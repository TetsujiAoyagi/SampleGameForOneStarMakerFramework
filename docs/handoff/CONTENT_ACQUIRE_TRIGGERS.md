# 取得を始めるきっかけ — S4-3c

## 0. メタデータ

このtracked文書の全Phase欄では、各成果物の取得案内を渡す既存の引渡し先・担当と状態（未生成／未保存／ローカル固定済み（未昇格）／引渡し未完了／確認済み）を、公開可能な範囲で記録する。取得に使うreference・期待packageSha256の実値、ローカルpath、内部catalog/receiptはこの文書へ転記しない。空欄を保存済み・引渡し済みと扱わない。

- type: `slice`（[program](PLAY_CONTENT_RESOLUTION_PROGRAM.md) §8 の S4-3c）
- status: `A`（revision 1。差し戻しの B が E-C7 で止まり、owner が 2026-12-01 に案 (1) の A 再開を選んだ。§6「差し戻しの B（巡 1）」。revision 1 が変えるのは D-3 の ①、D-10（新設）、N1 の経路、N6 の例外、AC6・AC6b（新設）・AC6c（新設）・AC9、§2.8 の 1 行、§3〜§5 の該当の行だけで、他は revision 0 の凍結のまま）
- branch: `claude/content-acquire-triggers`（PR の base は `develop`）
- implementation base commit: `4ab02489972df1e16820c3ccb73e671cca96096e`（`develop`、2026-12-01。revision 1 の A の頭で merge した。revision 0 の base は `f0bad7c0`。§1 の「実測の方法」）
- implementation head commit: 未固定
- A3 凍結記録: owner（root）、2026-11-30、revision 0（凍結版はこの記録を含む commit。凍結した内容は commit `e23bc27c3e6d254d3171f7e5468760854204198c` の本書に、§0 の凍結の記録と票、§1・§2.10・§2.12 の承認の記録を足した物）。根拠: owner の chat の指示（外部計画レビュー 6 巡目の確認と反映の後に凍結する。§2.10 の O-1〜O-4 はレビューの推奨のとおり）
- risk: `high`（program の行は `normal`。Play の transaction に非同期の段を足し、取得の task と Play の入口と hook の依頼が同時に走る順と、domain reload をまたぐ寿命を決める。高リスクの例の「並行処理」「所有者・寿命」に当たる。Framework の公開 API・asmdef・`Scripts/Runtime/` は変えない）
- owner: root（依頼者）
- created: 2026-11-28
- expires: 2026-12-31、または Phase D で harvest・削除した時点
- harvest to: [18 章](../../unity/Assets/Docs/Architecture/18-asset-description.md)「宣言からの Play 経路」（Play を押した時の取得、取得の依頼、record の取得の欄、待ちの後に script の reload が未処理なら止まることと、その読みが Unity の非公開の口に依ること）、[Content Directory の実測](../unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md)「登録の寿命」（§6 のスパイクの SP-D と E-C7 の crash の観測）、[13 章](../../unity/Assets/Docs/Architecture/13-resource-system.md)「まだ保証しないこと」（compile の扱いの行）、[Harness README](../../tools/Harness/README.md)「実機の検証の scenario」、repo の README の「試す」、[program](PLAY_CONTENT_RESOLUTION_PROGRAM.md) §4.2 の表と §8 の行と後続へ送る入力
- Phase A snapshot の取得案内・状態: 該当なし（機械向けの期待値・照合 script は無い。§5。レビューの入力は本書と base の code だけ）
- Phase B result snapshot の取得案内・状態: 未生成
- evidence bundle の取得案内・状態: 未生成
- C' blind bundle の取得案内・状態: 未生成
- 引継ぎ票:
  - 次の Phase・役割: Phase B（revision 1 の実装。差し戻しの巡 1 の続き）。**§0 に revision 1 の凍結の記録が無い間は始めない。**
  - 次の作業: §4「revision 1 の実装」の順のとおり、D-10 の port と実物、止まる計画の理由、単体 test（AC6 の ① の例、AC6b）、driver の E-C7 の読み（AC9）を実装する。実装の後に票を動作確認へ向ける。動作確認は driver の `Invoke-Play` を使う全ての case（E-C1・E-C2・E-C3・E-C4・E-C7・E-C8）を走らせ直す（E-C5 は revision 0 の動作確認の観測のまま。E-C6・E-C6b は判定 C）。
  - 読む範囲: §0〜§5（§5.1 は「revision 1」の段だけ）と、§6 の「差し戻しの B（巡 1）」「スパイク（revision 1 の A の入力）」。§6 の他の段は revision 0 の実装の経緯。
  - 引き継ぐ commit: この票を含む commit（SHA は PR の状態ブロックと起動指示で渡す）。
  - 必要な権限: 窓のある Editor の起動（driver）、Unity の batch（P1 の publish）、pwsh の test。
  - 停止規則: §2.6、§4 の差し戻しの条件と owner の判断へ戻す条件。Unity の終了 stall は Harness README の停止規則。
  - 引き渡さないもの: 目的・利用者を変えて目的レビューをやり直す時は、2 欄の原文だけを渡す。
  - owner の決定（2026-12-01、chat）: 「Reopen Phase A (1)」。§6 の案 (1) を選んだ。同日、スパイク（§6）の結果を見て「Phase A に進む」。Play に入った直後の reload で Content Directory の解除が crash することの行き先は §2.10 の O-5、読めない版の扱いは O-6。同日、O-5・O-6 を推奨案のとおり承認し、凍結はまだ行わないと指示した（revision 1 は未凍結）。
- 無人の進行（owner、2026-11-30。owner は寝ていて答えられない）:
  - 進行役が、動作確認 → 発見 C → 判定 C → C' を順に起こして取りまとめ、監視する。各担当の出口で記録 commit（HANDOFF だけか、票の欄が規則どおりか）を確かめ、PR の状態ブロックの行を置き換えて作業 branch へ通常の push をする（force push、`develop`・`main` への push はしない）。判定 C と C' の起動の直前に PR の timeline の新着を見る。
  - 担当は CLI で background に起こす（`claude -p --model opus --permission-mode auto`）。確認待ちのカードを残さない。各担当の prompt は「本書の §0 引継ぎ票に従って <役割> を行う（引き継ぐ commit は <SHA>）」の一文。担当は確認を求めず停止規則で止まり、他の担当を起こさない。Fable と Sonnet を担当にしない。判定 C は実行担当と判断担当を別の session にする。
  - C' は §5 の予約のとおり。Codex CLI は起動の前に最小のプローブで確かめる（`-m gpt-5.6-luna`、effort medium を必ず書く。astra・sol は使わない）。クレジット切れなどで使えなければ、Phase A・B・C に関与していない Claude の新しい session にし、`独立性制約あり` と §8 に書く。
  - 同じ account で他の作業も走っている。同時に動かす担当は 2 本まで。起こす前に利用枠を見て、5 時間枠の残りが 2 割を切ったら新しい担当を起こさず、状態ブロックに止めた所を書いて待つ。
  - Unity の長い run は担当が `Start-Process` で切り離し、10 分以内の前景の確かめを繰り返す。XML の完成の後に Unity が残れば Harness README の停止規則で止め、AC14 の受容として先へ進む（取り直さない）。
  - Artifact Storage（`tools/artifacts.ps1` の publish・fetch など）は owner の許可が要る。許可がこの欄に書かれていなければ、その操作の手前で止まり、状態ブロックに「Artifact Storage の許可待ち」と書く。
  - 進行役が止まる時: 停止規則に当たった、owner の判断が要る、差し戻しが B の修正を要する（B を自動では起こさない）。止まった所と次の一手を状態ブロックと本書 §0 に書いて終える。
  - 進行役の停止（2026-11-30）: 動作確認が E-C3・E-C7 を B へ差し戻した（§6「動作確認」）。B の修正が要るので、発見 C 以降を起こさずにここで止まった。次の一手: owner が Phase B の差し戻しの担当を起こす（上の引継ぎ票のとおり。引き継ぐ commit は本行を含む commit）。

### 実測の方法

- base の code と文書を、worktree（base と同じ tree）で読んだ。行数は `[IO.File]::ReadAllLines` の件数。Unity は起動していない。
- S4-3b の Phase A の案（branch `claude/lan-content-origin` の worktree の `docs/handoff/LAN_CONTENT_ORIGIN.md` §2.8。未凍結）を読み、§2.9 で依る所を書いた。
- 2026-11-30、`develop`（`f0bad7c0`。S4-3b・S4-4a・S4-4c の merge の後）を branch に merge し、S4-3b が変えた file（`ContentAcquireLauncher.cs`・`PlayEntryInterceptor.cs`・`PlayEntryWindow.cs`・`Scenario.psm1` と test）を読み直して、§1 の現況・§2.9・§3 の行数を直した。S4-3b が本書へ送った入力（program §8 の「S4-3b から移送した入力」の S4-3c の項）と、S4-4c の結論（program §5.3「登録の寿命の実測」）も読んだ。Unity は起動していない。
- 2026-12-01（revision 1）、`develop`（`4ab02489`）を branch に merge した。`f0bad7c0` の後の 26 commit は streaming の benchmark（`unity/Assets/OneStarMaker/Tests/Streaming/Benchmark/`、`docs/handoff/` の 2 本、`docs/README.md`）だけで、本書の §3 の file と重ならない（`git diff --name-only`）。§1 の現況の表は revision 0 の A1 の時点の物で、行数は直していない（revision 1 が触る file の今の行数は §3）。D-10 の前提は実機のスパイクで見た（§6「スパイク（revision 1 の A の入力）」。各 1 回の観測）。

## 1. 目的と対象外

- 目的: Editor で Play を押した時に使える検証済みの base が手元に無い時と、source を checkout で更新した時に、利用者が取得の操作を覚えていなくても、取得元の種類に依らない同じ 1 つの取得が始まり、Play は取得した base で始まるか、取得できない理由を示して止まるようにする。その間も、Play ボタンの入口の 3 条件（Play ボタンから起動できる、利用者の明示設定を壊さない、失敗と由来を診断できる）と、取り消し → 準備 → 再 Play の transaction の再入・二重 Play・crash の後の ledger の残りを防ぐ性質を、取得の待ちと script の compile をまたいでも保つ。
- 利用者: (a) 経路 Built・Built + open scenes・Built + local edits で Play する編集する開発者。(b) VCS の hook か手で source を checkout し、その後に Play する開発者（VCS の種類を問わない。hook を登録する人を含む）。
- 目的・利用者の記録: A0 と A1 は同じ文言（A1 で改めていない）。owner が 2026-11-30 に承認した（§2.10 の O-1）。
- 対象外（所有は §2.8）:
  - 取得の中身: 取得元の実装、照会・open・read の期限、進捗、遅い転送の間の取消と cache の lock の持ち方、同時の取得の合流の規則、取得を main thread の外で走らせること（S4-3b）。本書は `ContentAcquisition.AcquireAsync` を黒箱として呼ぶ。
  - どの (revision, digest) を対象にするか（S4-3d）。本書の取得は今のまま取得元の head の 1 件で、pin を渡さない。base があるのに head が新しい時に Play で取り直すことはしない。
  - known-good の昇格の呼び手、cache の掃除の入口、壊れた install を直す操作、印を書く前に失われた staging の残り（S4-3c-2。§2.7）。
  - 遊べる Player の入口（`PlayerOverlayLaunch`）が base の install を代わりに行うこと（S4-3d-2 へ移す案。S4-3d-2 は S4-3d の A1 が足した案の行。§2.10 の O-2）。
  - Play を始めてから残りを取る先読み（要求の時点の install が要る。S4-4b。§2.2）。
  - 要求の時点の install と登録、Player での取得（S4-4、U10）。VCS の adapter と SVN の実装、観測 UI と menu の整理（S5）。
  - G19 の段ごとの所要、Built の Play の繰り返しの再検証、streaming の cold load の測定（S4-3a の A1 が置いた「取得元が出来た後の調査記録」のまま）。
  - Framework の `Scripts/Runtime/` と `Scripts/Editor/`、asmdef。
- 現況（base `f0bad7c0`。S4-3b が変えた file の行は merge の後に読み直した）:

| 事実 | 場所 | 本書に効く点 |
|---|---|---|
| Play の transaction は `Idle`・`WaitingForTick`・`Entering` の 3 相で、tick の 1 回の同期の呼び出しの中で、再判定 → 未保存の asset の確認 → 複製 → 上書きの段 → ledger → 計画の公開 → `EnterPlaymode` を続けて行う。状態はメモリにだけあり、domain reload で消える | `PlayEntryTransaction.cs`（239 行。`:51-60`、`:117-170`） | 取得（非同期で長い）は今の tick に入らない。待つ相を足す |
| 再 Play が Play に至らずに idle へ戻った時は、複製を戻して観測を閉じる（`_awaitingPlay`）。program §8 の「S0-c から移送した入力」の S0-d の項（`Planned` のまま観測が閉じない）はこれで閉じている | `PlayEntryTransaction.cs:64-65,120-127` | 足す相も同じく、Play に至らない終わりで record を閉じる必要がある |
| 判定表で候補が無い時は行 `NoVerifiedCandidate`（拒否、回復 `VerifyPlayBuild | SwitchToSource`）。この行より前に、batch・PlayMode テスト・再入・directory と再利用しうる Scene・1 回の ledger・明示設定・競合・経路 Source・混成の経路が扱えない設定の行がある。回復の値は test が完全一致で見る | `PlayEntryDecision.cs`（360 行。`:192-261`、`:241-246`）、`SampleGame/Tests/Editor/Build/PlayEntryDecisionTests.cs:338,462` | 取得のきっかけを `NoVerifiedCandidate` に限れば、明示設定と ledger の行は今のまま先に当たる |
| 取得の操作が走っている間は、入口の候補の段は候補を検証せずに「Content acquisition is running; cancel it or wait …」の理由で候補 0 にする（S4-3b の D-8。取得は対象を決める間と manifest の先の読みの間は cache の lock を持たないので、lock の拒否に頼らない）。判定は `NoVerifiedCandidate` になる。走っていない時の候補の段は cache の `Inspect` を呼び、lock（`transaction.lock` を `FileShare.None` で開いた `FileStream`）が取れないと「The content cache cannot be read」の理由で候補 0 | `PlayEntryInterceptor.cs`（303 行。`:182-194`、`:256-258`）、`PlayEntryCandidates.cs`（209 行。`:50-60`）、`ContentCacheStore.cs:98-116,136` | 取得が走っている間に Play を押すと、今は「取得が走っている」で拒否される。本書の入口はこの時も `NoVerifiedCandidate` を見て取得の終わりを待つ（D-1） |
| 1 回の Play の ledger は、`EnteredEditMode` と、Play でも移行中でもない idle で戻る。`ApplyForOnePlay` は Play の間と移行中に投げる | `ContentDeliveryPlayBridge.cs`（234 行。`:74-79`、`:128-150`） | 取得の待ちの前に ledger を置くと、待ちの間の idle で戻る。ledger は取得が終わった後の tick で置く |
| 取得の操作 `ContentAcquireLauncher` は 1 つずつ走る。`Start()` は main thread で設定を 1 回読み、合流の key（`ContentAcquireKey`: RunPurpose、正規化した cache root、budget、手元の取得元の root、LAN の URL）を作り、走っている操作との関係を 1 つの純粋な関数 `Admit`（`Start`・`Join`・`Reject`）で決める。同じ key なら走っている操作の番号を返し（合流）、違えば新しい番号の `Rejected`。Play・移行・compile・import の間も新しい番号の `Rejected`、設定の読みが投げたら新しい番号の `Failed`。**どの場合も番号を返すので、返り値の番号だけでは始まった・合流した・拒否したを見分けられない。** 取得の本体は thread pool で走り、終わりの処理（直近の結果を置き、走っていない状態にする）は main thread の継続で動く。状態（走っている操作と key、直近の結果 1 件、番号、進捗）は static で domain reload で失われる。呼び手は窓のボタンと `eval` だけ | `ContentAcquireLauncher.cs`（476 行。`:110-143`、`:172-184`、`:219-279`、`:313-328`、`:459-462`）、`PlayEntryWindow.cs`（241 行。`:110-128`） | 窓以外のきっかけが無い。きっかけは始まり方を区別する結果を要る（D-1・D-6） |
| 検証 Play は install を await してから、直前の再検査 → bridge（ledger）→ `EnterPlaymode` に進む。install の待ちの間に domain reload が起きると操作ごと消え、bridge の前なので環境は変わらない | `VerifyPlayLauncher.cs`（510 行。`:84-153`） | 非同期の段の後に再検査して ledger を置く形の前例 |
| record は `SessionState` にあり、Play と domain reload をまたぎ、Editor の process と共に消える。状態は `Planned`・`EnteredPlay`・`Blocked`・`StartupFailed` | `PlayEntryRecord.cs`（445 行。`:12`、`:18`、`:153-162`） | reload で transaction が消えても、record で「取得の待ちの途中だった」ことが分かる |
| この project は Play に入る時の domain reload を切っている（`m_EnterPlayModeOptions: 1`）。script の compile では reload が起きる | `unity/ProjectSettings/EditorSettings.asset:29-30` | 取得の途中の compile で取得の task が失われうる |
| 取得の途中で task が失われた時、staging は次の install の `MakeRoom` が片付ける（印を書く前の staging は残る。U11 の (t)）。cache の `transaction.lock` の handle が reload の時に離れるかは測っていない。S4-4c は、登録の 2 つの lock（cache の lock とは別の file）が Play に入る時の reload と Play の中の compile の reload の後に排他で開けることを測った（1 層・Scene なしの範囲） | [13 章](../../unity/Assets/Docs/Architecture/13-resource-system.md)「まだ保証しないこと」（`:446`）、S4-3a の HANDOFF（Phase D で削除済み。program §8 の S4-3a の行）、program §5.3「登録の寿命の実測」 | handle が離れないと、以後の全ての取得と Play の候補が `Busy` になりうる。S4-4c の観測は cache の lock の保証にしない（D-5 の保留は task の喪失そのものを防ぐために要る） |
| `MarkKnownGood` と `Evict` の製品の呼び手は無い（test だけ）。`LockReloadAssemblies` と `RequestScriptReload` の呼び手も無い | `git grep` の結果（`ContentCacheStore.cs:157,181` の定義と test だけ） | 掃除と昇格は今どこからも呼ばれない（§2.7 で分ける） |
| 実機の検証の基盤: `Invoke-ScenarioCommand` は外部 command を走らせて記録する。checkout を使わない case で終了を確かめられない時は `quarantine`（`checkout` が null）の行を書いて止まるが、どの checkout にも使用中の記録を置かない。Editor の再起動（前の Editor の終了を確かめるまで次を通さない）、読む `eval` の reload をまたぐ読み直しは、README では offline test だけで示した拡張点のまま（S4-3b は `Start-ScenarioHelper` を実機で通した。program §8 の S4-4c の行は、S4-4c の実機の検証が (b) の reload をまたぐ読み直しで足りたと書くが、README の実機の行は直っていない） | `tools/Harness/Scenario.psm1`（879 行。`:426-428`、`:705-721`、`:801-879`）、[Harness README](../../tools/Harness/README.md)「scenario の書き方」（`:173-174`） | 本書が実の使い方を確かめる。program §8 の「S4-V から移送した入力」の S4-3c の項を決める |
| S4-3a の E 系列の driver は、X の batch の publish、Y の窓のある Editor、設定の file、Local の取得元の fixture の型を持つ。`Invoke-Acquire` は `Start` の応答を失うと 30 分の期限まで待つ（U11 の (v)） | `tools/s43a-local-origin.ps1`（507 行。`:207-227`） | 本書の driver は型を参考にし、(v) の待ち方を写さない |
| program §4.2 の表は、`Menu → Game` で次の content が無い時の予防を「Play 入口で RunPurpose 相当を先読み」、VCS の更新の時の予防を「checkout の hook で Content も取得。Editor 操作からも実行できる」とし、どちらも S4-3 の所有 | program §4.2（`:160-161`） | §2.2 で 2 つを目的から分ける |

- UC ごとの利用者の入力:

| UC | 利用者が選ぶ・入れるもの | 機械が決めるもの（誰がいつ） | 目的からの正当化 |
|---|---|---|---|
| U1 Play を押す（経路 Built 系統で、使える base が手元に無い） | Play の押下（実行時の操作）。RunPurpose と経路は今ある永続の選択 | 取得を始めること、取得元とその順、取る revision と digest（取得元の head）、取得の後の再判定と再 Play（入口。自動導出） | 目的の「取得の操作を覚えていなくても」「Play は取得した base で始まる」。押下以外の入力は無い |
| U2a 取得そのものをやめる | 窓の取得の Cancel（実行時の操作。今あるボタン） | 取得の操作の全体の取消（合流している全ての待ち手に効く）と、その後の再判定（他に検証済みの base があればそれで Play、無ければ止まる。D-4） | 取得が長い・要らない時に利用者が止められる。目的の「理由を示して止まる」 |
| U2b この Play だけをやめる（取得は続ける） | 窓の「Stop waiting for Play」（実行時の操作。入口が取得を待っている間だけ押せる） | この Play の待ちを捨てて `Blocked` にし、取得は続ける（D-4） | 取得は依頼（hook）や他の待ち手と共有しうるので、Play をやめたい利用者が取得まで消さずに済む。目的の「理由を示して止まる」 |
| U3 取得が走っている間に Play を押す | Play の押下 | 走っている取得の終わりを待ち、その結果で判定する（入口。自動導出） | 目的の「Play ボタンから起動できる」を取得の待ちの間も保つ。今の「cache を読めない」の拒否を利用者に見せない |
| U4 checkout の後に取得させる（hook） | hook の登録（開発時の宣言、1 回。VCS ごとの置き場に 1 行の呼び出しを書く） | 依頼の file を書くこと（公開入口の script）、Editor が依頼を拾って取得を始める時（Editor が idle の時。閉じていれば次の起動の後）、対象の RunPurpose（入口の今の選択）、取得元と head | 目的の「checkout で更新した時に…取得が始まる」。checkout のたびの入力は無い |
| U5 手で checkout した後に取得させる | 公開入口の script を実行するか、窓の「Acquire content」を押す（実行時の操作） | U4 と同じ | 目的の「VCS の種類を問わない」。hook を使わない人も同じ規則で取る |
| U6 結果と理由を読む | なし（窓・Console・record を読む） | record の取得の欄（きっかけ、操作の番号、状態、対象、取得元、digest の出所、Play が使う revision）、止まった理由 | 目的の「失敗と由来を診断できる」 |

