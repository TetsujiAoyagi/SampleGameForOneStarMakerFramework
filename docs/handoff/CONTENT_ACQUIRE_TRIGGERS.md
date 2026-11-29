# 取得を始めるきっかけ — S4-3c

## 0. メタデータ

このtracked文書の全Phase欄では、各成果物の取得案内を渡す既存の引渡し先・担当と状態（未生成／未保存／ローカル固定済み（未昇格）／引渡し未完了／確認済み）を、公開可能な範囲で記録する。取得に使うreference・期待packageSha256の実値、ローカルpath、内部catalog/receiptはこの文書へ転記しない。空欄を保存済み・引渡し済みと扱わない。

- type: `slice`（[program](PLAY_CONTENT_RESOLUTION_PROGRAM.md) §8 の S4-3c）
- status: `A`（A3 の統合案。未凍結）
- branch: `claude/content-acquire-triggers`（PR の base は `develop`）
- implementation base commit: `3b79733b5c43ac0a9ef71393d6df831b5c1fe415`（`develop`、2026-11-28）
- implementation head commit: `未固定`
- A3 凍結記録: 未凍結
- risk: `high`（program の行は `normal`。Play の transaction に非同期の段を足し、取得の task と Play の入口と hook の依頼が同時に走る順と、domain reload をまたぐ寿命を決める。高リスクの例の「並行処理」「所有者・寿命」に当たる。Framework の公開 API・asmdef・`Scripts/Runtime/` は変えない）
- owner: root（依頼者）
- created: 2026-11-28
- expires: 2026-12-31、または Phase D で harvest・削除した時点
- harvest to: [18 章](../../unity/Assets/Docs/Architecture/18-asset-description.md)「宣言からの Play 経路」（Play を押した時の取得、取得の依頼、record の取得の欄）、[13 章](../../unity/Assets/Docs/Architecture/13-resource-system.md)「まだ保証しないこと」（compile の扱いの行）、[Harness README](../../tools/Harness/README.md)「実機の検証の scenario」、repo の README の「試す」、[program](PLAY_CONTENT_RESOLUTION_PROGRAM.md) §4.2 の表と §8 の行と後続へ送る入力
- Phase A snapshot の取得案内・状態: 該当なし（機械向けの期待値・照合 script は無い。§5。レビューの入力は本書と base の code だけ）
- Phase B result snapshot の取得案内・状態: 未生成
- evidence bundle の取得案内・状態: 未生成
- C' blind bundle の取得案内・状態: 未生成
- 引継ぎ票:
  - 次の Phase・役割: Phase A の A3（owner）。
  - 次の作業: Draft PR での外部計画レビューと owner の凍結の判断（§2.10 の O-1〜O-4 を含む）。凍結の後に Phase B。
  - 読む範囲: 既定（全節）。
  - 引き継ぐ commit: この票を含む commit（SHA は PR の状態ブロックと起動指示で渡す）。
  - 必要な権限: なし（読むだけ）。
  - 停止規則: §2.6。凍結の前に Phase B を始めない。
  - 引き渡さないもの: 目的・利用者を変えて目的レビューをやり直す時は、2 欄の原文だけを渡す。

### 実測の方法

- base の code と文書を、worktree（base と同じ tree）で読んだ。行数は `[IO.File]::ReadAllLines` の件数。Unity は起動していない。
- S4-3b の Phase A の案（branch `claude/lan-content-origin` の worktree の `docs/handoff/LAN_CONTENT_ORIGIN.md` §2.8。未凍結）を読み、§2.9 で依る所を書いた。

## 1. 目的と対象外

- 目的: Editor で Play を押した時に使える検証済みの base が手元に無い時と、source を checkout で更新した時に、利用者が取得の操作を覚えていなくても、取得元の種類に依らない同じ 1 つの取得が始まり、Play は取得した base で始まるか、取得できない理由を示して止まるようにする。その間も、Play ボタンの入口の 3 条件（Play ボタンから起動できる、利用者の明示設定を壊さない、失敗と由来を診断できる）と、取り消し → 準備 → 再 Play の transaction の再入・二重 Play・crash の後の ledger の残りを防ぐ性質を、取得の待ちと script の compile をまたいでも保つ。
- 利用者: (a) 経路 Built・Built + open scenes・Built + local edits で Play する編集する開発者。(b) VCS の hook か手で source を checkout し、その後に Play する開発者（VCS の種類を問わない。hook を登録する人を含む）。
- 目的・利用者の記録: A0 と A1 は同じ文言（A1 で改めていない）。owner の承認は得ていない（§2.10 の O-1）。
- 対象外（所有は §2.8）:
  - 取得の中身: 取得元の実装、照会・open・read の期限、進捗、遅い転送の間の取消と cache の lock の持ち方、同時の取得の合流の規則、取得を main thread の外で走らせること（S4-3b）。本書は `ContentAcquisition.AcquireAsync` を黒箱として呼ぶ。
  - どの (revision, digest) を対象にするか（S4-3d）。本書の取得は今のまま取得元の head の 1 件で、pin を渡さない。base があるのに head が新しい時に Play で取り直すことはしない。
  - known-good の昇格の呼び手、cache の掃除の入口、壊れた install を直す操作、印を書く前に失われた staging の残り（S4-3c-2。§2.7）。
  - 遊べる Player の入口（`PlayerOverlayLaunch`）が base の install を代わりに行うこと（S4-3d-2 へ移す案。S4-3d-2 は S4-3d の A1 が足した案の行。§2.10 の O-2）。
  - Play を始めてから残りを取る先読み（要求の時点の install が要る。S4-4。§2.2）。
  - 要求の時点の install と登録、Player での取得（S4-4、U10）。VCS の adapter と SVN の実装、観測 UI と menu の整理（S5）。
  - G19 の段ごとの所要、Built の Play の繰り返しの再検証、streaming の cold load の測定（S4-3a の A1 が置いた「取得元が出来た後の調査記録」のまま）。
  - Framework の `Scripts/Runtime/` と `Scripts/Editor/`、asmdef。
- 現況（base `3b79733b`）:

| 事実 | 場所 | 本書に効く点 |
|---|---|---|
| Play の transaction は `Idle`・`WaitingForTick`・`Entering` の 3 相で、tick の 1 回の同期の呼び出しの中で、再判定 → 未保存の asset の確認 → 複製 → 上書きの段 → ledger → 計画の公開 → `EnterPlaymode` を続けて行う。状態はメモリにだけあり、domain reload で消える | `PlayEntryTransaction.cs`（239 行。`:51-60`、`:117-170`） | 取得（非同期で長い）は今の tick に入らない。待つ相を足す |
| 再 Play が Play に至らずに idle へ戻った時は、複製を戻して観測を閉じる（`_awaitingPlay`）。program §8 の「S0-c から移送した入力」の S0-d の項（`Planned` のまま観測が閉じない）はこれで閉じている | `PlayEntryTransaction.cs:64-65,120-127` | 足す相も同じく、Play に至らない終わりで record を閉じる必要がある |
| 判定表で候補が無い時は行 `NoVerifiedCandidate`（拒否、回復 `VerifyPlayBuild | SwitchToSource`）。この行より前に、batch・PlayMode テスト・再入・directory と再利用しうる Scene・1 回の ledger・明示設定・競合・経路 Source・混成の経路が扱えない設定の行がある。回復の値は test が完全一致で見る | `PlayEntryDecision.cs`（360 行。`:192-261`、`:241-246`）、`SampleGame/Tests/Editor/Build/PlayEntryDecisionTests.cs:338,462` | 取得のきっかけを `NoVerifiedCandidate` に限れば、明示設定と ledger の行は今のまま先に当たる |
| 候補の段は cache の `Inspect` を呼び、lock が取れない（取得の install の間など）と「The content cache cannot be read」の理由で候補 0 になる。lock は `transaction.lock` を `FileShare.None` で開いた `FileStream` | `PlayEntryCandidates.cs`（209 行。`:50-60`）、`ContentCacheStore.cs:98-116,136` | 取得が走っている間に Play を押すと、今は「cache を読めない」で拒否される |
| 1 回の Play の ledger は、`EnteredEditMode` と、Play でも移行中でもない idle で戻る。`ApplyForOnePlay` は Play の間と移行中に投げる | `ContentDeliveryPlayBridge.cs`（234 行。`:74-79`、`:128-150`） | 取得の待ちの前に ledger を置くと、待ちの間の idle で戻る。ledger は取得が終わった後の tick で置く |
| 取得の操作 `ContentAcquireLauncher` は 1 つずつ走り（2 つ目は `Rejected`）、Play の間・移行の間・compile と import の間は始まらない。状態（走っている操作、直近の結果、番号）は static で domain reload で失われる。呼び手は窓のボタンと `eval` だけ | `ContentAcquireLauncher.cs`（286 行。`:102-148`、`:153-167`、`:270-276`）、`PlayEntryWindow.cs`（240 行。`:110-127`） | 窓以外のきっかけが無い |
| 検証 Play は install を await してから、直前の再検査 → bridge（ledger）→ `EnterPlaymode` に進む。install の待ちの間に domain reload が起きると操作ごと消え、bridge の前なので環境は変わらない | `VerifyPlayLauncher.cs`（510 行。`:84-153`） | 非同期の段の後に再検査して ledger を置く形の前例 |
| record は `SessionState` にあり、Play と domain reload をまたぎ、Editor の process と共に消える。状態は `Planned`・`EnteredPlay`・`Blocked`・`StartupFailed` | `PlayEntryRecord.cs`（445 行。`:12`、`:18`、`:153-162`） | reload で transaction が消えても、record で「取得の待ちの途中だった」ことが分かる |
| この project は Play に入る時の domain reload を切っている（`m_EnterPlayModeOptions: 1`）。script の compile では reload が起きる | `unity/ProjectSettings/EditorSettings.asset:29-30` | 取得の途中の compile で取得の task が失われうる |
| 取得の途中で task が失われた時、staging は次の install の `MakeRoom` が片付ける（印を書く前の staging は残る。U11 の (t)）。lock の file の handle が reload の時にいつ離れるかは測っていない | [13 章](../../unity/Assets/Docs/Architecture/13-resource-system.md)「まだ保証しないこと」（`:446`）、S4-3a の HANDOFF（Phase D で削除済み。program §8 の S4-3a の行） | handle が離れないと、以後の全ての取得と Play の候補が `Busy` になりうる |
| `MarkKnownGood` と `Evict` の製品の呼び手は無い（test だけ）。`LockReloadAssemblies` と `RequestScriptReload` の呼び手も無い | `git grep` の結果（`ContentCacheStore.cs:157,181` の定義と test だけ） | 掃除と昇格は今どこからも呼ばれない（§2.7 で分ける） |
| 実機の検証の基盤: `Invoke-ScenarioCommand` は外部 command を走らせて記録する。checkout を使わない case で終了を確かめられない時は `quarantine`（`checkout` が null）の行を書いて止まるが、どの checkout にも使用中の記録を置かない。Editor の再起動（前の Editor の終了を確かめるまで次を通さない）、読む `eval` の reload をまたぐ読み直しは offline test だけで示した拡張点 | `tools/Harness/Scenario.psm1`（839 行。`:705-721`、`:774-794`）、[Harness README](../../tools/Harness/README.md)「scenario の書き方」（`:172-173`） | 本書が実の使い方を確かめる。program §8 の「S4-V から移送した入力」の S4-3c の項を決める |
| S4-3a の E 系列の driver は、X の batch の publish、Y の窓のある Editor、設定の file、Local の取得元の fixture の型を持つ。`Invoke-Acquire` は `Start` の応答を失うと 30 分の期限まで待つ（U11 の (v)） | `tools/s43a-local-origin.ps1`（507 行。`:207-227`） | 本書の driver は型を参考にし、(v) の待ち方を写さない |
| program §4.2 の表は、`Menu → Game` で次の content が無い時の予防を「Play 入口で RunPurpose 相当を先読み」、VCS の更新の時の予防を「checkout の hook で Content も取得。Editor 操作からも実行できる」とし、どちらも S4-3 の所有 | program §4.2（`:160-161`） | §2.2 で 2 つを目的から分ける |

- UC ごとの利用者の入力:

