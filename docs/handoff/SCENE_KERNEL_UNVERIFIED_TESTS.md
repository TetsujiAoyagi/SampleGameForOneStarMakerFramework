# `未確認` の test の追加測定: 候補の中核で、落ちた言明の後ろの保証を確かめる（スパイク）

## 0. メタデータ

- type: `research`（スパイク。code は採らない。工程は `flow.md` の「スパイク・`research`」）
- status: `B`（計画は A3 凍結版の revision 4。W0〜W6 が済み、owner の中間の判定待ち）
- branch: `claude/scene-kernel-unverified-tests`（この文書だけ。PR の base は `develop`）。実験の code は `claude/scene-kernel-unverified-tests-probe`（PR にしない。マージしない）
- implementation base commit: `4c31b6e4`（`develop`）。実験の branch は、K2b の仮配線の凍結 head `6be7b089` へ `4c31b6e4` を merge して始める
- implementation head commit: 配線の凍結 head は `f241c262`（W1 を流した `6d8cceef` に、費用の project の書き出しの直しだけを足した物。`unity/Assets` は同じ）。書き換えた test の凍結 head は `06ee5ca7`（後の commit は一覧の文書だけ）。候補の本番の前に固定したのは `d4e9e1a5`、本番の後に 2 本を直したのが `61e82579`（§6.5）、W5b の指摘を直したのが `06ee5ca7`（§6.8）
- A3 凍結記録（revision 4）: 承認者 owner（root）、2026-12-24、対象 `92853479`。根拠: 主担当の会話で、凍結（§5 の run と D9 の project の Build・起動の許可を含む）と W0 の再開を問い、owner が再々レビューの確認の後の凍結と、W0 からの再開を指示した。計画レビューは 3 回（§7）で、最後の回は追加の指摘なし。凍結の commit は §0 と §7 の記録だけを変え、§1〜§5 は `92853479` のままである
- A3 凍結記録（revision 2。revision 4 で置き換える）: 承認者 owner（root）、2026-12-24、対象 revision 2（`a8ca996c`）。根拠: 主担当の会話で、凍結してよいか（§5 の run と D9 の project の Build・起動の許可を含む）を問い、telemetry で測れるかの確認に答えた後、owner が「そのまま進めよう」と答えた。外部の計画レビューは行っていない。凍結の commit は §0 と §2.7 の最後の 1 項目だけを変え、答えと合否に関わる所は `a8ca996c` のままである
- risk: `normal`（製品の code・公開 API を変えない。答えは置き換えを続けるかの判断に使う）
- workflow task: `scene-kernel-unverified-tests`
- owner: root（依頼者）
- created: 2026-12-24
- expires: 2027-01-31、または結果を program へ移した時点
- harvest to: [SCENE_SYSTEM_PROGRAM.md](SCENE_SYSTEM_PROGRAM.md) §9「次の作業」の 4
- Phase A snapshot の取得案内・状態: 不要（Git の外の補助 file・期待値 file を使わない）
- Phase B result snapshot: 不要（結果は §6、code は push 済みの実験の branch の SHA で固定する）
- evidence bundle の取得案内・状態: ローカル固定済み（未昇格）。取得案内は task `scene-kernel-unverified-tests` の `evidence inspect`。W5b の担当が取得と閲覧を確かめた（直しの後の run の分は、その後に足した）
- C' blind bundle: 適用除外（`research`）
- 引継ぎ票:
  - 次の Phase と作業: owner の中間の判定（program §9 の「owner に返す事」の 4）。この文書の作業は全部済んだ。実験の branch `claude/scene-kernel-unverified-tests-probe` は、判定まで残す
  - 読む物: この文書の全部。program §9 の「次の作業」の 1・2・4 と「性能の測り方」。K2b の記録（`git show b994cb04:docs/handoff/SCENE_KERNEL_K2B_WIRING_SPIKE.md`）の §2.3・§6.1 の Q1 と Q2・§6.3
  - 必要な権限: Unity の EditMode の run と、測る project の Build・起動（D11。この凍結で許可済み）。commit・push は上の 2 つの branch だけ
  - 停止規則: §2.6。§1〜§5 を変えない。変えないと進めない時は、理由と案を書いて Phase A へ返す。owner の指示なしにマージしない
  - 引き渡さないもの: 期待する答え（§2.1 の予想は、結果を書く時に比べるだけに使う）