自己点検: 目的の「取得の操作を覚えていなくても」に対して、U1・U3 の入力は押下だけ、U4 は hook の登録 1 回だけで、所在・digest・revision・RunPurpose は入れない。U5 の script の実行とボタンは、hook を使わない人の手段で、目的の「VCS の種類を問わない」から要る。script の引数は省略できる（既定は script と同じ checkout の `unity`）。U2b のボタンは、取得の取消（U2a）と Play の取消を分ける唯一の新しい操作で、取得を共有する他の待ち手（依頼）を巻き込まずに Play をやめるために要る（横断計画レビュー P1-2）。2 度目の Play の押下は重複の抑止だけで、取消の操作にしない（D-2）。

## 2. 意思決定と受け入れ境界

### 2.1 用語

- **取得の操作（既存）:** `ContentAcquireLauncher` の 1 回の取得（S4-3a）。中で `ContentAcquisition.AcquireAsync` を呼ぶ。番号は Editor の process の中で 1 ずつ増える。
- **きっかけ（本書が足す）:** 取得の操作を始める者。窓のボタン（既存、`Manual`）、Play の入口（`PlayEntry`）、取得の依頼（`Request`）の 3 つ。結果の欄 `trigger` に名前を残す。
- **Play を押した時の取得:** Play の入口が、判定が `NoVerifiedCandidate` になった Play を待たせて取得の操作を始め、終わった後に判定をやり直すこと。
- **合流（入口の側）:** Play を押した時に取得の操作が既に走っていれば、新しく始めずにその操作の終わりを待ってから判定すること。合流の key が同じなら S4-3b の `Start` の合流（`Join`）でその操作に乗り、違えば始めずにその操作の終わりを待つ（先行の待ち。D-1）。
- **始まり方（本書が足す）:** きっかけが使う internal の開始の結果の種類。`Started`（新しく始めた）、`Joined`（走っている操作に合流した）、`Deferred`（今は始められないが、Editor が idle に戻るか走っている操作が終われば始められる。Play・移行・compile・import の間、合流の key が違う操作が走っている）、`Refused`（同じ入力では何度呼んでも始まらない。設定の読みの失敗、S4-3d の読めない pin）。`Started` と `Joined` だけが操作（番号と id）を持つ。`Deferred` は、合流の key が違う操作が走っている時だけ、その操作の id（待つべき id）を持ち、Editor が忙しい時は空にする（理由の文字列で 2 つを分けない）。
- **取得の依頼:** checkout の hook か利用者が公開入口の script で書く file（`unity/UserSettings/OSMContentAcquireRequest.json`。git 管理外）。Editor が idle の時に拾い、取得の操作を 1 回始め、終わったら消す。
- **先読み:** Play を始めた後に要る content を、Play の始まりを待たせずに前もって取ること。

### 2.2 3 つのきっかけを目的から分ける

配布の単位が revision 全体のまま（program §4.2 の Stage I）の時、経路 Built 系統の Play は宣言の revision の全体が install 済みでないと始まらない（候補の検証が revision の全体を見る。`PlayEntryCandidates.cs:113-149`）。このため program §4.2 の 2 行は次のように分かれる。

| use case | 利用者が困ること | 本書の答え |
|---|---|---|
| Play を押したが base が無い（clone の直後、cache を消した後、宣言を変えた後） | Play に入れない | **Play を押した時の取得。** Play を待たせて取り、取れた base で入る。取れなければ理由を示して止まる |
| `Menu → Game` で次の content が手元に無い（§4.2 の 4 行目） | ゲーム中に止まる | revision 全体の配布では、Play に入れた時点で次の content も手元にあるので、この困りごとは起きない。「Play 入口で RunPurpose 相当を先読み」は、Play を押した時の取得と同じ操作になる（RunPurpose の revision の全体を Play の前に取る）。Play を始めた後に残りを取る本来の先読みは、Play の始まりより後に install する経路（要求の時点の install、S4-4）か部分の配布（Stage II、S2）が出来てから意味を持つので、S4-4b へ送る（§2.10 の O-3） |
| VCS から source を更新した（§4.2 の 5 行目） | 周辺の content が古い・無い | **取得の依頼。** checkout の時点で（Play を押す前に）取る。Play を待たせないのが目的で、依頼が処理中の時に押された Play は合流する |

Play を押した時の取得は「Play に入れない」時だけに始め、base があるのに取得元の head が新しい時には始めない。理由: (1) どの base を使うかは S4-3d の問いで、Play のたびに head を照会すると、その規則を本書が先に決めることになる。(2) Play のたびに取得元へ問い合わせると、LAN（S4-3b）の期限が全ての Play の待ちに乗る。(3) 新しい base を取る時点は source が変わった時（hook）で足りる。

### 2.3 設計の決定

- **D-1 Play を押した時の取得の始め方:** tick の最終の判定が `NoVerifiedCandidate` で、その Play でまだ取得を始めていなければ、入口は launcher の internal の `Start(trigger)`（きっかけ `PlayEntry`）を 1 回呼び、始まり方（§2.1）で分ける。`Started`・`Joined` → record を `Acquiring`（番号・id・きっかけ・始まり方）にし、transaction は相 `Acquiring` に入ってその id を待つ。`Deferred` で待つべき id がある時（合流の key が違う操作が走っている）→ 始めずに、`Start` が返したその id を待つ（先行の待ち。record は `Acquiring`、始まり方 `Deferred`）。待つべき id が空の `Deferred`（tick は idle の時にだけ判定するので、判定から `Start` までの間に compile 等が始まった時だけ）→ D-3 の ① と同じ「Editor の状態が変わった」の `Blocked`。`Refused` → rule `NoVerifiedCandidate`・回復の値は今のまま、理由に `Refused` の理由を足した `Blocked`（取得の操作は無い）。1 回の押下で始める取得は高々 1 回で、待つ取得は高々 2 回（先行の待ちの 1 回と、その後の自分の 1 回。D-3 の ④）。合流するか・待つか・始めるかの判断は S4-3b の `Admit`（`ContentAcquireKey` の比較）だけが持ち、入口は key を作らず比べない（S4-3b から移送した入力の (1)「別の比較を並べない」。外部計画レビューの Z-6 の `TargetKey` は、S4-3b の merge で同じ役の `ContentAcquireKey` と `Admit` が出来たので作らない）。pin を key に足すのは S4-3d が `ContentAcquireKey` と `Admit` の中で行い、入口の file は変わらない（§2.9）。
- **D-2 待ち方と結果の持ち方:** 取得の終わりは update の tick で知る（非同期の継続で transaction を動かさない）。取得の操作は始めた時に操作の id（GUID。番号は reload で 1 から振り直されるので id で結ぶ）を作り、終わった結果を id ごとに `SessionState`（`OSM.ContentAcquire.Outcomes.v1`）へ直近 8 件まで残す（所有者は launcher、寿命は Editor の process。窓の `LastResultJson` は今のまま直近の 1 件）。待ち手（入口の transaction と依頼の処理）は id を持ち、終わりを「走っている操作の id でなく、その id の結果が残っている」で読む。走っていないのに id の結果が無い時（8 件より古くなった、process をまたいだ）は「結果が見えない（`OutcomeUnavailable`）」として、入口は Play に進まず、id と理由つきの `Blocked` にする（A3 で G-1・V-4 を採用）。待ち手の結果を件数で失わない理由（横断計画レビュー P2 の 2 つ目）: 待ち手（入口の transaction と依頼の処理）はどちらも `EditorApplication.update` の tick ごとに待っている id の結果を見る（依頼の処理の約 1 秒の間隔は依頼の file の有無を見る間隔だけ。5 巡目の W-6 を採用）。操作は 1 つずつ走り、新しい操作は main thread の `Start` でしか始まらず、終わりの処理は main thread の継続で後の tick に動くので、待ち手の 1 つの tick から次の tick までに終わる操作は 8 件に届かない。`OutcomeUnavailable` は、待ち手が id を持ったまま tick を受けられなかった場合（domain reload は待ち手のメモリも消すので当たらない。process をまたいだ record の id）だけに当たる fail-closed の枝として残す。結果の保持は launcher から分けた `ContentAcquireOutcomes`（§3）が持つ。入口が取得を待っている間、窓の「Acquire content」は押せない。待ちの間に来た `ExitingEditMode`（2 度目の押下）は重複の抑止だけで、Play を取り消し、計画も取得も増やさず、待ちもやめない（待ちをやめる操作は D-4）。
- **D-3 終わった後:** 取得が終わった次の idle の tick で、facts を集め直して判定をやり直し、次の順で最初に当たった所で決める（外部計画レビューの X-1・X-7・Y-1・Z-1・Z-2・Z-5 を採用。AC6 はこの順を検証する）。① 待ちの間に Play・移行に入ったことを transaction が見た（待ちの tick ごとに記録する）、または compile 中・import 中、または script の reload が要求されて未処理（revision 1。読みと理由の文は D-10）→ 「取得の間に Editor の状態が変わった。もう一度 Play を押す」の `Blocked`。② 再判定が `NoVerifiedCandidate` より前のどの行でも（行の列挙に依らず前の全ての行。素通りの行も含む）→ 同じ「状態が変わった」の `Blocked` で、理由に元の rule と理由（`ConflictingState` なら `ConflictReason`）を 1 行足す。入口は待ちの後に判定の外で Play を許さず、他の入口の ledger の下で Play に入らない。③ 再判定が介入 → 取得の対象の違いに依らず、今の順（未保存の asset の確認 → 複製 → 上書きの段 → ledger → 計画の公開 → `EnterPlaymode`）を同じ tick で続ける。④ 再判定が `NoVerifiedCandidate` で、待っていた取得が先行の待ち（始まり方 `Deferred`）で、その結果が `Canceled` でなく（取消は合流・先行の全ての待ち手に効く。D-4 の (b)。`Canceled` なら ⑥ へ進む。5 巡目の W-3 を採用）、この Play でまだ自分の取得を始めていない → D-1 のとおり `Start(trigger)` を 1 回呼ぶ（`Started`・`Joined` なら相 `Acquiring` に戻る。`Refused` なら D-1 の `Refused` の止まり方。2 度目の `Deferred` は待つべき id の有無に依らず待たず、① と同じ「Editor の状態が変わった」の `Blocked`。5 巡目の W-7 を採用）。⑤ 再判定が `NoVerifiedCandidate` で、待っていた取得（始まり方 `Started`・`Joined`）の合流の key と今の設定の key が `Admit` で合流にならない（待ちの間に Delivery の窓で cache root を変えた等。比べるのは launcher の internal の `SameInputsAsNow(operationId)` で、入口は key を持たない。今の設定の読みが投げた時は偽を返し、理由に例外の文を足す。5 巡目の W-9 を採用）→ 「設定が変わった」の `Blocked`。⑥ 再判定が `NoVerifiedCandidate` → 待っていた取得の結果（番号・状態・理由）を理由に足した `Blocked`（回復の値は変えない）。⑦ 候補の後の拒否の行（`BuiltWithReusableScenes`、`SnapshotNothingToCarry`、`SnapshotUnsupportedScenes`）→ 取得の対象の違いに依らず、その計画の rule・理由・回復の値のまま、取得の結果を理由に 1 行足した `Blocked`。取得を始める前に、候補が来ても止まると分かる拒否を前に判定して取得を省くことはしない（判定表の `Decide` の行と順を変えないため。取った content は次の Play で使える）。
- **D-4 取消（横断計画レビュー P1-2 を採用。3 つの操作を分ける）:** (a) 待ちの間の 2 度目の Play の押下は重複の抑止だけ（D-2）。(b) 窓の取得の Cancel は今のまま取得の操作の全体を取り消し、合流している全ての待ち手に効く。取消で終わった後も D-3 のとおり判定し、他に検証済みの base があれば（先行の待ちの間は候補の段が拒否していた base など）それで入り、Warning「取得を取り消した。install 済みの <revision> で Play する」を出す。無ければ `Blocked`（理由に `Canceled`）。(c) 窓の「Stop waiting for Play」（入口の transaction が相 `Acquiring` の時だけ押せる）は、この Play の待ちだけを捨てる: transaction を `Idle` に戻し、record を「利用者が Play の待ちをやめた（取得 #<番号> は取り消していない）」の `Blocked` にし、取得を取り消さない（取消を呼ばずに待ちを捨てる。S4-3b から移送した入力の (1)）。続いた取得の結果は launcher と依頼の処理が今のまま扱う。待ちの始まりの Console の 1 行に、(b) と (c) の場所を書く。窓の 2 つのボタンの説明（tooltip と待ちの間の 1 行）は、(b) を「取得を取り消す。install 済みの別の base があれば、その base で Play が始まる」、(c) を「この Play をやめる。取得は続く」と書き、(b) を Play の取消と誤認させない（6 巡目の R-3 を採用）。
- **D-5 取得の途中の domain reload:** 取得の操作は、始まってから終わるまで assembly の reload を保留する（`EditorApplication.LockReloadAssemblies` を始まりで 1 回、終わりの全ての経路で `UnlockReloadAssemblies` を 1 回。拒否した操作は保留しない）。これで、取得の task が失われて lock の file の handle と印の前の staging が残る経路を閉じる。script の編集は取得の終わりまで反映が遅れる（窓の取得の欄に 1 行出す）。保留しても reload が起きた時（保留が効かない reload、取得が終わった後で再 Play の前の reload）のために、入口は Editor の起動と reload の後（`[InitializeOnLoad]`）に record が `Acquiring` のままなら、「script の reload で Play の待ちが途切れた。もう一度 Play を押す」で `Blocked` にする。record は待っている取得の id を持ち、その id の結果が `SessionState` に残っていれば、結果（番号・状態・対象・取得元・digest の出所）を record に写してから閉じる（取得は成功したのに record から結果が消える読みを防ぐ。A3 で V-2 を採用）。閉じるかと閉じる理由は、record の値を受けて計画を返す Unity 無しの関数（`PlayEntryDecision` に置く）が決め、`PlayEntryRecord` は保存だけを持つ（A3 で G-3 を採用）。保留は取得の操作の始め方が持つ（3 つのきっかけで同じ）。S4-3b の merge の後の `RunAndStore` の終わり（直近の結果を置き、走っていない状態にする所）は main thread の継続で動くので、解放はそこで行い、別の thread へ回す口は要らない（`ContentAcquireLauncher.cs:313-328`）。合流（`Joined`）と先行の待ちは保留を取らない（保留は走っている操作が 1 つ持つ）。
- **D-6 取得の依頼（hook の公開入口）:** 公開入口は `tools/content-acquire-request.ps1`（引数 `-ProjectPath`。省けば script と同じ checkout の `unity`）で、依頼の file を呼び出しごとに GUID を含む一時名（同じ directory）に書き、元の名前へ上書きの rename で置き換えるだけで Unity を起動しない（同時に起動した script の一時名は衝突せず、最後に置き換えた依頼が残る）。file は版 1 の `version`・`requestId`（GUID）・`requestedUtc`・`source`（既定 `script`）を持つ。Editor の側（`ContentAcquireRequests`、`[InitializeOnLoad]`）は約 1 秒ごとに file の有無を見て、Editor が idle（Play でも移行中でもなく、compile・import 中でなく、取得の操作が走っておらず、Play の入口の transaction が `Idle` で再 Play を待っていない）の時に、依頼の file を処理中の名前（`OSMContentAcquireRequest.processing.json`）へ rename して取り、入口の今の RunPurpose で取得の操作を 1 回始める（きっかけ `Request`）。処理中に script が書いた新しい依頼は元の名前に残るので、比べてから消す間の競合が無い（X-10 を採用）。**依頼は積み上がる queue ではなく、合流する通知（coalescing mailbox）である:** 1 つの依頼は「処理の時点の checkout で取得を 1 回走らせよ」という通知で、まだ処理されていない古い通知は新しい通知に集約される（古い通知の分の取得を別に走らせない）。**処理中の file を元の名前へ戻す操作（以下「戻す」）は、上書きしない rename の 1 回で行う**（存在を確かめてから上書きする 2 段にしない。その間に script が書いた新しい依頼を失うため）。戻す rename が宛先が既にあることで失敗した時だけ、新しい通知が古い通知を集約したとして処理中の file を消す。それ以外の I/O の失敗では処理中の file を残し、理由を Warning に 1 回出して次の機会に戻し直す（6 巡目の R-1 を採用）。消すかどうかは `Start(trigger)` の始まり方（§2.1）で決め、結果の `state` や理由の文字列では決めない（X-2・Y-8、横断計画レビュー P1-1 を採用）: `Deferred`（Editor が忙しい、合流の key が違う操作が走っている）の時は処理中の file を戻し、次の機会に回す。`Refused`（設定が読めない、S4-3d の読めない pin）の時は理由を Warning に 1 回出して処理中の file を消す（同じ入力では始まらないので戻さない。利用者が設定を直した後に script かボタンで出し直す）。`Started`・`Joined` の時は、結果がどの状態でも（開始の後の `Rejected`・`Failed` を含む）終わった時に処理中の file を消し、成功以外は理由を Warning に出す（毎秒の再試行にしない）。待っている id が走っていないのに結果が無い（`OutcomeUnavailable`）時は、Warning を 1 回出して処理中の file を戻し、次の機会に処理し直す（`AlreadyInstalled` なら bytes を読まない。黙って捨てない。5 巡目の W-6 を採用）。reload の後と Editor の起動の時に処理中の file が残っていれば、同じ規則で戻して処理し直す（`AlreadyInstalled` なら bytes を読まない）。形が読めない file は Warning を 1 回出して消す。
  - 依頼の意味（横断計画レビュー P2 の 1 つ目）: 依頼は「処理する時点の checkout と入口の RunPurpose で取得せよ」という通知で、書いた時点の revision を固定しない。対象の (revision, digest) は処理の時に launcher が今の設定の読み（S4-3d の後は pin を含む）から決める。pin を書く者（S5 の VCS の adapter 等）は pin の更新を終えてから依頼を書く順を守ればよい（S5 へ申し送る。§2.8）。依頼の file は `requestId` 以外に対象の値を持たない。
  - Editor が開いている時は数秒以内に始まり、閉じている時は次の起動の後に始まる。Editor を閉じたまま取得を済ませる batch の入口は作らない（Editor が開くまで Play は無いので、待ちの総量は変わらない。batch は Editor と project lock を取り合う。要る時に S5 か別の行が足す）。
  - 依頼の処理は入口の経路が Source でも行う（cache に入れるだけで Play を変えない）。
  - VCS の hook の file は repo に置かない。VCS ごとに置き場が違い、install は利用者の明示の操作で、tracked の hook はこの repo の開発者の checkout の動きを変えるからである。最小の hook は「checkout の後に `pwsh tools/content-acquire-request.ps1` を呼ぶ 1 行」で、README の「試す」に例を書く（Phase D の harvest）。SVN の型も VCS の型も OSM に入らない（program §7 の D8）。手で checkout する人は同じ script か窓のボタンを使い、同じ取得元の列と head の規則で取る。