| UC | 利用者が選ぶ・入れるもの | 機械が決めるもの（誰がいつ） | 目的からの正当化 |
|---|---|---|---|
| U1 Play を押す（経路 Built 系統で、使える base が手元に無い） | Play の押下（実行時の操作）。RunPurpose と経路は今ある永続の選択 | 取得を始めること、取得元とその順、取る revision と digest（取得元の head）、取得の後の再判定と再 Play（入口。自動導出） | 目的の「取得の操作を覚えていなくても」「Play は取得した base で始まる」。押下以外の入力は無い |
| U2 取得の待ちをやめる | 窓の Cancel（実行時の操作。今あるボタン） | 取消の後の再判定（他に検証済みの base があればそれで Play、無ければ止まる） | 待ちが長い時に利用者が止められる。目的の「理由を示して止まる」 |
| U3 取得が走っている間に Play を押す | Play の押下 | 走っている取得の終わりを待ち、その結果で判定する（入口。自動導出） | 目的の「Play ボタンから起動できる」を取得の待ちの間も保つ。今の「cache を読めない」の拒否を利用者に見せない |
| U4 checkout の後に取得させる（hook） | hook の登録（開発時の宣言、1 回。VCS ごとの置き場に 1 行の呼び出しを書く） | 依頼の file を書くこと（公開入口の script）、Editor が依頼を拾って取得を始める時（Editor が idle の時。閉じていれば次の起動の後）、対象の RunPurpose（入口の今の選択）、取得元と head | 目的の「checkout で更新した時に…取得が始まる」。checkout のたびの入力は無い |
| U5 手で checkout した後に取得させる | 公開入口の script を実行するか、窓の「Acquire content」を押す（実行時の操作） | U4 と同じ | 目的の「VCS の種類を問わない」。hook を使わない人も同じ規則で取る |
| U6 結果と理由を読む | なし（窓・Console・record を読む） | record の取得の欄（きっかけ、操作の番号、状態、対象、取得元、digest の出所、Play が使う revision）、止まった理由 | 目的の「失敗と由来を診断できる」 |

自己点検: 目的の「取得の操作を覚えていなくても」に対して、U1・U3 の入力は押下だけ、U4 は hook の登録 1 回だけで、所在・digest・revision・RunPurpose は入れない。U5 の script の実行とボタンは、hook を使わない人の手段で、目的の「VCS の種類を問わない」から要る。script の引数は省略できる（既定は script と同じ checkout の `unity`）。

## 2. 意思決定と受け入れ境界

### 2.1 用語

- **取得の操作（既存）:** `ContentAcquireLauncher` の 1 回の取得（S4-3a）。中で `ContentAcquisition.AcquireAsync` を呼ぶ。番号は Editor の process の中で 1 ずつ増える。
- **きっかけ（本書が足す）:** 取得の操作を始める者。窓のボタン（既存、`Manual`）、Play の入口（`PlayEntry`）、取得の依頼（`Request`）の 3 つ。結果の欄 `trigger` に名前を残す。
- **Play を押した時の取得:** Play の入口が、判定が `NoVerifiedCandidate` になった Play を待たせて取得の操作を始め、終わった後に判定をやり直すこと。
- **合流（入口の側）:** Play を押した時に取得の操作が既に走っていれば、新しく始めずにその操作の終わりを待ってから判定すること。
- **取得の依頼:** checkout の hook か利用者が公開入口の script で書く file（`unity/UserSettings/OSMContentAcquireRequest.json`。git 管理外）。Editor が idle の時に拾い、取得の操作を 1 回始め、終わったら消す。
- **先読み:** Play を始めた後に要る content を、Play の始まりを待たせずに前もって取ること。

### 2.2 3 つのきっかけを目的から分ける

配布の単位が revision 全体のまま（program §4.2 の Stage I）の時、経路 Built 系統の Play は宣言の revision の全体が install 済みでないと始まらない（候補の検証が revision の全体を見る。`PlayEntryCandidates.cs:113-149`）。このため program §4.2 の 2 行は次のように分かれる。

| use case | 利用者が困ること | 本書の答え |
|---|---|---|
| Play を押したが base が無い（clone の直後、cache を消した後、宣言を変えた後） | Play に入れない | **Play を押した時の取得。** Play を待たせて取り、取れた base で入る。取れなければ理由を示して止まる |
| `Menu → Game` で次の content が手元に無い（§4.2 の 4 行目） | ゲーム中に止まる | revision 全体の配布では、Play に入れた時点で次の content も手元にあるので、この困りごとは起きない。「Play 入口で RunPurpose 相当を先読み」は、Play を押した時の取得と同じ操作になる（RunPurpose の revision の全体を Play の前に取る）。Play を始めた後に残りを取る本来の先読みは、Play の始まりより後に install する経路（要求の時点の install、S4-4）か部分の配布（Stage II、S2）が出来てから意味を持つので、S4-4 へ送る（§2.10 の O-3） |
| VCS から source を更新した（§4.2 の 5 行目） | 周辺の content が古い・無い | **取得の依頼。** checkout の時点で（Play を押す前に）取る。Play を待たせないのが目的で、依頼が処理中の時に押された Play は合流する |

Play を押した時の取得は「Play に入れない」時だけに始め、base があるのに取得元の head が新しい時には始めない。理由: (1) どの base を使うかは S4-3d の問いで、Play のたびに head を照会すると、その規則を本書が先に決めることになる。(2) Play のたびに取得元へ問い合わせると、LAN（S4-3b）の期限が全ての Play の待ちに乗る。(3) 新しい base を取る時点は source が変わった時（hook）で足りる。

### 2.3 設計の決定

- **D-1 Play を押した時の取得の始め方:** tick の最終の判定が `NoVerifiedCandidate` で、その Play でまだ取得を始めていなければ、入口は record を `Acquiring` にして取得の操作を始め（きっかけ `PlayEntry`）、transaction は相 `Acquiring` に入る。取得の操作が既に走っていれば、新しく始めずにその操作を待つ（合流）。1 回の押下で始める取得は高々 1 回で、待つ取得は高々 2 回（合流した 1 回と、合流した取得の対象が違った時の自分の 1 回）。「対象が同じ」は、launcher の 1 つの関数（`ContentAcquireLauncher.TargetKey`）が作る対象の key が等しいことを言う。取得の操作は始めた時の key を結果に書き、transaction は入口の判定の宣言と cache root から同じ関数で作った key と比べるだけで、設定の file を読まない。`TargetKey` は入口の facts（宣言と cache root）だけを受け、それ以外の対象の値（S4-3d の pin）は launcher が自分の設定の読みから足すので、入口の呼び出しは変わらない（Z-6 を採用）。今の key は contentSet と正規化した cache root（`ContentBaseSelection.NormalizeCacheRoot` と同じ規則。大小文字を区別しない）で、pin を key に足すのは S4-3d（§2.9。A3 で G-2、外部計画レビューで Y-6 を採用）。
- **D-2 待ち方と結果の持ち方:** 取得の終わりは update の tick で知る（非同期の継続で transaction を動かさない）。取得の操作は始めた時に操作の id（GUID。番号は reload で 1 から振り直されるので id で結ぶ）を作り、終わった結果を id ごとに `SessionState`（`OSM.ContentAcquire.Outcomes.v1`）へ直近 8 件まで残す（所有者は launcher、寿命は Editor の process。窓の `LastResultJson` は今のまま直近の 1 件）。待ち手（入口の transaction と依頼の処理）は id を持ち、終わりを「走っている操作の id でなく、その id の結果が残っている」で読む。走っていないのに id の結果が無い時（8 件より古くなった、process をまたいだ）は「結果が見えない（`OutcomeUnavailable`）」として、入口は Play に進まず、id と理由つきの `Blocked` にする（A3 で G-1・V-4 を採用）。入口が取得を待っている間、窓の「Acquire content」は押せない。待ちの間に来た `ExitingEditMode`（2 度目の押下）は Play を取り消すだけで、計画も取得も増やさない。
- **D-3 終わった後:** 取得が終わった次の idle の tick で、facts を集め直して判定をやり直し、次の順で最初に当たった所で決める（外部計画レビューの X-1・X-7・Y-1・Z-1・Z-2・Z-5 を採用。AC6 はこの順を検証する）。① 待ちの間に Play・移行に入ったことを transaction が見た（待ちの tick ごとに記録する）、または compile 中・import 中 → 「取得の間に Editor の状態が変わった。もう一度 Play を押す」の `Blocked`。② 再判定が `NoVerifiedCandidate` より前のどの行でも（行の列挙に依らず前の全ての行。素通りの行も含む）→ 同じ「状態が変わった」の `Blocked` で、理由に元の rule と理由（`ConflictingState` なら `ConflictReason`）を 1 行足す。入口は待ちの後に判定の外で Play を許さず、他の入口の ledger の下で Play に入らない。③ 再判定が介入 → 取得の対象の違いに依らず、今の順（未保存の asset の確認 → 複製 → 上書きの段 → ledger → 計画の公開 → `EnterPlaymode`）を同じ tick で続ける。④ 待っていた取得が合流した取得で、その key が再判定の key と違い、この Play でまだ自分の取得を始めていない → 自分の取得を 1 回始め、相 `Acquiring` に戻る（D-1）。⑤ 再判定が `NoVerifiedCandidate` で、自分の取得の key（D-1）が再判定の key と違う（待ちの間に Delivery の窓で cache root を変えた等）→ 「設定が変わった」の `Blocked`。⑥ 再判定が `NoVerifiedCandidate` → 待っていた取得（自分の取得か、key が同じ合流した取得）の結果（番号・状態・理由）を理由に足した `Blocked`（回復の値は変えない）。⑦ 候補の後の拒否の行（`BuiltWithReusableScenes`、`SnapshotNothingToCarry`、`SnapshotUnsupportedScenes`）→ 取得の対象の違いに依らず、その計画の rule・理由・回復の値のまま、取得の結果を理由に 1 行足した `Blocked`。取得を始める前に、候補が来ても止まると分かる拒否を前に判定して取得を省くことはしない（判定表の `Decide` の行と順を変えないため。取った content は次の Play で使える）。
- **D-4 取消:** 窓の Cancel は今のまま取得の操作の全体を取り消す。取消で終わった後も D-3 のとおり判定し、他に検証済みの base があればそれで入り、Warning「取得を取り消した。install 済みの <revision> で Play する」を出す。
- **D-5 取得の途中の domain reload:** 取得の操作は、始まってから終わるまで assembly の reload を保留する（`EditorApplication.LockReloadAssemblies` を始まりで 1 回、終わりの全ての経路で `UnlockReloadAssemblies` を 1 回。拒否した操作は保留しない）。これで、取得の task が失われて lock の file の handle と印の前の staging が残る経路を閉じる。script の編集は取得の終わりまで反映が遅れる（窓の取得の欄に 1 行出す）。保留しても reload が起きた時（保留が効かない reload、取得が終わった後で再 Play の前の reload）のために、入口は Editor の起動と reload の後（`[InitializeOnLoad]`）に record が `Acquiring` のままなら、「script の reload で Play の待ちが途切れた。もう一度 Play を押す」で `Blocked` にする。record は待っている取得の id を持ち、その id の結果が `SessionState` に残っていれば、結果（番号・状態・対象・取得元・digest の出所）を record に写してから閉じる（取得は成功したのに record から結果が消える読みを防ぐ。A3 で V-2 を採用）。閉じるかと閉じる理由は、record の値を受けて計画を返す Unity 無しの関数（`PlayEntryDecision` に置く）が決め、`PlayEntryRecord` は保存だけを持つ（A3 で G-3 を採用）。保留は取得の操作の始め方が持つ（3 つのきっかけで同じ）。
- **D-6 取得の依頼（hook の公開入口）:** 公開入口は `tools/content-acquire-request.ps1`（引数 `-ProjectPath`。省けば script と同じ checkout の `unity`）で、依頼の file を別名に書いて置き換えるだけで Unity を起動しない。file は版 1 の `version`・`requestId`（GUID）・`requestedUtc`・`source`（既定 `script`）を持つ。Editor の側（`ContentAcquireRequests`、`[InitializeOnLoad]`）は約 1 秒ごとに file の有無を見て、Editor が idle（Play でも移行中でもなく、compile・import 中でなく、取得の操作が走っておらず、Play の入口の transaction が `Idle` で再 Play を待っていない）の時に、依頼の file を処理中の名前（`OSMContentAcquireRequest.processing.json`）へ rename して取り、入口の今の RunPurpose で取得の操作を 1 回始める（きっかけ `Request`）。処理中に script が書いた新しい依頼は元の名前に残るので、比べてから消す間の競合が無い（X-10 を採用）。消すかどうかは `Start(trigger)` が操作（番号と id。§2.9）を返したか（走り始めたか、S4-3b の合流で走っている操作に乗ったか）で決め、結果の `state` では決めない（X-2・Y-8 を採用）: 操作を返さなかった（Editor が忙しい。S4-3b の merge の前は、走っている時も）時は処理中の file を元の名前へ戻し（元の名前に新しい依頼があれば処理中の file を消して新しい方を残す）、次の機会に回す。操作を返した時は、結果がどの状態でも（開始の後の `Rejected`・`Failed` を含む）終わった時に処理中の file を消し、成功以外は理由を Warning に出す（毎秒の再試行にしない）。reload の後と Editor の起動の時に処理中の file が残っていれば、同じ規則で元の名前へ戻して処理し直す（`AlreadyInstalled` なら bytes を読まない）。形が読めない file は Warning を 1 回出して消す。
  - Editor が開いている時は数秒以内に始まり、閉じている時は次の起動の後に始まる。Editor を閉じたまま取得を済ませる batch の入口は作らない（Editor が開くまで Play は無いので、待ちの総量は変わらない。batch は Editor と project lock を取り合う。要る時に S5 か別の行が足す）。
  - 依頼の処理は入口の経路が Source でも行う（cache に入れるだけで Play を変えない）。
  - VCS の hook の file は repo に置かない。VCS ごとに置き場が違い、install は利用者の明示の操作で、tracked の hook はこの repo の開発者の checkout の動きを変えるからである。最小の hook は「checkout の後に `pwsh tools/content-acquire-request.ps1` を呼ぶ 1 行」で、README の「試す」に例を書く（Phase D の harvest）。SVN の型も VCS の型も OSM に入らない（program §7 の D8）。手で checkout する人は同じ script か窓のボタンを使い、同じ取得元の列と head の規則で取る。