**出典。** 次の作業 2（中核だけの費用）の結果は、[PR #341](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/341) で `develop` に入った（2026-12-24）。§2.5 の線と場面は、program §9 の 2 とその「4 と 6 への入力」から引いた。`a86baf99` から `4c31b6e4` までの差は program の文書だけで、code は同じである。

## 1. 目的と対象外

- **目的:** 候補の中核（`SceneKernel`）へ置き換える作業を続けてよいかを owner が決められるように、K2b で途中までしか走らなかった既存の test の、残りの保証が成り立つかを確かめる。あわせて、配線した時の費用が、溜まらず、線に収まるかを確かめる。
- **利用者:** なし（製品の振る舞いは変えない。結果の読み手は、置き換えを続けるかを決める owner と、K2c の計画の担当）。
- **対象外:** 中核の規則の変更。公開 API・asmdef。Δ の採否（owner）。O9 の直し（次の作業 5）。到着の時間と実際の I/O（6）。旧い入口を消す事（7）。落ちなかった test の見直し（§2.7）。
- **現況:** K2b で、対照で通り候補で落ちた test は 94 件（method で 84 本）。うち 75 本（85 件）は `未確認` で、落ちた言明の後ろの保証が走っていない。中核はその後 PR #326 で変わった（終わった個体を捨てる、個体は番号でなく参照で渡す、N7・N13 を直した）が、配線は旧い中核の上に在る。

**目的の語の範囲。**
- 「残りの保証」: 75 本の、落ちた言明とその後ろに在る G1〜G11 の言明（§3 の「確かめる保証」）。既存の test に無い保証は範囲外で、操作の test（K2b の O1〜O16）が別に見る。
- 「成り立つ」: test が緑である事ではなく、その保証が、候補の中核を通った run で、公開の結果として観測された事（§2.4）。
- 「費用」: main thread の時間。「溜まらず」は、1,024 回の往復で時間の比と持ち続ける参照の数が増えず、どの出口の後も（遅れて戻る段は、戻った後に）参照の数が基準へ戻る事。「線」は、program §9 の 1 更新あたりの上限（通常の出入り 0.5 ms、季節の一括の撤去 8.3 ms）。
- 「配線した時」: 実験の仮配線。製品の配線ではない。
- 「続けてよいか」: program §9 の中間の判定（製品の側の改修 5・7 へ進むか）。置き換えの採用は、8 で決める。

**語。** 「対照」は切替なし（今の Director）、「候補」は `OSM_SPIKE_KERNEL=default`。G1〜G11 は K2b の記録の §2.3 の保証、Δn は契約の変更、N1〜N13 は同じ記録の §6.3 の「Δ の外」の規則である。

| G | 要旨 |
|---|---|
| G1 | Add は Ready か理由つきで決着し、待ったままにならない |
| G2 | Remove が正常に戻ったら、部分木の全部が終わり、資源が返っている |
| G3 | 一緒に外す全部の ViewOut・`OnPreUnLoaded` の後に、unload を始める |
| G4 | `OnPreLoaded` と `OnAfterUnLoaded` が対。`Dispose` は 1 回 |
| G5 | 対象自身は、子の終わりの後に外す |
| G6 | 同じ名前の実体は 1 つ。次の世代は、返却の後に始まる |
| G7 | 片付けの例外で撤去を止めない。解放の失敗は隔離・`ReleaseFailed` で出る |
| G8 | 閉じ始めた親の下に作らない |
| G9 | VFX は、持ち主の実体が外れる前に回収する |
| G10 | 閉鎖で、要求が決着し、scope を残さず、遅れた戻りが結果を変えない |
| G11 | 結果を確定してから外部の code を呼ぶ |

## 2. 意思決定と受け入れ境界

### 2.1 問いと予想

| # | 問い | 予想 |
|---|---|---|
| Q1 | 落ちた言明の後ろに在る保証は、候補で成り立つか | Δ1・Δ5 の test に破れは無い。組み立てが Δ で消える数本が `測れない` の候補になる |
| Q2 | 配線した候補で、出入りを繰り返しても、時間と参照が溜まらないか | 溜まらない（配線の入れ物を直した後） |
| Q3 | 配線した候補の費用は、線と「今の 2 倍」に収まるか | 一括は収まる。teleport は余裕が約 0.19 ms しか無く、外れうる |

### 2.2 決めた事

| # | 決定 | 理由 |
|---|---|---|
| D1 | 実験の配線で変えてよいのは次の 6 つだけ。(a) 個体を番号でなく参照で引く。中核の一覧が縮むようになったので、`Instances.Count` を次の番号に使う所（`FirstId`）と、子の一覧を歩く所（`HasNewRequestBelow`・`QuarantineBehind`）が、終わった子の消えた後も正しいかを W0 で確かめて直す。(b) 旧い `UnloadScene` の相手を、**その名前の枠を持つ、終わっていない個体。無ければ `FindLatest`** で引いて、中核の `Remove` を呼ぶ（K2b で分かっていた配線の誤り。3 本に効く）。`FindLatest` だけで引くと、旧い世代の unload の途中に次の世代が待つ時、対照は撤去中の旧い世代に当たって何もしないのに、候補は次の世代を外してしまう。3 本は、どれも旧い Unload の時点で旧い世代が枠を返しているか、世代が 1 つなので、この引き方で次の世代に届く。前の場合を見る test を 1 本足す（W0）。(c) 終わった個体の控えを外す（D2）。(d) 記録を、引数を作る前に止める口。(e) 費用の計時の口（§2.5）。(f) `LiveGenerationCount` が、中核の生きている個体の数を返す | 中核の規則と既存の製品の手順は変えない。(f) は、新しい中核に当たる事実が出来たため。ただし中核の自己申告なので、保証の証拠には使わない（D5） |
| D2 | 配線の入れ物 `_nodes`・`_requests`・`_removals`・`KernelWiringFaults._entries` は、**その個体の最後の決着の効果の後**に外す（中核は、終わり → 要求の決着 → 撤去の決着の順に知らせる）。遅れて戻る段（切り離した ViewIn、走っている `OnStabled`）が残る個体は、その戻りの後に外す。解放の失敗の例外は `SceneInstance` へ移し、親の撤去の決着と拒否の理由はそこから引く。終わった個体への Remove は、中核を呼ばずに `SceneInstance` の控えから答える | 今の配線は 4 つとも外さないので、O15 で往復に比例して増える。終わりの効果で外すと、続く決着が相手を引けず、`SceneReleaseFailedException` の元の例外も消える（G7） |
| D3 | **test を書き換える前に、元の test を新しい中核の上で流し直す（W2）。** §3 の一覧から外さず、足すだけにする | 中核も配線も変わったので、K2b の落ち方はそのままでは使えない。N7・N13 は直っている見込みである |
| D4 | 書き換えは §2.3 の 8 つの形だけ。**保証の言明は弱めない。** 替えた言明は 1 つずつ一覧にし、候補で流す前に commit で固定する | 「記録して続ける」が保証まで飲み込むと、破れが `破れなし` に化ける |
| D5 | 保証は公開の結果で見る: 要求・撤去の決着、`WhenEnded`、`ContainsScene`、hook・`Dispose`・unload・解放の回数と順、次の世代の Ready。候補で定数を返す読み口（`InFlightOperationCount`・`HasPendingUnload`・`GroupMemberCount`・`Drain` など）と `LiveGenerationCount` だけに頼る言明は、保証の観測に数えない。**`ContainsScene` が偽である事も、単独では数えない** | 候補で 0 や null を返す口は、何も起きなくても通る。候補の `ContainsScene` は、受理済みで `SceneBase` の無い個体にも偽を返す |
| D6 | 単位は test の 1 件（引数つきは場合ごと）。答えは `破れなし`・`破れ`・`測れない` の 3 つ | program の決め方 |
| D7 | telemetry の言明だけの 3 本は `測れない（配線が span を書かない）` とし、書き換えない（§3 の T）。残りの telemetry の 5 本は、telemetry の言明だけを替えて後ろを流す | 保証の言明が無い物は、流しても答えに効かない |
| D8 | 正しさの run と費用の run を分ける。正しさは製品の project の EditMode、費用は IL2CPP の Player（§2.5）。**EditMode の所要は合否に使わない** | 2 の結果で、Editor の Mono は Player の 6〜9 倍だった。倍率で換算もできない（場面で 0.94〜2.5 倍に割れた） |
| D9 | 費用の project は、2 で使った最小の project に `OneStarMaker/Scripts` の `Foundation`・`Runtime` と、その依存 package・DLL だけを足す。`.meta`（asmdef の GUID の参照と、DLL・analyzer の設定）、`Foundation/csc.rsp`、`packages-lock.json` も一緒に写す。製品の `ProjectSettings` を写し、IL2CPP・`High`・開発用の flag なし。測る code は `internal` を読むため `OneStarMaker.Tests` という名前の assembly に置く | 製品の Player は content の Build まで要り、測る物（判断と配線）に関係しない。asmdef の足し算は測る project の中だけで、製品には無い |
| D10 | 実験の配線が Δ を全部採った組だけを流す | 組を変えた時の取り直しは 8 の判定の前に行う（program） |
| D11 | **この文書の凍結で、§5 の表の run と、D9 の project の Editor の batch・Player の Build・起動を、実行の担当に許す。** 製品の project の Player は Build しない。Unity は 1 度に 1 つ、PC 全体の順番待ちの slot を通す | program の作業の範囲の中の、機械の操作である |

### 2.3 書き換えの規則（候補で流す前に固定）

| 形 | 落ち方 | 替え方 |
|---|---|---|
| S1 | 言明の不一致（契約の変更・規則の差を言明している） | `Assert` を、値を `REPLACED <test> <番号> <値>` として記録する呼び出しに替え、続ける |
| S2 | 来ない途中の状態を待つ、または保つ | 待つ条件に「候補で同じ操作の後に来る節目」を **または** で足す（例: Ready、または個体の終わり）。上限つきの待ちは残す |
| S3 | 差の結果の例外・null | 結果を受けて記録し、続ける。次の操作に要る参照が無い時は、同じ操作の戻り値から取る |
| S4 | 待っていた log が来ない、余分な log が来る | その log だけを記録に替える。`LogAssert.ignoreFailingMessages` を test の全体に掛けない |
| S5 | test が gate を握ったまま、候補では gate の後に来る物を待つ | gate を開ける所を、その待ちの前へ移す。gate を開ける前に見ていた「まだ終わっていない」は残す |
| S6 | 候補で定数を返す読み口 | 同じ事実を、D5 の公開の結果で見る言明へ替える |
| S7 | telemetry | telemetry の言明だけを記録に替える |
| S8 | 解放の回数が、候補ではロードの前に外れるので合わない | 「実体のロードに成功した個体は、解放がちょうど 1 回」に替える。成功していない個体は 0 回か 1 回（対照の取消の掃除は、ロードが無くても unload を 1 回呼ぶ）。`SceneRemovedLoadFailureTests` は、元の言明が無い `NoFault` を含む全部の件に書く |

- **替えた言明の期待値。** S1〜S4・S6〜S8 で替える言明ごとに、対照の値と、**Δn・Nn の規則から決まる候補の値**を、候補で流す前に一覧へ書く（例: Δ1 で、要求の結果は `NotReady`、理由は `Removed`）。要求・撤去の決着の値、終わりの理由、例外の型は、必ず期待値を持つ。
- **順の言明。** 記録の位置を比べる言明（`IndexOf` と `LessThan` の形）は、無い時の -1 で通る。両方の記録が在る事を先に言明し、`if` で「記録が在る時だけ比べる」形も同じに直す（どの記録が必ず在るかを、件ごとに候補で流す前に決める）。個体の終わりは `Removed`・`CancelCleanedUp` の両方か `WhenEnded` で見る。§3 の全件で、この形を洗い直す。
- **G4 の観測。** G4 は `OnPreLoaded` の開始・`OnAfterUnLoaded`・`Dispose` の対なので、`OnPreUnLoaded` の回数や解放の回数では観測した事にならない。G4 を付けた件は、個体ごとにこの 3 つを数え、`OnPreLoaded` を始めた個体で後の 2 つがちょうど 1 回である事を言明する（閉鎖と、その個体の解放の失敗を除く）。数える口は、test の `TestSceneBase` に 1 つ足す。
- **前提の記録。** 注入した例外、握った段、再入が本当に起きた事を、件ごとに `PREMISE` の行で記録する。
- **替えてはいけない物:** §3 の「確かめる保証」に当たる言明。S6・S8 で見方を替える時と、S5 で時点を移す時だけ、同じ保証を同じ強さで書き直す。弱めたかの判断は「保証が破れた時に、元の言明なら落ちるのに、書き直した方が通るか」で行う。
- **足してよい物:** 保証が D5 の口でしか書かれていない時の、公開の結果の言明。条件つきで言明を飛ばす分岐は足さない（最後まで走った事が、全部の言明が走った事になるように）。
- 操作（Add・Remove・取り下げ・gate の開閉・例外の注入）の種類と相手は変えない。順は S5 の時だけ変える。それでは組み立てられない test は、代わりの検査（§2.4 の行 7）へ回す。
- 書き換えは、元の method を残して、隣に `…_Continued` の名前で足す。元の test は対照で通る事の確認に使い続ける。
- 書き換えた test は **対照でも流す**。全部通り、`REPLACED` の値が、元の言明が求めていた値と同じ事を確かめる。違えば書き換えの誤りである。

### 2.4 正しさの答えの写し（run の前に固定）

run が `無効` なのは、compile error、切替か filter の違い、記録の欠け、旧い手順へ入った記録（`OLD`）か adapter の誤り（`ERROR`）が在る時だけ。直して流し直し、回数と理由を書く。候補で始まって終わらなかった test は、`無効` でなく「その待ちで落ちた」と読む。

1 件ごとに、上から順に見て、最初に当たった行を答えにする。

| 順 | 観測 | 答え | 次 |
|---|---|---|---|
| 1 | 書き換えた test が対照で落ちる。`REPLACED` の値が、対照で元の期待と違う。または対照で前提が起きない | まだ答えにしない | 書き換えの誤りを直す。直せなければ行 7 |
| 2 | 候補で、保証の言明で落ちる。または保証の決着を待つ所で止まる | `破れ` の候補 | その 1 件だけで流し直す。下の「破れの分け方」 |
| 3 | 候補で、保証でない言明で落ちる。または `REPLACED` の値が、候補の期待値と違う | まだ答えにしない | **その値が G の違反なら、値の不一致の形で見つかっても行 2 で読む。** 期待値を直してよいのは、保証の言明が全部成り立っている時だけ。原因を Δn・Nn の規則と code の行で書ければ、一覧に足して替える（全部で 3 巡まで）。書けなければ `破れ（原因不明）` の候補として行 2 と同じに扱う |
| 4 | 最後まで走ったが、「確かめる保証」のどれかが D5 の公開の結果で観測されていない | まだ答えにしない | 観測を足す（行 3 の巡に数える） |
| 5 | 候補で前提が起きず、「確かめる保証」が、その前提についての物である（失敗の扱いの G7、失敗や再入の後の G11、閉じかけの親への要求の G8 など） | まだ答えにしない | 行 7 |
| 6 | 最後まで走り、「確かめる保証」の全部が公開の結果で観測され、成り立つ | `破れなし`。前提が起きなかった件は `破れなし（前提は起きえない）` とし、起きえない規則を書いて別に数える | — |
| 7 | 組み立てが作れない、3 巡で終わらない、行 5 に当たる | 代わりの検査を 1 つ書き、下の「代わりの検査」で答える | — |

元の test が W2 で候補でも通った時は、書き換えずに行 4 から読む。

**代わりの検査。** 元の件の「確かめる保証」の全部と、その保証が要る前提を引き継ぐ。書く前に、保証ごとに「どの操作の後に、どの公開の結果を、どの値と比べるか」と、`PREMISE` に残す前提を一覧にし、候補で流す前に commit で固定する。上から順に見る。

| 順 | 観測 | 答え |
|---|---|---|
| 1 | 対照で、前提が起きない、保証のどれかが D5 の公開の結果で観測されない、または期待値と違う | 代わりの検査の誤り。直す（行 3 の巡に数える）。直せなければ `測れない（理由）` |
| 2 | 候補で、保証の言明で落ちる。または決着の待ちで止まる | §2.4 の行 2 |
| 3 | 候補で、前提が起きない、または保証のどれかが観測されない | `測れない（起きなかった前提か、観測できない保証の名前）`。**代わりの代わりは書かない** |
| 4 | 候補で、保証でない言明か、期待値の不一致で落ちる | §2.4 の行 3 と同じ。直せる巡が残っていなければ `破れ（原因不明）` の候補 |
| 5 | 両側で前提が起き、保証の全部が観測され、期待値と一致する | `破れなし（代わりの検査）` |

両側で通っただけでは 5 にならない。元の test が同じ保証を入口ごと（親を指す `AddChild` と名前だけの `Add` など）に言明している時は、入口ごとに観測する。保証の一部が観測できない事を、注記だけで済ませて 5 にしない。引き継げない保証が在れば、その保証だけを `測れない` とし、件の答えも `測れない` にする。

**破れの分け方。** `破れ` の候補は、次の順で分ける。分けられない事は `測れない` の理由にしない。
1. 誤っている test の行を書ける → test の誤り。直して取り直す。
2. 誤っている配線の行を書け、中核の入力・効果を変えずに直せる → 配線の誤り。まとめて直し、W1 からやり直す（2 回まで）。直し切れない物は `破れ（配線。未修正）`。
3. 中核の規則を足すか変えないと直らない → `破れ（Gn、原因の Δ か規則、足りない規則、満たせない操作の順）`。
4. どれとも書けない → `破れ（原因不明）`。

**Δ ごとの読み方。** Δ1（Δ4 を含む）と Δ5 の採用の条件の 1 つ目は、§3 の表でその Δ に付けた **全部の件** が `破れなし`（代わりの検査を含む）の時だけ満たす。

| 観測 | その Δ について書く事 |
|---|---|
| 3 の `破れ` か、原因不明の `破れ` が 1 件でも在る | 条件を満たさない。置き換えを中止するかの判断として owner に返す |
| `破れ（配線。未修正）` か `測れない` が残る | 条件を満たしたと言わない。その Δ の採否は保留。残った件と理由を並べる |
| 全部が `破れなし` | 条件の 1 つ目を満たす。代わりの検査の数を添える |

- Δ1 と Δ5 に付かない件（Δ7、Δ の外、telemetry）の `破れ` は、どの Δ を採っても残るか、Δ7 の採否に効く。同じ分け方で書き、3 と 4 は同じく owner に返す。`測れない` は名前を並べる。
- 配線の誤り・test の誤りを直した件は、最後の答えの隣に回数と行を書く。

**道具が破れを拾う事の確認（W3 の終わり、候補の本番の前）。** 誤った配線を 4 つ、1 つずつ入れて、書き換えた test の **全部**（R6）を流す。
- m-G2: Remove を、閉じ始めの時点で決着させる
- m-G3: 退場の hook（`OnPreUnLoaded`）を 2 frame 遅らせて始め、段はすぐ終わったと返す
- m-G4: `OnAfterUnLoaded` を呼ばない
- m-G6: 実体の返却の前に、次の世代を始める（枠を先に返す）

§3 で G2・G3・G4・G6 を付けた件ごとに、当たる誤りで赤になるかを表にする。赤にならない件は、言明を足して赤にするか、その操作にその誤りが現れない理由を書く。どちらも書けない件の、その保証は、観測されていないと読む（行 4）。G2 は、Remove の決着の継続の中で、部分木の終わりと解放の回数を読む言明で見る（「全員の終わりと決着の両方」を待つ形では、早すぎる決着が見えない）。G1 は待ちの上限が拾う。G5・G7〜G11 には当たる誤りを作らないので、答えの隣にそう書く。

### 2.5 費用の測り方と答えの写し（run の前に固定）

**測る区間。** 「撤去の要求から最後の unload の発行までの、待ちを除いた時間」を、次で定める。
- 始まり: `IScenes.Remove` を呼ぶ直前。終わり: 対象自身の実体の unload（測った時の名前は `PerformUnitySceneUnload`。今は `ISceneBody.Unload`）に入った時（対象は最後に外れる。G5）。
- 偽の I/O と hook は、全部、呼び出しの中で同期に終わる（例外は C2 の Add の 2 件だけで、2 の場面と同じく実体のロードで止める。片付けは計時の外で行う）。待ちは、対照の `DrainAndRemoveAsync` に在る 2 回の `UniTask.Yield()` だけになる。計時は、各 `Yield` の直前で止め、再開の直後に動かす。止めた回数と動かした回数を記録する。
- **区間の自己検査:** 呼び出しが戻った時と、毎 frame の終わりに、計時が動いたままなら、数えていない待ちが在る。止めた回数と動かした回数が違う時も同じ。その標本は誤りとする。対照は止めた回数が 2、候補は 0 で、unload の発行の数が閉じる個体の数と同じ事も標本ごとに見る。W0 で待ちの数が違うと分かった時は、測る前に、この行を実際の数へ直して記録する（区間の定義は変えない）。
- 線と比べる値は別の区間で、候補の **1 回の更新の中の呼び出し全部の、始まりから戻りまで**（撤去の決着まで、同じ呼び出しで終わる）。

**両側で揃える物。** 同じ Player の file、同じ偽の factory・hook・I/O、telemetry は Off、画面と log の出力なし、寿命の記録は引数を作る前で止める（D1 の (d)）。違うのは環境変数だけ。

**場面。** 組み方・生存数・暖機・GC・cache の追い出し・統計（C5 は、cache の追い出しと GC を組の前だけに行う）（順位で取る中央値と p95、3 回の起動の真ん中）は、2 の HANDOFF（`git show d66ac4ab:docs/handoff/SCENE_KERNEL_UNITY_COST.md`）の §2.3・§2.4 と同じにし、場面の定義と `defs.csv` は `9eb4421e` の物を使う。計る直前に、生存数と、全部が Ready で閉じていない事を、公開の口で確かめる。

| # | 場面 | 標本 | 見る値 |
|---|---|---|---|
| C1 | 2 の N1（セルと環境の子の往復。生存 100） | 200 | 候補の合計 ≤ 0.5 ms |
| C2 | 2 の N3b（teleport。セル 9 件・22 個体を外し、2 件を Add） | 200 | 候補の合計 ≤ 0.5 ms |
| C3 | 2 の B1（季節 116 個体の撤去） | 100 | 候補の合計 ≤ 8.3 ms |
| C4 | 上限の規模: 親と `OnDemand` の子 255（256 個体）の親の撤去（O16 を上限へ直した形） | 100 | 上の区間で、候補 ÷ 対照 ≤ 2.0 |
| C5 | 同じ子の Add → Ready → Remove を 1,024 回（O15）。1 起動で 10 組。**組ごとに新しい Director で始め**、暖機は別の Director で行う | 10 組 | 候補の、最後の 64 回の合計 ÷ 最初の 64 回の合計 ≤ 1.2 |

- C1〜C3 と C5 は対照でも流し、記録だけにする。C4 の区間は C3 でも両側で取り、比を記録だけにする。C2 と C3 は、中核だけの所要（2 の口）も同じ Player で取り、配線の分を分ける。
- N2・N3a・N4 を流さないのは、2 で C2（N3b）より線から遠かったためである。
- 起動は対照・候補を交互に 3 回ずつ、計 6 回。C4 の比は、それぞれの 3 回の真ん中の中央値どうしで取る。p95 の比も同じに取る。C5 は組ごとの比の中央値を起動の値とし、その 3 回の真ん中を使う。
- 起動の前の静かさの条件と `無効` の決め方は 2 と同じ。遅い事は `無効` の理由にしない。

**参照の数（Q2。正しさの run で、EditMode で見る）。** O15 の往復の 64 回目・1,024 回目の後に、中核の `Instances` の数と、配線の側で個体・要求・撤去を持つ全部の入れ物の数を記録する。入れ物の一覧は、W0 で配線の field を全部読んで作る（D2 の 4 つに限らない）。

**参照の数は、成功した往復だけでなく、出口の種類ごとにも見る。** 下の種類ごとに 1 度暖機し、生きている個体が同じ状態の数を基準として、64 回くり返した後に、全部の入れ物と中核の `Instances` が基準の数へ戻るかを見る。
- PreLoad の途中の取り下げ / 実体のロードの途中の Remove / hook の失敗（`OnLoaded`・`OnStabled`）/ ロード中の子を持つ親の Remove / 拒否された Add（閉じかけの親、隔離した名前）/ 終わった個体への Remove
- **遅れて戻る段:** `OnStabled` と ViewIn のそれぞれを握ったまま外し、個体の終わりを確かめてから戻す。戻した hook が戻り切った事を `PREMISE` に残し、その後の数を基準と比べる。戻す前の数は記録だけにする。

**答えの写し。** 基準は 3 つで、別々に答える。どの基準も上から順に見る。

| 順 | 観測 | 答え |
|---|---|---|
| 1 | 標本の誤り（自己検査、始めの状態、終わりの状態）、遅れた段が戻り切った事・出口の操作が起きた事・基準の数のどれかを確認できない、設定の違い、Build か起動ができない、`無効` が同じ起動で 3 回続く | `測れない`。口を直して 1 度だけやり直す。なお残れば owner に返す |
| 2 | **溜まり:** 参照のどれかが、1,024 回目で 64 回目より多い。**遅れた段が戻った後、または出口の種類のどれかを 64 回くり返した後に、基準の数より多い。** または C5 の比が 1.2 を超える | `溜まる`。配線の入れ物が原因と行で示せる時は、直して W1 から取り直す（§2.4 の「2 回まで」に数える）。中核が原因なら owner に返す |
| 3 | **線:** C1〜C3 のどれかで中央値が線を超える。**2 倍:** C4 の中央値の比が 2.0 を超える | `線の外`・`2 倍の外`。中核の分と配線の分を添えて owner に返す。ここでは直さない |
| 4 | **線:** C1〜C3 の全部で p95 が線以下。**2 倍:** C4 の中央値と p95 の比が、どちらも 2.0 以下。**溜まり:** 2 に当たらない | `線の内`・`2 倍の内`・`溜まらない` |
| 5 | 残り（中央値は内で、p95 だけが外） | `割れ`。全部の起動を 1 度だけ取り直し、取り直した分だけを 1 から読む。また 5 なら `外（p95 だけ）` として 3 と同じに返す |

- 答えに必ず添える: 余裕の %、最大、線を超えた標本の数、対照の値、「この PC の描画の無い Player、偽の I/O、実験の配線」の但し書き。実験の配線は製品の配線ではない。線の外でも内でも、製品の配線の値は 6 と 8 が見る。
- D9 の project が Build できない時も、EditMode の値で代えない。`測れない` と書き、正しさの答えは別に出す。

**保証と費用を合わせた、owner への渡し方。** 判定は owner がする。担当は、当たる行を全部書く。

| 結果 | 渡し方 |
|---|---|
| 中核の規則を足さないと直らない `破れ`、または原因不明の `破れ` が在る | program の決定の「中止して owner に報告」に当たる。費用の結果に依らない |
| Δ1 か Δ5 に `測れない`・`破れ（配線。未修正）` が残る | その Δ は保留。中間の判定へは「条件を満たしていない」と渡す |
| 保証は全部 `破れなし` で、費用のどれかが外か `溜まる`（中核が原因） | 「費用の基準を満たせない時」の候補として返す。中核の分と配線の分、まだ使っていない評価の直し（2 で認められた 1 回）で減る見込みを添える |
| 保証は全部 `破れなし` で、費用に `測れない` が在る | 保証の条件は満たした。費用は 6 まで未確認、と渡す |
| 保証は全部 `破れなし` で、費用は 3 つとも内 | 中間の判定へ進める材料がそろった、と渡す |

### 2.6 成立条件・終わり方・停止規則

- 不変条件: 対照で、元の test と書き換えた test が通る。候補で `OLD`・`ERROR` の記録が 0。`Kernel/*.cs` は `4c31b6e4` と byte で同じ。§3 の保証の欄と §2.3〜§2.5 は、候補の run の後に変えない（変える必要が出たら、元の答えを残し、別の欄に書く）。
- 成立条件: §3 の全部の件に答えが在り、Δ1・Δ5 の読みと、費用の 3 つの答えが書けている。
- `REPLACED` の候補の期待値は、W3 の head で固定する。run の後に直した時は、元の値と理由を残し、W5b で全部読む。
- 終わり方: `完了`（成立条件を満たした。答えが否定でも完了）か、`部分`（下の上限に当たった。答えた物と答えていない物を分ける）。
- 停止規則:
  - W1 の一致を取る直しは 5 回の run まで。K2b で `MATCH` だった台本に残る不一致が在れば、W2 へ進まず `部分` で返す（配線が崩れたまま test を測らない）。
  - 書き換えの巡は 3 回、配線の直しの取り直しは 2 回、費用の取り直しは 1 回まで。
  - 中核の規則、公開 API、製品の asmdef の変更が要ると分かったら、作らずに記録する。
  - `破れ`（3 か 4）が出ても、残りの件は流し切ってから返す（1 件の破れだけでは、owner が範囲を読めない）。

### 2.7 ここでは答えない問い

- Δ を 1 つずつ外した組、製品の配線、実際の I/O、実機。所有: program §9 の 6・8、K2c。
- K2b で **通ったが数えなかった** test のうち、D5 の定数の読み口を呼んだ 104 件。program の 4 は落ちた test だけを問う。D1 の (f) で、`LiveGenerationCount` の分は実際の数を読むようになり、W2 の結果に現れる。残りの読み口の扱いは K2c（program §9「K2b から K2c への入力」）。
- 次の作業 6 の計時（6 への入力。W6 で program へ移す）: 到着の時間と frame 時間は、telemetry で取る事に限らない（owner、2026-12-24）。実験の配線は寿命の span も Stable の時刻も出さず、撤去の span は frame の待ちを含む経過時間である。6 の Phase A で、両側に span を足す案と、telemetry に依らない同じ計時の口を両側に足す案を比べて決める。どちらでも、Stable の印がその個体に結び付く事の対照は要る。
- 未決事項: なし

## 3. 対象の表

`未確認` の 75 本（85 件）の全部。原因の合計: Δ1 が 32 本、Δ5 が 5 本（ほかに Δ1 と重なる 1 本）、Δ7 が 5 本、読み口だけが 2 本、Δ の外が 24 本、telemetry が 7 本（ほかに Δ1 と重なる 1 本）。program の「65 本」は、落ちた言明より後ろだけを数えた物。この表は、落ちた言明そのものが保証の物も入れるので多い。

「形」は §2.3 の、最初に落ちた言明の替え方。W2 で落ち方が変わったら直し、直した事を書く。「確かめる保証」は減らさない。

revision 3 で、75 本の本体の言明と、この欄を 1 本ずつ突き合わせ、抜けていた保証を足した。外したのは N3 の `ReleaseFailed_…` の G11 だけである（本体に、結果の確定と外部の呼び出しの順を見る言明が無い）。

**Δ1（32 本・42 件）** — 締切の後の Remove・取り下げで、Ready まで進めずに外す。

| test | 形 | 確かめる保証 |
|---|---|---|
| `SceneDemandTests.PendingUnload_ConsumedAtReady_AutoCreatedAncestor`・`…_IncrementalChild` | S1 | G2。前の 1 本は G1（子の要求が `ParentRemoved` で決着）も |
| `SceneDemandTests.RemoveLoading_AfterPoNR_WaitsEnded` | S1 | G1（要求が理由つきで決着）・G2 |
| `SceneDemandTests.ReservedAncestor_NameOnlyChildAdd_LiftsReservation` | S3 | G1（拒否の理由つき決着）・G2（閉じた P が終わる） |
| `SceneDemandTests.SoleWithdraw_AfterPoNR_ReadyThenRemoved` | S1 | G1・G2・G4 |
| `SceneDemandTests.WithdrawAfterPoNR_NewAddBeforeReady_KeepsInstance` | S1 | G1（2 つ目の要求が Ready）・G6 |
| `SceneDirectorCancellationTests.UnloadScene_AfterPNR_RegistersPendingUnload` | S1 | G2 |
| `SceneDirectorFailedLoadCleanupTests.Recover_ChildPreUnloadHookFails_RemovesWholeGroup` | S1 | G1・G2・G7 |
| `SceneDirectorFailedLoadCleanupTests.Recover_PreUnloadHookFails_RemovesAndLogsHookOnce` | S1＋代わりの検査（候補では hook に入らず、注入した失敗が起きない） | G1・G2・G7 |
| `SceneDirectorFailedLoadCleanupTests.UnloadScene_DuringFailedAdd_DoesNotLeavePending` | S3 | G1・G2 |
| `SceneDirectorSceneScopedAssetLoadTests.DirectUnloadDuringOnLoadedAssetLoad_RunsOnceAfterStable_AndLeavesNoOwner` | S1 | G2（所有者が残らず、解放 1 回）・G4。所有者を数える時点を `Removed` から個体の終わりの通知へ広げる |
| `SceneDirectorTelemetryTests.DeferredUnloadAndRepeat_AreSeparateRequests` | S7 | G2 |
| `SceneDirectorTransitionTests.SwitchScene_FromOwnOnStabled_ThenHookThrows_Returns` | S1 | G1・G2（P・N・M が終わる） |
| `SceneFailureReclaimTests.DeferredRemoveReleaseFailure_FirstRemoveFails` | S3 | G1・G7 |
| `SceneInstanceContractTests.ReadyNotification_Reentry` | S2 | G1・G2・G6・G10・G11。(a) と (d) は通知の中の取り下げ・閉鎖が確定した Ready を変えない事、(c) は撤去が要求の公開の後に始まる事（G11）。(b) の出し直しは、Ready の通知か、B の終わりの通知で出す |
| `SceneLegacyCompatTests.PendingInstance_AfterTaskAndHideRunAfterRemovalStarts` | S1 | G1（旧い Add が戻る）・G2 |
| `SceneOperationBoundaryTests.OnDemandChild_JoinsEndsAndReenters` | S1 | G1・G2・G6 |
| `SceneOperationTests.StabledFault_RetainsTargetUntilRemoval` | S1 | G1（元の例外で決着）・G2・G4（終わりの通知は合わせて 1 回）・G10 |
| `SceneOperationTests.ReentrantRemoval_KeepsSuccessorPendingUnload`（D1 の (b)、N10） | S1 | G1・G2・G6 |
| `SceneRemovedLoadFailureTests.LegacyUnload_InOnStabled_ThenOwnOnStabledThrows_Converges` | 元のまま候補で通る（W2）。足りない観測だけを足す | G1・G2・G4・G6。順の関数（`AssertOrder`）は呼ばないので、G3 は付けない。残数の言明が D5 の口だけなので、次の世代の Ready（G6）を足す |
| `SceneRemovedLoadFailureTests.Remove_DuringLoad_NoFault_ReachesReadyThenRemoved`（6 件） | S6・S8 | G1・G2・**G3・G5**・G4・G6。下の「必ず在る記録」。Ready に達する言明は S1 |
| `SceneRemovedLoadFailureTests.Remove_DuringLoad_ThenOwnOnStabledThrows_Converges`（6 件） | S6・S8 | G1・G2・**G3・G5**・G4・G6。下の「必ず在る記録」。`PStabled` のほかは、候補では例外が投げられない見込み（前提は起きえない） |
| `SceneTransitionsTests.Switch_FromOwnOnStabled_ThenHookThrows_ResultIsTerminal` | S1 | G1・G2（P・N・M が終わる） |
| `SceneTreeClosureTests.ParentRemove_ChildFailsAfterDeadline_ReclaimEndsChild`（Δ5 にも付ける） | S4 | G1・G2・G4・G5 |
| `SceneTreeClosureTests.ParentRemove_ConsumesChildPendingUnloadOnce` | S1 | G2・G4・G5 |
| `SceneTreeClosureTests.ReservedChildReadyEvent_RejectsGrandchildUnderUnmarkedParent` | 代わりの検査 | G2・G8（親を指す `AddChild` と、名前だけの `Add` のそれぞれ）。手順と期待値は、この表の下の「閉じかけの親の代わりの検査」 |
| `ScenesDebugCommandHandlerTests.Handler_PendingUnloadAfterPointOfNoReturn_IsMarkedOnlyOnThatRow` | S1 | G2 |
| `StreamingIntegrationTests.PendingUnload_CellStabilizes_ThenAutoUnloads` | S1 | G2 |
| `DistanceSeasonIntegrationTests.DeferredRemove_SwitchesWithoutReentry` | S2 | G2・G6 |
| `DistanceSeasonIntegrationTests.RepeatedVisits_KeepOnlyLiveTargets` | S1 | G1・G2 |
| `MajorEventDriverTests.CompletionDuringLoading_EndsAndUnloadsOnce` | S1 | G2・G4 |
| `MajorEventDriverTests.TerminalDuringLoading_ReturnsToIdleOnlyAfterAddEnds` | S1 | G2・G6 |
| `SceneTelemetryOffTests.OffSkipsObservationAcrossOutcomes`（W2 で足した件） | S1・S7 | G1・G2 |

**閉じかけの親の代わりの検査（`ReservedChildReadyEvent_…`）。** 元の test は、C が閉じかけで、N は生きていて自分には印が無い時に、2 つの入口がどちらも `ParentLeaving` で拒む事を見る。C のロードの gate を開ける前に要求を出す形は使えない: 対照の C は予約の段階で閉じておらず、`Add(Y)` を受理して予約を解く（`ReservedAncestor_…` が言明している振る舞い）。操作は元と同じ（C の取り下げ → C のロードの gate を開ける）にし、**N の `OnAfterUnLoaded` と、C の実体の unload を握って**、2 つの時点で同じ 2 つの要求を出す。

| 時点 | 前提（`PREMISE`。両側とも） | `AddChild(N, Y)` | `Add(Y)` |
|---|---|---|---|
| (A) gate を開け、N の `OnAfterUnLoaded` に入った後。まだ戻さない | C も N も閉じていて（`IsClosing`）、どちらも終わっていない | `ParentLeaving` | `ParentLeaving` |
| (B) N の hook を戻し、C の実体の unload に入った後 | C は閉じていて終わっていない。N は終わっている | `ParentEnded` | `ParentLeaving` |

- どちらの時点の後も、最後まで、Y は 1 度も作られない。unload を戻すと、C は `Withdrawn` で終わり、部分木に何も残らない（G2）。
- **G8 の観測は (A) で決める。** 生きている閉じかけの親への `AddChild` を通す誤りは、(B) では `ParentEnded` に隠れるためである。(A) の前提か、2 つの入口のどちらかを観測できなければ、この件は `測れない` で、Δ1 の「全部の件が `破れなし`」に入れない。
- **別に記録する事（合否に入れない）:** 「N 自身に印が無い」時点の有無。取り下げの呼び出しが戻った直後の `N.IsClosing` を `REPLACED` に残す（予想: 対照は偽、候補は真）。候補は、C を閉じる同じ処理の中で、効果を渡す前に子孫の全部へ印を付けるので（`SceneKernel.CloseBatch`）、この操作では印の無い N が見えない。必須の子への遅らせた Remove では、印が祖先だけに在る時点が候補にも在りうるが、元の test の操作ではないので、この件では答えない（K2c への入力に名前を残す）。

**`SceneRemovedLoadFailureTests` の、必ず在る記録。** 元の `AssertOrder` は、記録が欠けると順を比べずに通る。書き換えた test は、次の 2 つを分けて、この順に言明する。

**(1) 保証（到達した段から決まる）。破れは §2.4 の行 2 で、行 3 で期待値を直してはならない。** 到達は fixture の記録で読む（`OnPreLoaded` の開始、実体のロードの成功、`OnLoaded` の正常な終わり）。実体のロードの成功は、記録を 1 つ足す。

| 到達した事 | 必須になる事 | 保証 |
|---|---|---|
| `OnPreLoaded` を始めた | `OnAfterUnLoaded` と `Dispose` がちょうど 1 回 | G4 |
| 実体のロードが成功した | 解放がちょうど 1 回（S8） | G2 |
| `OnLoaded` を正常に終えた | `OnPreUnLoaded` がちょうど 1 回 | G3 の前提（元の `AssertOnce`） |
| N・M の `OnPreUnLoaded` と、N・M の解放が在る | その `OnPreUnLoaded` が、N・M の最初の解放より先 | G3 |
| P の解放に入った（unload の入口の中で読む） | N・M が終わっていて、成功したロードの分の解放が済んでいる | G5 |
| P の `OnPreUnLoaded` が在る | N・M の最後の解放より後 | 元の言明の、既存の順の条件 |

`OnPreUnLoaded` と解放が 2 回以上なのも、到達に依らず行 2 である。

**(2) どの段に到達するかの予測。** 対照は、どの時点でも N・M・P が 3 つとも到達する。候補は、段の規則（子の実体は、親の実体の後に始まる。閉じた後は、次の段を始めない）から次になる。

| 握った時点 | 実体のロードの成功 N / M / P | `OnLoaded` の終わり N / M / P | G3 が見える物 |
|---|---|---|---|
| `PLoad` | 0 / 0 / 1 | 0 / 0 / 0 | 無い（前提は起きえない） |
| `NLoad` | 1 / 1 / 1 | 0 / 1 / 0 | M |
| `NLoaded`・`NStabled` | 1 / 1 / 1 | 1 / 1 / 0 | N・M |
| `PLoaded`・`PStabled` | 1 / 1 / 1 | 1 / 1 / 1 | N・M |

- **(1) が全部成り立ち、(2) の到達だけが予測と違う時に限り、§2.4 の行 3 で読む。** 直すのは (2) の表だけで、(1) は変えない。例: `NLoaded` で N の実体のロードが成功し、N の解放が 0 回なら、行 2。N の実体のロードがそもそも始まっていなければ、行 3。
- (2) も言明するので、記録が欠けて (1) を比べずに通る事は無い。
- m-G3 では、`NLoaded` から `PStabled` の 4 時点 × 2 本が赤になる事を求める。
- `PLoad` の候補の G3 だけは §2.4 の行 4・5 に当てず、`前提は起きえない` と書く（(1) と (2) が通った時に限る）。ほかの保証は、`PLoad` でも観測する。

**Δ5（5 本。ほかに上の `ParentRemove_ChildFailsAfterDeadline_…`）** — 閉じた部分木のロード中の子を、Active まで進めずに外す。

| test | 形 | 確かめる保証 |
|---|---|---|
| `SceneDirectorSceneScopedAssetLoadTests.ParentUnloadDuringChildOnLoadedAssetLoad_RunsOnceAfterStable_AndLeavesNoOwner` | S1 | G2・G4（Δ1 の同じ関数と同じ直し） |
| `SceneTreeClosureTests.LateActiveChild_StabledAwaitsParentRemoval_Converges` | S2 | G1・G2。子の `OnStabled` に入らないので、相互の待ちは起きえない見込み |
| `SceneTreeClosureTests.StuckDrain_SnapshotShowsSubtreeAndReservations` | S1 | G2・G7。診断の項目の言明だけを替える。隔離の組では、捨てている Remove の結果を受け、`SceneReleaseFailedException` を言明する |
| `DistanceSeasonIntegrationTests.ParentExit_WaitsForLoadingCell` | S1 | G2・G5（子の終わりが季節より先。順の言明の規則で書き直す） |
| `SeasonMajorEventPlayTests.SessionUnloadDuringEventLoad_EventEndsAfterPending_AndRequestsAreRejected` | S1 | G2・G8 |

**Δ7（5 本）** — 祖先が Active になってから子が始まる。「祖先のロード中に子が PreLoad 中」という組み立てが来ないので、多くは S2 で「子が受理済みで、まだ始まっていない」へ広げる。

| test | 形 | 確かめる保証 |
|---|---|---|
| `SceneDemandTests.SharedAncestor_WithdrawOneCell_KeepsAncestorAndOther` | S2 | G1（残りの要求が Ready）・G2 |
| `SceneDemandTests.SharedAncestorLoadStartedByOther_NotCanceled` | S2 | G1・G2 |
| `SceneFailureReclaimTests.AutoCreatedAncestorJoiner_ChildPreLoadFault_AncestorReachesReady` | S2 | G1・G2 |
| `SceneLegacyCompatTests.UnloadDuringAncestorLoad_CancelsInWindow` | S2 | G1・G2・G4 |
| `SceneDirectorConcurrentAddSceneTests.Concurrent_AddTwoCells_UnloadOneDuringParentLoad_Converges`（D1 の (b)） | 元のまま候補で通る（W2）。足りない観測だけを足す | G1（残りのセルが Stable）・G2 |

**読み口だけ（2 本）**

| test | 形 | 確かめる保証 |
|---|---|---|
| `SceneFailureReclaimTests.RecreatedNecessaryChildFault_KeepsReadyParent` | S6 | G1・G2・G6 |
| `SceneInstanceContractTests.Dispose_ClosesSupersededUnregisteredGeneration` | S6 | G10 |

**Δ の外（24 本）**

| 規則 | test | 形 | 確かめる保証 |
|---|---|---|---|
| N1 | `SceneInstanceContractTests.StabledRemovesOwnAncestor_NotReady` | S1＋代わりの検査（候補では、旧い Add の時に Root がもう終わっている） | G1・G2・G8（閉じ始めの後の旧い Add は例外で決着） |
| N1 | `SceneTransitionsTests.TransitionChain_ResultShape_ExitsAfterReady` | S3 | G1・G2 |
| N2 | `SceneDemandTests.MutualDemand_BothWithdrawnBeforePoNR_BothCleaned` | S1 | G1・G2・G4 |
| N3 | `SceneDirectorContentLoaderTests.DeclaredSnapshotScene_CanceledInPreLoad_IsCleanedUpThroughTheRegistryOnly` | S1 | G1・G2 |
| N3 | `SceneDirectorDebugSnapshotTests.Capture_DuringCancelCleanup_ShowsLoadCanceled` | S1 | G2 |
| N3 | `SceneUpdateActivationGateTests.ReleaseFailed_OnCancelCleanup_DoesNotBlockOtherScenesActivation` | 代わりの検査 | G7。候補では unload が呼ばれず、注入した失敗が起きない。A の `ReleaseScene`（両側の取消の掃除が通る）で失敗させる。前提: 注入した例外がちょうど 1 回投げられ、A が `LoadCanceled` を通り `PreUnloading` を通っていない。期待（両側とも）: A の要求が決着し、`WhenEnded` の理由が `ReleaseFailed`、`Remove(A)` が `SceneReleaseFailedException` で中の例外が注入した物、A への次の Add が `ReleaseFailed` の拒否、Director は閉じていない、B の新しい Element が動き始める（元の言明） |
| N3 | `VfxSystemSceneDirectorTests.CancelDuringPreLoad_DestroysAtLoadCanceled` | S3 | G9 |
| N4 | `SceneRemovalFailureTests.CleanupFaults_CancelCleanup_ContinueLoggedOnce` | S4 | G1・G2・G6・G7（2 つの log が 1 回ずつ。順だけを替える） |
| N5 | `SceneFailureReclaimTests.NestedLoadedFault_ChildPreUnloadFaultOnce_ReclaimCompletes`・`NestedLoadedFault_FaultsOnTwoLevels_ReclaimCompletes` | S1 | G1・G2・G4・G6・G7 |
| N6 | `SceneFailureReclaimTests.RootLoadedFault_ChildPreUnloadFaultOnce_ReclaimCompletes` | S1 | G1・G2・G4・G6・G7 |
| N7 | `SceneFailureReclaimTests.RootLoadedFault_LoadingIncrementalChildPreUnloadFails_RemovedOnce` | S1＋代わりの検査（候補では I が論理の段に入らず、注入した失敗が起きない） | G1・G2・G4・G7 |
| N8 | `SceneFailureReclaimTests.UserRemoveOfIncrementalChild_ParentFailsMidway_KeepsNormalHookHandling` | S5 | G2・G4・G7。hook の回数は、相対の比較に加えて 1 回と言明する |
| N8 | `DistanceBranchClosureTests.CloseAtPreLoaded_ReclaimsDespiteIgnoredCancel`・`CloseAtPreLoaded_StabledCancel_ReclaimsChild`・`CloseDuringPreLoadingEvent_ReclaimsOnlySelectedChild` | S5・S8 | G1（セルの Add が理由つきで終わる）・G2（子の終わり 1 回、旧い枝の残り 0）・G5。gate を開ける前の「まだ」の言明からは、子の項だけを外し、子の終わりが季節より先である事を足す |
| N9 | `SceneOperationBoundaryTests.DisposeDuringHooks_BlocksFurtherTransitions` | S1 | G10 |
| N9 | `SceneOperationTests.ParentOwnsChild_DuplicateUnloadJoins` | S2 | G2・G4 |
| N10 | `SceneOperationTests.Reentry_DoesNotAdoptOldTarget`（D1 の (b)） | S1（直した配線でも、3 つ目の世代の登録の言明で落ちる） | G1・G2・G6 |
| N11 | `SceneTreeClosureTests.ParentRemove_WaitsChild_LineageOnlyAdmission` | S1 | G1（受理済みの旧い Add が決着）・G2・G8 |
| N12 | `SceneUpdateActivationGateTests.Removal_ViewOutInProgress_KeepsGateClosed` | S1 | G2 |
| N13 | `SceneDirectorFailedLoadCleanupTests.Recover_FailedAfterUnload_LoggedAndRemoved_AllowsReAdd`・`Recover_FailedPreUnload_LoggedAndRemoved_AllowsReAdd` | S4 | G1・G2・G6・G7 |
| N13 | `SceneDirectorFailedLoadCleanupTests.Recover_FailedUnityUnload_QuarantinesName` | S4 | G1・G7 |

**telemetry（7 本。ほかに Δ1 の `DeferredUnloadAndRepeat_…`）**

| test | 形 | 確かめる保証 |
|---|---|---|
| `SceneDirectorTelemetryTests.StableMarkerBindsExactInstanceBeforeReady` | S7 | G1・G2 |
| `SceneStreamingBackendTests.RequestAdd_AfterParentClosing_IsRejectedAndObserved` | S7 | G1・G8 |
| `SceneStreamingBackendTests.RequestRemove_WritesVerboseUnloadSpan` | S7 | G2 |
| `StreamingIntegrationTests.Backend_RequestAdd_PropagatesPriorityAndVerboseTelemetry` | S7 | G2 |
| **T:** `SceneDirectorCancellationTests.UnloadCancellation_RecordsSeparateFailedJoinAndCancelRequest`・`SceneDirectorTelemetryTests.LifecycleTelemetry_ReportsPhasesAndOutcomes`・`SceneEventIdentityTests.Events_CarryInstance_SequenceMonotonic` | — | なし。`測れない`（D7） |

**対象に入れない 9 本**（K2b で意味が決まった物）: 順序依存 5 本、`test だけの書き直し` 2 本、`契約の変更` 2 本。W2 の元の test の run には入る。

**W2 で足す規則。** 対照で通り、新しい中核の候補で落ちた test が、上の 75 本にも 9 本にも無い時は、同じ手順で原因を書き、当たる Δ・規則の表へ足す。確かめる保証は、その test の本体に在る G の言明の全部にする。原因を書けなければ、保証の言明で落ちたかに関わらず、§2.4 の行 2 から読む。9 本が別の形で落ちた時も同じ。

## 4. 作業順

| # | 作業 | 完了の条件 |
|---|---|---|
| W0 | 実験の branch を作る（`6be7b089` へ `4c31b6e4` を merge。衝突は `tools/SceneKernelOfflineTests/Program.cs` の 1 file の見込み）。D1 の (a)〜(f)。旧い世代の unload の途中に次の世代が待つ時の旧い `UnloadScene` の test を 1 本足す。O13 を参照へ、O16 を 256 個体へ直し、参照の数の test（往復、出口の種類ごと、遅れて戻る段）を足す。配線の field を全部読み、入れ物の一覧を §6 に書く。並行して、D9 の project の Build と起動を 1 度通す | compile が通り、K2b の W0 の 6 本が候補で動く。費用の口は、自己検査が両側で通る（所要の値は見ない） |
| W1 | 配線の正しさの台本を作り直して流す（K2b の W1 と同じ比べ方）。元の数は 456 本。数が違えば、理由を書いてから進む | 全部が `MATCH`。名指しの例外は、`release_failed_waits_children` の `quarantine` と、未検査の `remove_deferred_closes_staged_child` だけ。通った head を配線の凍結 head として §0 に書き、push する |
| W2 | 元の test を対照と候補で流し、落ちる集合と言明を取り直す。O1〜O16 も流す | §3 の表の形を確定し、足す test を書いた |
| W3 | test を書き換え、対照で流し、替えた言明の一覧を §6 に書く。道具の確認 4 つ | 対照で全部通る。候補の期待値の一覧と、代わりの検査の前提と保証の一覧と、誤り 4 つの件ごとの表が埋まっている。その head を固定して push する |
| W4 | 書き換えた test を候補で流し、§2.4 で答える | §3 の全部の件に答えが在る |
| W5 | 費用の run（配線の凍結 head から。W4 で配線を直した時は、直した head から） | §2.5 の 3 つの答えが在る |
| W5b | 記録の確認 1 回（別の文脈）: `破れなし` の全件で、保証の言明が弱まっていないか、候補の期待値が規則から出るかを、元の test と code で確かめる。替えた言明の一覧・XML・記録・CSV と §6 を突き合わせる | 不一致 0、または直した記録 |
| W6 | 結果を program §9 の 4 へ移し、owner の中間の判定へ渡す | — |

- W0 の費用の project は、W1〜W4 を待たせない。Unity の run は重ねない。
- Phase A へ戻す条件: §3 の保証が契約の文と食い違うと分かった時。§2.4・§2.5 で 2 つの答えに読める観測が出た時。

## 5. run の表とレビュー計画

正しさの run は、全部 `tools/Harness/watch-unity-run.ps1`・`-WithGraphics`・EditMode。環境変数は起動する process に置く。集合は K2b の §5 と同じ。

| 組 | 対象 |
|---|---|
| R1 | `^OneStarMaker\.Tests\.SceneSystem\.(?!KernelComparison\|KernelWiring)`（表の中の `\|` は `|`） |
| R2 | `OneStarMaker.Tests.Streaming`・`SampleGame.Tests.Streaming`・`SampleGame.Tests.Scene` |
| R3 | `SceneDirector` を構築する残り（VFX・Update・入力・debug。K2b と同じ名前） |
| R4 | `KernelWiringComparison` |
| R5 | `KernelWiringOperation` |
| R6 | 書き換えた test（`_Continued`）の全部 |

| 順 | 段 | run | 切替 |
|---|---|---|---|
| 1 | W1 | R4 | `default` |
| 2 | W2 | R1・R2・R3・R5 | なし、続けて `default` |
| 3 | W2 | 落ちた test だけの filter（順序依存を分ける） | `default`、続けてなし |
| 4 | W3 | R6 | なし |
| 5 | W3 | R6（m-G2・m-G3・m-G4・m-G6 を 1 つずつ） | `default` |
| 6 | W4 | R6。落ちた件は 1 件だけの filter でもう 1 回 | `default` |
| 7 | W5 | 費用の Player の起動 6 回 | 交互 |

- `StreamingPolicyByteTests.S92ByteExperiment` は K2b の対照でも落ちたので、比べる集合から外し、名前を書く。`SceneTelemetryOffTests` は、候補では span を書かないので何も確かめずに通る。「候補で通った」に数えない。
- 終了の stall は [Harness README の停止規則](../../tools/Harness/README.md#unity終了時の既知native-stallと調査の停止規則)で扱う。XML と記録がそろっていれば使う。止まる test が在って R1〜R3 の候補の run が 90 分を超えたら、自分の run だけを止め、終わった test と止まった test を記録から分け、残りを割って流す。
- 全回帰ゲート・判定 C・C'・外部の実装レビュー: 適用除外（`research`。製品の code をマージしない）。代わりは W5b の 1 回。`k2a-wide` は中核の規則を変えないので流さない。
- 生の証拠（XML、記録、CSV、設定の読み戻し、Build の log）は `evidence stage` で固定し、git に入れない。
- 機械検査: この PR は `docs-audit`、実験の branch は `contract-audit`。

**実験の code の置き場（責務）。** 配線の変更は `SceneSystem/KernelWiring/` と `SceneDirector.KernelWiring.cs` の中（K2b の記録の §3 の分担のまま）。外で触るのは 3 か所だけで、`SceneDirector.Unloading.cs`（D1 の (b) の入口の分岐）、`SceneDirector.Instances.cs`（(f)）、`SceneDirector.TreeClosure.cs`（計時の口 4 行）である。書き換えた test は、元の test の class の partial として隣の file に置く。`REPLACED` の記録は `KernelWiringRecord` を使い、新しい仕組みを作らない。費用の code は `tools/Research/SceneKernelWiringCost/` に置き、2 の場面の source を使う。

## 6. 結果

**正しさ（§6.5）と費用（§6.6）の問いに答えが出た。** 費用の「2 倍」は外である。どちらも W5b（別の文脈の記録の確認）の前の値である。

### 6.1 W0（配線・test・費用の口）

実験の branch の `00373bd8` で、`KernelWiringOperation` を候補で流した。54 件のうち 52 件が通過、2 件が失敗。`contract-audit` は違反 0。

- 失敗は `O9`（表示の失敗の後の再表示）と `O12f`（ロード中に台帳を閉じる）で、K2b でも候補に残した赤と同じ。期待は変えていない。
- K2b の W0 の 6 本は、候補で通った。
- D1 の (b): 旧い `UnloadScene` は、その名前の枠を持つ終わっていない個体を引き、無ければ `FindLatest` で引く。旧い世代の unload の途中に次の世代が待つ時の test（`O17`）を足し、候補で通った。
- 参照の数: `O15` の 64 回目と 1,024 回目で、下の入れ物の数が全部同じ。出口の種類ごとの 64 回と、遅れて戻る段（`O15b`・`O18a`〜`O18h`）の後も、基準の数へ戻る。例外は、隔離した名前と、その個体が残る `O18f`（隔離の規則どおり）。
- 費用の口は、3 回目で通った。1 回目は、Git LFS の DLL を pointer のまま書き出したので、Build の compile で止まった。2 回目は、C2 の自己検査の式が誤っていた。`f241c262` と `76bc1805` で直した。
- 3 回目（配線の source は `f241c262`）は、対照・候補とも自己検査の誤りが 0、設定の読み戻しが一致。計時を止めた回数は、対照が C1・C3・C4 で 2、C5 で 128（64 回の往復の合計）、候補は全部 0 で、§2.5 の見込みどおり。所要の値は見ていない。
- 画面の更新の上限は、C5 だけ外し（`targetFrameRate` を -1）、ほかは 60 にした。C5 は 1 起動で 10,240 往復し、対照は 1 往復で 2 frame 待つためである。計時は待ちを除くので、測る区間は変わらない。

**個体・要求・撤去を持つ入れ物の一覧**（field を全部読んだ物）

| 持ち主 | 入れ物 |
|---|---|
| 中核 | `_instances`、枠の世代（`Slots` の `_generations`）、`_completions`、`_effects`、個体の `Children`・`PendingRequests`・`PendingRemovals` |
| 配線 | `_nodes`、`_requests`、`_removals`、`_currentAdd`・`_currentRemoval`、`_quarantinedNames`、`KernelWiringFaults._entries`、`_lastCreator`（最後の 1 件だけを持つので増えない。数えていない） |
| 配線の node | `Requests`、`Creator`、`Pair`、`PreLoadCancel`、`Roots`（node と一緒に外れる） |
| `SceneDirector` | `_currentScenes`、`_live`、`_latest`、`_requests`、`_quarantined`、`_unsettledResults`、`_phaseHeld`、`_inFlight…` の 3 つ |

参照の数の test が数えないのは 3 つ: `_lastCreator`（上の理由）、中核の `_effects`（入力 1 つの処理の終わりに空にする）、node の中の入れ物（node の数で見る）。

### 6.2 W1（配線の正しさの台本）

`6d8cceef` で、`KernelWiringComparison` を候補で流した。配線の直しの run は 0 回。

- 台本は 497 本（手で書いた 67 本と、作り直した 430 本）。答えの行 4,473（497 × 9 種類）は、`MATCH` 4,463、`MISMATCH` 1、`UNVERIFIED` 9。
- `MISMATCH` は `release_failed_waits_children` の `quarantine`、`UNVERIFIED` の 9 行は全部 `remove_deferred_closes_staged_child` で、どちらも先に名指しした例外である。
- **元の 456 本から増えた理由:** 1 で中核が、入場の演出（`ViewIn`）を待たずに退場を始めるようになった。閉じた後も `ViewIn` が残る遷移が 48 種類増え、閉じた後も `Initializing` のまま `ViewIn` の戻りを待つ遷移が 7 種類無くなった（作り直した台本は 389 本から 430 本）。増減は、全部この形である。
- **未検査:** 台本に写せない遷移の種類は 33（種類の全部は 463）。全部、scope を返す同期の段の途中に、別の入力が挟まる形である（K2b では 22）。

### 6.3 W2（元の test の取り直し）

配線の凍結 head と同じ `unity/Assets` で、§5 の順 2 と 3 の 12 run を流した。全部、記録の `OLD`・`ERROR` が 0 で、始まった test と終わった test の数が同じ。`無効` は 0 回。

| 組 | 件数 | 対照の失敗 | 候補の失敗 |
|---|---|---|---|
| R1 | 433 | 1 | 80 |
| R2 | 320 | 1 | 13 |
| R3 | 108 | 0 | 2 |
| R5 | 54 | 1 | 2 |
| 落ちた test だけ（順序依存の疑い） | 14 | 0 | 2 |
| 落ちた test だけ（残り） | 86 | 0 | 86 |

- **対照の失敗 3 件は、比べる集合に入れない。** `StreamingPolicyByteTests.S92ByteExperiment`（§5 で名指し済み）。`SceneTelemetryAssemblyBoundaryTests.AssemblyIsInsideGuardedBuilders`（違反は全部、実験の配線の file。製品の code の違反は 0）。`O12f`（候補の赤と同じ、名指し済みの件）。
- **新しく通った 2 本:** `Concurrent_AddTwoCells_…`（D1 の (b) の直し）と `LegacyUnload_InOnStabled_…`。§2.4 の行 4 から読む。
- **新しく落ちた 1 本:** `SceneTelemetryOffTests.OffSkipsObservationAcrossOutcomes`。Δ1（保留の Unload を置かない）で落ちる。§3 の「W2 で足す規則」で表へ足した。§5 の「候補では何も確かめずに通る」は、この 1 本では誤りだった。
- **順序依存:** 分けた run で通った物を、順序依存と読んだ。どの 5 本が落ちるかは K2b と入れ替わったが、原因は同じで、前の test から漏れた log である。
- **対象に入れない 9 本**のうち、`test だけの書き直し` 2 本と `契約の変更` 2 本は、落ち方が変わっていない。順序依存の 5 本は、今回は全部通った（代わりに、上の別の 5 本が落ちた）。
- 残りの落ち方は §3 の原因のままである。2 つの組の run で落ちた 88 件のうち 86 件は、分けた run でも同じ言明で落ちる。`DirectUnloadDuringOnLoadedAssetLoad_…` と `SessionUnloadDuringEventLoad_…` の 2 件は、分けた run では漏れた `ObjectDisposedException` の log で先に落ち、言明まで見えない。§3 の「形」の欄は、W2 で決めるとした物と、落ち方から直した物を書き換えた。「確かめる保証」は減らしていない。
- **代わりの検査を 3 つ足した**（§3 で先に名指しした 2 つと合わせて 5 つ）。元の test の書き換えも残し、注入した失敗か、閉じる途中の親が、両側で起きる組み立てを別に書く。

### 6.4 W3（書き換えと、道具の確認）

候補の期待値は、候補の本番の前に `d4e9e1a5` で固定した。件ごとの表と、替えた言明の全部は、同じ branch の `50e71964` の `tools/Research/SceneKernelContinued/W3_LIST.md` に在る（言明が 219 行あるので、ここには写さない）。

- **数:** T の 3 本を除く 73 本に答えを出すための test が 77 本（87 件）。書き換え 71 本と、代わりの検査 6 本（うち 4 本は、書き換えと両方を流す）。6 本目は W5b の後に足した（§6.8）。
- **対照の run は 3 回。** 1 回目は 86 件のうち 4 件が落ちた。全部 test の側の誤り（対照の期待値の書き誤り 2、個体の終わりを待つ範囲の誤り 2）で、直して 2 回目に全部通った。3 回目は、下の直しの後で、これも全部通過。W5b の直しの後の 4 回目も、87 件が全部通過。
- **保証の観測:** §3 の「確かめる保証」は、対照の記録で、件ごとに全部観測された。例外は `Remove_DuringLoad_…` の `PLoad` の 2 件で、候補では G3 を見る hook が無い（§3 で先に決めた例外）。
- **誤り 4 つの run は 2 巡。** 1 巡目で、Remove の決着の直後に読んでいない言明が 5 本、旧い Unload の戻りで読んでいない物が 1 本見つかり、読む時点を足した。落ちた test の残りが次の test を赤にする事も分かり、その test 自身の失敗として記録する形へ替えた。
- **下の表は、W5b の直しの後の最後の巡**（`06ee5ca7`）の数。2 巡目の表には、誤りと関係なく候補で落ちる 2 本（§6.5）が「赤」に入っていたので、直して全部を流し直した。候補の本番が全部通る head なので、表の赤に、候補の期待値の違いによる物は無い。

| 誤り | 赤（87 件のうち） | §3 でその保証を付けた件の読み |
|---|---|---|
| m-G2 | 38 | 赤にならない件が残る。理由は下の 4 つ |
| m-G3 | 21 | `PLoad` の 2 件のほかは全部赤。`PLoad` は論理に入る個体が無く、hook が 1 つも無い |
| m-G4 | 77 | 全部赤 |
| m-G6 | 77 | 全部赤 |

m-G2 で赤にならない件の理由:
- **決着を読まない（27 件）:** 取り下げ・失敗・すぐ戻る旧い Unload などで、片付けを個体の終わりの継続で読む。m-G6 で赤になる。実体をロードしない件は m-G6 が当たらず、m-G4 で赤になる事を確かめた。
- **隙間が無い（15 件）:** 決着を読むが、候補では片付けの全部が呼び出しの中で同期に終わる。早い決着と本当の決着の間に、読む側の code が走らない。m-G6 で赤になる。
- **driver が両方を待つ（1 件）:** Add の決着も待つので、早い Remove だけでは進まない。m-G6 で赤になる。
- **何も始めない（3 件）:** `SharedAncestorLoadStartedByOther_…`・`SharedAncestor_WithdrawOneCell_…`・`Concurrent_AddTwoCells_…` は、候補では対象の個体が PreLoad も始めずに終わる（Δ7）。返す物が無いので、どの誤りでも赤にならない。この 3 件の G2 は「始めなかった」事の観測である。

G5・G7〜G11 には当たる誤りを作っていない（§2.4 のとおり）。m-G3 の赤の総数は run ごとに 1〜2 件動く。動くのは G3 を付けていない件だけで、表の読みは変わらない。

### 6.5 W4（正しさの答え）

**見つかった `破れ` は 0 件。** 候補の最後の run（`06ee5ca7`。W5b の指摘を直した後）は 87 件が全部通り、§3 の「確かめる保証」は、代わりの検査を含めて件ごとに全部観測された（`PLoad` の 2 件の G3 を除く）。同じ head の対照も全部通過。`OLD`・`ERROR` は 0。

| 原因の組 | 本数 | `破れなし` | `破れなし（前提は起きえない）` | `破れなし（代わりの検査）` | `測れない` |
|---|---|---|---|---|---|
| Δ1（`OffSkips…` を含む） | 33 | 27 | 3 | 3 | 0 |
| Δ5 | 5 | 4 | 1 | 0 | 0 |
| Δ7 | 5 | 0 | 5 | 0 | 0 |
| 読み口だけ | 2 | 1 | 1 | 0 | 0 |
| Δ の外 | 24 | 18 | 3 | 3 | 0 |
| telemetry | 7 | 4 | 0 | 0 | 3 |
| 計 | 76 | 54 | 13 | 6 | 3 |

下に名前の無い件は、全部 `破れなし` である。

- **`破れなし（代わりの検査）`:** Δ1 は `Recover_PreUnloadHookFails_…`・`ReservedChildReadyEvent_…`・`ReentrantRemoval_KeepsSuccessorPendingUnload`（G6 だけ。元の件では、次の個体が PreLoad も始めずに終わるので、候補で観測できない）。Δ の外は `StabledRemovesOwnAncestor_…`・`RootLoadedFault_LoadingIncremental…`・`ReleaseFailed_OnCancelCleanup_…`。6 本とも、対照と候補の両方で前提が起きた。
- **`測れない`:** telemetry の T の 3 本（D7）。`Events_CarryInstance_…` は通知と連番の言明も持ち、候補はそこを通った後に span の言明で落ちる。ほかの 2 本は telemetry の言明だけである。
- **`破れなし（前提は起きえない）`:** 元の test が仕掛けた状況（注入した失敗、始まっていた子、取消や閉鎖の途中に居る個体）の一部が、候補では起きない。付けた保証は、その状況についての物ではなく、全部観測された。契約の値だけが違う件（保留の印、Ready に届くか、登録の世代）と、片付けの回数だけが違う件（`DistanceBranchClosureTests` の 3 本の、掃除の unload）は、ここに入れない。

| test | 候補で起きない事 | 起きない規則 |
|---|---|---|
| `UnloadScene_DuringFailedAdd_…` | `OnLoaded` の失敗 | 閉じた後は次の段を始めない（Δ1） |
| `Remove_DuringLoad_NoFault_…` | `PLoad` の 1 件だけ、G3 を見る hook が無い | 同上 |
| `Remove_DuringLoad_ThenOwnOnStabledThrows_…` | `PStabled` のほかの 5 件で `OnStabled` の失敗。`PLoad` では G3 を見る hook も無い | 同上 |
| `LateActiveChild_…` | 子が `OnStabled` に入る | 同上（Δ5） |
| `SharedAncestor_WithdrawOneCell_…`・`SharedAncestorLoadStartedByOther_…`・`UnloadDuringAncestorLoad_…`・`AutoCreatedAncestorJoiner_…`・`Concurrent_AddTwoCells_…` | 祖先のロード中に子が始まっている | 子は祖先が Active になってから始まる（Δ7） |
| `Capture_DuringCancelCleanup_…`・`CancelDuringPreLoad_…`・`DeclaredSnapshotScene_…` | 取消の片付けの中の unload | ロードしていない実体は unload しない（N3） |
| `Dispose_ClosesSuperseded…` | 登録されていない途中の世代が、生きたまま閉鎖に会う | 枠を取る前に閉じた個体は、その場で終わる |

**候補の結果の後に直した事（1 巡目。上限は 3 巡で、2 巡目は §6.8）。** 1 回目の run（`d4e9e1a5`）は 86 件のうち 84 件が通過。落ちた 2 件は、どちらも test の側で、中核と配線は変えていない（`Scripts/` は `f241c262` のまま）。直した 2 本は、1 件だけの filter でも候補で通った。

| test | 落ち方 | 読み（§2.4） | 直し |
|---|---|---|---|
| `OffSkips…` | 180 秒の時間切れ | 行 2。流し直しでなく、誤っている行を書けたので test の誤り。Remove の前に `Build` の合図を待っていた。候補はこの合図を個体の終わりで出す（`KernelWiringProjection.ApplyEnded`） | 待つ条件だけを替えた。言明は変えていない |
| `SessionUnloadDuringEventLoad_…` | 「Session の unload の開始の直後に Season の unload が始まった（drain の前）」（期待は真、実際は偽） | 行 3。Δ5。親を外すとその場で閉じ、drain を待たない | 候補の期待値 2 つを替えた。元の値は対照と同じ物で、「直後に Season がまだロード済み」が真 → 偽、「Event のロード中に Season の unload が始まった」が偽 → 真。後ろの G2・G8 は 2 回目で観測された |

**採用の条件への読み。** Δ1 は 33 本、Δ5 は 5 本と、両方に付く `ParentRemove_ChildFailsAfterDeadline_…` の全部が `破れなし` なので、2 つとも条件の 1 つ目を満たす（代わりの検査は Δ1 の 3 本）。Δ7 の 5 本にも `破れ` は無い。採るかどうかは owner の判定である。

**この答えの限り。**
- 既存の test が見ていた操作の範囲で `破れ` が無い、という答えである。test に無い操作の保証は言わない。
- G5・G7〜G11 は、test が破れを拾う事を誤りの注入では確かめていない。
- Δ7 の 3 本の G2 は、「始めなかった」事の観測に留まる（§6.4）。
- §2.3 の「前提を件ごとに `PREMISE` で記録する」は、満たしていない。行が在るのは 77 本のうち 30 本で、残りの 47 本は、握った段や再入を、待ちの条件か、ほかの言明の値で見ている。記録だけでは、前提が起きた事を確かめられない。この 47 本の前提は、W5b の担当が code を読んで見た。
- `PendingUnload_ConsumedAtReady_AutoCreatedAncestor` の子が、対照で祖先のロード中に始まっていたかは、記録から分からない（元の test も言明していない）。

### 6.6 W5（費用の答え）

配線の凍結 head `f241c262` の IL2CPP の Player を、対照・候補の交互に 3 回ずつ起動した。取り直し 0、`無効` 0、標本の誤り 0、設定の検査は OK。GC は C1〜C4・K2・K3 で 0、C5 で 64 往復ごとに対照 4 回・候補 2 回（最初と最後の 64 往復で同じ回数なので、比は動かない）。値は 3 回の起動の真ん中（ms）。

| 場面 | 候補の中央値 | 候補の p95 | 候補の最大 | 対照の中央値 | 基準 |
|---|---|---|---|---|---|
| C1（セルの往復） | 0.158 | 0.179 | 0.353 | 0.132 | 0.5。超えた標本 0/600 |
| C2（teleport） | 0.435 | 0.483 | 0.939 | 0.206 | 0.5。超えた標本 25/600 |
| C3（季節 116 個体の撤去） | 4.342 | 4.423 | 4.656 | 0.136（待ちを除く区間は 0.725） | 8.3。超えた標本 0/300 |
| C4（256 個体の親の撤去の区間） | 18.624 | 19.121 | 20.881 | 1.703 | 対照の 2.0 倍 |

| 基準 | 答え | 値 |
|---|---|---|
| 線 | `線の内` | p95 の余裕は C1 が 64%、C2 が 3%、C3 が 47% |
| 2 倍 | **`2 倍の外`** | C4 の比は中央値 10.9、p95 10.5。C3 の比（記録だけ）は中央値 6.0、p95 5.5 |
| 溜まり | `溜まらない` | C5 の比 0.89。参照の数は §6.1 のとおり増えない |

- **中核の分と配線の分:** 中核だけの所要は C2 が 0.282、C3 が 3.824。C3 は候補の 88% が中核の分である。C4 の中核だけの所要は、この run では測っていない（次の作業 2 の値を §6.7 で使う）。
- 116 個体の 4.34 ms に対して 256 個体は 18.6 ms で、個体が 2.2 倍で所要は 4.3 倍である。原因の行は §6.7。
- **渡し方（§2.5 の最後の表）:** 保証は全部 `破れなし` で、費用の 1 つが外なので、「費用の基準を満たせない時」の候補として owner へ返す。ここでは直さない。評価の直し（1 回）で減る見込みは §6.7。
- **C2 は余裕が無い。** p95 は起動ごとに 0.477・0.483・0.511 で、3 回目だけは線を超える。`線の内` は、先に決めた読み方（3 回の真ん中）の答えである。
- この PC の描画の無い Player、偽の I/O、実験の配線の値である。製品の配線の値は 6 と 8 で見る。

### 6.7 C4 が遅い原因と、評価の直しで減る見込み

**答え: 遅いのは中核で、1 歩進むたびに全部の個体を見直すためである。認められた評価の直し（1 回）では、2 倍に届かない見込み（約 8〜9 倍に残る）。** 中核は直していない。下の試しは、Git の外の写しで行った。

**中核の分と配線の分。** C4 と同じ形・同じ中核の、中核だけの所要は、次の作業 2 の L1 に在る（同じ PC の Player で中央値 17.62 ms。[`d66ac4ab` の記録](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/d66ac4aba2c45d98aa350f71c4e124d58fe6b6e0/docs/handoff/SCENE_KERNEL_UNITY_COST.md)の §5）。C4 の 18.62 ms の約 95% が中核、残りの約 1.0 ms が配線である。Build は別なので、差は目安である。配線は 1 個体あたり約 4 µs で、C3（約 4.5 µs）と同じ大きさなので、個体の数に比例していると読める。

**原因の行**（`Kernel/`。`4c31b6e4` と同じ物）。`Pump` は、1 歩進めると始めへ戻る（`SceneKernel.cs:896`〜`910`）。256 個体の撤去は 1 個体に約 10 歩かかり、その 1 歩ごとに次を行う。数は、同じ形の撤去 1 回で個体を見た回数（全部で 1,421,458。次の作業 2 の照合値と一致）。

| 行 | する事 | 回数 | 割合 |
|---|---|---|---|
| `SceneKernel.cs:983`〜`987`（`ApplyClosingRules`） | 閉じる規則を、全部の個体に当て直す。もう全員が閉じているので、毎回空振りする | 458,244 | 32.2% |
| `KernelMateScan.cs:65`〜`75`（`Visit`。呼び手は `SceneKernel.cs:1202`・`1219`） | 「仲間が全部退場したか」「全部の実体が外れたか」を、部分木の全部を見て答える。控えは 1 歩ごとに捨てる（`SceneKernel.cs:863`） | 422,280 | 29.7% |
| `KernelMateScan.cs:45`〜`52`（`Of`） | 仲間を待つ個体の 1 つずつが、その控えを引く | 226,188 | 15.9% |
| `SceneKernel.cs:897`〜`905` | 進める個体を、毎回先頭から探す。待っている個体を通り過ぎる | 166,524 | 11.7% |
| ほか（見限りの伝播 `KernelGuards.cs:229` の 4.6% など） | — | 148,222 | 10.4% |

上の 4 つで 89.6% で、どれも個体の数の二次で増える。対照の同じ区間は、116 個体で 0.725 ms、256 個体で 1.703 ms と、個体の数にほぼ比例している（2.2 倍の個体で 2.3 倍）。

**認められた 1 回の直しで減る見込み。** owner が認めたのは「規則と見る順を変えない評価の直しを、1 回だけ」である（program §9「owner に返す事」の 2）。それを具体にした方式は [`d66ac4ab` の記録](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/d66ac4aba2c45d98aa350f71c4e124d58fe6b6e0/docs/handoff/SCENE_KERNEL_UNITY_COST.md)の §3 に在る（自分の欄だけで外せる個体を、見直しから外す。閉じる規則の側と、進める規則の側の 2 つ）。C4 では全員が閉じていて段も同期に終わるので、効くのは表の 1 行目だけである。閉じる規則の側だけを写しに当て、.NET で測った（進める規則の側で外せる個体は、C4 では 0 である）。参考に、仲間の答えの控えも直した版（表の 2・3 行目に効く。上の方式には入っていない）を並べる。どの版も、次の作業 2 の 14 場面で、効果の列の hash と終わりの状態が元と一致した。

| 版 | 見た回数 | .NET の中央値（256 個体） | C4 の見込み（ms） | 対照（1.70 ms）との比 |
|---|---|---|---|---|
| 今 | 1,421,458 | 7.28 | 18.6（実測） | 10.9（実測） |
| 上の方式 | 963,214（-32%） | 6.01（-17%） | 約 13〜15.5 | 約 8〜9 |
| 参考: 仲間の答えの控えも直す | 640,124（-55%） | 3.10（-57%） | 約 8.5〜9 | 約 5 |

- 見込みは、中核の 17.62 ms に「見た回数の減り」と「.NET の所要の減り」を掛けた幅へ、配線の 1.0 ms を足した。**Player では測っていない。** .NET と Player の倍率は一定でない（次の作業 2 の結果）ので、比は 1 桁目までしか言えない。
- **2.0 倍に収めるには、中核を 2.4 ms 以下（今の 14%）にする必要が在る。** 表の 4 行を全部無くした時の残りが 10.4% なので、「歩ごとに全員を見直す」形そのものを、変わった個体だけを見直す形へ替えないと届かない。この案は、中核の直し（次の作業 1）の D6 が「見る順が再入の規則なので、変えると契約が変わる」という理由で採らず、上の記録の §3 も試さない事に入れている。**見る順を保ったまま、変わった個体だけを見直せるかは、確かめていない。**
- 上の方式は、ほかの場面には効く見込みである。閉じる規則の側だけで、teleport の形（N3b）は .NET で 0.277 → 0.186 ms（-33%）、季節の撤去（B1）は 1.67 → 1.39 ms（-17%）。進める規則の側を足すと、N3b はもっと減りうる（見た回数の 38% が外せる。所要は測っていない）。C2 の p95 の余裕（今は 3%）が広がる向きである。
- 効果の列の一致は 14 場面だけの確認で、規則が変わっていない証明ではない。採る時は、中核を変えるスライスとして検査を流し直す。

### 6.8 W5b（記録の確認）

**不一致は、答えを変えない物だけで、全部直した。** 測っていない別の文脈の 3 人が、Δ1 の 33 本、残りの 43 本、数と証拠に分けて 1 回ずつ読んだ。同じ系列の model なので、共通の盲点がありうる。数の担当は、測った側の集計の script を開かずに、証拠から計算し直した。

- **合っていた事:** 件ごとの赤と緑、替えた言明の両側の値、§2.5 の 3 つの答え、C4 の原因の回数と見込み、head どうしの差。候補の期待値は、どれも Δn・Nn の規則から出る。
- **言明が弱かった所（書き換えの 2 巡目で直した）:**

| 見つけた事 | 直し |
|---|---|
| `ReentrantRemoval_…`: 候補では次の個体が PreLoad も始めずに終わり、G6 が観測されていない | 次の個体のロードを始めさせてから外す代わりの検査を足し、G6 をそこで見る |
| 8 本: 個体の終わりを待った後に「旧い Add が戻った時には外れている」を言明していて、早く戻る Add を見逃す | 待つ前に言明する |
| `Recover_FailedAfterUnload_…`・`Recover_FailedPreUnload_…`: 旧い Unload の決着の時点で片付けを読んでいない（m-G2 で緑だった理由も誤り） | 決着の継続で読む。m-G2 で赤になった |
| `DeferredRemoveReleaseFailure_…`: 終わりの通知を `Removed` だけで数え、候補では必ず通る。前提の記録が定数 | `CancelCleanedUp` も数える。解放が投げた回数を記録する |
| 切り替えの 2 本: 「行き先の Y は、P の片付けの後に作る」を見なくなっていた | Y を作る時点の残りを読む |
| `ParentRemove_WaitsChild_LineageOnlyAdmission`: 閉じ始めた後に C を作らない事（G8）の読みが弱い | 閉じ始める直前の数と比べる |
| 印の説明が、実際の言明より強い 3 か所 | 実際の言明に合わせた |

- **直しの後の run:** 候補を流す前に、保証・前提・期待値を commit（`06ee5ca7`）で固定した。対照・候補とも 1 回で 87 件が全部通過。誤り 4 つも全部を流し直した（§6.4 の表）。中核と配線は変えていない。
- **記録の直し:** §6.5 の分類（60・8・5・3 → 54・13・6・3。基準を書き、同じ事情の件をそろえた）、§6.3 の順序依存と落ち方の文、§6.6 の GC と C2 の起動ごとの p95、§6.7 の試しの範囲。
- **計画とのずれ（直さず、残した）:** 前提の記録（§6.5 の「この答えの限り」）。`ParentRemove_WaitsChild_LineageOnlyAdmission` は、表示の gate を開ける所を移しているが、§3 の「形」に S5 が無い。正しさの run の証拠には commit の SHA が無く、head との対応は時刻から読む。
- 直しの後の run と文は、書いた担当が照合した。別の文脈ではもう一度読んでいない（§4 の W5b は 1 回）。

## 7. レビューの採否

**目的レビュー**（2026-12-24。渡したのは §1 の目的と利用者の 2 行だけ。sha256 `c4448a8bd22d6e3afbcca9d69bae2962f5f8a6944b975fb3b2f323d5d67c100e`）

| 指摘 | 採否 |
|---|---|
| 「残りの保証」「成り立つ」「費用」「溜まらず」「線」「配線した時」「続けてよい」が 2 通り以上に読める | 採用。§1「目的の語の範囲」。目的の文は変えない |
| 保証と費用で結果が割れた時の扱いが無い | 採用。§2.5 の終わりの表 |
| 既存の test に無い保証は範囲外と明記する | 採用。§1 |
| 達成と誤読される結果（中核を通っていない、期待値を緩めた、対応の無い緑の件数） | 初稿の §2.3・§2.4・D5 で塞いでいる。計画の側のレビューで確かめる |
| 「利用者: なし」と読み手の記載が矛盾して見える | 不採用。template の「利用者」は製品の操作の利用者で、括弧の中に結果の読み手を分けて書いてある |

**計画とアーキテクチャのレビュー**（2026-12-24。初稿の copy、sha256 `c65573640e098fc3bda96fb805e0997169cbbb14b322a825d93c086f5571e6d2`。code は `a86baf99`。2 件のレビューは別々の文脈だが、起草の担当と同じ系列の model で、共通の盲点がありうる）

| # | 指摘 | 採否 |
|---|---|---|
| 1 | 候補の `REPLACED` の値を誰も読まず、誤った決着の値が `破れなし` へ落ちる | 採用。§2.3 の期待値の一覧、§2.4 の行 3 |
| 2 | 注入した失敗や再入が候補で起きなくても `破れなし` になる | 採用。§2.3 の前提の記録、§2.4 の行 5・6、§3 の 3 本 |
| 3 | 順の言明が、記録の無い時の -1 で通る | 採用。§2.3 の順の言明（`ParentExit_…` で確かめた） |
| 4 | 解放の回数「ちょうど 1 回」は、ロードの前に外れる候補では正しくない | 採用して直した。「ロードの成功 = 解放」のままでは、対照の取消の掃除（ロード 0・unload 1 回）で落ちるので、S8 の形にした |
| 5 | 候補の `ContainsScene` は、待っている個体にも偽を返す | 採用。D5 |
| 6 | `ReservedChildReadyEvent_…` は、時点を広げると正しい候補が落ちる | 採用。§3 で代わりの検査にした |
| 7 | 誤り 3 つの確認が、弱まった件を拾わない | 採用。R6 の全部へ流し、件ごとの表にした |
| 8 | C5 の組を同じ Director で続けると、溜まりが薄まる | 採用。§2.5 |
| 9 | C2 の Add は、2 では実体のロードで止まる | 採用。§2.5 |
| 10 | 控えを個体の終わりで外すと、続く決着が相手と元の例外を失う | 採用。D2（中核の `End` の効果の順で確かめた） |
| 11〜14 | D1 の範囲の名指し、N8・`StuckDrain_…` の言明、自己検査の口、C4 の標本数、D9 で写す物 | 採用 |

**計画レビュー（revision 2、`9df8ef04`）**（2026-12-24。[PR #342](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/342) の timeline のコメント。静的なレビューで、Unity は実行していない。凍結の後に届いたので、revision 3 として開き直した）

| # | 指摘 | 採否 |
|---|---|---|
| R1 | [P1] §2.4 の行 7 の代わりの検査が、前提と保証の観測を飛ばして `破れなし` になる。N3 の G11 の観測が書かれていない | 採用。§2.4「代わりの検査」。N3 は本体を読み、G11 の言明が無いので外し、前提と期待値を書いた。同じ形の `ReservedChildReadyEvent_…` も直した |
| R2 | [P1] `SceneRemovedLoadFailureTests` の 12 件で、`AssertOrder` の順の保証が表から抜け、記録が欠けると比べられない。G4 の観測の所も無い | 採用。§3「必ず在る記録」、§2.3 の G4 の観測、m-G3。`LegacyUnload_…` は `AssertOrder` を呼ばないので G3 は付けない |
| R3 | [P2] 遅れて戻る段の後の参照の残りが、Q2 の答えの写しに入っていない | 採用。§2.5 の行 1・行 2 |

**再レビュー（revision 3、`5cfbb544`）**（2026-12-24。同じ PR の timeline のコメント。静的なレビュー。前回の 3 件の修正と、費用の区間は確認済みで、追加の指摘は次の 2 件）

| # | 指摘 | 採否 |
|---|---|---|
| R4 | [P1] 閉じかけの親の代わりの検査は N の終わった後なので、生きている閉じかけの親への `AddChild` だけを誤って通す実装でも緑になる。合格に含めるかも決まっていない | 採用。N の `OnAfterUnLoaded` を握れば、両側で N が生きていて閉じている時点を作れるので、`測れない` にせずそこで見る。C の unload の時点は残す。「印の無い N が在るか」は合否と分けて記録する。入口ごとに観測する事を、§2.4 の代わりの検査の一般の規則にも足した |
| R5 | [P2] 回数が表と違う時を一律に行 3 へ送るので、解放の欠けのような保証の違反でも期待値を直せる | 採用。§3 を、保証（到達した段から必須。行 2）と、到達の予測（行 3）に分けた。§2.4 の行 3 にも同じ区別を書いた |

**再々レビュー（revision 4、`92853479`）**（2026-12-24。同じ PR の timeline のコメント。静的なレビュー）: R4・R5 は解消。凍結を妨げる追加の指摘なし。実行時に確かめる事として、閉じかけの親の代わりの検査の時点 (A) を両側で実際に作れるか（W3）、D9 の Build と計時の自己検査（W0）が挙がった。

**起草の担当の再点検（revision 3）**

| # | 見つけた事 | 直し |
|---|---|---|
| S1 | D1 の (b) の `FindLatest` だけの引き方は、旧い世代の unload の途中に待つ次の世代を、対照と違って外す | D1 の (b)、W0 の test 1 本 |
| S2 | `ReservedChildReadyEvent_…` の代わりの検査は、対照が `Add(Y)` を受理するので前提が成り立たない | §3 の行 |
| S3 | 「確かめる保証」の抜けは R2 の 12 件だけでなく、ほかに約 30 行に在った（片付けの例外の G7、要求の決着の G1、再入の G11 など） | §3 の全行を本体と突き合わせて足した |
| S4 | 参照の数を見るのが、成功した往復だけだった | §2.5 の出口の種類 |

起草の担当の側の再レビュー（A2）は行わない。revision 3・4 の変更は、答えの条件を厳しくする物と、対象の test の前提の直しだけで、費用の区間・線・作業順を変えていない。

確かめられていない事: D9 の project の Build（W0 で見る）、撤去の要求から最初の `Yield` までに別の待ちが無い事（W0 の自己検査で見る）。