- **D-7 取得元に依らない:** 3 つのきっかけはどれも `ContentAcquireLauncher` を通り、取得元の列（`ContentOriginSettings`）・取得元の型・`Id` を見ない。
- **D-8 検証の基盤の外部 command（S4-V から移送）:** 本書の hook の case は checkout Y を使う case で script を走らせる（script は Y の `UserSettings` に書く）。checkout を使わない case の外部 command は、基盤が process を作る前に拒む（case の記録に原因を残して非 0）。補助の process と揃えて全ての checkout を隔離する案は採らない。checkout を使わない外部 command の実の使い方が無く、拒めば「確かめられない command が checkout に触れていたかもしれない」状態そのものが起きないからである。使い方が出来た行が、理由と offline test を付けて緩める。
- **D-9 S4-3a の driver は変えない:** U11 の (v) は本書の driver が写さない（`Start` の応答を失った時は、直後に番号と `IsRunning` を 1 回読み、始まっていなければ case を `not-started` で止める）。S4-3a の driver の修正は U11 のまま。
- **D-10 要求済みで未処理の script の reload（revision 1）:**
  - 起きる事: 取得の保留（D-5）の間に求められた script の reload（`EditorUtility.RequestScriptReload()`）は、保留を解いた後に起きる。入口が保留の解除と同じ frame の tick で Play に入ると、reload は Play に入った直後に起き、Unity が native で crash する（§6「差し戻しの B（巡 1）」）。実 compile はこの道を通らない: 保留の間も解いた後も `isCompiling` が真で、今の ① が止める（§6 のスパイクの SP-B）。
  - 読み: transaction の新しい port `ScriptReload`（`Func<ScriptReloadState>`。値は `None`・`Pending`・`Unreadable` の 3 つ。既定は `None`）。制御は値だけで分け、文で分けない。理由に足す文は `PlayEntryDecision` の internal const の 2 つ（`ScriptReloadPendingNotice`・`ScriptReloadUnreadableNotice`。違う文）で、test と判定 C の照合はこの const を照合先にする。
  - 止める所は 2 つ（A2 の V1 を採用。保留が作る道は待ちの相の外にもある）:
    - (1) 取得を待った後（D-3 の ①）: `Pending` と `Unreadable` のどちらでも `Blocked`（rule・回復は今の ① と同じ。理由に値に応じた文を足す）。
    - (2) 取得を待たない tick（相 `WaitingForTick` の判定が介入になった時。`Proceed` の前）: `Pending` の時だけ `Blocked`（rule はその計画の rule、回復なし、理由に `ScriptReloadPendingNotice`。未保存の確認・複製・上書きの段・ledger・`EnterPlaymode` を呼ばない）。`Unreadable` では止めず、今のまま進む。この道は、窓や依頼の取得が保留を持っている間に script が変わり、Play の押下の次の tick が取得の終わり（保留の解除）と同じ frame に来る順で通る（走っていないので候補があり、取得を待たずに介入へ進む）。素通りの行と拒否の行は port を読まず、今のまま。(2) で止まり続ける順は本書の保留では起きない: 取得が走っている間は候補の段が拒否して判定が `NoVerifiedCandidate` になり、(2) ではなく待ちに入る。(2) を通るのは取得が終わって保留を解いた後で、reload は次の frame で処理され、読みは `None` に戻る（次の押下は入れる。AC6c）。
  - 実物（`PlayEntryInterceptor`）: internal の `ReadScriptReloadState()` が port の実物で、`UnityEditorInternal.InternalEditorUtility` の static で引数なしの `IsScriptReloadRequested`（6000.6.9f1 では非公開で `bool` を返す）を reflection で解決して保持する。解決は `BindingFlags.Static | NonPublic | Public` と `Type.EmptyTypes` で引き、失敗（見つからない・例外）は捕まえて「解決できない」として保持し、型の初期化を失敗させない（投げると入口の全体が動かず、Play が素通りになる。A2 の G1 を採用）。値の分類は Unity 無しの internal の関数 `ClassifyScriptReload`（読む口を引数に取る）が決める: 偽 → `None`、真 → `Pending`、解決できない・`bool` でない値・呼び出しの例外 → `Unreadable`。asmdef の参照は足さない（`UnityEditor` は既に参照している）。
  - 既存の `IsCompilingOrUpdating` の実物には足さない。その port は上書きの段でも読まれ（`PlayEntryTransaction.cs:394,397`）、足すと読めない版で全ての介入の Play が止まるからである。
  - fail-closed の代償と残る穴: 読めない版では、取得を待った Play が毎回 1 回止まる。取得は終わっているので、次の押下は検証済みの候補があり、取得を待たずに入る（余分な押下が 1 回）。読めない版の (2) の道は止めない（全ての介入の Play を止めないため）ので、その版では (2) の順の crash が残る。Unity の更新でこの口が消えた・形が変わった時に黙ってこの状態にならないよう、解決を実 Editor の test で固定する（AC6b）。
  - 止まった後（見込み。スパイクの各 1 回の観測と bfix1 の log の順から導いた物で、保証ではない）: reload は Unity が処理する。(1) で止まれば record は `Blocked` で閉じていて、reload の後の初期化（D-5）は何もしない。待ちの tick が reload より後の frame になった時は、transaction は reload で消えていて、初期化が `Acquiring` の record を「script の reload」で閉じる（D-5 のまま）。どちらの順でも Play に入らず `Blocked` で終わる見込み（AC9）。「読みが偽に戻ったのに reload がまだ起きていない frame」は観測していない。そこに tick が来る順があれば Play に入るので、E-C7 で `EnteredPlay` か crash を見たら §4 の差し戻しの条件に当たる。1 回の E-C7 の run は、その run が通った順だけを示す。
  - ここで扱わない事: 保留と関係の無い reload（Play の押下の後、`Proceed` の中の dialog や import の間に新しく求められた reload）、素通りの Play（経路 Source、明示設定など。入口は判定の外で止めない。取得が reload を保留している間に素通りで入った Play では、取得の終わりで保留が解けて Play の中で reload が起きる。それが初回 Scene の統合と重なる時だけ下の crash の条件に当たる。外部計画レビューの E1）、Play に入った直後の reload で Content Directory の解除が crash すること自体（§2.8。落ち着いた Play の中の reload は crash しなかった。§6 のスパイクの SP-D）。

### 2.4 このスライスの問いと、進める最低条件

- このスライスが答える問い: Play を押した時の取得、Play 入口の先読み、checkout hook が呼ぶ公開入口（U7）を、取得元の種類に依らずに持てるか（program §8 の S4-3c の行）。本書の答えの形: 先読みは revision 全体の配布の下では Play を押した時の取得と同じ操作で（§2.2）、Play を押した時の取得と取得の依頼を、取得元に依らない 1 つの取得の操作の上に、Play の入口の 3 条件と transaction の性質を崩さずに持てるか。

#### 不変条件（起きてはいけないこと）

| ID | 守る主張 | 主張を崩しうる既存の経路と、探索した境界 |
|---|---|---|
| N1 | 1 回の Play の押下は、Play に 1 回入るか、理由つきの `Blocked` で終わるかのどちらかで、2 回入ることも、record が `Acquiring`・`Planned` のまま黙って消えることも無い | transaction の状態はメモリにだけあり reload で消える（`PlayEntryTransaction.cs:51-52`）。待ちの間の 2 度目の押下（今の `WaitingForTick` の扱い `:75-79` と同じく取り消す必要）。再 Play が Play に至らない（`_awaitingPlay`、`:120-127`）。取得の終わりと tick の間の reload。検証 Play が待ちの間に Play に入る（`VerifyPlaySequence` は入口と別に `EnterPlaymode` を呼ぶ。`VerifyPlayLauncher.cs:135-136`）。保留の間に求められた reload が、保留の解除の後、入口が Play に入った直後に起きる（Unity が crash し、record を読めないまま Editor が終わる。revision 1、D-10）。未確認: Unity が `EnterPlaymode` の要求を受理せずに捨てる条件の網羅 |
| N2 | 利用者の明示設定（`content:` の 3 key と上書きの 2 key のどの層の値、手で戻す ledger、Variant profile、コマンドラインの値）を書き換えず、明示設定がある Play で取得を始めない。1 回の ledger は、その Play の `EnterPlaymode` と同じ tick でだけ置く | 判定表の行の順（`PlayEntryDecision.cs:197-246`。明示設定と ledger の行は `NoVerifiedCandidate` より前）。1 回の ledger は idle で戻る（`ContentDeliveryPlayBridge.cs:139-143`）ので、待ちの前に置くと待ちの間に戻り、再 Play が ledger なしで入る。待ちの間に利用者が環境変数・app-config を変える、Delivery の窓で「Use For Next Play」を押す。探索した境界: 入口が置く値は `ApplyForOnePlay` の 1 か所（`PlayEntryInterceptor.cs:36`）。未確認: 他の editor の拡張が待ちの間に process の環境変数を変える経路 |
| N3 | 取得のきっかけと結果を診断できる: 取得を伴った Play の record と Console に、きっかけ・操作の番号・取得の状態・対象・取得元・digest の出所・Play が使った revision が残り、取得の失敗で止まった Play は取得の理由を示す | 取得の結果は static で reload で消え（`ContentAcquireLauncher.cs:178`）、直近の 1 件しか持たない（`:178`、`:323`）。`Start` は拒否の時も番号を返すので、番号だけで待つと始まっていない操作を待つ（`:233-279`）。待っている番号と違う操作の結果を読む（窓のボタンが間に始めた操作）。取得の失敗が「候補なし」の文に埋もれる（`PlayEntryDecision.cs:243-246`） |
| N4 | 取得の task が script の compile で途中で失われない。失われた時も、cache の lock を持ったまま残らず、以後の Play と取得が `Busy` で止まり続けない。取得の install が、Play の入口が検証した候補を Play の登録の前に消さない | domain reload で managed の task が止まると、`transaction.lock`（`FileShare.None`、`ContentCacheStore.cs:106`）の handle が離れる時点は未測定。印を書く前の staging は残る（13 章 `:446`）。reload の保留が全ての reload に効くかは未確認（Phase C の初回確認。§5）。保留を解かない経路（例外で抜ける、task が終わらない）があると script が二度と reload されない。取得の容量の確保（`MakeRoom`、`ContentCacheStore.cs:184-232`）は今回の対象でも known-good でもない install を消すので、入口の検証から Play の登録までの間に依頼の取得が走ると、検証した候補が消えうる（S4-3b の D-8 の (1)(2) と同じ順の要求） |
| N5 | きっかけの code が取得元の種類で分岐しない | 入口・依頼の code が `ContentOriginSettings`・`ContentOrigins`・`IContentOrigin` を参照すると、取得元を足すたびにきっかけの code が変わる |
| N6 | 取得を使わない Play の動きが変わらない: 経路 Source、明示設定・ledger の Play、検証済みの候補がある経路 Built 系統の Play は、取得元を照会せず、判定の行・置く値・回復の値が今と同じ。依頼の file が無い間、依頼の処理は何もしない。revision 1 の例外は 1 つ: 介入の Play は、script の reload が要求されて未処理と読めた時だけ止まる（D-10 の (2)、AC6c） | 判定は `NoVerifiedCandidate` 以外の行で今のまま決まる必要がある（test の完全一致 `PlayEntryDecisionTests.cs:338,462`）。依頼の処理の update の購読は全ての Editor で走る |
| N7 | 公開入口は依頼の file だけを書き、Unity を起動せず、cache・設定・source に触れない。依頼は合流する通知で、積み上がる queue ではない（D-6）。書いた依頼は、取得の操作が 1 回走り終わるか、始まり方が `Refused` の理由を Warning に出すか、形が読めない理由を Warning に出すか、まだ処理されていない間に後の依頼に集約されるかのどれかで消え、それ以外の道で黙って捨てられない（5 巡目の W-4、6 巡目の R-1 を採用）。集約された後も、後の依頼が処理の時点の checkout で取得を 1 回走らせる | script が project の外の path に書く。Editor が依頼を処理している間に新しい依頼が書かれる（消すと新しい依頼が捨てられる）。依頼の処理が始まらない間に Editor が閉じる（file は残り、次の起動で処理される） |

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
| AC4 | （S3、N1）判定が `NoVerifiedCandidate` で、tick の時点で取得が走っていれば、入口の `Start(trigger)` は新しい取得を始めない: 合流の key が同じなら `Joined` でその操作の id を待ち、違えば `Deferred` で走っている操作の id を待つ（先行の待ち）。record に「待った操作の番号・id・きっかけ・始まり方」を残す。終わった後に候補があれば Play に入る。`Joined` で待った操作が終わって候補が無ければ、その結果で `Blocked`（自分の取得を始めない）。先行の待ちの後に候補が無ければ自分の取得を 1 回始める（D-3 の ④）。合格例: cache A への取得の間に cache B へ設定を変えて Play → 先行の待ちの後に B への取得が 1 回走る。不合格例: B に候補が無いのに「取得が終わった」で止まる、入口が key を自分で作って比べる（`Admit` の外の比較） | 単体、実機 E-C3 |
| AC4c | （N3、N7）launcher の internal の `Start(trigger)` は始まり方を返す: Editor が忙しい時は待つべき id が空の `Deferred`、合流の key が違う操作が走っている時はその操作の id を持つ `Deferred`、設定の読みが投げた時は `Refused`（操作も保留も無い）、新しく始めた時は `Started`、合流した時は `Joined`。public の `Start()` は今のまま番号を返し、直近の結果に今と同じ `Rejected`・`Failed` を残す（S4-3b の test が変更なしで通る）。入口と依頼の処理は始まり方だけで分け、`reason` の文字列で分けない | 単体（`ContentAcquireLauncherTests`）、`git grep` で入口と依頼の処理の file が `reason` の頭の文字列を比べないこと |
| AC4b | （N3）待っている id の結果は、別の操作（窓・依頼）が後から結果を書いても読める（直近 8 件の範囲）。走っていないのに id の結果が無い時は `OutcomeUnavailable` で、Play に進まず、id と理由つきの `Blocked`。入口が待っている間、窓の「Acquire content」は無効 | 単体 |
| AC5 | （S1 の取消の側、N1）待ちの間の取得の Cancel で取得が `Canceled` で終わり、他に検証済みの base があればそれで Play に入り Warning を出す。無ければ `Blocked`（理由に `Canceled`） | 単体 |
| AC5b | （N1）相 `Acquiring` の間の「Stop waiting for Play」は、transaction を `Idle` にし、record を「待ちをやめた（取得 #<番号> は取り消していない）」の `Blocked` にし、取得の Cancel を呼ばず、`EnterPlaymode`・`ApplyForOnePlay` を呼ばない。その後に取得が終わっても入口は判定も Play もしない。合格例: 依頼の取得に合流して待つ間に押す → record は `Blocked`、取得は `Acquired` で終わり、依頼の file は D-6 のとおり消える。不合格例: 取得が `Canceled` になる、取得の終わりの後に Play に入る。相 `Acquiring` でない時はボタンが押せず、`AbandonWait` 自体も何もしない（eval からも呼べるので、ボタンの無効に頼らない。単体の例: 取得の終わりの後で次の idle の tick の前に呼ぶ → 何もしない。5 巡目の W-11 を採用） | 単体（transaction の port の呼び出しの記録） |
| AC6 | （N2、N3、N6）`NoVerifiedCandidate` より前の行と、候補がある経路 Built 系統の Play では、取得を始めず、走っている取得を待ちもしない。取得の後の判定は D-3 の ①〜⑦ の順で決まる。単体の例: 各段に 1 つずつ（① は待ちの間に別の Play に入って出た後の idle の tick と、revision 1 の 2 つ: 取得の終わりの後の tick で port `ScriptReload` が `Pending` → `Blocked`、理由に `ScriptReloadPendingNotice`、record の取得の欄に待っていた取得の結果、`ApplyForOnePlay`・`EnterPlaymode` を呼ばず、facts を集め直さない。`Unreadable` → 同じく `Blocked` で、理由は `ScriptReloadUnreadableNotice`。`None` は今のまま ② 以降へ進む。② は `OnePlayLedger`・`ExplicitSetting`・`ConflictingState`（理由に `ConflictReason`）・素通りの行、⑦ は `BuiltWithReusableScenes` → rule と回復 `EmptyScene` のまま）と、重なりの 4 つ（待っていた取得の key が今の設定と合流にならず再判定が介入 → Play に入る、同じく再判定が `NoVerifiedCandidate` → 「設定が変わった」、先行の待ちの後に再判定が `NoVerifiedCandidate` → 自分の取得を始める（止まらない）、key が合流にならず再判定が `BuiltWithReusableScenes` → rule と回復 `EmptyScene` のまま）と、D-1 の `Refused` と判定から `Start` までの間の `Deferred` の止まり方、先行の待ちの取得が `Canceled` で終わった後に再判定が `NoVerifiedCandidate` → 自分の取得を始めず ⑥ の `Blocked`（理由に `Canceled`）、④ で 2 度目の `Deferred` → ① の `Blocked`。合格例: 待ちの間に検証 Play が ledger を置いて Play に入った → 入口は待ちの後に `Blocked` で、Play に入らない。不合格例: 入口が他の入口の ledger の下で `EnterPlaymode` を呼ぶ、回復 `EmptyScene` を落とす、待ちの後に素通りの行で判定の外の Play を許す、reload の要求が未処理なのに `EnterPlaymode` を呼ぶ。既存の `PlayEntryDecisionTests`・`PlayEntryTransactionTests`・`PlayEntryLocalEditsTransactionTests` が変更なしで通る（port `ScriptReload` の既定は `None` なので、配線しない既存の test の動きは変わらない） | 単体、既存 test |
| AC6b | （N1。revision 1）D-10 の実物の読み: (1) 実 Editor の EditMode test で、`ReadScriptReloadState()` が `Unreadable` を返さない（`IsScriptReloadRequested` が解決でき、`bool` を返す。値が `None` か `Pending` かは問わない: test の間の Editor の状態に依るため。A2 の G3 を採用）。Unity の更新でこの口が消える・形が変わると、この test が全 EditMode 回帰で落ちる。(2) `ClassifyScriptReload` の単体で、解決できない・`bool` でない値・呼び出しの例外の 3 つが `Unreadable`、真が `Pending`、偽が `None`。2 つの文の const は違う。(3) 配線: `PlayEntryInterceptor.cs` の port の初期化が `ScriptReload = ReadScriptReloadState` である（port の既定は `None` で、配線を忘れても単体は通るため。A2 の V2 を採用）。(4) 実物が実際に要求を拾う事（実機、E-C7。外部計画レビューの E3・E4 を採用）: E-C7 の reload を求める送る `eval` が、取得の保留の下で、`RequestScriptReload()` の直前と直後に `ReadScriptReloadState()` を呼んで値を返す。直前が `None`、直後が `Pending` の run が合格。それ以外の値は不合格（実物が要求を拾わない・口の意味が変わった）。同じ `eval` が解決した method の宣言型と署名の文字列も返し、Unity の版（S0）と一緒に証拠に残す。これで、E-C7 が AC9 の枝 (b) を通った run でも、実物の `Pending` の検出は実機で見える | 単体（実 Editor の解決、Unity 無しの関数）、機械検査（`git grep`）、実機 E-C7 |
| AC6c | （N1、N6。revision 1）取得を待たない tick（D-10 の (2)）。単体: 相 `WaitingForTick` の判定が介入で port が `Pending` → `Blocked`（その計画の rule、理由に `ScriptReloadPendingNotice`）で、未保存の asset の確認・複製・上書きの段・`ApplyForOnePlay`・`EnterPlaymode` を呼ばない。同じ状態で `Unreadable` → 今のまま Play に入る。`None` → 今のまま。`Pending` で止まった後、port が `None` に戻ってからの次の押下は Play に入る（止まり続けない）。判定が素通り・拒否の行の時は、port の値に依らず今と同じ（port を読まない）。実機の case は置かない（押下の次の tick を取得の終わりと同じ frame に合わせる手段が無い。順は単体で持つ） | 単体 |
| AC7 | （N2）`ApplyForOnePlay` は、取得の待ちの後の tick で、`EnterPlaymode` の直前にだけ呼ばれる（同じ tick に無い呼び出しは不合格） | 単体（呼び出しの tick の番号の記録） |
| AC8 | （N4、S6）取得の操作は、始まった時に reload の保留を 1 回取り、成功・失敗・例外・取消の全ての終わりで 1 回だけ離す。解放は、id の結果を `SessionState` に保存し走っていない状態にした後で、間に `await` を挟まない（X-8 を採用。単体で「解放の口が呼ばれた時点で `TryGetOutcome(id)` が読める」を見る）。拒否した操作は取らない。実機（E-C6・E-C6b）の読み方はここだけに書く（§5 の表と照合の規則はここを指す）: reload の行は、`ContentAcquireLauncher` の初期化（`[InitializeOnLoad]` の static constructor。§4 の順の 1 で作り、初期 gate から使える。5 巡目の W-1 を採用）が出す 1 行 `[ContentAcquire] domain initialized`（Unity 自身の行は使わない）。印は `AppDomain.CurrentDomain.SetData("OSM.S43c.ReloadMark", <GUID>)` で置き `GetData` で読んで、送った GUID と一致するかを見る（domain の reload で消え、型を足さない。`SessionState`・`EditorPrefs`・file に置くと reload で消えないので不合格の置き方）。E-C6 と E-C6b の取得は barrier の上で走らせ、取得の途中に reload の要求が来ることを確実にする（6 巡目の R-2 を採用）: 送る `eval` は reflection で internal の `Start(ContentAcquirePorts)` を、製品の既定の port のうち取得の関数だけを包んだ port で呼ぶ。包んだ関数は本体の取得に入る前に「入った」の印を置き、`eval` が放すまで待ち、放された後に本体の取得を続ける。barrier の object は `AppDomain.CurrentDomain.SetData("OSM.S43c.Barrier", …)` に置く（保留が効いていれば同じ domain に残る）。reload の保留の取得と解放は包まないので、製品の保留の道を通る。順は、印を置く → barrier の上で始める → 入ったの印を読む → reload を要求する（E-C6 は `EditorUtility.RequestScriptReload()`、E-C6b は実 compile: Editor の asmdef の下に一時の probe の `.cs` を書き `AssetDatabase.ImportAsset` する。probe は driver の管理する file として Cleanup で消す）→ 真の間に印を読む（1 回以上）→ barrier を放す → 終わりと reload を待つ。既定の port を作る口が launcher に無ければ internal で足す（公開面と asmdef を変えない。§2.9 の member に数える）。`RequestScriptReload` の合格だけでは実 compile の保留を保証したと扱わない: AC8 の合格は E-C6 と E-C6b の両方の (b) を要る。判定は case ごとに次の優先で決める（Y-2・Y-3 を採用）: (a) start の行の後、同じ番号の end の行より前に reload の行がある run、または start の後に end が無いまま reload の行がある run は、印の読みの有無に依らず**不合格**（D-5 の前提の反証で NO-GO。§4 の差し戻し）。(b) start → end（`Acquired`）→ reload の行の順が成り立ち、`IsRunning` が真の間の読む `eval` が 1 回以上あって、その時点の印が送った GUID と一致する run は合格（install と選んだ base の記録が P1 であることも要る）。(c) (b) の順が成り立つが、真の間の読みが 1 回も無い run、または barrier の入ったの印が読めない run だけを未観測とし、合格に数えない。(d) (a)〜(c) のどれにも当たらない run（end が `Acquired` 以外、end の後に reload の行が出ない、真の間の読みはあるが印が送った GUID と一致しない・読めない）は不合格で、印の不一致は (a) と同じく D-5 の前提の反証（NO-GO）とする（Z-4 を採用） | 単体（保留の port の取得と解放の回数と順）、実機 E-C6・E-C6b |
| AC9 | （N1、N3）入口の初期化（Editor の起動と reload の後）で record が `Acquiring` なら `Blocked`（理由に「script の reload」）にする。待っている id の結果が `SessionState` に残っていれば、閉じる前に record の取得の欄へ写す（順: 取得の成功 → 結果の保存 → reload → 初期化で写して閉じる。この順で record の取得の欄が空なら不合格）。閉じる判断は Unity 無しの関数の単体で見る。実機（E-C7）の読み方はここだけに書く: reload を送る同じ送る `eval` が、その時点の `IsRunning` と transaction の相を返して記録する。真・`Acquiring` でなければ未観測で、合格に数えない（X-4 を採用）。そうなら、次の全てを満たす run が合格（revision 1。revision 0 は `EnteredPlay` の枝も合格にしていたが、その枝の直後に reload が起きて Unity が crash するので外した）: (i) reload の後（`[ContentAcquire] domain initialized` の行の後）に読んだ record の最後の状態が `Blocked` で、理由が次のどちらか: (a) D-3 の ① の「Editor の状態が変わった」の計画で、理由が `ScriptReloadPendingNotice` を含む、(b) 初期化の `CloseInterruptedWait` の計画の理由（「script の reload」）。照合する文は implementation head の `PlayEntryDecision.cs` の const と計画の文から取る（本書に文を写さない）。どちらを通ったかを case の記録に残す（どちらも合格。保留の解除と同じ frame に待ちの tick があれば (a)、後の frame なら (b) で、順は Unity が決める）。(b) だけを通った run では、D-10 の (1) の製品の道は実機で未観測と記録する（順は単体で持つので、合否はこの条件で変えない。Y-7 と同じ扱い。A2 の V2 を採用）。(ii) どちらの枝でも record の取得の欄に、待っていた id の番号・状態 `Acquired`・P1 の revision がある。(iii) `isPlaying` が偽で、Editor の log の区間（取得の start の行から reload の後の読みまで）に `Entering Playmode` の行と crash の行（`Native Crash Reporting`）が無く、Editor が終了コード 0 で強制なしに終わる。(iv) log の順が、取得の start → 同じ番号の end（`Acquired`）→ reload の行（`Reloading assemblies due to reload request.`）→ `[ContentAcquire] domain initialized`。(v) reload の後にもう一度 Play を押すと、record が P1 の revision の `EnteredPlay`・取得の欄が空で、Title の load の記録が P1（理由の文の「もう一度 Play を押す」が成り立つ）。不合格: record が `EnteredPlay`（(v) の押下の前）、`Acquiring`・`Planned` のまま残る、`ScriptReloadUnreadableNotice` で止まる（6000.6.9f1 では読めるはずで、AC6b の (1) と食い違う）、(i)〜(v) のどれかを満たさない（(a)・(b) 以外の理由の `Blocked` を含む）、Editor が crash する。crash した run は record を読めないが、未観測ではなく不合格とする。判定に要る証拠は次の 7 つで、どれかが欠けた run は、crash の行がある時は不合格、無い時は未観測とする: 送る `eval` の応答（`IsRunning`・相・AC6b の (4) の 2 つの値）、reload の後の record、reload の後の `isPlaying`、Editor の log の区間、もう一度の Play の record、その Title の load の記録、Editor の終了の記録。読む順は、応答 → log の順 (iv) と crash の行 → record (i)(ii) → (iii) → (v)。(iii) の終了について: (v) までの値が全て取れた後の Editor の終了 stall（crash の行が無く、Harness README の停止規則で止めた）は AC14 の受容 (3) と同じく不合格にしない | 単体（record、AC6 の ① の例）、実機 E-C7 |
| AC10 | （S4、S5、N7）依頼の処理: file が無ければ何もしない。idle なら処理中の名前へ rename して始め、idle でなければ触らない。始まり方が `Deferred` なら戻す。戻すは上書きしない rename の 1 回で、宛先がある失敗の時だけ処理中の file を消し、他の I/O の失敗では処理中の file を残して Warning を出し次の機会に戻し直す（D-6）。`Refused` なら理由の Warning を 1 回出して処理中の file を消し、次の poll で始め直さない。`Started`・`Joined` なら、結果の状態に依らず終わった時に処理中の file を消し、成功以外は Warning を出す（例: `Started` → 結果が `Rejected` → file が消え、次の 1 秒で取得を始め直さない）。`OutcomeUnavailable` なら Warning を出して戻す。処理中に書かれた新しい依頼は元の名前に残り、次に処理される。reload の後と起動の時の処理中の file は戻して処理し直す（`AlreadyInstalled` で bytes を読まない）。形が読めない file は Warning を出して消す。競合を注入する単体（file の操作の port を差し替える）: 戻す rename の直前に元の名前へ新しい依頼が現れる → 新しい依頼が残り、処理中の file が消え、新しい依頼が次に処理される。戻す rename が宛先以外の理由で失敗する → 処理中の file が残り、Warning が 1 回、次の機会に戻る。script: 引数の project（`ProjectSettings/ProjectVersion.txt` がある directory）の `UserSettings/` にだけ、呼び出しごとの一時名から置き換えて書き、project でない path では書かずに非 0 で終わる。script の offline test: 同時に 2 つ起動しても両方が 0 で終わり、一時名が残らず、元の名前に形の読める依頼が 1 つある。実機: 依頼の file の有無は元の名前と処理中の名前の 2 つで記録し、「消えた」は両方が無いことを言う（Y-4 を採用）。Editor が開いている時の script で取得（`Request`）が始まって終わり、両方の file が無くなり、次の Play が取得した revision を使い、Play の取得は起きない。Editor が閉じている時の script で、起動の前に元の名前がある・処理中の名前が無く、起動の後に取得（`Request`、番号 1）が始まって終わり、両方の file が無くなる | 単体（依頼の規則）、script の offline test、実機 E-C4・E-C5 |
| AC11 | （N6）候補がある経路 Built の Play は、取得の操作を始めず、record の取得の欄が空で、Editor の log の Play の区間に `[ContentAcquire]` の start の行が無い | 単体、実機 E-C8 |
| AC12 | （N5）Phase B の commit が変える file のうち、`PlayEntryTransaction.cs`・`PlayEntryInterceptor.cs`・`PlayEntryRecord.cs`・`ContentAcquireRequests.cs` が `ContentOriginSettings`・`ContentOrigins`・`IContentOrigin` を参照しない。`unity/Assets/OneStarMaker/` に差分が無い | 機械検査（`git grep`、`git diff --stat`） |
| AC13 | （S7）checkout を使わない case の `Invoke-ScenarioCommand` は process を作らずに失敗し、case の記録の `base` に原因が出て driver は非 0。checkout を使う case の外部 command は今のまま。既存の driver（S4-2、S4-3a、疎通）の offline test が通り、本書の driver が走査の列と `-DryRun` の順の test に入る | 基盤の offline test |
| AC14 | 全 EditMode 回帰が XML の failed 0 と root result `Passed`。既知の受容（A3 で V-1 を受けて読み方を固定した）: (1) content build の staging の `Directory.Move` の access denied（`<failure><message>` に `Directory.Move`・`Access to the path`・`is denied` の 3 つを全て含む失敗だけ。落ちる test は run ごとに変わる）。この失敗だけで failed が 0 でない run は、同じ head で走らせ直し、落ちた test の全てが他の run で通り、判定必須の class が全て通った時に合格と読む（S3-4b の判定 C の owner の決定と同じ読み）。他の失敗が 1 件でもあれば不合格。(2) `-nographics` の VFX の Inconclusive で `step.json` が `failed`、(3) XML の完成の後の Unity の終了 stall（Harness README の停止規則） | `run-tests.ps1` |
| AC15 | Phase B の commit が変える file は §3 の責務マップの file だけ | 機械検査 |