- **D-7 取得元に依らない:** 3 つのきっかけはどれも `ContentAcquireLauncher` を通り、取得元の列（`ContentOriginSettings`）・取得元の型・`Id` を見ない。
- **D-8 検証の基盤の外部 command（S4-V から移送）:** 本書の hook の case は checkout Y を使う case で script を走らせる（script は Y の `UserSettings` に書く）。checkout を使わない case の外部 command は、基盤が process を作る前に拒む（case の記録に原因を残して非 0）。補助の process と揃えて全ての checkout を隔離する案は採らない。checkout を使わない外部 command の実の使い方が無く、拒めば「確かめられない command が checkout に触れていたかもしれない」状態そのものが起きないからである。使い方が出来た行が、理由と offline test を付けて緩める。
- **D-9 S4-3a の driver は変えない:** U11 の (v) は本書の driver が写さない（`Start` の応答を失った時は、直後に番号と `IsRunning` を 1 回読み、始まっていなければ case を `not-started` で止める）。S4-3a の driver の修正は U11 のまま。

### 2.4 このスライスの問いと、進める最低条件

- このスライスが答える問い: Play を押した時の取得、Play 入口の先読み、checkout hook が呼ぶ公開入口（U7）を、取得元の種類に依らずに持てるか（program §8 の S4-3c の行）。本書の答えの形: 先読みは revision 全体の配布の下では Play を押した時の取得と同じ操作で（§2.2）、Play を押した時の取得と取得の依頼を、取得元に依らない 1 つの取得の操作の上に、Play の入口の 3 条件と transaction の性質を崩さずに持てるか。

#### 不変条件（起きてはいけないこと）

| ID | 守る主張 | 主張を崩しうる既存の経路と、探索した境界 |
|---|---|---|
| N1 | 1 回の Play の押下は、Play に 1 回入るか、理由つきの `Blocked` で終わるかのどちらかで、2 回入ることも、record が `Acquiring`・`Planned` のまま黙って消えることも無い | transaction の状態はメモリにだけあり reload で消える（`PlayEntryTransaction.cs:51-52`）。待ちの間の 2 度目の押下（今の `WaitingForTick` の扱い `:75-79` と同じく取り消す必要）。再 Play が Play に至らない（`_awaitingPlay`、`:120-127`）。取得の終わりと tick の間の reload。検証 Play が待ちの間に Play に入る（`VerifyPlaySequence` は入口と別に `EnterPlaymode` を呼ぶ。`VerifyPlayLauncher.cs:135-136`）。未確認: Unity が `EnterPlaymode` の要求を受理せずに捨てる条件の網羅 |
| N2 | 利用者の明示設定（`content:` の 3 key と上書きの 2 key のどの層の値、手で戻す ledger、Variant profile、コマンドラインの値）を書き換えず、明示設定がある Play で取得を始めない。1 回の ledger は、その Play の `EnterPlaymode` と同じ tick でだけ置く | 判定表の行の順（`PlayEntryDecision.cs:197-246`。明示設定と ledger の行は `NoVerifiedCandidate` より前）。1 回の ledger は idle で戻る（`ContentDeliveryPlayBridge.cs:139-143`）ので、待ちの前に置くと待ちの間に戻り、再 Play が ledger なしで入る。待ちの間に利用者が環境変数・app-config を変える、Delivery の窓で「Use For Next Play」を押す。探索した境界: 入口が置く値は `ApplyForOnePlay` の 1 か所（`PlayEntryInterceptor.cs:36`）。未確認: 他の editor の拡張が待ちの間に process の環境変数を変える経路 |
| N3 | 取得のきっかけと結果を診断できる: 取得を伴った Play の record と Console に、きっかけ・操作の番号・取得の状態・対象・取得元・digest の出所・Play が使った revision が残り、取得の失敗で止まった Play は取得の理由を示す | 取得の結果は static で reload で消え（`ContentAcquireLauncher.cs:102`）、直近の 1 件しか持たない（`:113`）。待っている番号と違う操作の結果を読む（窓のボタンが間に始めた操作）。取得の失敗が「候補なし」の文に埋もれる（`PlayEntryDecision.cs:243-246`） |
| N4 | 取得の task が script の compile で途中で失われない。失われた時も、cache の lock を持ったまま残らず、以後の Play と取得が `Busy` で止まり続けない。取得の install が、Play の入口が検証した候補を Play の登録の前に消さない | domain reload で managed の task が止まると、`transaction.lock`（`FileShare.None`、`ContentCacheStore.cs:106`）の handle が離れる時点は未測定。印を書く前の staging は残る（13 章 `:446`）。reload の保留が全ての reload に効くかは未確認（Phase C の初回確認。§5）。保留を解かない経路（例外で抜ける、task が終わらない）があると script が二度と reload されない。取得の容量の確保（`MakeRoom`、`ContentCacheStore.cs:184-232`）は今回の対象でも known-good でもない install を消すので、入口の検証から Play の登録までの間に依頼の取得が走ると、検証した候補が消えうる（S4-3b の D-8 の (1)(2) と同じ順の要求） |
| N5 | きっかけの code が取得元の種類で分岐しない | 入口・依頼の code が `ContentOriginSettings`・`ContentOrigins`・`IContentOrigin` を参照すると、取得元を足すたびにきっかけの code が変わる |
| N6 | 取得を使わない Play の動きが変わらない: 経路 Source、明示設定・ledger の Play、検証済みの候補がある経路 Built 系統の Play は、取得元を照会せず、判定の行・置く値・回復の値が今と同じ。依頼の file が無い間、依頼の処理は何もしない | 判定は `NoVerifiedCandidate` 以外の行で今のまま決まる必要がある（test の完全一致 `PlayEntryDecisionTests.cs:338,462`）。依頼の処理の update の購読は全ての Editor で走る |
| N7 | 公開入口は依頼の file だけを書き、Unity を起動せず、cache・設定・source に触れない。書いた依頼は、取得の操作が 1 回走り終わるか、形が読めない理由を Warning に出すかのどちらかで消え、黙って捨てられない | script が project の外の path に書く。Editor が依頼を処理している間に新しい依頼が書かれる（消すと新しい依頼が捨てられる）。依頼の処理が始まらない間に Editor が閉じる（file は残り、次の起動で処理される） |

#### 成立条件（起きなければならないこと）

| ID | 条件 |
|---|---|
| S1 | 経路 Built で、宣言の検証済みの install が cache に無く、取得元に head がある時、Play を押すと取得の操作（きっかけ `PlayEntry`）が走り、終わった後に Play に 1 回入り、初回 Scene の load の記録が取得した revision と digest になる |
| S2 | 取得元が無い・持っていない時、Play を押すと取得の操作が `NotFound` で終わり、Play は `NoVerifiedCandidate` の `Blocked` で、理由に取得の番号・状態・理由があり、回復の値は今と同じ |
| S3 | 取得の操作が走っている間に Play を押すと、入口は取得を新しく始めずにその操作の終わりを待ち、取得した revision で Play に入る（「cache を読めない」で拒否しない） |
| S4 | Editor が開いている時に公開入口の script を実行すると、利用者の操作なしに取得の操作（きっかけ `Request`）が始まって終わり、依頼の file が消え、その後の Play が取得した revision を使う |
| S5 | Editor が閉じている時に script を実行すると依頼の file が残り、次に Editor を起動すると取得の操作（きっかけ `Request`）が始まって終わり、file が消える |
| S6 | 取得の操作の途中で script の reload を求めても取得は最後まで走り（`Acquired` で終わり、install と選んだ base の記録が残る）、reload は取得の終わりの後に起きる |
| S7 | 基盤は checkout を使わない case の外部 command を、process を作る前に拒み、case の記録に原因を残す |

### 2.5 受け入れ条件