### 2.6 判定定義と停止規則

- GO: AC1〜AC15（AC4b・AC4c・AC5b・AC6b・AC6c を含む）を全て満たし、問いに致命的な反証が無い。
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
- 契機 3（高リスクの初回実機で独立して失敗しうる未知）: 未知は 2 つ。(1) reload の保留が 6000.6.9f1 の compile と `RequestScriptReload` の reload に効くか（E-C6b と E-C6）、(2) Editor を閉じた状態の依頼を起動の後に拾えるか（E-C5、基盤の Editor の再起動の初回の実使用）。(1) が不成立なら D-5 を変える（§4 の差し戻し）が、(2) と依頼の残りの設計は変わらない。どちらも同じ driver の別の case で別に判定できる（E-C6 と E-C5 は独立に合否が出る）ので、**分けない。**

### 2.8 ここでは答えない問いと所有する後続

| 問い・入力 | 行き先 |
|---|---|
| known-good の昇格の呼び手（Play の起動の成功の後に `MarkKnownGood`）、cache の掃除の入口（`Evict` の呼び手）、壊れた install を直す操作（壊れた receipt で全ての install が `InstallConflict` になる時など）、印を書く前に失われた staging の残り（U11 の (t)） | S4-3c-2（新しい行。§2.10 の O-4） |
| Play に入った直後（初回 Scene の統合の間）に domain reload が起きると、Content Directory の解除（`ContentLoadManager.UnregisterContentDirectory` → `ContentDirectory::UnloadAll`）が native で crash すること。本書の D-10 は、取得の保留が作るこの入口だけを閉じる。残る入口の例: 取得を待たない Play の押下の直後に終わる compile、Play の中から求める reload が Scene の統合と重なる時、取得が reload を保留している間に素通り（明示設定など）で入った Play の初回 Scene の統合と取得の終わりが重なる時、D-10 の読みが `Unreadable` の版での D-10 の (2) の順。観測は §6（E-C7 の 2 回は入った直後で crash、スパイクの SP-D は Title の load の 30 秒後で crash なし。各 1 回） | program §8 の後続へ送る入力（revision 1。行き先の行は §2.10 の O-5）。本書の Phase D の harvest で、program に項として足し、[Content Directory の実測](../unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md)「登録の寿命」の未測定の行を直す |
| 遊べる Player の入口が base の install を代わりに行うこと（S4-2 から） | S4-3d-2（S4-3d の A1 が足した案の行）へ移す案（§2.10 の O-2）。Editor の Play ボタンの入口が代わりに install することは、本書の Play を押した時の取得が答える |
| Play を始めてから残りを取る先読み（program §4.2 の 4 行目の残り。要求の時点の先読み） | S4-4b（§2.10 の O-3。本書の Phase D の harvest で program の S4-4b の行の入力に 1 項として足す。revision 全体の先読みは本書の Play を押した時の取得が答える） |
| S4-3b の決定記録 DR-1 の (a)（`HttpContentArtifactSource` が期限・取消で捨てた send・read の linked の `CancellationTokenSource` を破棄しない時の資源の閉じ方を loopback で確かめる。S4-3b が本書の Phase A の入力にした） | S4-3b-2（HTTP の取得元を次に触り、LAN の server を配るかを決める行）。本書に入れない理由: 本書の取得は、検証済みの base が無い Play の押下 1 回につき高々 1 回と、依頼 1 件につき 1 回で、HTTP の期限・取消が繰り返される頻度は窓のボタン（S4-3b の既存の操作）の押下と同じ種類にとどまる。本書の検証は手元の directory の取得元だけで組み、HTTP の取得元の性質を測る経路を持たない |
| 3 つの行（S4-3b・S4-3c・S4-3d）の通しの scenario（LAN・pin・hook・Play・取消を 1 つの run で通す。横断計画レビュー P2 の 4 つ目） | S4-3d（後に merge する行の Phase B と判定 C。S4-3b から移送した入力の (1) の「3 つの行を合わせた検証は後に merge する行の Phase B が持つ」と同じ持ち主）。本書の Phase D の harvest で program の S4-3d の行の入力に足す |
| pin を書く者が、pin の更新を終えてから依頼を書く順（D-6 の依頼の意味） | S5（VCS の adapter。本書の Phase D の harvest で program の S5 の行の入力に足す） |
| head が新しい時に取り直すか、どの base を使うか、pin を運ぶ経路、選んだ base の記録が壊れている時の書き直し（U11 の (x)。`ContentBaseSelection.cs` は S4-3d の file） | S4-3d（(x) は U11 のまま。触る見込みの行として書く） |
| 取得の期限・進捗・取得の間の cache の lock の持ち方、同じ宣言の取得の合流の規則、取得を main thread の外で走らせること | S4-3b |
| G19、Built の Play の繰り返しの再検証、streaming の cold load、D7 の「より安い解決の比較」 | 調査記録（S4-3a の振り分けのまま）。D7 の比較は §2.2 の表が本書の答え（checkout の時点の取得と、Play を押した時の取得） |
| Editor を閉じたまま取得を済ませる batch の入口、VCS の adapter と hook の file、Workset | S5（要る時） |
| S4-3a の driver の `Invoke-Acquire` の待ち方（U11 の (v)） | U11 のまま（本書の driver は写さない） |
| record の突き合わせの強化、観測 UI の整理 | S5 |

### 2.9 他の行との境界と前提

**前提にする他の行の契約:**

- S4-3a: 取得の操作と結果の欄、選んだ base の記録、入口の並び（18 章「宣言からの Play 経路」）。本書は結果に `trigger` を足すだけで、状態の 10 個と並びの規則を変えない。
- S4-3b（merge 済み。PR #221。program §8 の「S4-3b から移送した入力」の S4-3c の項の (1)）: (1) `Start` の合流は `ContentAcquireKey` と純粋な関数 `Admit` が決める（同じ key は走っている操作の番号を返し、違えば `Rejected`）。本書の始まり方（§2.1）は `Admit` の答えと Editor の忙しさと設定の読みの成否を写すだけで、別の比較を並べない（D-1）。(2) 取得が走っている間の入口の候補の段の拒否（`SelectUnlessAcquiring`）は消さない。本書の transaction は、その拒否で判定が `NoVerifiedCandidate` になった Play を、取得の終わりまで待たせてから判定し直す（S4-3b が許した「合流して取得の終わりを待ってから候補を検証する」への置き換え）。検証から登録までの間に取得の install が入らない順は、入口の検証から `EnterPlaymode` までが 1 つの同期の呼び出しであること（今のまま）、取得が Play の間と移行の間に始まらないこと（今のまま）、依頼の処理が「transaction が `Idle` で再 Play を待っていない」時だけ始めることで保つ（N4）。(3) 取得は thread pool で走り、`RunAndStore` の終わりは main thread の継続で動く（確かめた。§1）。本書は reload の保留の解放をそこで行う（D-5）。(4) 待ちをやめる側は取消を呼ばずに待ちを捨てる（D-4 の (c)。D-2 の 2 度目の押下も取消を呼ばない）。(5) public の `Start()` の番号の契約と直近の結果の `Rejected`・`Failed` は変えない（AC4c）。
- S4-3d（#222、未凍結）: base の選び方と pin。本書の 3 つのきっかけは pin を渡さず、S4-3d は `ContentAcquireLauncher` の設定の読み（`LoadSettings`）に pin を足せば、きっかけを変えずに済む。合流・待ち・始めるかは `ContentAcquireKey` と `Admit` が決める（D-1）ので、pin を key に足すのは S4-3d が launcher（S4-3d が既に変える file）の中で行い、入口の file（`PlayEntryTransaction`・`PlayEntryDecision`）と依頼の処理の file は変えずに済む（#222 の §2.8 の「S4-3d の比較の関数を呼ぶ」と同じ内容）。**#222 に求める修正（横断計画レビュー P1-1）:** #222 の D-3 は読めない pin を `Start` の中の拒否（id を返さない）にし、§2.8 は本書に `reason` の頭（`The pin file `）で見分けさせる。本書は診断の文字列で制御を分けないので、読めない pin を本書の始まり方の `Refused`（恒久の拒否）として返し、本書の入口と依頼の処理は `Refused` で止まる（入口は `Blocked`、依頼は Warning を出して消す。毎秒の再試行にならない）。#222 の D-3・§2.8 を「読めない pin は `Start(trigger)` の `Refused`」に揃えることを求める（S4-3d の Phase B が `Start(trigger)` の `Refused` の枝に pin の読みの失敗を足す。本書が先に merge するので、枝の置き場所は本書が作る）。pin がある時に既存の候補と pin が違う Play を pin が拘束するか（#222 の D-4。横断計画レビュー P2 の 3 つ目）は S4-3d の問いで、本書の取得のきっかけ（判定が `NoVerifiedCandidate` の時だけ）と D-3 の順はどちらの答えでも変わらない（拘束するなら S4-3d が候補の段で pin と違う候補を候補にせず、判定が `NoVerifiedCandidate` になってから本書の取得が pin で走る）。
- S4-V: `Invoke-ScenarioCommand`、Editor の再起動、読む `eval` の reload をまたぐ読み直し（§9.1 の (b)）。本書が実の使い方を確かめ、D-8 の拒否を足す。S4-4c は本書より先に merge し（PR #226）、基盤を変えずに (b) の読み直しを使った（program §8 の S4-4c の行）。本書の Phase B は基盤のその部分を足さずに使う（X-9 を採用）。
- Phase B の順: program の既定（S4-3b → S4-3c → S4-3d の直列）に従う。S4-3b は merge 済みで、base `f0bad7c0` はその後の `develop`。本書の Phase B は始めに `develop` が `f0bad7c0` から進んでいないかを見て、進んでいれば base を取り直し、§1 の現況と §3 の行数と下の member の一覧を確かめ直す。検証は手元の directory の取得元だけで組み、LAN に依らない。

**Phase B が変える file・member（共有の file は member で書く）:**

- `ContentAcquireLauncher.cs`（S4-3b・S4-3d と共有）: `ContentAcquireOutcome` に `trigger`・`operationId` と合流の key の欄（`ContentAcquireKey` の 5 つの値。⑤ の比べ直しに使う）。新しい internal の始まり方の型（`ContentAcquireStartKind` の `Started`・`Joined`・`Deferred`・`Refused` と、操作（番号と id）・待つべき走っている操作の id（`Deferred` のうち合流の key が違う操作が走っている時だけ。Editor が忙しい時は空）・理由を持つ結果。5 巡目の W-5 を採用）。`ContentAcquirePorts` に reload の保留の口（`HoldReload`、`Func<IDisposable>`）。`Start(ContentAcquirePorts)` を始まり方を返す `Start(ContentAcquirePorts, string trigger)` にし（`Admit` の `Reject` と Editor の忙しさは `Deferred`、`TakeSnapshot` の例外は `Refused`）、`Started` の時だけ保留を取る。public の `Start()` と internal の `Start(ContentAcquirePorts)`（既存の `ContentAcquireLauncherTests` が約 20 か所で呼ぶ）は、`Manual` で新しい overload を呼んで今と同じ番号と直近の結果を返す wrapper として残す（AC4c。5 巡目の W-2 を採用）。番号を使い、直近の結果に `Rejected`・`Failed` を置き、`#<番号> end state=…` の log を出すのは `Started`・`Joined` の操作と、この 2 つの wrapper の `Deferred`・`Refused` だけで、internal の `Start(trigger)` の `Deferred`・`Refused` は番号を使わず直近の結果を変えず、`[ContentAcquire] <trigger> deferred|refused: <理由>` の 1 行だけを出す（窓の直近の結果を入口や依頼の拒否で上書きしない。5 巡目の W-8 を採用）。`RunAndStore` の終わりで結果を `ContentAcquireOutcomes` に保存し、走っていない状態にしてから、`await` を挟まずに保留を離す（全ての経路で 1 回）。`DefaultPorts`（保留の実物）。新しい internal の `Start(string trigger)`・`RunningOperationId`（走っている操作の id。無ければ空）・`TryGetOutcome(string operationId)`（`ContentAcquireOutcomes` を読む）・`SameInputsAsNow(string operationId)`（その操作の key と今の設定の key を `Admit` で比べる）。`Admit`・`ContentAcquireKey`・`RunAsync`・`Fill`・`Describe`・`LoadSettings`・進捗は変えない。
- `ContentAcquireOutcomes.cs`（新規）: id ごとの結果を `SessionState` の `OSM.ContentAcquire.Outcomes.v1` に直近 8 件まで保存し読む（§3）。
- `PlayEntryInterceptor.cs`（S4-3b・S4-3d と共有）: `Transaction` の port の初期化（取得の口）、static constructor（record が `Acquiring` なら閉じる）、新しい internal の `IsEntryIdle` と `AbandonWait`（窓の「Stop waiting for Play」が呼ぶ）。`CollectFacts` と `SelectUnlessAcquiring` は変えない（S4-3b の D-8 の条件は残す）。revision 1: port `ScriptReload` の配線（`ScriptReload = ReadScriptReloadState`）と、internal の `ReadScriptReloadState()`（reflection の解決を例外を出さずに static に保持して読む）・`ClassifyScriptReload`（Unity 無し。D-10）。`IsCompilingOrUpdating` の配線は変えない。
- `PlayEntryTransaction.cs`（revision 1）: enum `ScriptReloadState`（`None`・`Pending`・`Unreadable`）、`PlayEntryPorts.ScriptReload`（既定は `None`）、`TickAcquiring` の ① の条件、相 `WaitingForTick` の判定が介入の時の `Pending` の止まり（`Proceed` の前）。この 2 か所の他で port を読まない。
- `PlayEntryDecision.cs`（revision 1）: const `ScriptReloadPendingNotice`・`ScriptReloadUnreadableNotice`、「状態が変わった」の計画（`AcquisitionStateChanged`）が理由に足す文の引数（省略できる。既存の 2 つの呼び手は変えない）、取得を待たない tick の止まる計画。`Decide` は変えない。
- `PlayEntryWindow.cs`（S4-3b と共有）: `DrawSelection` の無効の条件（入口が取得を待っている間も RunPurpose と経路を変えさせない）、`DrawDocument` に record の取得の欄の行、`DrawAcquisition` に「取得の間は script の reload を保留する」の 1 行と、入口が取得を待っている間は「Acquire content」を無効にする条件と「Stop waiting for Play」のボタン（D-4 の (c)）。進捗の行（S4-3b）には触れない。
- `PlayEntryCandidates.cs`・`ContentBaseSelection.cs`・`ContentOriginSettings.cs`・`PlayerOverlay*.cs` は変えない。

### 2.10 owner の裁定を待つ項目と、決定済みの項目

**owner の裁定（2026-11-30 に全て推奨案のとおり承認）:**

| ID | 何を決めるか | 推奨案 | 理由 | 認めない時にどうなるか |
|---|---|---|---|---|
| O-1 | 目的・利用者の 2 欄の文言（横断計画レビューは「取消の UX の明確化の後に承認」を推奨した） | 今の文言のまま承認する。取消の UX は D-4 の 3 つの操作（2 度目の押下は重複の抑止、窓の取得の Cancel は取得の全体の取消、窓の「Stop waiting for Play」はこの Play の待ちだけを捨てて取得は続ける）に決めた | program の S4-3c の行の問いと §4.3 の入口の 3 条件を、利用者の言葉（取得の操作を覚えなくてよい、取れなければ理由で止まる）で書いた。取消の 3 つの操作は文言の「理由を示して止まる」の中で分けられ、文言を変えずに済む。A2 の目的レビューも文言を問う指摘を出さなかった | 文言を直して目的レビューを 1 回やり直し、設計（§2）を照合し直す。凍結は遅れる。D-4 の (c) を認めない時は、ボタンと AC5b を外し、Play をやめるには取得の Cancel（依頼の取得も消える）を使う形に戻す |
| O-2 | 遊べる Player の入口が base の install を代わりに行うことの行き先（S4-3a の振り分けでは S4-3c） | S4-3d-2（S4-3d の A1 が足した案の行）へ移す。S4-3d の O-1 と一緒に裁定し、受け取る側の記載は #222 の修正で S4-3d-2 の行に足す | 変えるのは S4-3d-2 が持つ `PlayerOverlayLaunch` の base の段で、確かめに遊べる Player の build が要る。本書の他の検証は Player を使わない | 本書か S4-3d の O-1 のどちらかが認められなければ、S4-3c-3 として遊べる Player の build を使う別の行にする。本書に入れると本書の検証に Player の build が加わる |
| O-3 | program §4.2 の 4 行目（`Menu → Game` の先読み）の所有 | revision 全体の先読みは本書の「Play を押した時の取得」で答え、Play を始めてから取る要求の時点の先読みを S4-4b の入力にする。本書の Phase D の harvest で、program の S4-4b の行の入力に 1 項として足し、§4.2 の表の所有の欄を直す（横断計画レビューの条件「後者を S4-4b へ確実に渡す」を harvest の項目にした） | revision 全体の配布では、Play に入れた時点で次の content も手元にあり、ゲーム中に止まる困りごとが起きない。残りを後から取る先読みは要求の時点の install（S4-4）が出来てから意味を持つ | 本書が先読みの仕組みを作ることになり、要求の時点の install を持たない今は試す方法が無い（作っても検証できない） |
| O-4 | program の S4-3c の行の gate にある「cache の掃除」の行き先 | known-good の昇格の呼び手・壊れた install を直す操作・U11 の (t) と一緒に S4-3c-2 へ送る。開始は S4-3c の Phase D の後 | どれも「cache に何を残すか・どう直すか」で、取得のきっかけと独立に変わる。今の install の容量の確保が budget を超える分を消すので、きっかけを足しても cache は際限なく増えない | 本書に掃除の入口・昇格の呼び手・直す操作が加わり、問いが 2 つになる（§2.7 の契機 1）。risk と検証の case が増える |

**revision 1 の owner の裁定（2026-12-01、chat。O-5・O-6 とも推奨案のとおり承認。凍結はまだ行わない、との指示）:**

| ID | 何を決めるか | 推奨案 | 理由 | 認めない時にどうなるか |
|---|---|---|---|---|
| O-5 | Play に入った直後の domain reload で Content Directory の解除が crash することの行き先（§2.8 の 1 行目） | 本書では直さず、program §8 の「後続へ送る入力」に優先度の低い項として足す（持ち主は、Content Directory の登録の寿命を次に触る行。今の候補は S4-4b）。本書は D-10 で、取得の保留が作る入口だけを閉じる | crash するのは Unity の native と Framework の登録の解除の順で、本書が変えない所（`unity/Assets/OneStarMaker/`）にある。落ち着いた Play の中の reload は crash せず（SP-D）、範囲は「入った直後」に限られる見込み。保留が作る道は、待ちの後（D-10 の (1)）と待たない tick（同 (2)）の両方で閉じる。保留と関係の無い reload は次の frame で処理され、Play の押下と重なる窓は狭い | 本書に Framework の登録の解除の修正と、その検証（Scene を載せた Play の reload の fixture）が加わる。Framework の変更は §4 の owner の判断へ戻す条件に当たり、risk と期限が変わる |
| O-6 | D-10 の読みが `Unreadable` の Unity の版で、取得を待たない tick（D-10 の (2)）を止めずに進める事（その版では (2) の順の crash が残る。外部計画レビューの E4） | 止めずに進める。今の版（6000.6.9f1）は読める。読めなくなった時は AC6b の (1) の test が全 EditMode 回帰で落ちるので、Unity を上げる作業の中で気づける | 止める側に倒すと、読めない版では経路 Built 系統の全ての Play が止まり、Play ボタンから起動できる（目的の 3 条件の 1 つ）を失う。残る穴は「保留の間に script を変え、押下の次の tick が取得の終わりと同じ frame に来る」順だけ | D-10 の (2) も `Unreadable` で止める形に直す（AC6c の `Unreadable` の例が逆になる）。読めない版では Play に入れなくなるので、その版へ上げる前に別の読み方を用意する必要が出る |

**決定済みの項目（担当の決定と理由）:** Play を押した時の取得は候補が無い時だけ（§2.2）。待ちは tick で番号を見る（D-2）。取得の後は判定をやり直し、介入以外は止める（D-3）。取得の途中の reload は保留し、途切れた Play は起動と reload の後に閉じる（D-5）。hook の公開入口は依頼の file を書く script で、Editor が閉じていれば次の起動の後に処理し、batch の入口は作らない（D-6）。VCS の hook の file は repo に置かない（D-6）。基盤は checkout を使わない case の外部 command を拒む（D-8）。S4-3a の driver は変えない（D-9）。測定の 3 項目は調査記録のまま（§2.7 の契機 2）。 A3 の後の再レビュー: G の観点（責務・依存・寿命）は、外部計画レビューの修正が新しい file・状態・公開面を足していない（処理中の file の名前、log の 1 行、launcher の key の関数だけ。key の関数は 4 巡目で S4-3b の `ContentAcquireKey` と `Admit` に置き換えた）ので行わない。V の観点（不変条件・受け入れ条件・検証経路）は、外部計画レビューの 2 巡で同じ観点を見た（§5.1）ので、A2 の V の再レビューは行わない。4 巡目（横断計画レビュー）の修正は新しい file・型・利用者の操作を足したので、G と V を兼ねた確かめを 5 巡目として行う（§5.1）。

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

- revision 0: なし（O-1〜O-4 は 2026-11-30 に承認済み。同日に A3 凍結）。revision 1: O-5・O-6 は 2026-12-01 に承認済み。残るのは owner の凍結判断だけ。
- Unity の `EnterPlaymode` の要求が受理されない条件の網羅（N1 の未確認）。

## 3. 責務マップ

| file | 責務（1 文） | 変更理由 | 所有者・寿命 | 依存 | 公開面 | テスト境界 | 配置の理由 | 行数（今 → 予想） |
|---|---|---|---|---|---|---|---|---|
| `SampleGame/DependOnAll/Editor/Build/PlayEntryTransaction.cs` | Play の取り消し → 待ち → 判定 → 適用 → 再 Play の順を持つ状態機械 | Play の入口の順の変更（取得の待ちの相） | 入口の 1 回の介入の間（メモリ、reload で消える） | 直接の Unity の I/O は無い。判定（`PlayEntryDecision`）と計画・facts の型を直接使い、副作用は port 越し | internal | 単体で全ての順（port の差し替え） | 既存の順の持ち主。取得の待ちは順の 1 段で、別の class に出すと「いつ再判定するか」が 2 か所に分かれる。待ちを捨てる口（D-4 の (c)）も同じ順の 1 段 | 239 → 約 335（+40%）。500 未満。順の 1 責務 |
| `…/PlayEntryInterceptor.cs` | Unity の Play ボタンの配線と Editor の事実・副作用の実物 | port の実物の追加、reload の後の record の閉じ | Editor の process（static） | `ContentAcquireLauncher`、`PlayEntryRecord`、Unity | internal（`IsEntryIdle`・`AbandonWait` を足す） | 実物は実機（E 系列）、規則は transaction と record の単体 | 今の配線の場所 | 303 → 約 335 |
| `…/PlayEntryRecord.cs` | 1 回の Play の policy と record（`SessionState`） | record の欄（取得の欄、状態 `Acquiring`）と、その保存 | Editor の process（`SessionState`、reload をまたぐ） | Unity の `SessionState` | internal | 欄の読み書きは既存の `PlayEntryRecordTests`（実の `SessionState`）。途切れた待ちを閉じる判断は持たない（下の `PlayEntryDecision` の純粋な関数が決め、record は渡された計画と写す結果を保存するだけ） | record の唯一の持ち主 | 445 → 約 485。500 を超えたら警報。分けない（足すのは欄と保存の口で、既存の保存・表示・log の解釈の混在は既存由来。新しい判断は外に置いた） |
| `…/PlayEntryDecision.cs` | 判定表と計画の型 | D-3 の ①〜⑦ のうち止まる段の計画（状態が変わった（元の rule と理由つき）、設定が変わった、取得の結果つきの `NoVerifiedCandidate`、候補の後の拒否の行に取得の結果を 1 行足す、結果が見えない）と、reload の後に record の値から途切れた待ちを閉じる計画を返す関数 | 値だけ | 直接の Unity の I/O は無い。Framework の Editor・Runtime の型（`ContentInstallResult` など）と `UnityEngine` の型を参照する（`:6-8`、`:78`。既存） | internal | 単体（Unity の I/O 無し） | 止まる計画の文と回復の値を判定表と同じ所に置く（回復の値の完全一致を 1 か所で守る）。閉じる判断も「どの計画で止めるか」の規則 | 360 → 約 400。判定の行（`Decide`）は変えない |
| `…/PlayEntryWindow.cs` | 入口の観測 UI | 取得の欄の表示、選択の無効の条件、「Stop waiting for Play」のボタン | Editor の窓 | record、launcher、入口の `AbandonWait` | internal | 実機の目視は求めない（表示は record の値の写し。ボタンの規則は transaction の単体） | 今の窓 | 241 → 約 270 |
| `…/ContentAcquireLauncher.cs` | 1 回の取得の操作の始め方と結果 | きっかけの名前、始まり方の区別、reload の保留、操作の id | 走っている操作は static（reload の保留で寿命を取得の終わりまで延ばす） | Runtime の `ContentAcquisition`、`ContentAcquireOutcomes`、Unity | public の class（足す member は internal） | 単体（`ContentAcquireLauncherTests`。始まり方の 4 種、保留の port を数える） | 取得の操作の持ち主。保留は操作と同じ寿命の延長。始まり方は `Admit` と設定の読みの答えを写すだけ | 476 → 約 510（500 を超える。id ごとの結果の保持は寿命（Editor の process）と保存先（`SessionState`）が操作（domain の static）と違うので下の新しい file へ分け、ここに残すのは始まり方・保留・id。超えた分は既存の S4-3b の合流・進捗の code と同じ「1 回の操作の始め方」の責務で、分けない） |
| `…/ContentAcquireOutcomes.cs`（新規） | id ごとの取得の結果を `SessionState` に直近 8 件まで保存し、id で読む | 結果の保持の形と件数 | Editor の process（`SessionState`、reload をまたぐ）。書くのは launcher の `RunAndStore` だけで、待ち手は読むだけ。解放は件数で押し出す | Unity の `SessionState`（読み書きの口を差し替えられる） | internal | 単体（保存の口を差し替えて「後の操作の後でも前の id を読める」「9 件目で最古が押し出される」） | launcher の static の状態と寿命が違い、record（`PlayEntryRecord`）とも持ち主が違う（取得の結果は 3 つのきっかけに共通） | 新規 約 70 |
| `…/ContentAcquireRequests.cs`（新規） | 取得の依頼の file を処理中の名前へ rename して取り、idle の時に取得の操作を 1 回始め、終わったら処理中の file を消す。（reload の行は launcher の初期化が出す） | 依頼の形と処理の規則 | 依頼の file（元の名前と処理中の名前。`UserSettings/`、処理の終わりまで。reload と起動の後は処理中の file を元の名前へ戻して処理し直す）。メモリに持つのは待っている操作の id だけ（reload で消えても file が残る） | launcher、入口の `IsEntryIdle`、Unity | internal | 規則は単体（file の口・時刻の口・idle の口・launcher の口を差し替え）、実物は実機 E-C4・E-C5 | 入口とも launcher とも変更理由が違う（依頼の形と消す規則）。Unity の配線と規則を同じ file の ports の型で分ける（`ContentAcquirePorts` の流儀） | 新規 約 180 |
| `tools/content-acquire-request.ps1`（新規） | 依頼の file を project の `UserSettings/` に別名から置き換えて書く公開入口 | 依頼の形 | 呼び出しの間 | なし（pwsh だけ） | script の引数 `-ProjectPath` | offline test | U7 の「`tools/` の script」。host の file の形なので SampleGame の checkout の `tools/` | 新規 約 60 |
| `tools/content-acquire-request.tests.ps1`（新規） | 上の offline test | 同上 | — | — | — | Unity 無し | `tools/<名前>.tests.ps1` の既存の置き方 | 新規 約 100 |
| `tools/Harness/Scenario.psm1` | 実機の検証の基盤の公開関数 | `Invoke-ScenarioCommand` の checkout を使わない case の拒否（D-8） | run | — | 公開関数の引数は変えない | 基盤の offline test | 基盤の契約の持ち主 | 879 → 約 885（既に 500 超。既存。今回の増分は 1 関数の数行で、分ける理由にならない） |
| `tools/Harness/README.md` | 基盤の契約 | 「scenario の書き方」の外部 command の行（`:174`）と実機で通した操作の行（`:173`） | — | — | — | — | 契約の正本 | 数行 |
| `tools/Harness/tests/Scenario.Tests.ps1`・`ScenarioDriver.Tests.ps1` | 基盤と driver の offline test | 拒否の test、本書の driver の走査の列と `-DryRun` の順 | — | — | — | Unity 無し | 既存の置き場 | 587 → 約 617（既に 500 超。基盤の外部 command の test の隣に 1 件足すだけで、分けると基盤の test の fixture が 2 か所になる。分けない）、509 → 約 540（既に 500 超。driver の走査の列に 1 行と `-DryRun` の順の 1 件で、既存の driver の test と同じ形。分けない） |
| `tools/s43c-acquire-triggers.ps1`（新規） | 本書の E 系列の case の列 | 本書の検証 | run | `Scenario.psm1` だけ | driver の引数（`-RunId`・`-Only`・`-DryRun`・`-Commit`・`-XRoot`・`-YRoot`） | `-DryRun` の offline test | S4-3a の driver と同じ置き場と形 | 新規 約 450 |
| test（新規）`SampleGame/Tests/Editor/Build/PlayEntryAcquisitionTransactionTests.cs`、`ContentAcquireRequestsTests.cs`、`ContentAcquireOutcomesTests.cs` | 取得の待ちの順、依頼の規則、結果の保持の単体 | — | — | — | — | Unity の Play 無し | `PlayEntryTransactionTests.cs`（503 行）に足さず、`PlayEntryLocalEditsTransactionTests.cs` の前例で分ける | 各 約 280・200・60 |
| test（変更）`ContentAcquireLauncherTests.cs`、`PlayEntryRecordTests.cs` | 始まり方、保留の回数ときっかけ、record の欄 | — | — | — | — | — | 既存 | 455 → 約 520（500 を超える。S4-3b の合流・進捗の test と同じ fixture（signal で止める偽の取得の口）を使うので分けない）、294 → 約 340 |

- **revision 1 の増分（上の表の「行数」は revision 0 の A1 の予想。今の行数は revision 0 の実装の後、`67d77564`）:**

| file | revision 1 が足す物 | 配置の理由 | 行数（今 → 予想） |
|---|---|---|---|
| `…/PlayEntryTransaction.cs` | enum `ScriptReloadState`、port `ScriptReload`、① の条件、取得を待たない tick の介入の前の止まり | どちらも順の 1 段で、読む時点（待ちの後は facts を集め直す前、待たない tick は判定の後で `Proceed` の前）を順の持ち主が決める。enum は port の型なので port の隣 | 425 → 約 445 |
| `…/PlayEntryInterceptor.cs` | `ReadScriptReloadState()`（reflection の解決を例外を出さずに static に保持）と `ClassifyScriptReload`（Unity 無し）、port の配線 | 「Editor の事実の実物」の持ち主。別の file・型を作らない。Unity の非公開の口への依存はこの file の 1 か所に閉じ、関数の名前と AC6b の test で探せる | 336 → 約 365 |
| `…/PlayEntryDecision.cs` | 2 つの文の const、「状態が変わった」の計画の理由に足す文の引数、取得を待たない tick の止まる計画 | 止まる計画の文の持ち主 | 454 → 約 470 |
| test（変更）`PlayEntryAcquisitionTransactionTests.cs` | AC6 の ① の例（`Pending`・`Unreadable`・`None`）と AC6c の例 | 取得の待ちの順の単体の置き場（AC6c は同じ fixture の port を使う） | 568 → 約 640（既に 500 超。同じ fixture を使うので分けない） |
| test（新規）`SampleGame/Tests/Editor/Build/PlayEntryScriptReloadTests.cs` | AC6b の (1)（実 Editor の解決）と (2)（Unity 無しの関数） | transaction の fixture を使わず、落ちた時に「Unity の口が変わった」と名前で分かる | 新規 約 50 |
| `tools/s43c-acquire-triggers.ps1` | E-C7 の手順（§4 の revision 1 の順の 3）: 証拠の名前の接頭辞、reload の後の読み、もう一度の Play、Editor の終了で待ちを抜ける事 | 本書の driver | 667 → 約 720 |
| `tools/Harness/tests/ScenarioDriver.Tests.ps1` | E-C7 の `-DryRun` の順が変わる分 | 既存の置き場 | 数行（順が変わらなければ変更なし） |

- revision 1 は、新しい状態・保存先・公開面・asmdef の参照を足さない。足す依存は Unity の非公開の口 1 つ（reflection。compile の時の参照ではない）。
- namespace: 新しい C# は既存の `SampleGame.DependOnAll.Editor.Build`、test は `SampleGame.Tests.Editor.Build` を継ぐ（同じ入口と取得の操作の仲間で、asmdef も同じ）。
- 新しい公開 API: なし（Framework）。SampleGame の public の class `ContentAcquireLauncher` に足す member は internal で、public の `Start()`・`Cancel()`・`LastResultJson`・`LastOperation`・`IsRunning` の契約は変えない。
- asmdef の参照: なし。
- 新しい状態: transaction の相 `Acquiring`（メモリ）、record の状態 `PlayEntryState.Acquiring` と取得の欄（待っている id と始まり方を含む。`SessionState`。enum は名前で保存し末尾に足す）、結果の欄 `trigger`・`operationId`・合流の key の 5 つの値、始まり方の型（戻り値だけで保存しない）、id ごとの結果（`SessionState` の `OSM.ContentAcquire.Outcomes.v1`、直近 8 件）、依頼の file（`UserSettings/OSMContentAcquireRequest.json` と処理中の名前 `OSMContentAcquireRequest.processing.json`）、reload の保留（取得の操作の寿命）。`SceneState` には触れない。

## 4. 実装計画

- 変更対象: §3 の file。
- 順序:
  1. `ContentAcquireLauncher` と `ContentAcquireOutcomes`: 始まり方（AC4c）、`trigger`・`operationId`・合流の key の欄、id ごとの結果の保存、`RunningOperationId`、`TryGetOutcome`、`SameInputsAsNow`、reload の保留と解放（結果の保存の後）、単体 test。
  2. **初期 gate（横断計画レビュー P1-3、6 巡目の R-2 を採用）:** driver `tools/s43c-acquire-triggers.ps1` の S0・P1・E-C6・E-C6b だけを先に作り、B の session が E-C6 と E-C6b を 1 回ずつ走らせる（発見用。判定の入力にしない。読み方と barrier は AC8）。**3 以降へ進むのは、両方の case が AC8 の (b) に当たった時だけ。** どちらかが (a) か (d) の印の不一致に当たったら、3 以降に進まず §4 の差し戻しの最初の条件で Phase A へ戻す。(c)（未観測）か、印の不一致でない (d)（end が `Acquired` 以外、end の後に reload の行が出ない）なら、case の手順を直してその case を 1 回だけ撃ち直す。撃ち直しても (b) にならなければ、前提が未確認のまま投資しないため 3 以降に進まず、観測と理由を §6 に書いて owner の判断へ戻す（停止。B の範囲で gate を外さない）。S4-3b の merge から取得の本体は thread pool の上で走るので、保留の無い今の製品でも取得の途中の reload の窓はある。この gate は本書の保留が窓を閉じるかを、他の段を作る前に見る。
  3. 基盤: `Invoke-ScenarioCommand` の拒否と offline test、README の 2 行。
  4. `PlayEntryRecord`: 状態 `Acquiring`、取得の欄、渡された計画と結果の保存、単体 test。閉じる判断は置かない。
  5. `PlayEntryDecision` の止まる計画（取得の結果つきの `NoVerifiedCandidate`、状態・設定が変わった、結果が見えない、`Refused`、待ちをやめた）と、reload の後に閉じる計画を返す関数、`PlayEntryTransaction` の相 `Acquiring`・待ちを捨てる口・port、単体 test（新しい file）。
  6. `PlayEntryInterceptor` の配線と初期化の閉じ、`PlayEntryWindow`。
  7. `ContentAcquireRequests` と単体 test、公開入口の script と offline test。
  8. driver の残りの case、走査の列と `-DryRun` の test。