| AC | 内容（検証する条件） | 検証 |
|---|---|---|
| AC1 | （S1、N1、N2、N3）tick の判定が `NoVerifiedCandidate` で走っている取得が無い時、入口は取得を 1 回始め、record を `Acquiring`（番号・きっかけ）にする。取得が終わるまで、未保存の asset の確認・複製・上書きの段・`ApplyForOnePlay`・`EnterPlaymode` を呼ばない。終わった後に候補があれば、今と同じ順でそれらを同じ tick に呼び、`EnterPlaymode` は 1 回。record の取得の欄が埋まる。経路 Built・Built + open scenes・Built + local edits の 3 つで同じ | 単体（port の呼び出し順の記録）、実機 E-C1（経路 Built） |
| AC2 | （N1）`Acquiring` の間の `ExitingEditMode` は `CancelPlay` だけを呼び、計画の公開・取得の開始・判定を増やさない。合格例: 待ちの間に 3 回押しても、取得の開始 1 回、`EnterPlaymode` 1 回。不合格例: 2 度目の押下で 2 つ目の取得が始まる、終わった後に `EnterPlaymode` が 2 回 | 単体 |
| AC3 | （S2、N3、N6）取得が `Acquired`・`AlreadyInstalled` 以外（13 章の 6 つ、`Rejected`、`Failed`）で終わり、判定がまだ `NoVerifiedCandidate` なら、`Blocked`、rule `NoVerifiedCandidate`、回復 `VerifyPlayBuild | SwitchToSource`、理由に番号・状態・取得の理由が入り、2 回目の取得を始めない。成功で終わったのに候補が無い（宣言と合わない等）時も同じ形で止まる | 単体、実機 E-C2 |
| AC4 | （S3、N1）判定が `NoVerifiedCandidate` で、tick の時点で取得が走っていれば、取得を始めずにその番号を待ち、record に「合流した番号・id・きっかけ」を残す。終わった後に候補があれば Play に入る。合流した取得の対象の key（D-1）が入口と同じで候補が無ければ、その結果で `Blocked`（自分の取得を始めない）。対象が違えば（宣言が違う、待っている間に cache root の設定が変わった）自分の取得を 1 回始める。合格例: cache A への取得の間に cache B へ設定を変えて Play → 待った後に B への取得が 1 回走る。不合格例: B に候補が無いのに「同じ宣言の取得が終わった」で止まる | 単体、実機 E-C3 |
| AC4b | （N3）待っている id の結果は、別の操作（窓・依頼）が後から結果を書いても読める（直近 8 件の範囲）。走っていないのに id の結果が無い時は `OutcomeUnavailable` で、Play に進まず、id と理由つきの `Blocked`。入口が待っている間、窓の「Acquire content」は無効 | 単体 |
| AC5 | （S1 の取消の側、N1）待ちの間の取消で取得が `Canceled` で終わり、他に検証済みの base があればそれで Play に入り Warning を出す。無ければ `Blocked`（理由に `Canceled`） | 単体 |
| AC6 | （N2、N3、N6）`NoVerifiedCandidate` より前の行と、候補がある経路 Built 系統の Play では、取得を始めず、走っている取得を待ちもしない。取得の後の判定は D-3 の ①〜⑦ の順で決まる。単体の例: 各段に 1 つずつ（① は待ちの間に別の Play に入って出た後の idle の tick、② は `OnePlayLedger`・`ExplicitSetting`・`ConflictingState`（理由に `ConflictReason`）・素通りの行、⑦ は `BuiltWithReusableScenes` → rule と回復 `EmptyScene` のまま）と、重なりの 4 つ（自分の取得の key が違い再判定が介入 → Play に入る、自分の取得の key が違い再判定が `NoVerifiedCandidate` → 「設定が変わった」、合流した取得の key が違い再判定が `NoVerifiedCandidate` → 自分の取得を始める（止まらない）、key が違い再判定が `BuiltWithReusableScenes` → rule と回復 `EmptyScene` のまま）。合格例: 待ちの間に検証 Play が ledger を置いて Play に入った → 入口は待ちの後に `Blocked` で、Play に入らない。不合格例: 入口が他の入口の ledger の下で `EnterPlaymode` を呼ぶ、回復 `EmptyScene` を落とす、待ちの後に素通りの行で判定の外の Play を許す。既存の `PlayEntryDecisionTests`・`PlayEntryTransactionTests`・`PlayEntryLocalEditsTransactionTests` が変更なしで通る | 単体、既存 test |
| AC7 | （N2）`ApplyForOnePlay` は、取得の待ちの後の tick で、`EnterPlaymode` の直前にだけ呼ばれる（同じ tick に無い呼び出しは不合格） | 単体（呼び出しの tick の番号の記録） |
| AC8 | （N4、S6）取得の操作は、始まった時に reload の保留を 1 回取り、成功・失敗・例外・取消の全ての終わりで 1 回だけ離す。解放は、id の結果を `SessionState` に保存し走っていない状態にした後で、間に `await` を挟まない（X-8 を採用。単体で「解放の口が呼ばれた時点で `TryGetOutcome(id)` が読める」を見る）。拒否した操作は取らない。実機（E-C6）の読み方はここだけに書く（§5 の表と照合の規則はここを指す）: reload の行は、`ContentAcquireRequests` の初期化（`[InitializeOnLoad]`）が出す 1 行 `[ContentAcquire] domain initialized`（Unity 自身の行は使わない）。印は `AppDomain.CurrentDomain.SetData("OSM.S43c.ReloadMark", <GUID>)` で置き `GetData` で読んで、送った GUID と一致するかを見る（domain の reload で消え、型を足さない。`SessionState`・`EditorPrefs`・file に置くと reload で消えないので不合格の置き方）。判定は次の優先で決める（Y-2・Y-3 を採用）: (a) start の行の後、同じ番号の end の行より前に reload の行がある run、または start の後に end が無いまま reload の行がある run は、印の読みの有無に依らず**不合格**（D-5 の前提の反証で NO-GO。§4 の差し戻し）。(b) start → end（`Acquired`）→ reload の行の順が成り立ち、`IsRunning` が真の間の読む `eval` が 1 回以上あって、その時点の印が送った GUID と一致する run は合格（install と選んだ base の記録が P1 であることも要る）。(c) (b) の順が成り立つが、真の間の読みが 1 回も無い run だけを未観測とし、合格に数えない。(d) (a)〜(c) のどれにも当たらない run（end が `Acquired` 以外、end の後に reload の行が出ない、真の間の読みはあるが印が送った GUID と一致しない・読めない）は不合格で、印の不一致は (a) と同じく D-5 の前提の反証（NO-GO）とする（Z-4 を採用） | 単体（保留の port の取得と解放の回数と順）、実機 E-C6 |
| AC9 | （N1、N3）入口の初期化（Editor の起動と reload の後）で record が `Acquiring` なら `Blocked`（理由に「script の reload」）にする。待っている id の結果が `SessionState` に残っていれば、閉じる前に record の取得の欄へ写す（順: 取得の成功 → 結果の保存 → reload → 初期化で写して閉じる。この順で record の取得の欄が空なら不合格）。閉じる判断は Unity 無しの関数の単体で見る。実機（E-C7）の読み方はここだけに書く: reload を送る同じ送る `eval` が、その時点の `IsRunning` と transaction の相を返して記録する。真・`Acquiring` でなければ未観測で、合格に数えない（X-4 を採用）。そうなら、record の最後の状態は「取得した revision の `EnteredPlay`」か「reload の理由の `Blocked`」のどちらかで、`Acquiring`・`Planned` のまま残らず、`isPlaying` が record と合い、入口の計画の公開は高々 1 回。`Blocked` の枝では record の取得の欄に、待っていた id の番号・状態 `Acquired`・P1 の revision がある（無ければ不合格）。どちらの枝を通ったかを case の記録に残し、`EnteredPlay` の枝だけの run では写しの実機は未観測とする（写しは単体で持つので、合否はこの条件で変えない。Y-7 を採用） | 単体（record）、実機 E-C7 |
| AC10 | （S4、S5、N7）依頼の処理: file が無ければ何もしない。idle なら処理中の名前へ rename して始め、idle でなければ触らない。`Start` が操作を返さなければ元の名前へ戻す（元の名前に新しい依頼があれば処理中の file を消す）。操作を返したら、結果の状態に依らず終わった時に処理中の file を消し、成功以外は Warning を出す（例: `Start` が受理 → 結果が `Rejected` → file が消え、次の 1 秒で取得を始め直さない）。処理中に書かれた新しい依頼は元の名前に残り、次に処理される。reload の後と起動の時の処理中の file は元の名前へ戻して処理し直す（`AlreadyInstalled` で bytes を読まない）。形が読めない file は Warning を出して消す。script: 引数の project（`ProjectSettings/ProjectVersion.txt` がある directory）の `UserSettings/` にだけ別名から置き換えて書き、project でない path では書かずに非 0 で終わる。実機: 依頼の file の有無は元の名前と処理中の名前の 2 つで記録し、「消えた」は両方が無いことを言う（Y-4 を採用）。Editor が開いている時の script で取得（`Request`）が始まって終わり、両方の file が無くなり、次の Play が取得した revision を使い、Play の取得は起きない。Editor が閉じている時の script で、起動の前に元の名前がある・処理中の名前が無く、起動の後に取得（`Request`、番号 1）が始まって終わり、両方の file が無くなる | 単体（依頼の規則）、script の offline test、実機 E-C4・E-C5 |
| AC11 | （N6）候補がある経路 Built の Play は、取得の操作を始めず、record の取得の欄が空で、Editor の log の Play の区間に `[ContentAcquire]` の start の行が無い | 単体、実機 E-C8 |
| AC12 | （N5）Phase B の commit が変える file のうち、`PlayEntryTransaction.cs`・`PlayEntryInterceptor.cs`・`PlayEntryRecord.cs`・`ContentAcquireRequests.cs` が `ContentOriginSettings`・`ContentOrigins`・`IContentOrigin` を参照しない。`unity/Assets/OneStarMaker/` に差分が無い | 機械検査（`git grep`、`git diff --stat`） |
| AC13 | （S7）checkout を使わない case の `Invoke-ScenarioCommand` は process を作らずに失敗し、case の記録の `base` に原因が出て driver は非 0。checkout を使う case の外部 command は今のまま。既存の driver（S4-2、S4-3a、疎通）の offline test が通り、本書の driver が走査の列と `-DryRun` の順の test に入る | 基盤の offline test |
| AC14 | 全 EditMode 回帰が XML の failed 0 と root result `Passed`。既知の受容（A3 で V-1 を受けて読み方を固定した）: (1) content build の staging の `Directory.Move` の access denied（`<failure><message>` に `Directory.Move`・`Access to the path`・`is denied` の 3 つを全て含む失敗だけ。落ちる test は run ごとに変わる）。この失敗だけで failed が 0 でない run は、同じ head で走らせ直し、落ちた test の全てが他の run で通り、判定必須の class が全て通った時に合格と読む（S3-4b の判定 C の owner の決定と同じ読み）。他の失敗が 1 件でもあれば不合格。(2) `-nographics` の VFX の Inconclusive で `step.json` が `failed`、(3) XML の完成の後の Unity の終了 stall（Harness README の停止規則） | `run-tests.ps1` |
| AC15 | Phase B の commit が変える file は §3 の責務マップの file だけ | 機械検査 |

### 2.6 判定定義と停止規則

- GO: AC1〜AC15（AC4b を含む）を全て満たし、問いに致命的な反証が無い。
- NO-GO: どれかを満たさない。AC8 の実機が (a) か (d) の印の不一致に当たった時（保留が効かない）は、実装の不具合ではなく D-5 の前提の反証として §4 の差し戻しの条件に当たる。
- 停止規則: 進める最低条件を満たし、現在の問いに致命的な反証がなければ GO で終了する。最低条件未達のまま終了しない。
- 実機の観測が取れなかった項目（例: E-C3 で合流の欄が record に無い）は合格に数えない。
- A3 後の例外承認: なし。決定記録: なし。

### 2.7 スライス分割の判断（A1 の終わり）

- 契機 1（独立した変更理由の混在）:
  - Play を押した時の取得と取得の依頼は、どちらも「いつ取得の操作を始めるか」で、同じ取得の操作・同じ reload の保留・同じ「入口が idle か」の判断を使う。依頼が処理中の時の Play の合流（AC4）は 2 つの間の順そのものなので、分けると片方の行が相手なしに順を凍結することになる。**分けない。**
  - known-good の昇格の呼び手、cache の掃除の入口、壊れた install を直す操作は、「cache に何を残すか・どう直すか」の変更理由で、取得のきっかけと独立に変わる（昇格は Play の起動の成功の観測に、掃除は budget の方針に、直す操作は破損の種類に依る）。きっかけが無くても今の cache に要る操作で、本書の問いの判定に使わない。**S4-3c-2 に分ける**（印を書く前の staging の残り（U11 の (t)）も直す操作として同じ行）。program の S4-3c の行の gate にある「cache の掃除」を後続へ送るので、§2.10 の O-4 で owner の裁定を待つ。
  - 遊べる Player の入口が base の install を代わりに行うこと（program §8 の「S4-2 から移送した入力」）は、変える所が `PlayerOverlayLaunch` の base の段（S4-3d-2 が持つ file）で、実機の確かめに遊べる Player の build が要る。きっかけとしては Play を押した時の取得と同じ形（Player が指す identity と digest を pin にし、`artifacts/playable/transport` を手元の directory の取得元にした `AcquireAsync`）で書けるが、本書の他の検証は Player を要らない。**本書から外し、遊べる Player の入口と S4-2 の driver の再実行を持つ S4-3d-2（S4-3d の A1 が足した案の行）へ移す案**にする（§2.10 の O-2）。
- 契機 2（別の問いの判定に使う受け入れ条件）: G19、Built の Play の繰り返しの再検証、streaming の cold load は測定で、本書の問いの判定に使わない。S4-3a の A1 の振り分け（owner が凍結）のとおり「取得元が出来た後の調査記録」とし、本書に入れない。LAN の cold の測定は S4-3b の merge の後でないと取れないので、調査記録は S4-3b の Phase D の後に切るのがよい（切る時期は owner）。
- 契機 3（高リスクの初回実機で独立して失敗しうる未知）: 未知は 2 つ。(1) reload の保留が 6000.6.9f1 の compile と `RequestScriptReload` の reload に効くか（E-C6）、(2) Editor を閉じた状態の依頼を起動の後に拾えるか（E-C5、基盤の Editor の再起動の初回の実使用）。(1) が不成立なら D-5 を変える（§4 の差し戻し）が、(2) と依頼の残りの設計は変わらない。どちらも同じ driver の別の case で別に判定できる（E-C6 と E-C5 は独立に合否が出る）ので、**分けない。**

### 2.8 ここでは答えない問いと所有する後続