- **revision 1 の実装（revision 0 の実装 `67d77564` の上。上の 1〜8 はやり直さない）:**
  1. `ScriptReloadState` と port、`PlayEntryInterceptor` の `ReadScriptReloadState()`・`ClassifyScriptReload`・配線、`PlayEntryScriptReloadTests`（AC6b）。
  2. `PlayEntryDecision` の const と計画、`TickAcquiring` の ①、取得を待たない tick の止まり、`PlayEntryAcquisitionTransactionTests` の例（AC6、AC6c）。
  3. driver の E-C7（A2 の V4 を採用）: (a) `Invoke-Play` の証拠の名前に接頭辞の引数を足す（同じ case で 2 回呼ぶと、基盤が同じ名前の保存を拒むため）。(b) barrier を放した後、`[ContentAcquire] domain initialized` の行を待ってから record・`isPlaying`・取得の結果を読む（今の `Read-PlayOutcome` は `Blocked` の行の約 3 秒後に読むので、reload の前か最中に当たりうる）。(c) その後にもう一度 Play を押して読む（AC9 の (v)）。(d) log の行を待つ段は Editor の process の終了を見て抜ける（crash の時に期限まで待たない）。(e) reload を求める送る `eval` が、要求の直前と直後の `ReadScriptReloadState()` の値と、解決した method の署名を返す（AC6b の (4)）。crash した時も、それまでの値と log の該当の行を証拠に残す。`ScenarioDriver.Tests.ps1` の `-DryRun` の順が変われば直す。
  4. Editor の compile の確認と、発見用の E-C7 の 1 回（B の session。判定の入力にしない）。期待は AC9 の枝 (a)（bfix1 では待ちの tick が保留の解除と同じ frame にあった）。枝 (b) だった時は、そう §6 に書いて先へ進む。record が `EnteredPlay` になるか crash したら、5 へ進まず下の差し戻しの条件で Phase A へ戻す。未観測（送る eval の応答が `True|Acquiring` でない）なら手順を直して 1 回だけ撃ち直し、それでも未観測なら観測を §6 に書いて owner の判断へ戻す。
  5. 票を動作確認へ向ける。
- Phase B から Phase A へ差し戻す条件:
  - reload の保留（D-5）が compile か `RequestScriptReload` の reload に効かないと分かった時（E-C6・E-C6b を含む）。
  - revision 1: D-10 を入れた後も、E-C7 で入口が Play に入る（record が `EnteredPlay`）か Unity が crash する時（読みが保留の下の要求を拾わない、または読みと Play の間に別の道がある。D-10 の前提の反証）。
- Phase B を止めて owner の判断へ戻す条件: 初期 gate の撃ち直しの後も E-C6 か E-C6b が (b) にならない時（§4 の順の 2）。
  - Framework（`unity/Assets/OneStarMaker/`）、asmdef、新しい公開 API の変更が要る時。
  - 判定表の行（`PlayEntryDecision.Decide`）を変える必要が出た時。
  - `ContentAcquireLauncher` が、§2.9 の member の一覧の外（`Admit`・`ContentAcquireKey` の意味を含む）を変えないと本書の口を足せない時。
  - §3 に無い file・状態・所有者が要る時。
- 対象外を維持する方法: `PlayEntryCandidates.cs`・`ContentBaseSelection.cs`・`ContentOriginSettings.cs`・`PlayerOverlay*.cs`・Framework に差分が無いことを AC12・AC15 の機械検査で見る。pin を渡さない（`ContentAcquisitionRequest` を入口と依頼が作らない）。

## 5. テストとレビュー計画

- 単体テスト:
  - `PlayEntryAcquisitionTransactionTests`: AC1（3 経路）、AC2、AC3（10 の終わり方の表）、AC4（同じ key の `Joined`・key が違う先行の待ちの後の自分の取得）、AC4b（結果が見えない、窓のボタンの無効）、AC5、AC5b（待ちを捨てる。取得の Cancel を呼ばない、後の取得の終わりで Play しない）、D-1 の `Refused`・判定から `Start` までの `Deferred`、AC9 の閉じる関数、AC6（前の行の全てで始めず待たない、D-3 の ①〜⑦ の各段に 1 つと重なりの 4 つ。具体は AC6 の単体の例）、AC7（tick の番号）。
  - `ContentAcquireLauncherTests`: AC4c の始まり方（Editor が忙しい → id の無い `Deferred`、key が違う操作が走っている → その id を持つ `Deferred`、internal の `Deferred`・`Refused` が番号を使わず直近の結果を変えない、設定の読みが投げる → `Refused`、`Started`、同じ key → `Joined`、public の `Start()` の番号と直近の結果が今と同じ）、AC8 の保留の取得と解放（成功・失敗・例外・取消、`Deferred`・`Refused`・`Joined` は取らない）、`trigger`、`RunningOperationId`、`SameInputsAsNow`（cache root を変えた後は偽、設定の読みが投げたら偽）。
  - `ContentAcquireOutcomesTests`: 後の操作が結果を書いた後でも前の id を読める、9 件目で最古が押し出される、読めない値は無いとして読む。
  - `PlayEntryScriptReloadTests`（revision 1）: AC6b の (1) と (2)。`PlayEntryAcquisitionTransactionTests` に AC6 の ① の revision 1 の例と AC6c の例。
  - `PlayEntryRecordTests`: 取得の欄、閉じた結果の保存と読み（閉じる判断の単体は `PlayEntryAcquisitionTransactionTests` に置く）。
  - `ContentAcquireRequestsTests`: AC10 の規則（無い、idle・idle でない各条件、rename して始める、`Deferred` → 元の名前へ戻す（元の名前に新しい依頼がある時は処理中を消す）、`Refused` → 処理中を消して Warning・次の poll で始めない、`Started`・`Joined` → 結果 `Rejected`・`Failed` → 処理中を消して Warning・次の poll で始めない、`OutcomeUnavailable` → Warning と元の名前への戻し、待っている id の結果を poll の間隔に依らず次の tick で読む、処理中に書かれた新しい依頼が次に処理される、戻す rename の直前に新しい依頼が現れる競合と、宛先以外の rename の失敗（AC10 の競合を注入する単体）、起動と reload の後の処理中の file の戻し、形が読めない、版の違い、poll の間隔、）。
  - `tools/content-acquire-request.tests.ps1`: 書く場所、呼び出しごとの一時名からの置き換え、同時の 2 つの起動（AC10）、project でない path の拒否、欄。
  - 基盤: `Scenario.Tests.ps1` に AC13 の拒否、`ScenarioDriver.Tests.ps1` に本書の driver の走査と `-DryRun` の case の順。
- 差し戻し中の起点 `-Filter`: `SampleGame.Tests.Editor.Build.(PlayEntryAcquisitionTransactionTests|PlayEntryScriptReloadTests|PlayEntryTransactionTests|PlayEntryLocalEditsTransactionTests|PlayEntryDecisionTests|PlayEntryRecordTests|ContentAcquireLauncherTests|ContentAcquireOutcomesTests|ContentAcquireRequestsTests|ContentBaseSelectionTests|PlayEntryCandidatesTests)`。基盤と script の offline test（pwsh）。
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
| E-C3 | Y | 空の cache、取得元 X → 1 つの送る `eval` で `ContentAcquireLauncher.Start()` と `EnterPlaymode()` を続けて呼ぶ | record の取得の欄が「待った操作の番号（きっかけ `Manual`、始まり方 `Joined`）」、`EnteredPlay`、Title の記録が P1、「取得が走っている」「cache を読めない」の理由が無い（AC4）。待った操作の欄が無ければ未観測（合格にしない） |
| E-C4 | Y | 空の cache、取得元 X、Editor は idle → `Invoke-ScenarioCommand` で Y の `pwsh tools/content-acquire-request.ps1` → 取得の結果が `Request`・`Acquired` になるまで読む → Play | 依頼の file が元の名前・処理中の名前とも無い（AC10）、取得の結果が `Request`・`Acquired`・P1、続く Play の record の取得の欄が空で `EnteredPlay`・Title が P1（AC10、AC11 の非退行の側） |
| E-C5 | Y | 空の cache、取得元 X、Editor を起動しない → script → 2 つの名前の file の有無を保存 → Editor を起動 → 取得の結果を読む → Editor を止める | AC10 の実機の条件（起動の前に元の名前がある・処理中の名前が無い、起動の後の取得の結果が `Request`・番号 1・`Acquired`、両方の file が無い）（基盤の Editor の再起動の初回の実使用） |
| E-C6 | Y | 空の cache、取得元 X → 1 つの送る `eval` で印（AC8 の置き場所）を置き、barrier の上で取得を始め（AC8）、入ったの印を読んでから `EditorUtility.RequestScriptReload()` を呼ぶ → `IsRunning` が真の間に読む `eval` で印を 1 回以上読む → 送る `eval` で barrier を放す → reload の後の読む `eval` で cache と選んだ base の記録を読む | AC8 の (a)〜(d)（本書での reload をまたぐ読み直しの初回の実使用。Phase B の初期 gate でも 1 回走らせる。§4） |
| E-C6b | Y | E-C6 と同じ。ただし reload の要求は実 compile（Editor の asmdef の下に一時の probe の `.cs` を書いて `AssetDatabase.ImportAsset`。probe は管理する file） | AC8 の (a)〜(d)（実 compile の保留。Phase B の初期 gate でも 1 回走らせる。§4） |
| E-C7 | Y | 空の cache、取得元 X → AC8 と同じ barrier の上で取得を始める（きっかけ `Manual`）→ 入ったの印を読む → Play（入口は同じ入力の取得に合流する。`Joined`）→ record が `Acquiring` になるまで読む → 1 つの送る `eval` で `IsRunning` と transaction の相と `ReadScriptReloadState()` を読んでから `RequestScriptReload()` を呼び、もう一度 `ReadScriptReloadState()` を読んで、読んだ値と解決した method の署名を返す（AC6b の (4)）→ barrier を放す → `[ContentAcquire] domain initialized` の行を待つ → 読む `eval` で record・`isPlaying`・取得の結果を読む → もう一度 Play → record と Title の load の記録を読む（revision 1。手元の取得元の取得は数秒で終わるので、barrier で待ちの間を作る。AC9 はきっかけを問わない） | AC9 の実機の条件 (i)〜(v)（通った枝 (a)・(b) を記録に残す）と AC6b の (4)。crash した run も、それまでの値と log の該当の行を証拠に残す |
| E-C8 | Y | E-C1 の cache（P1 が install 済み）→ Play | record の取得の欄が空、log の Play の区間に `[ContentAcquire] … start` が無い、`EnteredPlay`（AC11） |
| Cleanup | なし | 外部 root を消し、管理する file を戻す | 記録だけ（外部 command を走らせない） |

  - 実機の観測が取れなかった項目は理由つきで record に残し、合格に数えない。driver は合否を判定しない。
- 未知の操作経路の疎通結果と、必要な検証支援・確認地点: (1) Editor を閉じた状態からの再起動（E-C5）と、読む `eval` の reload をまたぐ読み直し（E-C6・E-C7）は、基盤の (b) の拡張点で実機では未確認。**未確認。初回確認は Phase C**（理由: Unity の起動を要する。担当: 判定 C の実行担当。確認地点: E-C5・E-C6 の最初の run。不成立の時: 基盤の不備なら本書の Phase B の範囲で基盤を直して offline test を付け、§9.1 を直す。製品の不成立なら §4 の差し戻し）。(2) `LockReloadAssemblies` が 6000.6.9f1 の compile と `RequestScriptReload` の reload を保留するか: **未確認。初回確認は Phase B の初期 gate**（§4 の順の 2。B の session が E-C6 と E-C6b を 1 回ずつ走らせる発見用の確認で、判定は Phase C の E-C6・E-C6b。gate を通らなければ B は先へ進まない。理由: D-5 は設計の前提なので、他の段を作る前に反証を見つける（横断計画レビュー P1-3）。不成立なら D-5 の前提の反証として Phase A へ戻す）。(1) の読む `eval` の reload をまたぐ読み直しは、program §8 の S4-4c の行によれば S4-4c の実機で使われたが、Harness README の実機の行は直っていないので、本書でも未確認として扱い、E-C6 の最初の run で確かめる。(3) 送る `eval` の中で `Start()` の後に `EnterPlaymode()`・`RequestScriptReload()` を続けた時に、取得が同じ `eval` の中で終わってしまわないか（空の cache の revision の全体の copy は非同期の読み書きを伴う）: E-C3 の record と log で分かり、終わってしまった時は未観測として扱う（E-C6・E-C6b は barrier で取得の途中を作るので当たらない。AC8）。(4)（revision 1）D-10 の読みが保留の下の reload の要求を拾うか、平常時と実 compile でどう読めるか: **部品は凍結の前のスパイクで見た**（§6「スパイク（revision 1 の A の入力）」。各 1 回。平常時は偽、保留の下の `RequestScriptReload()` の直後から保留を解いた直後まで真、reload の後は偽、実 compile では終始偽で `isCompiling` が真）。製品の入口を通した確かめ（保留の解除と同じ frame の待ちの tick が真を読んで止まるか）は **未確認。初回確認は Phase B の revision 1 の順の 4**（B の session の発見用の E-C7 の 1 回。判定は Phase C の E-C7。不成立なら §4 の差し戻しの条件で Phase A へ戻す）。
- 人間の判断が必要な条件: なし。
- 高コスト証拠: なし（Player の build、実 R2、人の観察を使わない。E 系列は判定 C の通常の実行）。
- A3 の照合の試行（phase-a.md）: **対象外。** 本書は合成 fixture の期待を A3 で凍結しない（期待値は判定 C の run の P1 の head の file から導き、期待値 file を作らない）。試行の条件「A3 で合成 fixture の期待を凍結するスライス」に当たらない。
- 判定 C の照合 script の方式: **判定 C の offline 実行**。判定 C の担当が、保存された原記録（record の JSON、取得の結果の JSON、cache の一覧、Editor の log、依頼の file の有無（元の名前と処理中の名前の 2 つ））の複製に対して自分の環境で照合する（資格情報・network を使わない）。期待値の導出規則: revision と digest は P1 の head の file の `revision` と `manifestSha256` から、`transport.json` の SHA-256 と一致することを確かめてから使う。E-C6・E-C6b・E-C7 の合否と未観測の読み方は AC8・AC9 に従う（log の順は行番号の大小で決める）。回復の値は `PlayEntryDecisionTests.cs:338` の値。期待値 file は作らない。
- 機械検査: `pwsh tools/docs-audit.ps1`、`pwsh tools/contract-audit.ps1`、AC12 の `git grep`、AC6b の (3) の `git grep`、AC15 の `git diff --name-only <base> <head>` と §3 の照合、`unity/Assets/OneStarMaker/` の `git diff --stat` が空。
- program §9.1 の利用者表の自分の行の確かめ直し: 構成を「2 つの worktree、X の batch の publish、Y の窓のある Editor の Play を押した時の取得、compile と domain reload をまたぐ取得、hook の公開入口（Editor が開いている時と閉じている時）」に、基盤に要る操作に batch の起動・設定 file の書き込み・Play 中の読み・静かな待ちと「checkout を使わない case の外部 command の拒否（本書が足す）」を、利用者が持つ物を「case の列、Play を押した時の取得と hook の case、照合する値」に直した（A1、2026-11-28）。
- A0/A1 主担当・モデル・ベンダー: Claude Code の subagent（Anthropic、Claude Opus 5.5）。行の境界と制約の決定・A3 の統合の確認は進行役の session（Anthropic、Claude Fable 5.2）。`develop` の取り込みと外部計画レビューの 4 巡目の反映（2026-11-30）は別の進行役の session（Anthropic、Claude Opus 5.5）。revision 1 のスパイク・起草・統合（2026-12-01）は進行役の session（Anthropic、Claude Fable 5.2）。
- C' 用に予約した担当・モデル・ベンダー: OpenAI の Codex CLI の、Phase A に関与していない新しい session（使える時）。使えない時は Anthropic の Claude の、Phase A・B・C に関与していない新しい session。xAI の Grok は 2026-12-05 以降は使えない（Cursor の契約の終了）ので予約しない（2026-11-30 に予約を改めた）。Google の系列は使えない。
- 独立性の強化条件を満たせない場合の理由: Phase A に Anthropic（主担当・外部計画レビュー）と OpenAI（A2）の両方が関与し、Phase A に関与していない系列が残っていない。C' は `独立性制約あり` とし、Phase A・B・C に関与していない session と blind audit bundle で最低条件を満たす。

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

**外部計画レビュー（4 巡目。横断計画レビュー、2026-11-29）:**

- 担当: owner が Draft PR #223 に投稿した横断計画レビュー（担当のモデルは本文に書かれていない）。入力版: 本書の commit `8ea33b7f` と、S4-3b（#221）・S4-3d（#222、`67ba3237`）・S4-4a の計画。Unity は実行していない。判定は「修正後に A3 凍結を推奨」。
- 反映の前に `develop`（`f0bad7c0`。S4-3b・S4-4a・S4-4c の merge の後）を branch に merge し、S4-3b の実 code で §1・§2.9・§3 を直した（§1 の「実測の方法」）。S4-3b の実 code の `Start` は拒否の時も番号を返し、合流の key（`ContentAcquireKey`）と `Admit` を持つので、P1-1 の区別と D-1 の比較の持ち方はこれに合わせた。
- 採否: 7 件中 7 件を採用（P1 が 3、P2 が 4）。owner の裁定の推奨（O-1〜O-4）は §2.10 に反映した。

| 指摘 | 要旨 | 採否 | 反映 |
|---|---|---|---|
| P1-1 | #222 の読めない pin は開始の前の拒否で id を返さず、本書の依頼の処理と組み合わせると毎秒の再試行になる。`reason` の頭で分けるのは診断の文字列を制御に使う。開始の結果を「開始・合流・一時拒否・恒久拒否」に分ける | 採用 | §2.1 の始まり方（`Started`・`Joined`・`Deferred`・`Refused`）、D-1・D-6・AC4c・AC10、§2.9 の S4-3d の項に #222 へ求める修正（読めない pin は `Refused`）。public の `Start()` の契約は変えない |
| P1-2 | Play の取消と取得の取消の区別が無い | 採用 | D-4 を 3 つの操作（2 度目の押下は重複の抑止、取得の Cancel、「Stop waiting for Play」）に分け、U2a・U2b、AC5b、§3 の窓と transaction の行。O-1 の推奨に取消の UX を書いた |
| P1-3 | reload の保留の成立を Phase C の初回より前に確かめたい。S4-3b の非同期化から reload の窓がある | 採用 | §4 の順の 2 に Phase B の初期 gate（launcher の保留の後に E-C6 を 1 回。不成立なら他の段を作らずに Phase A へ）。§5 の未知の (2) |
| P2-1 | 依頼は処理の時点の checkout を取る通知か、発行の時点の revision の依頼か | 採用 | D-6 に「処理の時点の通知」と書き、pin → 依頼の順を S5 へ（§2.8） |
| P2-2 | 直近 8 件が待ち手の結果を失わない条件は件数だけに依るか | 採用（理由を書いた） | D-2 に、待ち手が tick ごとに読み、1 つの tick の間に終わる操作が 8 件に届かない理由と、`OutcomeUnavailable` を fail-closed の枝として残す理由。保持は `ContentAcquireOutcomes` に分けた（launcher が 500 行を超えるため。§3） |
| P2-3 | pin が既存の候補の自動選択を拘束するかを決め、D-3 の順も同時に確定する | 一部採用 | 拘束するかは S4-3d の問いとして S4-3d に残し、本書の取得のきっかけと D-3 の順はどちらの答えでも変わらないことを §2.9 に書いた |
| P2-4 | 3 つの行の通しの scenario を後の行の Phase C に申し送る | 採用 | §2.8 に S4-3d への行を足した |

- S4-3b から移送した入力の (2)（DR-1 の (a)、HTTP の linked の `CancellationTokenSource`）は §2.8 で S4-3b-2 へ送った（本書の Phase A の入力として扱いを決めた）。
- C' の予約を改めた（xAI の Grok は 2026-12-05 以降は使えない。§5）。
- 再レビューの要否: この巡の修正は、新しい file（`ContentAcquireOutcomes`）、新しい internal の型（始まり方）、新しい利用者の操作（「Stop waiting for Play」）を足し、A2 の G（責務・依存・寿命）と V（不変条件・受け入れ条件・検証経路）の両方の観点に当たる。目的・利用者の 2 欄は変えていない。G と V の観点を兼ねた確かめを 1 巡、この巡の修正差分に対して行う（5 巡目。下）。

**外部計画レビュー（5 巡目。4 巡目の修正の G と V を兼ねた確かめ、2026-11-30）:**

- 担当: Anthropic の Claude Opus 5.5 の新しい subagent（起草と同じ model の別 session で、独立性制約あり。OpenAI の Codex CLI は 2026-11-29 から利用上限で、回復を確かめていない）。入力版: 本書の commit `f7ded5a0` の固定 copy（sha256 `5af44c7b490f1f0a4b9bbe656426e5df282320634d4e3298f87428c7888b0d94`）、4 巡目の修正差分（`8ea33b7f..f7ded5a0` の本書だけ、sha256 `ec7b69f27f8a611c01062441287ecdcab21887c112266e5e22cc8e332c8fe30b`）、横断計画レビューの原文、`f7ded5a0` の clean な worktree。計画の変更は実装済みと仮定し、現コードは既存の契約と現況の行番号の照合にだけ使う枠で依頼した。§1・N3・§2.9 の現況の行番号は 1 か所（W-10）を除いて現コードと合っていた。結論は「W-1〜W-6 の後に凍結してよい。新しい観点の巡は要らない」。
- 採否: 11 件中 11 件を採用（要修正 6、提案 5）。

| 指摘 | 要旨 | 採否 | 反映 |
|---|---|---|---|
| W-1 | 初期 gate の時点で reload の行（`ContentAcquireRequests` の初期化）が無く、AC8 の (a) を検出できない。印の不一致でない (d) の扱いが無い | 採用 | reload の行を launcher の初期化に移し §4 の順の 1 で作る（AC8・§3）。gate の (d) は (c) と同じく 1 回だけ撃ち直す |
| W-2 | internal の `Start(ContentAcquirePorts)` を置き換えると既存の test が変わり AC4c と両立しない | 採用 | 今の番号を返す wrapper として残す（§2.9） |
| W-3 | 先行の待ちの間の取得の Cancel の後に ④ が自分の取得を始め、AC5・D-4 の (b)・U2a と食い違う | 採用 | ④ に「結果が `Canceled` でない」を足し、`Canceled` は ⑥ へ。AC6 の例 |
| W-4 | N7 が `Refused` で依頼を消す道を含まない | 採用 | N7 に足した |
| W-5 | 2 種の `Deferred` を見分ける手段が無い | 採用 | `Deferred` が待つべき id を持つ（busy は空）。D-1 は返った id を待つ。§2.1・§2.9・AC4c |
| W-6 | 依頼の処理の 1 秒の poll が D-2 の根拠に合わず、依頼の処理の `OutcomeUnavailable` の扱いが無い | 採用 | 待っている id は tick ごとに読み、1 秒は file の有無だけ（D-2）。`OutcomeUnavailable` は Warning と元の名前への戻し（D-6・AC10・§5） |
| W-7 | ④ の 2 度目の `Deferred` の止まり方が一意でない | 採用 | ① と同じ「Editor の状態が変わった」の `Blocked`。AC6 の例 |
| W-8 | internal の `Deferred`・`Refused` が番号・直近の結果・log をどう扱うか | 採用 | internal は番号を使わず直近の結果を変えず 1 行の log だけ。wrapper は今のまま（§2.9・§5） |
| W-9 | `SameInputsAsNow` が設定の読みに失敗した時 | 採用 | 偽を返し、理由に例外の文（D-3 の ⑤・§5） |
| W-10 | §2.10 の「launcher の key の関数」の古い記述、§3 の README の行番号 | 採用 | 注を付け、行番号を直した |
| W-11 | `AbandonWait` がボタンの無効に頼る、文言「続く」が終わった後と合わない | 採用 | `AbandonWait` は相 `Acquiring` 以外で何もしない（AC5b の例）。文言は「取り消していない」 |

- 再レビューの要否: 5 巡目の修正は本文の文と §3・§4・§5 の列の揃えで、新しい file・状態・公開面・利用者の操作を足していない。担当の結論に従い、新しい観点の巡は行わない。W-1 と W-3 の順は進行役が直した本文で照合した（W-1: reload の行は §4 の順の 1 の launcher の初期化が出し、順の 2 の E-C6 で (a) を検出できる。W-3: 順の 4 で ④ に当たらず ⑥ の `Canceled` の `Blocked` になり、AC5 と一致する）。

**外部計画レビュー（6 巡目。凍結前の最終確認、2026-11-30）:**

- 担当・入力版: owner が PR に貼った静的な計画レビュー（対象 head `7c80fdf8` の本書と PR 本文。Unity の実行と base の code の全体の再検証はしていない）。設計の方向と O-1〜O-4 の推奨には賛成で、限定的な修正を求めた。
- 採否: 3 件中 3 件を採用（P1 が 2、P2 が 1）。

| 指摘 | 要旨 | 採否 | 反映 |
|---|---|---|---|
| R-1（P1） | 処理中の file を戻す時に、存在の確認と上書きの 2 段だと間に書かれた新しい依頼を失う。N7 の「各依頼が走り終わる」が D-6 の新しい依頼の優先と矛盾する | 採用 | D-6: 依頼は合流する通知（coalescing mailbox）。戻すは上書きしない rename の 1 回で、宛先がある失敗の時だけ処理中を消し、他の I/O の失敗では残して Warning。script は呼び出しごとの一時名。N7 に集約を足した。AC10 に競合を注入する単体と、script の同時起動の offline test |
| R-2（P1） | 初期 gate が未観測のまま 3 以降へ進める。E-C6 を確実に取得の途中にする fixture が無い。`RequestScriptReload` だけで実 compile の保留を保証したと扱いうる | 採用 | AC8: barrier の上で取得を走らせ（取得の関数だけを包む port を reflection で渡す）、入ったの印の後に reload を要求する。実 compile の case E-C6b を足し、AC8 の合格は両方の (b) を要る。§4 の順の 2: 両方が (b) の時だけ進み、撃ち直しても (b) でなければ停止して owner の判断へ戻す |
| R-3（P2） | 取得の Cancel を Play の取消と誤認しうる | 採用 | D-4: 窓の 2 つのボタンの説明の文言を決めた |

- 再レビューの要否: R-1 は依頼の file の操作の順と AC10 の単体を、R-2 は実機の case の手順（新しい case 1 つ）と gate の停止の条件を変え、新しい製品の file・状態・公開面・利用者の操作を足していない（barrier は driver の `eval` が internal の既存の口に渡す包みで、製品の既定の port を作る internal の口が無ければ足す）。A2 の V の観点（受け入れ条件と検証経路）に当たるが、指摘の直し方の案のとおりで新しい選択を含まないので、owner の指示（2026-11-30、確認の後に凍結）に従い、新しい巡を行わずに凍結へ進む。

**revision 1 の A2（2026-12-01）:**

- 入力版: 固定 base `bc6eec1890de93292c3fb6c2f9c0717788f98241`（`develop` `4ab02489` を merge した後の branch。clean な detached checkout）と、本書の固定 copy（SHA-256 `ee07477b15ec7f675de3c3bbe4cf07cdb8d27d6e429fda252c19b0bbe6fac74c`）。対象は revision 1 の差分だけ。2 件は互いの指摘を見ていない。
- 目的レビュー: 行わない（目的・利用者の 2 欄を変えていない）。
- 担当: G（アーキテクチャゲート）と V（不変条件・受け入れ条件・検証経路）。どちらも Claude Code の subagent（Anthropic、Claude Opus 5.5）。起草の session と同じ系列なので `独立性制約あり`。
- 採否: G 4 件、V 6 件の全てを採用（blocker なし）。

| 指摘 | 要旨 | 採否 | 反映 |
|---|---|---|---|
| G1（要修正） | reflection の解決が型の初期化で投げると、入口の全体が動かず Play が素通りになる（fail-closed と逆） | 採用 | D-10 の実物: 解決は例外を出さず「解決できない」として保持する |
| G2（提案） | test から呼ぶ実物の口と文の名前が決まっていない | 採用 | D-10・§2.9: `ReadScriptReloadState`・`ClassifyScriptReload`、文は `PlayEntryDecision` の const 2 つ |
| G3（提案） | AC6b の (1) の「偽を返す」は test の間の Editor の状態で揺れうる | 採用 | AC6b の (1): `Unreadable` でない事だけを見る |
| G4（提案） | §3 の増分に `ScenarioDriver.Tests.ps1` が無い | 採用 | §3 の増分の表に 1 行 |
| V1（要修正） | 待ちの相を通らない道が残る: 窓・依頼の取得の保留の間に script が変わり、Play の押下の次の tick が取得の終わりと同じ frame に来ると、候補があるので取得を待たずに Play に入り、直後に reload が起きる | 採用 | D-10 の (2): 取得を待たない tick でも介入の前に読み、`Pending` の時だけ止める（port を 3 値にした）。N6 に例外、AC6c を新設、O-5 の理由を直した |
| V2（要修正） | port の既定が素通りなので、配線を忘れても単体が通り、E-C7 が枝 (b) で合格しうる | 採用 | AC6b の (3)（配線の機械検査）、AC9: 枝 (b) だけの run は D-10 の製品の道を未観測と記録、§4 の順の 4 は枝 (a) を期待 |
| V3（要修正） | AC9 の不合格の列挙に (i) の不成立が無い。照合する文と reload の行が固定されていない。終了 stall の扱い | 採用 | AC9: (i)〜(v)、照合は const と計画の文・reload の行の文、終了 stall は AC14 の受容 (3) と同じ |
| V4（要修正） | E-C7 の手順が今の driver で書けない（同じ名前の証拠の 2 回の保存、reload の前の読み、crash の時の待ち） | 採用 | §4 の revision 1 の順の 3 の (a)〜(d) |
| V5（提案） | AC6b の (1) の安定性（batch での読みは未観測） | 採用 | G3 の直し（値を問わない）で当たらなくなる |
| V6（提案） | スパイクから「どちらの順でも `Blocked`」を導く所に飛躍がある（解除の後の tick での読み、偽に戻って reload が未了の frame は未観測） | 採用 | D-10 の「止まった後」を見込みと書き、E-C7 の 1 回の run が示す範囲と、差し戻しの受け皿を明記 |

- 再レビューの要否: V1 の反映は、port の型（文から 3 値）と、読む所を 1 つ足した（取得を待たない tick）。新しい file・状態・公開面は足していないが、N6 に例外を足す設計の変更なので、外部計画レビュー（Draft PR）で G と V の両方の観点に当たる確かめを 1 巡行う。

**revision 1 の外部計画レビュー（1 巡、2026-12-01）:**

- 担当・入力版: OpenAI の Codex CLI の新しい session（`gpt-5.6-luna`、effort medium、read-only）。統合案 `eabec2f2a2e9a66902a6390685f4ccac4106f23d` の clean な checkout と、revision 1 の差分の全文。問いは 4 つに固定した（保留が作る道は閉じるか、N6 への影響、AC の機械的な判定、非公開の口への依存）。Unity と test は起動していない。
- 採否: 4 件（P1 が 3、P2 が 1）。設計を変える採用は無い。

| 指摘 | 要旨 | 採否 | 反映 |
|---|---|---|---|
| E1（P1） | 取得が reload を保留している間に素通り（明示設定など）で入った Play は、D-10 のどちらの止める所も通らず、取得の終わりで Play の中に reload が起きる | 止める所は足さない（不採用）。残る入口として明記する方を採用 | 素通りの Play を入口が止めると、明示設定の Play を変えない（N2・N6）を崩す。この順で reload が起きるのは取得の終わりで、Play に入った直後とは限らない（落ち着いた Play の中の reload は crash しなかった。SP-D）。D-10 の「ここで扱わない事」と §2.8 の 1 行目の残る入口に足した（行き先は O-5） |
| E2（P2） | (2) の `Pending` で止まり続ける順と、その回復が書かれていない | 採用 | D-10 の (2): 取得が走っている間は (2) を通らない事と、読みが `None` に戻る事。AC6c に「次の押下は入る」の例 |
| E3（P1） | 実物が常に `None` を返しても、AC6b・AC6c・枝 (b) の E-C7 は通りうる。AC9 は複合の証拠で、必須の項目と読む順が決まっていない | 採用 | AC6b の (4): E-C7 の送る `eval` が保留の下の要求の直前と直後に実物を読み、`None` → `Pending` を合格にする。AC9 に必須の 7 つの証拠と読む順 |
| E4（P1） | 口が同じ名前・`bool` のまま意味だけ変わると検出できない。(2) は `Unreadable` で進む（fail-open）のに owner の裁定が無い | 採用 | AC6b の (4)（実機で意味を見る。method の署名と Unity の版を証拠に残す）。§2.10 の O-6 |

- 再レビューの要否: 反映は受け入れ条件の実機の読み（E-C7 の `eval` が返す値）と証拠の列、残る入口の明記、owner の裁定の項目で、製品の設計（D-10 の 2 つの止める所、port の型）を変えていない。計画のとおり 1 巡で打ち切り、新しい巡は行わない。

## 6. Phase B 実装結果

- 実装（§4 の順）:
  1. `ContentAcquireLauncher`: きっかけの名前（`ContentAcquireTriggers`）、始まり方（`ContentAcquireStartKind` と `ContentAcquireStart`）、internal の `Start(trigger)`・`Start(ContentAcquirePorts, trigger)`（`Deferred`・`Refused` は番号を使わず直近の結果を変えず `[ContentAcquire] <trigger> deferred|refused: <理由>` の 1 行だけ）、public の `Start()` と internal の `Start(ContentAcquirePorts)` は `Manual` の wrapper（番号と直近の結果の `Rejected`・`Failed` は今と同じ）、結果の欄 `operationId`・`trigger`・合流の key の 5 つ、`RunningOperationId`・`TryGetOutcome`・`SameInputsAsNow`、`ContentAcquirePorts.HoldReload`（既定は `LockReloadAssemblies`/`UnlockReloadAssemblies` の 1 回ずつ）と `WithAcquire`、`DefaultPorts` を internal に、`[InitializeOnLoad]` の static constructor の `[ContentAcquire] domain initialized`。`RunAndStore` は id の結果を `ContentAcquireOutcomes`（新規、`SessionState` の `OSM.ContentAcquire.Outcomes.v1`、直近 8 件）に保存し、直近の結果を置き、走っていない状態にしてから、`finally` で保留を離す（間に `await` なし）。
  2. 初期 gate: driver の S0・P1・E-C6・E-C6b を作り、E-C6 と E-C6b を 1 回ずつ走らせた（発見用。下の「初期 gate の観測」）。両方が AC8 の (b) に当たったので 3 以降へ進んだ。
  3. 基盤: `Invoke-ScenarioCommand` は checkout を使わない case で process を作らずに拒む（`base` が `command`、`failure` に原因、driver は非 0）。offline test と README の 2 行。
  4. `PlayEntryRecord`: 状態 `Acquiring`（enum の末尾）、record の取得の欄（`Acquisition`。きっかけ・番号・id・始まり方・結果の状態・理由・対象・取得元・digest の出所・Play が使う revision）、`BeginAcquiring`、`CloseInterrupted`（渡された計画を保存し、RunPurpose と経路は前の record のまま）、Console の 1 行の取得の部分。
  5. `PlayEntryDecision`: 計画の `Acquisition` と `WithAcquisition`、止まる計画（待ち、`Refused`、状態が変わった（再判定の rule と理由つき）、設定が変わった、取得の結果を足す、結果が見えない、待ちをやめた、取消の後の Warning）と `CloseInterruptedWait`。判定表の `Decide` は変えていない。`PlayEntryTransaction`: 相 `Acquiring`、取得の 5 つの port（既定は理由の無い `Refused` で、取得を配線しない既存の test は今のまま止まる）、`IsEntryIdle`、`AbandonWait`、D-3 の ①〜⑦（`TickAcquiring`）。介入の順は `Proceed` に移しただけで順は変えていない。
  6. `PlayEntryInterceptor`: 取得の port の配線、static constructor の `CloseInterruptedWait`、`IsEntryIdle`・`IsWaitingForAcquisition`・`AbandonWait`。`PlayEntryWindow`: 待ちの間の RunPurpose・経路・「Acquire content」の無効、Cancel と「Stop waiting for Play」の tooltip と待ちの間の 1 行、「Script reloads are held until the acquisition finishes.」の 1 行、record の取得の欄。
  7. `ContentAcquireRequests`（新規）: 規則の `ContentAcquireRequestProcessor`（port の型 `ContentAcquireRequestPorts`）と Unity の配線（batch では購読しない）。公開入口 `tools/content-acquire-request.ps1` と offline test。
  8. driver の残りの case（E-C1〜E-C5、E-C7、E-C8）、`ScenarioDriver.Tests.ps1` の走査の列と `-DryRun` の順の test。
- 初期 gate の観測（発見用。判定の入力ではない。run の原記録は driver のある worktree の `TestResults/scenario/s43c/gate1`・`gate2`、ローカルだけ）:
  - checkout は登録済みの検証用 checkout（`osm-v/s43b-X`・`s43b-Y`。S4-3b の merge の後は使っていない。Library を使い回すため）を、手で対象の commit に detach して `-XRoot`・`-YRoot` で渡した。
  - gate1（commit `50f38525`）: S0・P1（batch の publish、exit 0）は通った。E-C6・E-C6b は barrier の送る `eval` が compile に失敗し（`Unwrap` は拡張 method で、eval の code に `using` が無い）、取得は始まっていない（log に start の行が無い）。取得が始まっていないので gate の試行に数えず、driver を直した（型の名前で呼ぶ）。
  - gate2（commit `372cb721`、`-Only E-C6,E-C6b,Cleanup`。X の transport は gate1 の P1 の物）: E-C6 は Editor の log で `[ContentAcquire] #1 start`（561 行の印の後）→ `#1 end state=Acquired`（652 行）→ `Reloading assemblies due to reload request.`（683 行）→ `[ContentAcquire] domain initialized`（696 行）。真の間の読み 3 回とも `IsRunning=True`・印が送った GUID と一致・入ったの印あり。E-C6b は start（521 行）→ probe の import（`isCompiling=True`）→ 真の間の読み 2 回（2 回目は 5 分後。compile は保留の間ずっと `isCompiling=True` のまま）とも印が一致 → end `Acquired`（667 行）→ `Reloading assemblies after finishing script compilation.`（734 行）→ `domain initialized`（818 行）。どちらも revision と digest は gate1 の P1 の head（`7b665535…`）、選んだ base の記録はその case の cache の entry が同じ revision・digest・`Declared`、cache の `installed/` に 1 件、`staging/` は空。AC8 の (b) に当たると読んだ（判定は Phase C の E-C6・E-C6b）。
  - gate2 の Cleanup は「外部 root に基盤の印がありません」で失敗した: どの case も外部 root を基盤で作らず（`-PathOnly`）、製品が cache の directory を作ったため。Y の管理する file は戻っていた（Reset は先に走った）。外部 root（`D:\ovr\s43c\gate2`、この run が作った cache の 2 つ）は手で消した。driver は cache の directory を基盤で作るよう直した（`Get-ScenarioDirectory` を `-PathOnly` なしで呼ぶ）。
- HANDOFF との差（B 適応。契約・責務配置・公開面は変えていない）:
  - E-C6b の probe は、Editor の asmdef の下に ignore される置き場が無いので、ignore される `unity/Assets/OsmPlaySnapshot/Editor/S43cCompileProbe.cs`（Unity の既定の Editor assembly）に管理する file として置く。Play snapshot の回収は名前の形の違う folder に触れない（`SnapshotRoot.Classify` の `Malformed`）。gate2 で実 compile と compile の後の reload を起こした。
  - E-C6b の終わりに probe の folder を AssetDatabase で消す（置き場に他の folder・file が無ければ置き場も消し、compile が済むまで待つ）。名前の形の違う folder が置き場に残ると、Play snapshot の回収が置き場を消さず、置き場の後始末を見る既存の test が落ちる（上の `7b405ab9` の全 run）。管理する file の probe もここで消えるが、基盤の復元は「書く前と同じく無い」として通る。
  - E-C6b の reload の要求は、入ったの印を読んだ後に probe を管理する file として書き、次の送る `eval` で `ImportAsset` する（2 つの送る `eval`）。先に probe を書くと、取得の前に Editor が import して compile が済みうるため。印 → barrier の上で開始 → 入ったの印 → reload の要求 → 真の間の読み → 放す の順は AC8 のまま。
  - D-8 の offline test は、既存の外部 command の test（Op15）がある `tools/Harness/tests/ScenarioUnity.Tests.ps1` に置いた（§3 の file の欄は `Scenario.Tests.ps1`）。既存の Op15 は checkout を使わない case で外部 command を走らせていたので、checkout を使う case に直した。§3 に無い file を変えたので AC15 の照合では差として読む。
  - 待ちの間の「Play・移行に入ったのを見た」（D-3 の ①）は `EnteredPlayMode` の通知で記録する。待ちの tick で Editor が idle でない時は判定せずに次の tick を待つ（取り消した 2 度目の押下の移行の tick を「Play に入った」と読まないため）。
  - 状態・設定が変わった、結果が見えない、待ちをやめた、reload で途切れた の `Blocked` は rule `NoVerifiedCandidate`・回復なし（取得を始めた行の rule。再判定の rule は理由に書く）。⑥⑦ と `Refused` は計画の rule と回復の値のまま。
  - 先行の待ち（`Deferred`）の record の番号は、待っている間は 0 で、結果が出た時に結果の番号を写す（`ContentAcquireStart` は `Deferred` に番号を持たない）。合流（`Joined`）と先行の待ちの きっかけ は結果の `trigger` を写す。
  - 行数が §3 の予想を超えた: `PlayEntryTransaction.cs` 239 → 423（+77%。予想 約 335）、`ContentAcquireLauncher.cs` 476 → 674（予想 約 510）、`PlayEntryRecord.cs` 445 → 521（予想 約 485、500 を超えた）、`ContentAcquireRequests.cs` 新規 246（予想 約 180）、driver 621（予想 約 450）、`ContentAcquireLauncherTests.cs` 455 → 613。どれも §3 の責務の中の増分（transaction は D-3 の 7 段と待ちの状態、launcher は始まり方の型と保留、record は取得の欄と Console の部分）で、分けていない。構造適合は Phase C が見る。