| 問い・入力 | 行き先 |
|---|---|
| known-good の昇格の呼び手（Play の起動の成功の後に `MarkKnownGood`）、cache の掃除の入口（`Evict` の呼び手）、壊れた install を直す操作（壊れた receipt で全ての install が `InstallConflict` になる時など）、印を書く前に失われた staging の残り（U11 の (t)） | S4-3c-2（新しい行。§2.10 の O-4） |
| 遊べる Player の入口が base の install を代わりに行うこと（S4-2 から） | S4-3d-2（S4-3d の A1 が足した案の行）へ移す案（§2.10 の O-2）。Editor の Play ボタンの入口が代わりに install することは、本書の Play を押した時の取得が答える |
| Play を始めてから残りを取る先読み（program §4.2 の 4 行目の残り） | S4-4（§2.10 の O-3） |
| head が新しい時に取り直すか、どの base を使うか、pin を運ぶ経路、選んだ base の記録が壊れている時の書き直し（U11 の (x)。`ContentBaseSelection.cs` は S4-3d の file） | S4-3d（(x) は U11 のまま。触る見込みの行として書く） |
| 取得の期限・進捗・取得の間の cache の lock の持ち方、同じ宣言の取得の合流の規則、取得を main thread の外で走らせること | S4-3b |
| G19、Built の Play の繰り返しの再検証、streaming の cold load、D7 の「より安い解決の比較」 | 調査記録（S4-3a の振り分けのまま）。D7 の比較は §2.2 の表が本書の答え（checkout の時点の取得と、Play を押した時の取得） |
| Editor を閉じたまま取得を済ませる batch の入口、VCS の adapter と hook の file、Workset | S5（要る時） |
| S4-3a の driver の `Invoke-Acquire` の待ち方（U11 の (v)） | U11 のまま（本書の driver は写さない） |
| record の突き合わせの強化、観測 UI の整理 | S5 |

### 2.9 他の行との境界と前提

**前提にする他の行の契約:**

- S4-3a: 取得の操作と結果の欄、選んだ base の記録、入口の並び（18 章「宣言からの Play 経路」）。本書は結果に `trigger` を足すだけで、状態の 10 個と並びの規則を変えない。
- S4-3b（未凍結の案。LAN_CONTENT_ORIGIN.md §2.8）: (1) `ContentAcquireLauncher.Start` の合流（同じ宣言・同じ cache root の要求は走っている操作の番号を返す）。本書の入口の合流（AC4）は、S4-3b の合流の有無に依らないよう、`Start` を呼ぶ前に走っている操作の番号を読む（無ければ始める）。(2) S4-3b の入口は取得が走っている間は候補を検証せずに理由つきで拒否する（D-8）。本書はその条件を消さず、transaction が走っている取得を見て待つので、検証した候補の段には取得が走っている間に着かない。検証から登録までの間に取得の install が入らない順は、依頼の処理が「transaction が `Idle` で再 Play を待っていない」時だけ始めることと、取得が Play の間と移行の間に始まらないこと（今のまま）で保つ（N4）。(3) 取得は thread pool で走る。本書の reload の保留は main thread で取って離す必要があるので、`RunAndStore` の終わりの継続（結果を置き、走っていない状態にする所）が main thread で動くこと、そうでなければ解放を `EditorApplication.delayCall` で main thread へ回すことを、S4-3b の `RunAndStore` に求める。(4) 待ちをやめる側は取消を呼ばずに待ちを捨てる（D-2 の 2 度目の押下は取消を呼ばない）。
- S4-3d: base の選び方と pin。本書の 3 つのきっかけは pin を渡さず、S4-3d は `ContentAcquireLauncher` の設定の読み（`LoadSettings`）か request に pin を足せば、きっかけを変えずに済む。合流の「対象が同じ」は launcher の `TargetKey` の 1 つの関数で比べる（D-1）ので、pin を key に足すのは S4-3d が launcher（S4-3d が既に変える file）の中で行い、入口の file（`PlayEntryTransaction`・`PlayEntryDecision`）は変えずに済む。S4-3d の §2.8 に同じ 1 行を足すことを求める（#222 の修正。Y-6 を採用）。`Start` の返り値は操作（番号と id）で、S4-3b の合流は走っている操作を返す。依頼を消すかは操作が返ったかで決める（D-6）。S4-3d の §2.8 の「番号を返したか」も「操作（id）を返したか」に揃えることを求める（Y-8 を採用）。S4-3d の案は pin が読めない時の `Rejected` を取得の操作が始まった後に返すが、本書の依頼の処理は操作が返った後の `Rejected` で依頼を消すので、毎秒の再試行にならない（X-2・X-7 を採用）。
- S4-V: `Invoke-ScenarioCommand`、Editor の再起動、読む `eval` の reload をまたぐ読み直し（§9.1 の (b)）。本書が実の使い方を確かめ、D-8 の拒否を足す。S4-4 の側（S4-4a の案）は、S4-4c も reload をまたいだ `eval` の拡張点を使い、先に merge した行が実装し後の行は base を取り直すとする。S4-4c が本書より先に merge したら、本書の Phase B は基盤のその部分を足さずに使い、§3 の `Scenario.psm1` の行数と §5 の未知の (1) を確かめ直す（X-9 を採用）。
- Phase B の順: program の既定（S4-3b → S4-3c → S4-3d の直列）に従う。本書の Phase B は S4-3b の merge の後に base を取り直し、§1 の現況と §3 の行数と、下の member の一覧と、S4-4c が先に merge したかを確かめ直す。検証は手元の directory の取得元だけで組み、LAN に依らない。

**Phase B が変える file・member（共有の file は member で書く）:**

- `ContentAcquireLauncher.cs`（S4-3b と共有）: `ContentAcquireOutcome` に `trigger` と `operationId` の欄。`RunAndStore` で結果を id ごとに `SessionState` へ残す（直近 8 件）。`ContentAcquirePorts` に reload の保留の口（`HoldReload`、`Func<IDisposable>`）。`Start(ContentAcquirePorts)` を `Start(ContentAcquirePorts, string trigger)` にして、始めた時に保留を取る（S4-3b が合流の判断を足した後の member に足す）。`RunAndStore` の終わりで保留を離す（全ての経路で 1 回）。`DefaultPorts`（保留の実物）。新しい internal の `Start(string trigger)`（番号と id を返す）・`RunningOperationId`（走っている操作の id と対象。無ければ空）・`TryGetOutcome(string operationId)`・`TargetKey`（対象の key を作る 1 つの関数。結果に key を書く）。public の `Start()` は `Manual` で今の契約のまま。`RunAsync`・`Fill`・`Describe`・`LoadSettings` は変えない。
- `PlayEntryInterceptor.cs`（S4-3b と共有）: `Transaction` の port の初期化（取得の 4 つの口）、static constructor（record が `Acquiring` なら閉じる）、新しい internal の `IsEntryIdle`。`CollectFacts` は変えない（S4-3b の D-8 の条件は残す）。
- `PlayEntryWindow.cs`（S4-3b と共有）: `DrawSelection` の無効の条件（入口が取得を待っている間も RunPurpose と経路を変えさせない）、`DrawDocument` に record の取得の欄の行、`DrawAcquisition` に「取得の間は script の reload を保留する」の 1 行と、入口が取得を待っている間はボタンを無効にする条件。進捗の行（S4-3b）には触れない。
- `PlayEntryCandidates.cs`・`ContentBaseSelection.cs`・`ContentOriginSettings.cs`・`PlayerOverlay*.cs` は変えない。

### 2.10 owner の裁定を待つ項目と、決定済みの項目

**owner の裁定を待つ項目:**

| ID | 何を決めるか | 推奨案 | 理由 | 認めない時にどうなるか |
|---|---|---|---|---|
| O-1 | 目的・利用者の 2 欄の文言 | 今の文言のまま承認する | program の S4-3c の行の問い（Play を押した時・先読み・hook を取得元に依らずに持つ）と §4.3 の入口の 3 条件を、利用者の言葉（取得の操作を覚えなくてよい、取れなければ理由で止まる）で書いた。A2 の目的レビューも文言を問う指摘を出さなかった | 文言を直して目的レビューを 1 回やり直し、設計（§2）を照合し直す。凍結は遅れる |
| O-2 | 遊べる Player の入口が base の install を代わりに行うことの行き先（S4-3a の振り分けでは S4-3c） | S4-3d-2（S4-3d の A1 が足した案の行）へ移す。S4-3d の O-1 と一緒に裁定し、受け取る側の記載は #222 の修正で S4-3d-2 の行に足す | 変えるのは S4-3d-2 が持つ `PlayerOverlayLaunch` の base の段で、確かめに遊べる Player の build が要る。本書の他の検証は Player を使わない | 本書か S4-3d の O-1 のどちらかが認められなければ、S4-3c-3 として遊べる Player の build を使う別の行にする。本書に入れると本書の検証に Player の build が加わる |
| O-3 | program §4.2 の 4 行目（`Menu → Game` の先読み）の所有 | 本書は「Play を押した時の取得」で答え、Play を始めてから取る先読みを S4-4 の入力にする。§4.2 の表の所有の欄は Phase D の harvest で直す | revision 全体の配布では、Play に入れた時点で次の content も手元にあり、ゲーム中に止まる困りごとが起きない。残りを後から取る先読みは要求の時点の install（S4-4）が出来てから意味を持つ | 本書が先読みの仕組みを作ることになり、要求の時点の install を持たない今は試す方法が無い（作っても検証できない） |
| O-4 | program の S4-3c の行の gate にある「cache の掃除」の行き先 | known-good の昇格の呼び手・壊れた install を直す操作・U11 の (t) と一緒に S4-3c-2 へ送る。開始は S4-3c の Phase D の後 | どれも「cache に何を残すか・どう直すか」で、取得のきっかけと独立に変わる。今の install の容量の確保が budget を超える分を消すので、きっかけを足しても cache は際限なく増えない | 本書に掃除の入口・昇格の呼び手・直す操作が加わり、問いが 2 つになる（§2.7 の契機 1）。risk と検証の case が増える |

**決定済みの項目（担当の決定と理由）:** Play を押した時の取得は候補が無い時だけ（§2.2）。待ちは tick で番号を見る（D-2）。取得の後は判定をやり直し、介入以外は止める（D-3）。取得の途中の reload は保留し、途切れた Play は起動と reload の後に閉じる（D-5）。hook の公開入口は依頼の file を書く script で、Editor が閉じていれば次の起動の後に処理し、batch の入口は作らない（D-6）。VCS の hook の file は repo に置かない（D-6）。基盤は checkout を使わない case の外部 command を拒む（D-8）。S4-3a の driver は変えない（D-9）。測定の 3 項目は調査記録のまま（§2.7 の契機 2）。 A3 の後の再レビュー: G の観点（責務・依存・寿命）は、外部計画レビューの修正が新しい file・状態・公開面を足していない（処理中の file の名前、log の 1 行、launcher の key の関数だけ）ので行わない。V の観点（不変条件・受け入れ条件・検証経路）は、外部計画レビューの 2 巡で同じ観点を見た（§5.1）ので、A2 の V の再レビューは行わない。

### 2.11 本文へ転記した実装制約

- 新規・編集する Unity 側の `.cs` は先頭に `#nullable enable`。既存の file から外さない。
- Unity 側の C# で `record` を使わない。
- Editor の code を Runtime の asmdef に置かない。本書の C# は全て `SampleGame.DependOnAll.Editor` の `Editor/Build/` と、その test の asmdef に置く。
- 公開 API の log は `ILogger<T>`（本書は Framework の公開 API を足さない。SampleGame の Editor の log は今の `Debug.Log` の流儀に揃える）。
- 破棄されうる `UnityEngine.Object` は `== null` / `!= null` で判定する。
- test で `Task.Delay` / `Thread.Sleep` を使わない。取得の終わりは差し替えた口の完了の印で進め、依頼の poll の間隔は時刻の口を注入して進める。
- asmdef の参照を足さない（足す必要が出たら §4 の差し戻し）。
- 参照 0 を削除理由にしない。
- path は `tools/path-budget.json` の予算に従う（新しい file の repo 相対 path の長さを含む）。
- 依存は Game → Framework の一方向。Framework の code は変えない。
- Update は `UpdateSystemRuntime` に登録する契約は Runtime の物で、本書の Editor の poll は `EditorApplication.update` を使う（既存の入口と同じ）。
- 検証の driver は `Scenario.psm1` だけを import し、process の起動と終了、checkout の確認と復元、証拠の退避、patch の適用、fault を入れる時点の制御、git・削除の code を書かない。

### 2.12 未決事項

- O-1〜O-4（§2.10）。
- Unity の `EnterPlaymode` の要求が受理されない条件の網羅（N1 の未確認）。

## 3. 責務マップ

| file | 責務（1 文） | 変更理由 | 所有者・寿命 | 依存 | 公開面 | テスト境界 | 配置の理由 | 行数（今 → 予想） |
|---|---|---|---|---|---|---|---|---|
| `SampleGame/DependOnAll/Editor/Build/PlayEntryTransaction.cs` | Play の取り消し → 待ち → 判定 → 適用 → 再 Play の順を持つ状態機械 | Play の入口の順の変更（取得の待ちの相） | 入口の 1 回の介入の間（メモリ、reload で消える） | 直接の Unity の I/O は無い。判定（`PlayEntryDecision`）と計画・facts の型を直接使い、副作用は port 越し | internal | 単体で全ての順（port の差し替え） | 既存の順の持ち主。取得の待ちは順の 1 段で、別の class に出すと「いつ再判定するか」が 2 か所に分かれる | 239 → 約 320（+34%）。500 未満。順の 1 責務 |
| `…/PlayEntryInterceptor.cs` | Unity の Play ボタンの配線と Editor の事実・副作用の実物 | port の実物の追加、reload の後の record の閉じ | Editor の process（static） | `ContentAcquireLauncher`、`PlayEntryRecord`、Unity | internal（`IsEntryIdle` を足す） | 実物は実機（E 系列）、規則は transaction と record の単体 | 今の配線の場所 | 289 → 約 320 |
| `…/PlayEntryRecord.cs` | 1 回の Play の policy と record（`SessionState`） | record の欄（取得の欄、状態 `Acquiring`）と、その保存 | Editor の process（`SessionState`、reload をまたぐ） | Unity の `SessionState` | internal | 欄の読み書きは既存の `PlayEntryRecordTests`（実の `SessionState`）。途切れた待ちを閉じる判断は持たない（下の `PlayEntryDecision` の純粋な関数が決め、record は渡された計画と写す結果を保存するだけ） | record の唯一の持ち主 | 445 → 約 485。500 を超えたら警報。分けない（足すのは欄と保存の口で、既存の保存・表示・log の解釈の混在は既存由来。新しい判断は外に置いた） |
| `…/PlayEntryDecision.cs` | 判定表と計画の型 | D-3 の ①〜⑦ のうち止まる段の計画（状態が変わった（元の rule と理由つき）、設定が変わった、取得の結果つきの `NoVerifiedCandidate`、候補の後の拒否の行に取得の結果を 1 行足す、結果が見えない）と、reload の後に record の値から途切れた待ちを閉じる計画を返す関数 | 値だけ | 直接の Unity の I/O は無い。Framework の Editor・Runtime の型（`ContentInstallResult` など）と `UnityEngine` の型を参照する（`:6-8`、`:78`。既存） | internal | 単体（Unity の I/O 無し） | 止まる計画の文と回復の値を判定表と同じ所に置く（回復の値の完全一致を 1 か所で守る）。閉じる判断も「どの計画で止めるか」の規則 | 360 → 約 400。判定の行（`Decide`）は変えない |
| `…/PlayEntryWindow.cs` | 入口の観測 UI | 取得の欄の表示と選択の無効の条件 | Editor の窓 | record、launcher | internal | 実機の目視は求めない（表示は record の値の写し） | 今の窓 | 240 → 約 260 |
| `…/ContentAcquireLauncher.cs` | 1 回の取得の操作の始め方と結果 | きっかけの名前、reload の保留、操作の id と id ごとの結果の保持 | 走っている操作は static（reload の保留で寿命を取得の終わりまで延ばす）。id ごとの結果は `SessionState` に直近 8 件（Editor の process。待ち手は読むだけで、解放は件数で押し出す） | Runtime の `ContentAcquisition`、Unity | public の class（足す member は internal） | 単体（`ContentAcquireLauncherTests`。保留の port を数える、結果の保存の口を差し替えて「後の操作の後でも前の id を読める」を見る） | 取得の操作の持ち主。保留と結果は操作と同じ寿命の延長 | 286 → 約 340（S4-3b の変更の後の行数に足す） |
| `…/ContentAcquireRequests.cs`（新規） | 取得の依頼の file を処理中の名前へ rename して取り、idle の時に取得の操作を 1 回始め、終わったら処理中の file を消す。初期化で reload の行を 1 行出す | 依頼の形と処理の規則 | 依頼の file（元の名前と処理中の名前。`UserSettings/`、処理の終わりまで。reload と起動の後は処理中の file を元の名前へ戻して処理し直す）。メモリに持つのは待っている操作の id だけ（reload で消えても file が残る） | launcher、入口の `IsEntryIdle`、Unity | internal | 規則は単体（file の口・時刻の口・idle の口・launcher の口を差し替え）、実物は実機 E-C4・E-C5 | 入口とも launcher とも変更理由が違う（依頼の形と消す規則）。Unity の配線と規則を同じ file の ports の型で分ける（`ContentAcquirePorts` の流儀） | 新規 約 180 |
| `tools/content-acquire-request.ps1`（新規） | 依頼の file を project の `UserSettings/` に別名から置き換えて書く公開入口 | 依頼の形 | 呼び出しの間 | なし（pwsh だけ） | script の引数 `-ProjectPath` | offline test | U7 の「`tools/` の script」。host の file の形なので SampleGame の checkout の `tools/` | 新規 約 60 |
| `tools/content-acquire-request.tests.ps1`（新規） | 上の offline test | 同上 | — | — | — | Unity 無し | `tools/<名前>.tests.ps1` の既存の置き方 | 新規 約 100 |
| `tools/Harness/Scenario.psm1` | 実機の検証の基盤の公開関数 | `Invoke-ScenarioCommand` の checkout を使わない case の拒否（D-8） | run | — | 公開関数の引数は変えない | 基盤の offline test | 基盤の契約の持ち主 | 839 → 約 845（既に 500 超。既存。今回の増分は 1 関数の数行で、分ける理由にならない） |
| `tools/Harness/README.md` | 基盤の契約 | 「scenario の書き方」の外部 command の行（`:173`）と実機で通した操作の行（`:172`） | — | — | — | — | 契約の正本 | 数行 |
| `tools/Harness/tests/Scenario.Tests.ps1`・`ScenarioDriver.Tests.ps1` | 基盤と driver の offline test | 拒否の test、本書の driver の走査の列と `-DryRun` の順 | — | — | — | Unity 無し | 既存の置き場 | 521 → 約 551（既に 500 超。基盤の外部 command の test の隣に 1 件足すだけで、分けると基盤の test の fixture が 2 か所になる。分けない）、459 → 約 490 |
| `tools/s43c-acquire-triggers.ps1`（新規） | 本書の E 系列の case の列 | 本書の検証 | run | `Scenario.psm1` だけ | driver の引数（`-RunId`・`-Only`・`-DryRun`・`-Commit`・`-XRoot`・`-YRoot`） | `-DryRun` の offline test | S4-3a の driver と同じ置き場と形 | 新規 約 450 |
| test（新規）`SampleGame/Tests/Editor/Build/PlayEntryAcquisitionTransactionTests.cs`、`ContentAcquireRequestsTests.cs` | 取得の待ちの順、依頼の規則の単体 | — | — | — | — | Unity の Play 無し | `PlayEntryTransactionTests.cs`（503 行）に足さず、`PlayEntryLocalEditsTransactionTests.cs` の前例で分ける | 各 約 250・200 |
| test（変更）`ContentAcquireLauncherTests.cs`、`PlayEntryRecordTests.cs` | 保留の回数ときっかけ、record の欄 | — | — | — | — | — | 既存 | 183 → 約 240、294 → 約 340 |

- namespace: 新しい C# は既存の `SampleGame.DependOnAll.Editor.Build`、test は `SampleGame.Tests.Editor.Build` を継ぐ（同じ入口と取得の操作の仲間で、asmdef も同じ）。
- 新しい公開 API: なし（Framework）。SampleGame の public の class `ContentAcquireLauncher` に足す member は internal で、public の `Start()`・`Cancel()`・`LastResultJson`・`LastOperation`・`IsRunning` の契約は変えない。
- asmdef の参照: なし。
- 新しい状態: transaction の相 `Acquiring`（メモリ）、record の状態 `PlayEntryState.Acquiring` と取得の欄（待っている id を含む。`SessionState`。enum は名前で保存し末尾に足す）、結果の欄 `trigger` と `operationId`、id ごとの結果（`SessionState` の `OSM.ContentAcquire.Outcomes.v1`、直近 8 件）、依頼の file（`UserSettings/OSMContentAcquireRequest.json` と処理中の名前 `OSMContentAcquireRequest.processing.json`）、reload の保留（取得の操作の寿命）。`SceneState` には触れない。

## 4. 実装計画

- 変更対象: §3 の file。
- 順序:
  1. 基盤: `Invoke-ScenarioCommand` の拒否と offline test、README の 2 行。
  2. `ContentAcquireLauncher`: `trigger`・`operationId`、id ごとの結果の保存、`RunningOperationId`、`TryGetOutcome`、reload の保留と解放（結果の保存の後）、単体 test。
  3. `PlayEntryRecord`: 状態 `Acquiring`、取得の欄、渡された計画と結果の保存、単体 test。閉じる判断は置かない。
  4. `PlayEntryDecision` の止まる計画 3 つ（取得の結果つきの `NoVerifiedCandidate`、状態・設定が変わった、結果が見えない）と、reload の後に閉じる計画を返す関数、`PlayEntryTransaction` の相 `Acquiring` と port、単体 test（新しい file）。
  5. `PlayEntryInterceptor` の配線と初期化の閉じ、`PlayEntryWindow`。
  6. `ContentAcquireRequests` と単体 test、公開入口の script と offline test。
  7. driver `tools/s43c-acquire-triggers.ps1`、走査の列と `-DryRun` の test。
- Phase B から Phase A へ差し戻す条件:
  - reload の保留（D-5）が compile か `RequestScriptReload` の reload に効かないと分かった時（E-C6 を含む）。
  - Framework（`unity/Assets/OneStarMaker/`）、asmdef、新しい公開 API の変更が要る時。
  - 判定表の行（`PlayEntryDecision.Decide`）を変える必要が出た時。
  - S4-3b の merge の後の `ContentAcquireLauncher` が、§2.9 の member の一覧の外を変えないと本書の口を足せない時、または `RunAndStore` の終わりを main thread に回せない時。
  - §3 に無い file・状態・所有者が要る時。
- 対象外を維持する方法: `PlayEntryCandidates.cs`・`ContentBaseSelection.cs`・`ContentOriginSettings.cs`・`PlayerOverlay*.cs`・Framework に差分が無いことを AC12・AC15 の機械検査で見る。pin を渡さない（`ContentAcquisitionRequest` を入口と依頼が作らない）。

## 5. テストとレビュー計画

- 単体テスト:
  - `PlayEntryAcquisitionTransactionTests`: AC1（3 経路）、AC2、AC3（10 の終わり方の表）、AC4（同じ対象・宣言が違う・cache root が違う）、AC4b（結果が見えない、窓のボタンの無効）、AC5、AC9 の閉じる関数、AC6（前の行の全てで始めず待たない、D-3 の ①〜⑦ の各段に 1 つと重なりの 4 つ。具体は AC6 の単体の例）、AC7（tick の番号）。
  - `ContentAcquireLauncherTests`: AC8 の保留の取得と解放（成功・失敗・例外・取消・拒否）、`trigger`、`RunningOperationId`・`TryGetOutcome`（後の操作が結果を書いた後でも前の id を読める、9 件目で最古が押し出される）。
  - `PlayEntryRecordTests`: 取得の欄、閉じた結果の保存と読み（閉じる判断の単体は `PlayEntryAcquisitionTransactionTests` に置く）。
  - `ContentAcquireRequestsTests`: AC10 の規則（無い、idle・idle でない各条件、rename して始める、`Start` が操作を返さない → 元の名前へ戻す（元の名前に新しい依頼がある時は処理中を消す）、受理 → 結果 `Rejected`・`Failed` → 処理中を消して Warning・次の poll で始めない、処理中に書かれた新しい依頼が次に処理される、起動と reload の後の処理中の file の戻し、形が読めない、版の違い、poll の間隔、初期化の reload の行）。
  - `tools/content-acquire-request.tests.ps1`: 書く場所、別名からの置き換え、project でない path の拒否、欄。
  - 基盤: `Scenario.Tests.ps1` に AC13 の拒否、`ScenarioDriver.Tests.ps1` に本書の driver の走査と `-DryRun` の case の順。