- 実行した検証（対象 commit は下の implementation head。Unity は `osm-v/s43b-Y` を同じ commit に detach して `run-tests.ps1` を走らせた）:
  - 起点 filter（§5）: XML の root `Passed`、total 237、passed 237、failed 0、skipped 0。
  - 全 EditMode 回帰（AC14）: XML の root `Passed`、total 2927、passed 2867、failed 0、skipped 35、inconclusive 25（`-nographics` の VFX。`step.json` は この理由で `failed`・exit 1、AC14 の受容 (2)）。XML の完成（2026-11-30 22:21、端末の時刻）の後に Unity が終わらず（thread 1、CPU 時間は増え続けた）、Harness README の停止規則で 22:59:14 に止めた（command line が `osm-v/s43b-Y` の project、作成時刻が run の開始の後、親がその run の `run-tests.ps1` の pwsh を CIM で確かめ、`Terminate`。AC14 の受容 (3)）。この前の commit `7b405ab9` の全 run は failed 1（`EditorSnapshotCandidateIntegrationTests.SnapshotScenes_AreTakenReloadedAndReleased...` の「Play を出た後に置き場が無い」）。原因は初期 gate の E-C6b が Y に残した probe の folder（`Assets/OsmPlaySnapshot/Editor` と .meta）で、製品の失敗ではない。driver を直し（下の B 適応）、Y の残りを手で消して `4facc3cf` で走らせ直したのが上の数
  - pwsh: `tools/Harness/tests/*.Tests.ps1` の 7 本（Harness 38、Scenario 25、ScenarioDriver 18、ScenarioUnity 29、UnityGate 21、UnityObservation 16、UnityTestRunner 31。failed 0）、`tools/content-acquire-request.tests.ps1`（5、failed 0）。
  - 機械検査: `pwsh tools/contract-audit.ps1`（errors 0、warnings 0）、`pwsh tools/docs-audit.ps1`（errors 0。warnings 2 は他の HANDOFF の既存）、AC12 の `git grep`（該当なし）、`unity/Assets/OneStarMaker/` の差分なし、入口と依頼の処理の file に `reason` の文字列の比較なし。
- 未実行: E 系列の E-C1〜E-C5・E-C7・E-C8（実機。B の後の動作確認と判定 C）。driver の後の変更（Cleanup の外部 root、残りの case）は `-DryRun` の offline test だけで、実機では走らせていない。
- implementation head commit: `4facc3cf928493cc91994e155818e7b632d8cfba`
- Phase B 担当・モデル・ベンダー: Claude Code の session（Anthropic）。

### 動作確認

- 対象 head: `4facc3cf928493cc91994e155818e7b632d8cfba`（implementation head）。
- 条件ごとの実行担当・環境・実行したコマンド:
  - 実行担当: 動作確認の担当（Claude Code の session。Phase B の session ではない）。この PC 1 台、Unity 6000.6.9f1。全 case を同じ担当が走らせた。
  - checkout: 初期 gate と同じ登録済みの検証用 checkout（`osm-v/s43b-X`・`s43b-Y`）。X を手で `4facc3cf` に detach した（Y は既に `4facc3cf`）。両方とも clean、隔離・予約なし、走っている Unity なし を確かめてから始めた。
  - 事前の退避: Y に `unity/UserSettings/OneStarMaker/DeveloperVariantSettings.asset`（2026-11-30 22:07、B の全 EditMode の run の時刻。`_activeProfileGuid` は空）があり、S0 が止まるので、driver の指示どおり checkout の外（担当の scratchpad）へ移した。戻していない（次の run の S0 も同じく止まるため）。
  - コマンド: `pwsh -NoProfile -Command "& tools/s43c-acquire-triggers.ps1 -RunId opcheck1 -Commit 4facc3cf928493cc91994e155818e7b632d8cfba -XRoot <s43b-X> -YRoot <s43b-Y> -Only S0,P1,E-C1,E-C2,E-C3,E-C4,E-C5,E-C7,E-C8,Cleanup"`（`Start-Process` で切り離し）。driver は E-C7 の body の失敗の後で終わった（E-C8・Cleanup は走らず）ので、同じ run の続き `-Only E-C8,Cleanup` を走らせた（`run-start` の `continued` が真、`priorQuarantines` は空）。最初に `-File` で `-Only` を 1 つの文字列で渡した起動は、基盤が何も書かずに拒んだ（`-Only の case の列に無い名前`）。
  - E-C6・E-C6b は走らせていない（初期 gate の観測があり、票のとおり判定 C で走らせる）。
- 生の観測（出力、事前・事後の観測。合否は書かない）と保存先・状態:
  - 保存先: この worktree の `TestResults/scenario/s43c/opcheck1`（ignore される。ローカルだけ。Artifact Storage の許可が無いので publish していない。evidence bundle は未生成のまま）。
  - S0: `base` ok。Editor の識別 `6000.6.9f1|<s43b-Y>\unity`、入口の設定 `spring-full|Built`、Editor の終了コード 0・強制なし。
  - P1: batch `exited`・exit 0・強制なし（約 1 分）。`transport.json` の SHA-256 `e6a35cdf7ab0a2345dc420f3399e1fbc97ab38bc2912d19a0bbe755b292f3889`。head の revision `20261130T141128249Z-c4df4aa2dc514d1fa494e6aecd50e3c7`（以下 R）。
  - E-C1: 最後の行 `record: state=EnteredPlay … revision=R … | acquisition: trigger=PlayEntry #1 start=Started state=Acquired revision=R digest=Declared …`。record の取得の欄の `manifestSha256` は P1 の `transport.json` の SHA-256 と同じ。`isPlaying` 真。Title の load の記録 `R|e6a35cdf…|ContentDirectory|registered-content-directory|VerifiedDigest`。log の Play の区間（印 play-start〜play-stop）: `[ContentAcquire] … start` 1 行、`[PlayEntry] policy:` 2 行（1 行目は `record: state=Acquiring`・`action=Reject rule=NoVerifiedCandidate`・理由「Play waits for content acquisition #1 (PlayEntry, Started)…」、2 行目は `EnteredPlay`）、`Entering Playmode` 1 行。§5 の表の「入口の計画の公開 1 回」と、待ちの record の行を数えるかの読みは判定に任せる。
  - E-C2: 最後の行 `action=Reject rule=NoVerifiedCandidate … reason="… Content acquisition #1 (PlayEntry, Started) ended NotFound: No origin named a target for spring-full/StandaloneWindows64-Player.." recovery=[VerifyPlayBuild, SwitchToSource] | record: state=Blocked`。`isPlaying` 偽。1 回の ledger（`OSM.ContentDelivery.PlayBridge.v1`）は空。cache の後の一覧は `installed`・`staging` とも空。
  - E-C3: 送る eval の応答 `1|True`（`Start()` の番号と、`EnterPlaymode()` を呼んだ直後の `IsRunning`）。log に `[ContentAcquire] #1 joined by a request with the same settings (PlayEntry).`。最後の行 `record: state=EnteredPlay … | acquisition: trigger=Manual #1 start=Joined state=Acquired revision=R`。Title は R・`ContentDirectory`/`VerifiedDigest`。log の Play の区間の start は 1 行、`Entering Playmode` 1 行。`[PlayEntry] policy:` は 2 行で、1 行目（585 行。待ちの record）は `action=Reject rule=NoVerifiedCandidate keys=0 reason="No verified installed content for 'spring-full'. Content acquisition is running; cancel it or wait until it finishes, then press Play again. Play waits for content acquisition #1 (, Joined). To stop, …" recovery=[VerifyPlayBuild, SwitchToSource] | record: state=Acquiring … | acquisition: trigger= #1 start=Joined state=running`、2 行目は上の `EnteredPlay`。「cache を読めない」の理由の行は無い。
  - E-C4: script の前の 2 つの名前は両方なし、script は exit 0（`[content-acquire-request] <id> -> <Y>\unity\UserSettings\OSMContentAcquireRequest.json`）、取得の結果は `operation 1`・`trigger Request`・`Acquired`・R・`e6a35cdf…`、その後の 2 つの名前は両方なし。続く Play の最後の行は `record: state=EnteredPlay … revision=R` で取得の部分が無い。Title は R。
  - E-C5: Editor を起動する前に script exit 0、その時点の file は元の名前あり・処理中の名前なし。起動の後の取得の結果は `operation 1`・`trigger Request`・`Acquired`・R・`e6a35cdf…`、その後の 2 つの名前は両方なし。基盤の Editor の起動・終了は `base` ok（Editor を閉じた状態の依頼を、起動の後に処理した。基盤の Editor の再起動の機能は使っていない）。
  - E-C7: `base` が `body`、failure `body: このオブジェクトにはプロパティ 'record' が見つかりません。…`、body の値なし。原出力（`base/E-C7/1`）: 送る eval 010（`EnterPlaymode()`、送信 14:21:20Z、応答 `entering`）→ log の `[ContentAcquire] #1 start`（533 行）→ 待ちの record の行 `state=Acquiring`（555 行）→ `#1 end state=Acquired revision=R`（570 行）→ `Entering Playmode with Reload Domain disabled.`（601 行）→ `record: state=EnteredPlay … revision=R`（673 行）。送る eval 011（`IsWaitingForAcquisition` と `IsRunning` を読んで `RequestScriptReload()`、送信 14:21:23Z）の応答は `False|other`。その後 log に `Reloading assemblies due to reload request.`（686 行）→ `Begin MonoManager ReloadAssembly` → `Native Crash Reporting`（managed の stack `ContentLoadManager:UnregisterContentDirectory` ← `UnityEditor.ContentLoadManagerResetHandler:OnContentResetRequested`、native の stack `ContentLoadFrontend::ContentSceneFile_IntegrateAtEndOfFrame` ← `WaitForAllOperations` ← `ContentDirectory::UnloadAll`）。Editor の process は signaled・終了コード `-1073741819`（`0xC0000005`）・強制なし（14:21:51Z）。基盤の復元は `gitStatusSame`・`headSame`・`indexClean` が真、使用中の記録は消えた。証拠は `before-*`・入口の設定・設定の file だけで、record・取得の結果・`after-*` は無い。
  - E-C8: Play の前の cache は E-C1 の cache（R が install 済み）。最後の行 `record: state=EnteredPlay … revision=R`、record の取得の欄は全て空、`isPlaying` 真、Title は R。log の Play の区間に `[ContentAcquire]` の行が無く、`[PlayEntry] policy:` 1 行、`Entering Playmode` 1 行。
  - Cleanup: `base` ok。外部 root `D:\ovr\s43c\opcheck1` は無くなった。Y は clean で、`UserSettings` に driver の管理する file（Delivery・Origin の設定、依頼の file）は残っていない（`OSMContentBaseSelection.json` は run の前からあった）。走っている Unity は 0。
- 検証経路の期待と違う観測と、B への差し戻し:
  - **E-C7（差し戻す。B と発見 C の差し戻しの巡の 1 巡目）:** (1) 検証経路は「record が `Acquiring` になるまで読む → 送る eval で `IsRunning` と相を読んでから reload を求める」だが、手元の取得元の取得が E-C4 の記録で約 4 秒で終わり、eval 011 が届いた時には取得は終わって Play に入っていた（応答 `False|other`。AC9 の読み方では未観測）。今の手順は取得の間に reload を届ける手段（E-C6 の barrier に当たる物）を持たない。(2) その reload の要求が Play の中（`EnteredPlay` の後）で効き、Unity が native で crash した（上の stack）。(3) driver の `Invoke-Play` は record を読めない時に `$summary.record` を読んで StrictMode で投げ、case の証拠（record・取得の結果・`after-*`）を残さずに body が失敗した。基盤不備・観測不足・実装欠陥の分類と直し方は B が決める。原因の調査と撃ち直しはしていない。
  - **E-C3（差し戻す。同じ巡）:** §5 の表の期待は「『取得が走っている』…の理由が無い」だが、待ちの record（`Acquiring`）の理由に `Content acquisition is running; cancel it or wait until it finishes, then press Play again.`（S4-3b の D-8 の候補の段の理由）が入っていた。同じ行の待ちの部分は `#1 (, Joined)` で、きっかけが空だった（最後の `EnteredPlay` の record の取得の欄は `Manual`。B 適応の「合流のきっかけは結果の `trigger` を写す」のとおりなら、待ちの間は空になる）。最後の record は Play に入った物で、この理由を持たない。
  - 他の case（S0、P1、E-C1、E-C2、E-C4、E-C5、E-C8、Cleanup）: 検証経路の期待との差は観測していない（E-C1 の計画の公開の数え方は上の生の観測のとおり）。
- `未実施` の条件と理由・担当: なし（E-C7 は走らせたが未観測。差し戻しの後の動作確認で走らせ直す）。E-C6・E-C6b は初期 gate の発見用の観測だけで、判定 C の実行担当が走らせる（票のとおり）。

### 差し戻しの B（巡 1）

- 引き継いだ commit `c3647c49`。`develop` は `f0bad7c0` から進んでいる（`4ab02489`）が、差し戻しの修正は base を取り直さずに行った（§2.9 の取り直しは初回の B の手順。merge は Phase C の前に owner が決める）。
- 分類と直し（implementation head `67d77564`）:
  - **E-C3（実装欠陥、B 適応）:** 待ちの record の理由が候補の段の拒否の文（取得が走っている間の「終わってからもう一度 Play を押す」）を継いでいた。`PlayEntryDecision.WaitingForAcquisition` は rule と回復の値を候補なしのまま、理由を待ちの文だけにした。合流の待ちのきっかけが空だった: launcher が走っている操作のきっかけを持ち（走っている操作の欄の 1 つ。寿命は操作と同じ）、`ContentAcquireStart` の `Trigger` で `Started`・`Joined` に返し、transaction が `Joined` の時に写す。単体 test を 2 か所足した（`PlayEntryAcquisitionTransactionTests` の合流の待ちの record、`ContentAcquireLauncherTests` の合流のきっかけ）。
  - **E-C7 の (1)（観測不足、B 適応）:** 手元の取得元の取得は数秒で終わり、待ちの間に reload を届ける手段が手順に無かった。driver の E-C7 は、AC8 と同じ barrier の上で取得を始め（きっかけ `Manual`）、Play を押して入口を同じ入力の取得に合流させ（`Joined`）、record が `Acquiring` の間に今の送る eval（`IsRunning` と相を読んで `RequestScriptReload()`）を送り、その後に barrier を放す。AC9 はきっかけを問わないので、受け入れ条件は変えていない（§5 の表の E-C7 の行の初期状態だけが変わる）。
  - **E-C7 の (3)（基盤不備ではなく driver の不備、B 適応）:** `Invoke-Play` は後の段が投げても `play.json` にそれまでの値を残し、失敗を `failure` に書いて投げ直さない（後の cache の一覧を続ける）。
  - **E-C7 の (2)（Play の中の reload の crash）:** 下の「新しい事実」。
- 実行した検証:
  - 実機（発見用。B の session の観測なので判定の入力にしない）: `pwsh tools/s43c-acquire-triggers.ps1 -RunId bfix1 -Commit 67d77564… -XRoot <s43b-X> -YRoot <s43b-Y> -Only E-C3,E-C7,Cleanup`（X・Y を `67d77564` に detach、X の transport は opcheck1 の P1 の R）。原記録はこの worktree の `TestResults/scenario/s43c/bfix1`（ローカルだけ）。
    - E-C3: 待ちの行 `reason="No verified installed content yet; Play waits for content acquisition #1 (Manual, Joined). …" | record: state=Acquiring … | acquisition: trigger=Manual #1 start=Joined state=running`。log に `Content acquisition is running` と「cache を読めない」の文が無い。最後は `EnteredPlay`・R、`isPlaying` 真、Title は R・`e6a35cdf…`・`ContentDirectory`/`VerifiedDigest`。Editor は終了コード 0・強制なし。
    - E-C7: barrier の開始の応答 `1|True|True`。待ちの間の送る eval の応答 `True|Acquiring`（AC9 の観測の条件に当たった）。log の順: `#1 start`（516 行）→ 合流（584）→ 待ちの record（600）→ barrier を放す印（615）→ `#1 end state=Acquired`（642）→ `Entering Playmode`（674）→ `record: state=EnteredPlay … revision=R | acquisition: trigger=Manual #1 start=Joined state=Acquired …`（746）→ `Reloading assemblies due to reload request.`（759）→ native crash（opcheck1 と同じ stack: `ContentLoadManager.UnregisterContentDirectory` → `ContentDirectory::UnloadAll` → `ContentLoadFrontend::WaitForAllOperations` → `ContentSceneFile_IntegrateAtEndOfFrame`）。Editor は終了コード `-1073741819`・強制なし。record の読みは「Editor が終わっています」で取れず、`isPlaying` も読めない。基盤の復元は ok。Unity の Bug Reporter の窓が残ったので、送らずに閉じた。
  - Editor の compile: E-C3・E-C7 の Editor が `67d77564` を compile し、eval が通った（compile error なし）。
  - pwsh: `pwsh tools/contract-audit.ps1`（契約違反なし）。`tools/Harness/tests/ScenarioDriver.Tests.ps1`（18、failed 0）。
  - 未実行: Unity の test（起点 filter と全 EditMode。Phase B では走らせない。Phase C の判定必須）。E-C1・E-C2・E-C4・E-C5・E-C8 の走らせ直し（`Invoke-Play` を変えたので、次の動作確認で走らせ直す）。
- **新しい事実と owner へ戻す判断:**
  - 事実: reload の保留（D-5）は効いた（取得の start と end の間に reload が無い）。しかし保留は利用者の reload を取得の終わりまで遅らせ、入口は D-3 の ③ で取得の終わりの次の idle の tick に Play に入る。Unity は保留を解いた後の reload を Play に入った後に行い、Content Directory を登録した Play の中の domain reload は Unity の native で crash する（opcheck1 で Play の中に reload を求めた時と同じ stack）。つまり、待ちの間に script を変えた利用者の Editor が、Play を押しただけで落ちる。D-3 の ① は compile・import 中だけを止め、要求済みで未処理の reload を見ない。AC9 は「`EnteredPlay` の枝」を合格の形に置いているが、その枝の後に crash が起きるので `isPlaying` と record を読めない。
  - 公開の API に「reload が要求されて未処理」を読む口は無い（6000.6.9f1 の `UnityEditor.CoreModule.dll` に internal の `InternalEditorUtility.IsScriptReloadRequested` だけがある）。
  - 分類: A 再開（待ちの後の止まる条件（fail-closed）の変更と、非公開の Unity API への依存の追加が要る。Play の中の reload の crash そのものは Unity と Framework の Content Directory の問題で、本書の対象外）。
  - 案（担当の推奨は (1)）:
    1. D-3 の ① に「script の reload が要求されて未処理」を足して `Blocked`（「Editor の状態が変わった」）にし、読みは `IsCompilingOrUpdating` の port の実物で internal の `IsScriptReloadRequested` を reflection で読む（読めない版では fail-closed で「状態が変わった」に倒す）。AC6 の ① の例と AC9 の実機の読み方（`Blocked` の枝が期待になる）を直す。Phase A の新しい revision で A2/A3 を行う。
    2. 待ちの後の判定を、保留を解いた後に Unity が reload を処理するまで数 tick 遅らせる（非公開 API に依らないが、時刻と Unity の処理順に依り保証にならない）。
    3. Play の中の reload の crash を既知として受容し、E-C7 の `EnteredPlay` の枝の後の crash を AC9 の合格に数える（受け入れ条件の読み替え。owner だけが決められる）。
  - Play の中の domain reload で Content Directory の解除が crash することは、本書の外の Framework・Unity の問題として、owner が後続の行（program §8）へ送るかを決める。
- Phase B 担当・モデル・ベンダー: Claude Code の session（Anthropic）。

### スパイク（revision 1 の A の入力）

- 目的: 案 (1)（D-10）の前提と、Play の中の reload の crash の範囲を、計画を書く前に見る。判定の入力ではない。製品の code は変えていない。各 round は 1 回の観測。
- 対象 commit `67d77564`（X・Y を detach）。run `spike1`（1 回目は SP-A の Editor がライセンスの確認の直後で 30 分止まり、基盤が期限で止めた。原因は log から分からない。同じ run の続きで全 round が `base` ok、Editor の終了は 3 つとも終了コード 0・強制なし）。原記録はこの worktree の `TestResults/scenario/s43c/spike1`（ローカルだけ）。driver は revision 0 の driver の helper を写した一時の script で、commit していない。
- 読みは eval から reflection で `UnityEditorInternal.InternalEditorUtility.IsScriptReloadRequested` を呼んだ（`Boolean IsScriptReloadRequested()`、static、非公開）。
- SP-A（保留の下の `RequestScriptReload()`。取得は走らせず、eval が `LockReloadAssemblies` を直接呼ぶ）: 平常時の読み 2 回は偽。保留を取った直後は偽、`RequestScriptReload()` の直後は真。保留の間の読み 2 回（約 6 秒の間隔）は真で、`isCompiling` は偽。保留を解いた直後（同じ eval の中）も真。解いた後、同じ eval で `EditorApplication.update` に足した記録の callback は 1 回も呼ばれずに reload が起き（`Reloading assemblies due to reload request.` → `[ContentAcquire] domain initialized`）、reload の後の読みは偽。
- SP-B（保留の下の実 compile。probe の `.cs` を import）: 保留の間の読み 3 回（約 60 秒）は偽で、`isCompiling` は真。保留を解いた後の update の 8 tick は全て読みが偽・`isCompiling` が真で、その後に `Reloading assemblies after finishing script compilation.`。
- SP-D（落ち着いた Play の中の reload）: 空の cache から Play を押し、取得の後に `EnteredPlay`（Title は `ContentDirectory`/`VerifiedDigest`）。Title の load の記録の 30 秒後に `RequestScriptReload()`（直後の読みは真）。reload が起き（`domain initialized`）、crash の行は無く、その後の `isPlaying` は真。
- 読み（担当の解釈）: (1) 読みは保留の下の reload の要求を、解除の直後まで拾う。平常時に誤って止めない。(2) 実 compile は読みに出ず、今の ① の `isCompiling` が拾う。2 つの条件は両方要る。(3) 要求された reload は frame の間に処理される。revision 0 の E-C7 では待ちの tick が保留の解除と同じ frame にあって Play に入った（bfix1 の log の順）。同じ frame なら D-10 の読みが真で止まり、後の frame なら reload が先で初期化が閉じる。(4) crash は「Content Directory の Scene を載せた Play の中の reload」一般ではなく、Play に入った直後の reload で起きた（E-C7 の 2 回と SP-D の 1 回）。
- 製品の入口を通した確かめは無い（部品を別々に見ただけ）。初回は Phase B の revision 1 の順の 4。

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