- 差し戻し中の起点 `-Filter`: `SampleGame.Tests.Editor.Build.(PlayEntryAcquisitionTransactionTests|PlayEntryTransactionTests|PlayEntryLocalEditsTransactionTests|PlayEntryDecisionTests|PlayEntryRecordTests|ContentAcquireLauncherTests|ContentAcquireRequestsTests|ContentBaseSelectionTests|PlayEntryCandidatesTests)`。基盤と script の offline test（pwsh）。
- 判定必須テスト（GO 候補 head）: 上の filter の全て、基盤と script の offline test、E 系列（下表）、全 EditMode 回帰（AC14）。
- 全 EditMode 回帰の適用除外: なし。
- 統合・Unity テスト: E 系列（実 Editor）。PlayMode テストは足さない（入口は batch と `InitTestScene` の Play を素通りするので、`run-tests.ps1` の Play では入口の判定を通らない）。
- 操作・実行時・目視条件の検証経路: 担当は Phase C の実行担当（判定 C の判断担当が実行できない時は、判定 C 用の実行担当の session）。環境はこの PC 1 台、検証用の checkout X と Y（別の `Library`）、手元の directory の取得元だけ（network なし）。driver `pwsh tools/s43c-acquire-triggers.ps1 -RunId <id> -Commit <implementation head>`（`-XRoot`・`-YRoot` は省けば基盤が用意）。各 case は Y の窓のある Editor を起動し、入口の設定（RunPurpose `spring-full`、経路）を S4-3a の driver と同じく製品の setter の reflection で置き、空の Scene を開いてから操作する。cache root は case ごとの外部 root（`Get-ScenarioDirectory`）を Delivery の設定（`Set-ScenarioFile`）で渡し、取得元の root は `OSMContentOrigin.json`（`Set-ScenarioFile`）で X の `artifacts/bs2b/transport` を指す。Play は `eval` の `EditorApplication.EnterPlaymode()`（Play ボタンと同じ `ExitingEditMode` を通る）で押し、移行の間は `-QuietMs` で `eval` を送らない。保存する証拠は各 case の record の JSON（`SessionState` の `OSM.PlayEntry.Record.v1` を読む `eval`）、取得の結果の JSON（`LastResultJson` と `OSM.ContentAcquire.Outcomes.v1`）、cache の一覧、依頼の file の有無、Editor の log（基盤が保存）、Title の load の記録。Title の load の記録は S4-3a の driver と同じ経路で読む: Play の中で `eval` から App の initializer の instance と `_sceneDirector`（private）に reflection で届き、`SceneDirector.GetContentLoadRecord("Title")` の revision・digest・`SourceKind`・provider・受け入れ根拠を読む（18 章「観測の注意」`:528`、`tools/s43a-local-origin.ps1` の `Read-LoadRecord`。A3 で V-3 を採用）。

| case | checkout | 初期状態 → 操作 | 観測と合否 |
|---|---|---|---|
| S0 | Y | 事実の採取（HEAD、設定の file） | 記録だけ |
| P1 | X | batch の publish（`SampleGameContentBatch.BuildAndPublish`、`-osmPurpose spring-full`。S4-3a の P1 と同じ） | head の file と `transport.json` の SHA-256 を保存（期待値の出所） |
| E-C1 | Y | 空の cache、取得元 X、経路 Built → Play | record が `EnteredPlay`、取得の欄が `PlayEntry`・`Acquired`・P1 の revision と digest、Title の load の記録が P1 の revision・digest・`ContentDirectory`/`VerifiedDigest`、入口の計画の公開 1 回（AC1） |
| E-C2 | Y | 空の cache、取得元の root が無い directory → Play | record が `Blocked`・rule `NoVerifiedCandidate`・回復 `VerifyPlayBuild, SwitchToSource`・理由に番号と `NotFound`、`isPlaying` が偽、cache に `installed/` の revision が無い、1 回の ledger が無い（AC3） |
| E-C3 | Y | 空の cache、取得元 X → 1 つの送る `eval` で `ContentAcquireLauncher.Start()` と `EnterPlaymode()` を続けて呼ぶ | record の取得の欄が「合流した番号（きっかけ `Manual`）」、`EnteredPlay`、Title の記録が P1、「cache を読めない」の理由が無い（AC4）。合流の欄が無ければ未観測（合格にしない） |
| E-C4 | Y | 空の cache、取得元 X、Editor は idle → `Invoke-ScenarioCommand` で Y の `pwsh tools/content-acquire-request.ps1` → 取得の結果が `Request`・`Acquired` になるまで読む → Play | 依頼の file が元の名前・処理中の名前とも無い（AC10）、取得の結果が `Request`・`Acquired`・P1、続く Play の record の取得の欄が空で `EnteredPlay`・Title が P1（AC10、AC11 の非退行の側） |
| E-C5 | Y | 空の cache、取得元 X、Editor を起動しない → script → 2 つの名前の file の有無を保存 → Editor を起動 → 取得の結果を読む → Editor を止める | AC10 の実機の条件（起動の前に元の名前がある・処理中の名前が無い、起動の後の取得の結果が `Request`・番号 1・`Acquired`、両方の file が無い）（基盤の Editor の再起動の初回の実使用） |
| E-C6 | Y | 空の cache、取得元 X → 1 つの送る `eval` で印（AC8 の置き場所）を置き、`Start()` と `EditorUtility.RequestScriptReload()` を呼ぶ → `IsRunning` が真の間に読む `eval` で印を 1 回以上読む → reload の後の読む `eval` で cache と選んだ base の記録を読む | AC8 の (a)〜(c)（基盤の reload をまたぐ読み直しの初回の実使用） |
| E-C7 | Y | 空の cache、取得元 X → Play → record が `Acquiring` になるまで読む → 1 つの送る `eval` で `IsRunning` と transaction の相を読んでから `RequestScriptReload()` を呼び、読んだ値を返す | AC9 の実機の条件（通った枝を記録に残す） |
| E-C8 | Y | E-C1 の cache（P1 が install 済み）→ Play | record の取得の欄が空、log の Play の区間に `[ContentAcquire] … start` が無い、`EnteredPlay`（AC11） |
| Cleanup | なし | 外部 root を消し、管理する file を戻す | 記録だけ（外部 command を走らせない） |

  - 実機の観測が取れなかった項目は理由つきで record に残し、合格に数えない。driver は合否を判定しない。
- 未知の操作経路の疎通結果と、必要な検証支援・確認地点: (1) Editor を閉じた状態からの再起動（E-C5）と、読む `eval` の reload をまたぐ読み直し（E-C6・E-C7）は、基盤の (b) の拡張点で実機では未確認。**未確認。初回確認は Phase C**（理由: Unity の起動を要する。担当: 判定 C の実行担当。確認地点: E-C5・E-C6 の最初の run。不成立の時: 基盤の不備なら本書の Phase B の範囲で基盤を直して offline test を付け、§9.1 を直す。製品の不成立なら §4 の差し戻し）。(2) `LockReloadAssemblies` が 6000.6.9f1 の compile と `RequestScriptReload` の reload を保留するか: **未確認。初回確認は Phase C**（担当と地点は E-C6。不成立なら D-5 の前提の反証として Phase A へ戻す）。(3) 送る `eval` の中で `Start()` の後に `EnterPlaymode()`・`RequestScriptReload()` を続けた時に、取得が同じ `eval` の中で終わってしまわないか（空の cache の revision の全体の copy は非同期の読み書きを伴う）: E-C3・E-C6 の record と log で分かり、終わってしまった時は未観測として扱う。
- 人間の判断が必要な条件: なし。
- 高コスト証拠: なし（Player の build、実 R2、人の観察を使わない。E 系列は判定 C の通常の実行）。
- 判定 C の照合 script の方式: **判定 C の offline 実行**。判定 C の担当が、保存された原記録（record の JSON、取得の結果の JSON、cache の一覧、Editor の log、依頼の file の有無（元の名前と処理中の名前の 2 つ））の複製に対して自分の環境で照合する（資格情報・network を使わない）。期待値の導出規則: revision と digest は P1 の head の file の `revision` と `manifestSha256` から、`transport.json` の SHA-256 と一致することを確かめてから使う。E-C6・E-C7 の合否と未観測の読み方は AC8・AC9 に従う（log の順は行番号の大小で決める）。回復の値は `PlayEntryDecisionTests.cs:338` の値。期待値 file は作らない。
- 機械検査: `pwsh tools/docs-audit.ps1`、`pwsh tools/contract-audit.ps1`、AC12 の `git grep`、AC15 の `git diff --name-only <base> <head>` と §3 の照合、`unity/Assets/OneStarMaker/` の `git diff --stat` が空。
- program §9.1 の利用者表の自分の行の確かめ直し: 構成を「2 つの worktree、X の batch の publish、Y の窓のある Editor の Play を押した時の取得、compile と domain reload をまたぐ取得、hook の公開入口（Editor が開いている時と閉じている時）」に、基盤に要る操作に batch の起動・設定 file の書き込み・Play 中の読み・静かな待ちと「checkout を使わない case の外部 command の拒否（本書が足す）」を、利用者が持つ物を「case の列、Play を押した時の取得と hook の case、照合する値」に直した（A1、2026-11-28）。
- A0/A1 主担当・モデル・ベンダー: Claude Code の subagent（Anthropic、Claude Opus 5.5）。行の境界と制約の決定・A3 の統合の確認は進行役の session（Anthropic、Claude Fable 5.2）。
- C' 用に予約した担当・モデル・ベンダー: Anthropic と OpenAI 以外の系列（候補は xAI の Grok。Google の系列は使えない）。
- 独立性の強化条件を満たせない場合の理由: 未定（A2 は OpenAI、主担当は Anthropic。C' は上の予約で強化条件を満たす見込み）。

### 5.1 A2 の独立レビューと A3 の採否

- A2 独立レビューごとの観点・担当・モデル・ベンダー、入力版（3 件とも新しい session で、互いの指摘を見せていない。2026-11-28）:
  - 目的レビュー（P）: OpenAI の Codex CLI、`gpt-5.6-luna`、effort `medium`、空の作業 directory。入力は §1 の目的と利用者の 2 欄の原文だけ（sha256 `11175a4b2f2066c243cc692a385347331fb68dc717a3f257e1ccf91692274474`）。
  - アーキテクチャゲート（G）: OpenAI の Codex CLI、`gpt-6-astra`、effort `high`（risk `high`）。固定 base `3b79733b5c43ac0a9ef71393d6df831b5c1fe415` の clean な detached checkout と、A1 の本書の copy（sha256 `dcc8d18b6caee6b2b0ccc34f3de3bbb94b7f95a1667976c235a9a7a13660bc32`）。
  - 不変条件・受け入れ条件・検証経路（V）: OpenAI の Codex CLI、`gpt-5.6-luna`、effort `medium`。入力は G と同じ。
- A3 統合担当・モデル・採否: 統合は A1 と同じ担当（Claude Code の subagent、Anthropic、Claude Opus 5.5）。確認は進行役の session。

| 指摘 | 要旨 | 採否 | 理由と反映 |
|---|---|---|---|
| G-1（阻害） | 待っている操作の結果の保持の所有者と寿命が無い（直近 1 件だと後の操作が上書きする） | 採用 | D-2 に id と `SessionState` の直近 8 件、`OutcomeUnavailable` の扱いを足した。AC4b、§3、§2.9 の member |
| G-2 | 合流の「同じ対象」に cache root が無い | 採用 | D-1 と AC4 に contentSet と正規化した cache root の比較を足した。値は launcher の結果で渡す |
| G-3 | reload の後に閉じる判断が record（保存）に混ざり、Unity 無しの境界が無い | 採用 | D-5 と §3 で、閉じる判断を `PlayEntryDecision` の純粋な関数に置き、record は保存だけにした |
| G-4 | 責務マップの依存の書き方、`Scenario.Tests.ps1`（521 行）の警報、namespace の理由 | 採用 | §3 を直した |
| V-1（阻害） | AC14 の「failed 0」と既知の受容が両立しない | 採用（読み方の固定） | AC14 に、3 つの文字列を全て含む失敗だけの run を走らせ直して読む規則を書いた（S3-4b の owner の決定と同じ読み）。process の終了の確認は Harness README の停止規則のまま |
| V-2 | 取得の成功 → reload → 初期化の順で record から結果が消える | 採用 | D-5 と AC9 に、id の結果を写してから閉じることを足した |
| V-3 | Title の load の記録の取り方が無い | 採用 | §5 に S4-3a の driver と同じ `GetContentLoadRecord` の経路を書いた |
| V-4 | 結果が取れない時の判定が無い | 採用 | G-1 と同じく `OutcomeUnavailable` で `Blocked` |
| V（N7 の注記） | 依頼の置き換えの中断、`requestId` の再利用、reload と削除の境界 | 一部採用 | AC10 に、毎回新しい GUID と reload の後の再処理を書いた。置き換えは別名からの置き換えで中断しても半端な file を残さない（既に AC10 にある） |
| P-1 | 保証すべき物（Play の入口から起動、取得元に依らない 1 つの取得、成功なら取得した base で Play、失敗なら理由で停止、明示設定、診断、transaction の性質、3 経路、hook と手の checkout） | 初稿に既にある | N1〜N7・S1〜S6・AC1 で持っている。新しい保証は無い |
| P-2 | 作らない物: 利用者が手で取得を開始・選択・再実行する操作 | 一部不採用 | 新しい手の操作は作っていない。U5 の script は hook と同じ公開入口で、窓のボタンは S4-3a の既存の操作。hook を使わない人が新しい head を取る手段として残す（目的の「VCS の種類を問わない」） |
| P-3 | 作らない物: crash の後の ledger を手で掃除する運用 | 初稿に既にある | ledger は process の環境と `SessionState` にあり process と共に消える（既存）。本書は ledger を待ちの後にだけ置く（AC7） |

  目的・利用者の 2 欄の文言を問う指摘は無く、2 欄は変えていない（目的レビューのやり直しは無い）。A3 の変更は G・V の観点の指摘への対応で、受け入れ条件の追加（AC4b）と読み方の固定（AC14）を含むので、G と V の再レビューの要否は owner が凍結の時に決める（本書の案: 外部計画レビューで足りる）。

**外部計画レビュー（1 件目、2026-11-29）:**

- 担当: Anthropic の Claude Opus 5.5 の新しい session（起草と同じ model の別 session で、独立性制約あり。OpenAI の Codex CLI が利用上限で実行できなかったため）。入力版: Draft PR #223 の統合案の commit `30126610`、base `3b79733b` の checkout、他の 3 行（S4-3b・S4-3d・S4-4a）の「他の行との境界と前提」の節。
- 採否: 11 件中 11 件を採用（阻害 1、要修正 5、提案 5）。

| 指摘 | 要旨 | 採否 | 反映 |
|---|---|---|---|
| X-1（阻害） | 取得の後の判定が候補の後の拒否の行（`BuiltWithReusableScenes` 等）になると、「状態が変わった」で理由と回復の値 `EmptyScene` を潰す。AC6 がそれを合格の形にしている | 採用 | D-3 と AC6: その計画の rule・理由・回復の値をそのまま使い、取得の結果を 1 行足す。「状態が変わった」は、取得の後に初めて前の行に当たった時と compile 中に限る。前判定で取得を省くことはしない（判定表を変えないため）と D-3 に書いた |
| X-2 | 開始の後の `Rejected`（S4-3d の pin の読みの失敗）で依頼の処理が毎秒の再試行になる | 採用 | D-6 と AC10: 消すかは `Start` が id を返したかで決める。§2.9 の S4-3d の項 |
| X-3 | A3 の後に §4・§5 の member と責務が §3・§2.9 と食い違う | 採用 | §4 の 2〜4、§5 の `PlayEntryRecordTests` を直した |
| X-4 | E-C7 は、reload が待ちに重ならなくても合格しうる | 採用 | AC9 と E-C7: reload を送る `eval` が `IsRunning` と相を返し、重ならなければ未観測 |
| X-5 | E-C6 は保留が効かなくても順が合いうる。reload の行の定義が無い | 採用 | AC8・E-C6・照合の規則: `IsRunning` が真の間の読みで static の印を見る。reload の行を `[ContentAcquire] domain initialized` に決めた |
| X-6 | O-2 の行き先（S4-3d-2）に受け取る側の記載が無い | 採用 | O-2 に、S4-3d の O-1 と一緒に裁定し、受け取る側の記載を #222 の修正で S4-3d-2 の行に足すことを書いた |
| X-7（提案） | 「対象が同じ」の比較に pin が無い。自分の取得の後に cache root が変わった時の理由が合わない | 採用 | §2.9 に「pin の比較は S4-3d」、D-3・AC6 に「設定が変わった」の止まり方 |
| X-8（提案） | 保留の解放と結果の保存の順が AC8 に無い | 採用 | AC8: 結果の保存の後、`await` を挟まずに解放する |
| X-9（提案） | reload をまたぐ `eval` の初回の実使用を S4-4c と取り合う | 採用 | §2.9 の S4-V の項と Phase B の順 |
| X-10（提案） | 依頼の file を比べて消す間の競合 | 採用 | D-6・AC10: 処理中の名前へ rename して取る。`requestId` の比較をやめた |
| X-11（提案） | 合流の条件の書き方が D-1 と AC4 で違う。AC6 に「待たない」が無い | 採用 | AC4 の冒頭と AC6 |

- 再レビューの要否: 変えたのは止まり方（D-3・AC6）、依頼の消し方（D-6・AC10）、実機の case の未観測の条件（AC8・AC9・E-C6・E-C7）で、どれも A2 の V の観点（不変条件・受け入れ条件・検証経路）に当たる。G の観点（責務・依存・寿命）は、新しい file・状態・公開面を足していない（処理中の file の名前と log の 1 行だけ）ので要らないと読む。V の観点の再レビューは外部計画レビューの 2 巡目で兼ねた（下。決定は §2.10 の決定済みの項目）。目的・利用者の 2 欄は変えていない。

**外部計画レビュー（2 巡目、2026-11-29）:**

- 担当: Anthropic の Claude Opus 5.5 の新しい session（独立性制約あり。理由は 1 件目と同じ）。入力版: 1 件目の修正差分（commit `30126610..11f2ed45`）と修正後の本書、S4-3b・S4-3d の「他の行との境界と前提」の節。範囲は修正差分。
- 採否: 8 件中 8 件を採用（要修正 7、提案 1）。同じ規則を 2 か所に書かないよう、取得の後の順は D-3、E-C6 の読み方は AC8、E-C7 の読み方は AC9 にだけ書き、AC6・§5 の表・照合の規則はそこを指す形にした。

| 指摘 | 要旨 | 採否 | 反映 |
|---|---|---|---|
| Y-1 | D-3・AC6 の取得の後の分け方に評価の順が無く、素通りの行と `ConflictingState` の理由が漏れる | 採用 | D-3 を ①〜⑥ の順にした（前の全ての行、`ConflictReason` を残す、介入は対象の違いに依らず Play）。AC6 は D-3 を指し、重なりの 2 例を足した |
| Y-2 | E-C6 で保留が効かなかった run が「未観測」に落ちる | 採用 | AC8 に優先 (a) 不合格（NO-GO）→ (b) 合格 → (c) 未観測を書いた。end の前か end の無いまま reload の行があれば、印の読みに依らず不合格 |
| Y-3 | static の印の置き場所が無い | 採用 | AC8: `AppDomain.CurrentDomain.SetData`／`GetData`。reload で消えない置き場を不合格の置き方として書いた |
| Y-4 | E-C4・E-C5 は処理中の file が残っても合格する | 採用 | AC10 の実機: 2 つの名前で記録し、両方が無いことを「消えた」とした。照合の原記録も 2 つ |
| Y-5 | X-2・X-10・X-1 の反映が §3・§5 に届いていない | 採用 | §3 の `PlayEntryDecision`・`ContentAcquireRequests` の行、§5 の `ContentAcquireRequestsTests` を直した |
| Y-6 | pin の比較に S4-3d 側の受け手が無い | 採用 | D-1: 比較は launcher の `TargetKey` の 1 つの関数。§2.9: pin を key に足すのは S4-3d が launcher の中で行い、S4-3d の §2.8 にも 1 行を求める |
| Y-7 | E-C7 の合格に取得の欄が無い | 採用 | AC9: `Blocked` の枝で取得の欄を必須にし、通った枝を記録する |
| Y-8（提案） | `Start` の返り値の呼び方が番号と id で揺れる | 採用 | §2.9 と D-6・AC10: 操作（番号と id）が返ったかで決める。「走っている」の例は S4-3b の merge の前に限った |

- 再レビューの要否: 2 巡目の修正は受け入れ条件の読み方の固定と節の間の揃えで、新しい file・状態・公開面は launcher の key の関数だけである。A2 の G・V の再レビューは行わない（§2.10 の決定済みの項目）。

**外部計画レビュー（3 巡目。最終の確かめ、2026-11-29）:**

- 担当: Anthropic の Claude Opus 5.5 の新しい session（独立性制約あり。理由は 1 件目と同じ）。入力版: 2 巡目の修正差分（commit `11f2ed45..5127175e`）と、差分が触れた節。結論は「指摘の解消の後に凍結」（要修正 4、提案 2）。
- 採否: 6 件中 6 件を採用（提案の 2 件も 1〜2 行で直せたので採った）。

| 指摘 | 要旨 | 採否 | 反映 |
|---|---|---|---|
| Z-1 | D-3 の順に「合流した取得の key が違えば自分の取得を始める」段が無く、AC4 と食い違う | 採用 | D-3 に ④ を足して ①〜⑦ にした。AC6 の重なりの例に足した |
| Z-2 | 待ちの間に別の Play に入って出ると、D-3 の順では ③ で Play に入りうる | 採用 | D-3 の ①: 待ちの間に Play・移行に入ったことを transaction が tick ごとに記録して止める。AC6 の例 |
| Z-3 | §5 の `PlayEntryAcquisitionTransactionTests` の AC6 の項が古い | 採用 | §5 は AC6 の単体の例を指す形にした |
| Z-4 | AC8 の (a)〜(c) に当たらない run が残る。§2.6 の NO-GO の行が (a) の後半を持たない | 採用 | AC8 に (d)（どれにも当たらない run は不合格、印の不一致は NO-GO）を足した。§2.6 は AC8 を指す |
| Z-5（提案） | 対象が違って候補の後の拒否に当たると、rule と回復の値が落ちる | 採用 | 「設定が変わった」（⑤）を再判定が `NoVerifiedCandidate` の時だけに限り、⑦ は対象の違いに依らずその計画のままにした |
| Z-6（提案） | `TargetKey` の入力が決まっておらず、AC4 が key の中身を別に書く | 採用 | D-1 に入力（入口の facts だけ、pin は launcher が足す）を書いた。AC4 は「対象の key（D-1）」を指す |

- この反映の後の確かめは未実施（3 巡目が最後の巡）。

## 6. Phase B 実装結果

- 実装:
- HANDOFF との差:
- 未実行:
- implementation head commit:
- Phase B 担当・モデル・ベンダー:

### 動作確認

- 対象 head:
- 条件ごとの実行担当・環境・実行したコマンド:
- 生の観測（出力、事前・事後の観測。合否は書かない）と保存先・状態:
- 検証経路の期待と違う観測と、B への差し戻し:
- `未実施` の条件と理由・担当:

## 7. Phase C

- 種別:
- 使用したevidence bundle の取得案内・状態:
- 構造適合:
- 現在の問いを阻害する findings:
- 後続スライスへ移送する findings:
- 実行したテストコマンドと `-Filter`、対象を選んだ理由:
- テスト結果:
- 判定必須のうち未実行:
- 重い検証を発見段階で限定実行した場合の理由と範囲:
- 未確認事項:
- 担当・モデル:

## 8. Phase C'

- 担当方式:
- 種別と巡:
- 受け取った決定記録の版:
- 使用したblind audit bundle の取得案内・状態:
- 確認範囲・方法:
- 判定:
- 現在の問いを阻害する findings:
- 後続スライスへ移送する findings:
- 残存リスク:
- 監査できなかった範囲:
- 独立性:
- 発見 C / 判定 C 結論の事前閲覧・設計実装への関与:
- 担当・モデル:

## 9. Phase D

- C / C' の突合:
- マージ判断:
- 必要なEvidenceの保存・取得・必須内容の閲覧確認:
- 取得案内の引渡し確認:
- harvest:
- 削除確認:
- 通常のtask終了・後始末の状態と未完了事項:
