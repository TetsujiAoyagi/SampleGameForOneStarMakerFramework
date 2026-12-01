# 取得を始めるきっかけ — S4-3c

## 0. メタデータ

このtracked文書の全Phase欄では、各成果物の取得案内を渡す既存の引渡し先・担当と状態（未生成／未保存／ローカル固定済み（未昇格）／引渡し未完了／確認済み）を、公開可能な範囲で記録する。取得に使うreference・期待packageSha256の実値、ローカルpath、内部catalog/receiptはこの文書へ転記しない。空欄を保存済み・引渡し済みと扱わない。

- type: `slice`（[program](PLAY_CONTENT_RESOLUTION_PROGRAM.md) §8 の S4-3c）
- status: `判定 C`（判定 C の実行担当が判定必須を implementation head で走らせ終えた。次は判断担当の照合と判定（§7「判定 C」の「実行担当の記録」）。その前に revision 2 の発見 C を終えた。現在の問いを阻害する指摘なし・差し戻しなし。起点 filter は 252 件 failed 0、offline test と機械検査は違反なし（§7「発見 C」）。その前に revision 2 の動作確認を終えた。E-C1・E-C2・E-C3・E-C4・E-C7・E-C8・E-C9 を `daa3dbd4` で各 1 回走らせ、検証経路の期待との差は無かった（§6「動作確認（revision 2）」）。revision 2 の Phase B を終えた。初期 gate の E-C6・E-C6b・E-C6L と発見用の E-C7・E-C9 は各 1 回の観測で AC8・AC8b・AC9・AC9b の合格の形に当たった（§6「revision 2 の Phase B」。判定は Phase C）。revision 0 の実装と差し戻しの B（E-C3 の修正）は `67d77564` までに入っている。revision 1 は凍結せずに置き換えた。revision 2 が変えた所は §2・§3・§4 の revision 2 の行）
- branch: `claude/content-acquire-triggers`（PR の base は `develop`）
- implementation base commit: `4ab02489972df1e16820c3ccb73e671cca96096e`（`develop`、2026-12-01。revision 1 の A の頭で merge した。revision 0 の base は `f0bad7c0`。§1 の「実測の方法」）
- implementation head commit: `daa3dbd4ce370bf4defeaf3ce1489c7c33b4e3ff`
- A3 凍結記録: owner（root）、2026-12-01、revision 2（凍結版はこの記録を含む commit。凍結した内容は commit `0328599c7867b1c2c6d14cb7be569421e07db8e8` の本書に、§0 の status・凍結の記録・票と §2.12 の未決の行を直した物）。根拠: owner の chat の指示「凍結する」（A2 と外部計画レビュー（2026-11-30T21:25Z）の反映の後。収束の規則は §4）。revision 1 は凍結していない。revision 0 の凍結: owner（root）、2026-11-30、revision 0（凍結した内容は commit `e23bc27c3e6d254d3171f7e5468760854204198c` の本書に、§0 の凍結の記録と票、§1・§2.10・§2.12 の承認の記録を足した物）。根拠: owner の chat の指示（外部計画レビュー 6 巡目の確認と反映の後に凍結する。§2.10 の O-1〜O-4 はレビューの推奨のとおり）
- risk: `high`（program の行は `normal`。Play の transaction に非同期の段を足し、取得の task と Play の入口と hook の依頼が同時に走る順と、domain reload をまたぐ寿命を決める。高リスクの例の「並行処理」「所有者・寿命」に当たる。Framework の公開 API・asmdef・`Scripts/Runtime/` は変えない）
- owner: root（依頼者）
- created: 2026-11-28
- expires: 2026-12-31、または Phase D で harvest・削除した時点
- harvest to: [18 章](../../unity/Assets/Docs/Architecture/18-asset-description.md)「宣言からの Play 経路」（Play を押した時の取得、取得の依頼、record の取得の欄、script の reload の直前に取得を取り消すことと自動で再開しないこと、reload で途切れた Play の待ちと押下を理由つきで閉じること）、[Content Directory の実測](../unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md)「登録の寿命」（§6 のスパイクの SP-D と E-C7 の crash の観測。S4-4c の結論は Mono の範囲の観測であること）、[13 章](../../unity/Assets/Docs/Architecture/13-resource-system.md)「まだ保証しないこと」（compile の扱いの行。reload で切れた取得の cache の状態と、取消を見ない区間の長さが未測定であること）、[Harness README](../../tools/Harness/README.md)「実機の検証の scenario」、repo の README の「試す」、[program](PLAY_CONTENT_RESOLUTION_PROGRAM.md) §4.2 の表と §8 の行と後続へ送る入力（§2.8 の O-5 の行、Framework の取消の粒度、lifecycle API への移行の gate を含む）
- Phase A snapshot の取得案内・状態: 該当なし（機械向けの期待値・照合 script は無い。§5。レビューの入力は本書と base の code だけ）
- Phase B result snapshot の取得案内・状態: 未生成
- evidence bundle の取得案内・状態: 未生成
- C' blind bundle の取得案内・状態: 未生成
- 引継ぎ票:
  - 次の Phase・役割: 判定 C の判断担当（revision 2 の implementation head。実行担当は判定必須を走らせ終えた）。実行担当・発見 C の session と別の session にする（§0 の無人の進行）。
  - 次の作業: 判定 C（`phase-c.md`）。判断担当が、§7「判定 C」の「実行担当の記録」の原記録の複製を §5 の照合の方式（判定 C の offline 実行）で読み、構造適合と AC1〜AC15 を判定して §7「判定 C」の残りの欄を埋める。発見 C の確認事項 1・2 は判断担当が凍結の読みで決める。原記録はこの票を書いた worktree の `TestResults/judgment-c` と `TestResults/scenario/s43c/judgec2`（`judgec1` は S0 で止まった run。ローカルだけ、未 publish）。実行担当は合否を判定していない。
  - 読む範囲: 既定（§0〜§8）。§6 は「revision 2 の Phase B」と「動作確認（revision 2）」の段が今の head の記録で、他の段は revision 0・1 の経緯。§7 は「発見 C」と「判定 C」の段。
  - 引き継ぐ commit: この票を含む記録 commit（SHA は PR の状態ブロックと起動指示で渡す）。implementation head は上の欄。
  - 必要な権限: 判断担当は pwsh と原記録の読み取り（Unity は起動しない。照合で原記録が足りない時は、判定必須の再実行を判定 C の新しい実行担当に回す。Unity の batch は sandbox 外、窓のある Editor は検証用 checkout `osm-v/s43b-X`・`s43b-Y`）。Artifact Storage は owner の許可が無い（evidence bundle は未生成のまま。許可の要る操作の手前で止まる）。
  - 停止規則: §2.6、§4 の方式の反証と owner の判断へ戻す条件。Unity の終了 stall は Harness README の停止規則。同じ account の他の session の Editor でメモリが足りない時は（§6 の gate2b）、起動の前に空きを確かめる。
  - 引き渡さないもの: 目的・利用者を変えて目的レビューをやり直す時は、2 欄の原文だけを渡す。
  - owner の決定（2026-12-01、chat）: 「Reopen Phase A (1)」。§6 の案 (1) を選んだ。同日、スパイク（§6）の結果を見て「Phase A に進む」。Play に入った直後の reload で Content Directory の解除が crash することの行き先は §2.10 の O-5、読めない版の扱いは O-6。同日、O-5・O-6 を推奨案のとおり承認し、凍結はまだ行わないと指示した（revision 1 は未凍結）。
  - owner の決定（2026-12-01、chat。revision 2）: 「計画は理想を持って当たる。現実的な解で妥協するにしても」として、revision 1 の凍結の前にスパイク 2（§6）を選んだ。スパイク 2 が run の前に固定した規則で「案 1（理想を先に）」になり、owner は「この方針でええ。rev.2 を頼む」と revision 2 の方針（§2.10 の 4 点）を承認した。revision 1 は凍結しない。O-6 は revision 2 で削除した（§2.10）。同日、外部計画レビュー（2026-11-30T21:25Z）の反映の後に「凍結する」と指示した（revision 2 の A3 凍結）。
- 無人の進行（owner、2026-11-30。owner は寝ていて答えられない）:
  - 進行役が、動作確認 → 発見 C → 判定 C → C' を順に起こして取りまとめ、監視する。各担当の出口で記録 commit（HANDOFF だけか、票の欄が規則どおりか）を確かめ、PR の状態ブロックの行を置き換えて作業 branch へ通常の push をする（force push、`develop`・`main` への push はしない）。判定 C と C' の起動の直前に PR の timeline の新着を見る。
  - 担当は CLI で background に起こす（`claude -p --model opus --permission-mode auto`）。確認待ちのカードを残さない。各担当の prompt は「本書の §0 引継ぎ票に従って <役割> を行う（引き継ぐ commit は <SHA>）」の一文。担当は確認を求めず停止規則で止まり、他の担当を起こさない。Fable と Sonnet を担当にしない。判定 C は実行担当と判断担当を別の session にする。
  - C' は §5 の予約のとおり。Codex CLI は起動の前に最小のプローブで確かめる（`-m gpt-5.6-luna`、effort medium を必ず書く。astra・sol は使わない）。クレジット切れなどで使えなければ、Phase A・B・C に関与していない Claude の新しい session にし、`独立性制約あり` と §8 に書く。
  - 同じ account で他の作業も走っている。同時に動かす担当は 2 本まで。起こす前に利用枠を見て、5 時間枠の残りが 2 割を切ったら新しい担当を起こさず、状態ブロックに止めた所を書いて待つ。
  - Unity の長い run は担当が `Start-Process` で切り離し、10 分以内の前景の確かめを繰り返す。XML の完成の後に Unity が残れば Harness README の停止規則で止め、AC14 の受容として先へ進む（取り直さない）。
  - Artifact Storage（`tools/artifacts.ps1` の publish・fetch など）は owner の許可が要る。許可がこの欄に書かれていなければ、その操作の手前で止まり、状態ブロックに「Artifact Storage の許可待ち」と書く。
  - 進行役が止まる時: 停止規則に当たった、owner の判断が要る、差し戻しが B の修正を要する（B を自動では起こさない）。止まった所と次の一手を状態ブロックと本書 §0 に書いて終える。
  - 進行役の停止（2026-11-30）: 動作確認が E-C3・E-C7 を B へ差し戻して止まった。差し戻しの B（`67d77564`）と revision 2 の A・B（§6）で済んだ。
  - 進行の再開（owner、2026-12-01、chat「しばらくリモートなので、別 session が CLI で全部回す進行役になる」）: 進行役は上の規則のまま、revision 2 の Phase B の記録 commit の後の動作確認から起こす（上の票）。owner は答えられない前提で、確認を求めず停止規則で止まる。

### 実測の方法

- base の code と文書を、worktree（base と同じ tree）で読んだ。行数は `[IO.File]::ReadAllLines` の件数。Unity は起動していない。
- S4-3b の Phase A の案（branch `claude/lan-content-origin` の worktree の `docs/handoff/LAN_CONTENT_ORIGIN.md` §2.8。未凍結）を読み、§2.9 で依る所を書いた。
- 2026-11-30、`develop`（`f0bad7c0`。S4-3b・S4-4a・S4-4c の merge の後）を branch に merge し、S4-3b が変えた file（`ContentAcquireLauncher.cs`・`PlayEntryInterceptor.cs`・`PlayEntryWindow.cs`・`Scenario.psm1` と test）を読み直して、§1 の現況・§2.9・§3 の行数を直した。S4-3b が本書へ送った入力（program §8 の「S4-3b から移送した入力」の S4-3c の項）と、S4-4c の結論（program §5.3「登録の寿命の実測」）も読んだ。Unity は起動していない。
- 2026-12-01（revision 1）、`develop`（`4ab02489`）を branch に merge した。`f0bad7c0` の後の 26 commit は streaming の benchmark（`unity/Assets/OneStarMaker/Tests/Streaming/Benchmark/`、`docs/handoff/` の 2 本、`docs/README.md`）だけで、本書の §3 の file と重ならない（`git diff --name-only`）。§1 の現況の表は revision 0 の A1 の時点の物で、行数は直していない（revision 1 が触る file の今の行数は §3）。D-10 の前提は実機のスパイクで見た（§6「スパイク（revision 1 の A の入力）」。各 1 回の観測）。
- 2026-12-01（revision 2）、branch の `27d6fb0c`（revision 1 の owner の裁定の記録）と、working tree の §6「スパイク 2」（未 commit）を読んだ。base は取り直していない（`4ab02489` のまま）。code は `ContentAcquireLauncher.cs`・`PlayEntryTransaction.cs`・`PlayEntryInterceptor.cs`・`PlayEntryDecision.cs`・`PlayEntryRecord.cs`・`ContentAcquireRequests.cs` と、Framework の `ContentInstaller.cs`・`ContentAcquisition.cs`・`ContentOriginCallScope.cs`（取消の token を見る所）を読んだ。`67d77564` から `27d6fb0c` までの code の差分は `develop` の merge（streaming の benchmark）だけで、revision 1 の D-10 は code に無い（`git grep`）。§3 の revision 2 の行数は `27d6fb0c` の `wc -l`。PR #223 の 2026-11-30T19:08Z の「Phase A revision 1 凍結前レビュー」と 19:23Z の「Unity 7 / CoreCLR を見据えた D-5・D-10 の負債解消計画」のコメントを読んだ（採否は §5.1）。Unity は起動していない。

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
| 取得の途中で task が失われた時、staging は次の install の `MakeRoom` が片付ける（印を書く前の staging は残る。U11 の (t)）。cache の `transaction.lock` の handle が reload の時に離れるかは測っていない。S4-4c は、登録の 2 つの lock（cache の lock とは別の file）が Play に入る時の reload と Play の中の compile の reload の後に排他で開けることを測った（1 層・Scene なしの範囲） | [13 章](../../unity/Assets/Docs/Architecture/13-resource-system.md)「まだ保証しないこと」（`:446`）、S4-3a の HANDOFF（Phase D で削除済み。program §8 の S4-3a の行）、program §5.3「登録の寿命の実測」 | handle が離れないと、以後の全ての取得と Play の候補が `Busy` になりうる。S4-4c の観測は cache の lock の保証にしない（D-5 の保留は task の喪失そのものを防ぐために要る）。revision 2: スパイク 2 の L0 で、cache の lock の handle は reload で離れることを見た。D-5 を reload の直前の取消に置き換えた |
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
- **reload の前の取消（revision 2）:** script の reload の直前（`AssemblyReloadEvents.beforeAssemblyReload`）に、launcher が走っている取得の操作を取り消し、取得の本体の task の終わりを上限つきで待ち、その操作の結果を保存すること（D-5）。callback の最初にその domain の受け付けを閉じ、以後その domain では取得を始めない。取得は reload をまたいで続かず、reload の後に自動で始め直さない。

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
- **D-3 終わった後:** 取得が終わった次の idle の tick で、facts を集め直して判定をやり直し、次の順で最初に当たった所で決める（外部計画レビューの X-1・X-7・Y-1・Z-1・Z-2・Z-5 を採用。AC6 はこの順を検証する）。① 待ちの間に Play・移行に入ったことを transaction が見た（待ちの tick ごとに記録する）、または compile 中・import 中 → 「取得の間に Editor の状態が変わった。もう一度 Play を押す」の `Blocked`。② 再判定が `NoVerifiedCandidate` より前のどの行でも（行の列挙に依らず前の全ての行。素通りの行も含む）→ 同じ「状態が変わった」の `Blocked` で、理由に元の rule と理由（`ConflictingState` なら `ConflictReason`）を 1 行足す。入口は待ちの後に判定の外で Play を許さず、他の入口の ledger の下で Play に入らない。③ 再判定が介入 → 取得の対象の違いに依らず、今の順（未保存の asset の確認 → 複製 → 上書きの段 → ledger → 計画の公開 → `EnterPlaymode`）を同じ tick で続ける。④ 再判定が `NoVerifiedCandidate` で、待っていた取得が先行の待ち（始まり方 `Deferred`）で、その結果が `Canceled` でなく（取消は合流・先行の全ての待ち手に効く。D-4 の (b)。`Canceled` なら ⑥ へ進む。5 巡目の W-3 を採用）、この Play でまだ自分の取得を始めていない → D-1 のとおり `Start(trigger)` を 1 回呼ぶ（`Started`・`Joined` なら相 `Acquiring` に戻る。`Refused` なら D-1 の `Refused` の止まり方。2 度目の `Deferred` は待つべき id の有無に依らず待たず、① と同じ「Editor の状態が変わった」の `Blocked`。5 巡目の W-7 を採用）。⑤ 再判定が `NoVerifiedCandidate` で、待っていた取得（始まり方 `Started`・`Joined`）の合流の key と今の設定の key が `Admit` で合流にならない（待ちの間に Delivery の窓で cache root を変えた等。比べるのは launcher の internal の `SameInputsAsNow(operationId)` で、入口は key を持たない。今の設定の読みが投げた時は偽を返し、理由に例外の文を足す。5 巡目の W-9 を採用）→ 「設定が変わった」の `Blocked`。⑥ 再判定が `NoVerifiedCandidate` → 待っていた取得の結果（番号・状態・理由）を理由に足した `Blocked`（回復の値は変えない）。⑦ 候補の後の拒否の行（`BuiltWithReusableScenes`、`SnapshotNothingToCarry`、`SnapshotUnsupportedScenes`）→ 取得の対象の違いに依らず、その計画の rule・理由・回復の値のまま、取得の結果を理由に 1 行足した `Blocked`。取得を始める前に、候補が来ても止まると分かる拒否を前に判定して取得を省くことはしない（判定表の `Decide` の行と順を変えないため。取った content は次の Play で使える）。
- **D-4 取消（横断計画レビュー P1-2 を採用。3 つの操作を分ける）:** (a) 待ちの間の 2 度目の Play の押下は重複の抑止だけ（D-2）。(b) 窓の取得の Cancel は今のまま取得の操作の全体を取り消し、合流している全ての待ち手に効く。取消で終わった後も D-3 のとおり判定し、他に検証済みの base があれば（先行の待ちの間は候補の段が拒否していた base など）それで入り、Warning「取得を取り消した。install 済みの <revision> で Play する」を出す。無ければ `Blocked`（理由に `Canceled`）。(c) 窓の「Stop waiting for Play」（入口の transaction が相 `Acquiring` の時だけ押せる）は、この Play の待ちだけを捨てる: transaction を `Idle` に戻し、record を「利用者が Play の待ちをやめた（取得 #<番号> は取り消していない）」の `Blocked` にし、取得を取り消さない（取消を呼ばずに待ちを捨てる。S4-3b から移送した入力の (1)）。続いた取得の結果は launcher と依頼の処理が今のまま扱う。待ちの始まりの Console の 1 行に、(b) と (c) の場所を書く。窓の 2 つのボタンの説明（tooltip と待ちの間の 1 行）は、(b) を「取得を取り消す。install 済みの別の base があれば、その base で Play が始まる」、(c) を「この Play をやめる。取得は続く」と書き、(b) を Play の取消と誤認させない（6 巡目の R-3 を採用）。
- **D-5 取得の途中の domain reload（revision 2 で置き換えた。revision 0 は取得の全期間の reload の保留）:** script の reload は取得の終わりを待たない。launcher は static の初期化（`[InitializeOnLoad]` の static constructor。domain ごとに 1 回）で `AssemblyReloadEvents.beforeAssemblyReload` を購読する。取得の寿命の所有者は launcher で、3 つのきっかけで同じ。callback は、まず受け付けを閉じ、走っている操作があれば続きを順に行い、無ければそこで終わる。
  - 受け付けを閉じる（外部計画レビュー P1-1）: callback の最初に（取消 (a) より前、例外を出しうる処理より前に）、その domain の受け付けを閉じる static の印（`_admissionClosed`）を立てる。閉じた後の `Start`（3 つのきっかけと public の `Start()` の wrapper）は、設定を読まずに待つべき id の無い `Deferred` を返す（理由は「script の reload の途中」の文）。public の `Start()` は今の wrapper のまま、新しい番号の `Rejected` を直近の結果に残す。依頼の処理は今の規則（`Deferred` → 処理中の file を戻す）で戻し、reload の後に処理し直される。印の寿命は domain で、新しい domain では開いている（static の初期値）。印は reload の後に始まる code generation への引き継ぎを持たない。理由: code unload の取消は利用者の取消と意味が違い、reload が始まった世代から新しい取得を始める理由は無い。上限を超えた worker が cache の lock を持ちうるので、同じ domain の中で再び受け付けると、その lock と取り合う。
  - 例外を外へ出さない（A2 の G-2）: callback の本体の全体を try/catch で囲み、例外は log に出して外へ出さない。`beforeAssemblyReload` が購読者ごとに例外を分けるかは確かめていないので、launcher と入口（D-11）のどちらの callback も、相手の callback を止めない形にする。launcher は、例外を出しうる処理（結果の欄、保存、log）より先に、受け付けの印と (a) の取消を行う（取消が呼ばれないと、worker が止まらず reload がスパイク 2 の B0 のように止まる）。
  - (a) 取消: 取消の理由を決めてから、今の `Cancel()` と同じ token を取り消す。token がまだ取り消されていない時だけ、中断の理由を code unload にする（結果の欄 `interruption` が `CodeUnload`、理由の文は reload の internal const）。利用者の取消で既に取り消されていれば、`interruption` は空で、理由は利用者の取消の理由のまま（A2 の V10）。中断の理由は static の印に持たず、(c) へ引数で渡す（A2 の G-5）。launcher は callback の初めに reload の 1 行（reload の行。番号を含む）を出し、(b) の後に待った ms を出す（A2 の V11。同じ行でも 2 行でもよい）。
  - 機械が読める中断の理由（外部計画レビュー P1-1）: `ContentAcquireOutcome`（Editor の internal の型）に欄 `interruption` を 1 つ足す。値は `CodeUnload`（reload の前の取消で終わった操作。上限を超えた時を含む）か空。依頼の処理（D-6 の戻す規則、`CheckWait`）と AC9 の照合は、この欄で判定する。理由の文の const は利用者向けの文と test の照合先として残し、制御には使わない。
  - (b) worker の終わりを上限 5 秒待つ: 待つのは worker の task（下の (i) が返す task）だけで、`RunAndStore` の task（`Running`）は待たない。その続きは main thread を要るので、main thread の callback の中で待つと止まる（CoreCLR コメントの A の 3）。待ちは port `WaitForWorker`（`Func<Task, TimeSpan, bool>`）越しにする。口の意味は「上限までに worker の task が終わったか」で、成功・`Faulted`・`Canceled` のどれで終わっても真、終わらなければ偽。既定の実物は投げない待ち方にする（`((IAsyncResult)task).AsyncWaitHandle.WaitOne(limit)` の真偽か、それと同じ意味の形。`Task.Wait(TimeSpan)` は `Faulted`・`Canceled` の task で投げるので使わない。A2 の G-3・V8）。単体 test はこの口を差し替えて、時刻を使わずに上限への到達を作る。callback が使う port（`WaitForWorker`・`SaveSelection`・`UtcNow`）は、操作を始めた時の ports で、走っている操作の欄に持つ（寿命は操作と同じ。A2 の G-4）。
  - (c) 終わりの処理を callback の中で同期に行う: worker の task が成功で終わっていれば、その結果から下の (ii) で結果の欄を作る（取消の後でも成功で終わった・`Canceled` 以外で終わった時は、その状態のまま書く。成功なら選んだ base を保存する。Play が使う revision の確かめ（content の tree の全体の検証）は reload を待たせるので (ii) の flag で行わず、`playReason` に「script の reload で確かめていない」と書く。次の Play の入口は自分で候補を検証する）。取消で `Canceled` に終わった結果は、(a) で決めた中断の理由と文を持つ（code unload なら Framework の「Canceled by the caller.」を reload の文で置き換える）。`Faulted` で終わった worker は、`RunAndStore` と同じく例外の文の `Failed` にする。上限までに終わらなければ、状態 `Canceled`、`interruption` が `CodeUnload`、理由は「reload の前に上限までに止まらなかった」の文（別の internal const）の結果を作り、Warning を 1 回出す。その後の worker の扱いは Unity に任せる（旧 domain の thread が止まるまで reload が待つことはスパイク 2 の B0 で観測した。止まらない区間の長さは後続の実測。§2.8）。
  - 診断の保存と、排他の解放・再 admission を分ける（外部計画レビュー P1-1）: 上限を超えた時も、診断の結果（上の `Canceled` の結果）を保存して `Finish` する（id の結果と直近の結果が読め、走っていない状態になる）。これは「この操作の結果を診断に残した」の意味だけで、worker が cache の lock を離したことも、この domain で新しい取得を始めてよいことも意味しない。受け付けは閉じたままで、この domain の中では再び admission しない。lock の解放と再 admission は、reload の後の新しい domain で cache の lock を取り直す今の道に任せる（lock が取れなければ今のとおり `Busy`）。
  - `RunAsync` を 2 つに分ける（A2 の G-1。今の `RunAsync` は worker を始める所（`ContentAcquireLauncher.cs:530`）、選んだ base の保存（`:537-558`）、Play の revision の確かめ（`:561-566`）、warning の組み立てを 1 つに持つ）: (i) worker を始めて task を返す部分。最初の `await` の前に、その task を走っている操作の欄へ入れる（`Start` の同期の区間の中で入る）。(ii) worker の結果から結果の欄を作る同期の関数。`Fill`、`RemovedInstalls` の warning、成功の時の選んだ base の保存、Play の revision の確かめ（行うかの flag）、warning の Console への出力を受け持つ。通常の続き（`RunAndStore`）は (i) を `await` した後に (ii) を呼び、callback は (c) で (ii) を呼ぶ。`Fill` は変えない。
  - 終わりの処理の 1 本化: 今の `RunAndStore` の終わり（id の結果の保存 → 直近の結果 → 走っていない状態 → end の log）を 1 つの関数（`Finish`）に寄せ、通常の続きと callback の両方が (ii) の後に呼ぶ。同じ操作で 2 回走らないよう、id の守りを `RunAndStore` の (i) と (ii) の間の 1 か所に置く: 続きは (i) の `await` の後、走っている操作の id がその操作の id でなければ（callback が終えた）、(ii) も `Finish` も呼ばずに抜ける（旧世代の続きが新しい操作の結果や状態を書かない。CoreCLR コメントの A の 4）。callback は走っている操作の id で (ii) と `Finish` を 1 回呼ぶ。どちらも main thread で動くので、守るのは順だけで lock は要らない。`Finish` は worker の task が終わっている時だけ `CancellationTokenSource` を破棄する。上限で抜けた時は破棄せず（走り続ける worker がその token を持つ）、domain の unload に任せる（A2 の G-6）。
  - 上限 5 秒の意味と理由: 5 秒は worker の task を待つ口の上限で、reload の全体、`Cancel()`、callback の同期の保存の上限ではない（外部計画レビュー P1-2）。窓の取得の欄の 1 行と、上限の Warning の文もこの区別を保つ（例えば「reload の前に取得を取り消し、止まるのを最大 5 秒待つ。止まらなければ reload は取得が止まるまで待つ」の意味にし、「5 秒で reload する」と読める文にしない）。スパイク 2 の B1・B1c で、token を見る区間（content の copy）で切った worker は 13・16 ms で終わった。5 秒はその約 300 倍で、run の前に固定した G1 の規則と同じ値なので、スパイクの観測がそのまま根拠になる。上限は「reload がいつまで待つか」を決めない（worker が止まるまで Unity が待つ。B0）。決めるのは、callback が結果を書いて main thread を返すまでの最長と、「止まらなかった」の結果を診断に残す境で、5 秒を超える freeze は利用者に見える。token を見ない区間がこれを超えるかは後続の実測が決める（§2.8）。
  - 保留を外す: `ContentAcquirePorts.HoldReload`・`NoHold`、`ReloadHold`、`DefaultPorts` の保留の実物、`RunAndStore` の保留の解放、保留の test（`ReloadHold_IsReleasedOnceOnEveryEnding` と fixture の `HoldCounter`）を消す。保留を前提にした doc と comment（`WithAcquire` の doc `ContentAcquireLauncher.cs:82-85`、static constructor の comment `:276-277`、`Start` の doc `:359`）も直す（A2 の G-7）。これは D-5 の置き換えの残骸で、「参照 0 を削除理由にしない」の契約の対象ではない（置き換えたので削除する）。窓の取得の欄の「取得の間は script の reload を保留する」の 1 行は、script の reload が取得を取り消すことを示す 1 行（上の 5 秒の区別を保つ文）に替える。
  - 自動で再開しない: reload で取り消した取得を、launcher は reload の後に始め直さない。窓と Play の入口の取得は、利用者がもう一度押す（Play の待ちは下の初期化が理由つきで閉じる）。依頼の取得は、取り消された 1 回を 1 回に数えない: 処理中の file が reload の後に元の名前へ戻り D-6 の今の規則で処理し直されるか、reload の前に依頼の処理が `interruption` が `CodeUnload` の結果を読んだ時は `Deferred` と同じく処理中の file を戻す（D-6。A2 の V7）。理由: 取得元が手元の directory と LAN の今は、取り直しの代価が小さい（スパイク 2 の B1・B1c の次の取得は数秒で `Acquired`）。reload をまたいで続ける・途中から再開するには、操作の状態を domain の外へ持ち出す所有者（永続の queue や別の process）が要り、大きな遠い取得の再開は S4-4 側の問いである。
  - reload の後の初期化（revision 0 の形のまま）: 入口は Editor の起動と reload の後（`[InitializeOnLoad]`）に record が `Acquiring` のままなら、「script の reload で Play の待ちが途切れた。もう一度 Play を押す」で `Blocked` にする。record は待っている取得の id を持ち、その id の結果が `SessionState` に残っていれば（reload の前の callback が保存した `Canceled`・`interruption` が `CodeUnload` の結果、または取消の前に終わった成功）、結果（番号・状態・対象・取得元・digest の出所）を record に写してから閉じる（A3 で V-2 を採用）。閉じるかと閉じる理由は、record の値を受けて計画を返す Unity 無しの関数（`PlayEntryDecision.CloseInterruptedWait`）が決め、`PlayEntryRecord` は保存だけを持つ（A3 で G-3 を採用）。
  - 待ちは初期化だけが閉じる（外部計画レビュー P1-1 で、見込みから仕組みに置き換えた）: 入口の reload の前の口（D-11）は、どの相でも transaction を「reload で閉じた」状態にし、以後の tick と `ExitingEditMode` は何もしない（`EnterPlaymode` も取得の開始も呼ばない）。このため、callback と domain の unload の間に update の tick が来ても（スパイク 2 の B1 の log の順では来ない: `Reloading assemblies` → `Begin MonoManager ReloadAssembly` → callback → `domain initialized`。1 回の観測）、D-3 の ③ の Play の要求も ⑥ の閉じも起きず、待ちは初期化（`CloseInterruptedWait`）だけが閉じる。期待の枝は 1 つ（AC9）。A2 の V6 で足した 2 本目の枝（⑥ で閉じる）はこれで外した。launcher の購読と入口の購読の順には依らない（入口は相 `Acquiring` で record を書かず、閉じるのは transaction のメモリだけ。両方の callback が例外を外へ出さない時に成り立つ。上の「例外を外へ出さない」）。
- **D-6 取得の依頼（hook の公開入口）:** 公開入口は `tools/content-acquire-request.ps1`（引数 `-ProjectPath`。省けば script と同じ checkout の `unity`）で、依頼の file を呼び出しごとに GUID を含む一時名（同じ directory）に書き、元の名前へ上書きの rename で置き換えるだけで Unity を起動しない（同時に起動した script の一時名は衝突せず、最後に置き換えた依頼が残る）。file は版 1 の `version`・`requestId`（GUID）・`requestedUtc`・`source`（既定 `script`）を持つ。Editor の側（`ContentAcquireRequests`、`[InitializeOnLoad]`）は約 1 秒ごとに file の有無を見て、Editor が idle（Play でも移行中でもなく、compile・import 中でなく、取得の操作が走っておらず、Play の入口の transaction が `Idle` で再 Play を待っていない）の時に、依頼の file を処理中の名前（`OSMContentAcquireRequest.processing.json`）へ rename して取り、入口の今の RunPurpose で取得の操作を 1 回始める（きっかけ `Request`）。処理中に script が書いた新しい依頼は元の名前に残るので、比べてから消す間の競合が無い（X-10 を採用）。**依頼は積み上がる queue ではなく、合流する通知（coalescing mailbox）である:** 1 つの依頼は「処理の時点の checkout で取得を 1 回走らせよ」という通知で、まだ処理されていない古い通知は新しい通知に集約される（古い通知の分の取得を別に走らせない）。**処理中の file を元の名前へ戻す操作（以下「戻す」）は、上書きしない rename の 1 回で行う**（存在を確かめてから上書きする 2 段にしない。その間に script が書いた新しい依頼を失うため）。戻す rename が宛先が既にあることで失敗した時だけ、新しい通知が古い通知を集約したとして処理中の file を消す。それ以外の I/O の失敗では処理中の file を残し、理由を Warning に 1 回出して次の機会に戻し直す（6 巡目の R-1 を採用）。消すかどうかは `Start(trigger)` の始まり方（§2.1）で決め、結果の `state` や理由の文字列では決めない（X-2・Y-8、横断計画レビュー P1-1 を採用）: `Deferred`（Editor が忙しい、合流の key が違う操作が走っている）の時は処理中の file を戻し、次の機会に回す。`Refused`（設定が読めない、S4-3d の読めない pin）の時は理由を Warning に 1 回出して処理中の file を消す（同じ入力では始まらないので戻さない。利用者が設定を直した後に script かボタンで出し直す）。`Started`・`Joined` の時は、結果がどの状態でも（開始の後の `Rejected`・`Failed` を含む）終わった時に処理中の file を消し（revision 2 の例外: 結果の欄 `interruption` が `CodeUnload` の時（script の reload の前の取消で終わった）は、`Deferred` と同じく処理中の file を戻す。script の reload で取り消された 1 回は「取得を 1 回走らせた」に数えない。判定は欄で行い、理由の文では分けない。D-5、A2 の V7、外部計画レビュー P1-1）、成功以外は理由を Warning に出す（毎秒の再試行にしない）。待っている id が走っていないのに結果が無い（`OutcomeUnavailable`）時は、Warning を 1 回出して処理中の file を戻し、次の機会に処理し直す（`AlreadyInstalled` なら bytes を読まない。黙って捨てない。5 巡目の W-6 を採用）。reload の後と Editor の起動の時に処理中の file が残っていれば、同じ規則で戻して処理し直す（`AlreadyInstalled` なら bytes を読まない）。形が読めない file は Warning を 1 回出して消す。
  - 依頼の意味（横断計画レビュー P2 の 1 つ目）: 依頼は「処理する時点の checkout と入口の RunPurpose で取得せよ」という通知で、書いた時点の revision を固定しない。対象の (revision, digest) は処理の時に launcher が今の設定の読み（S4-3d の後は pin を含む）から決める。pin を書く者（S5 の VCS の adapter 等）は pin の更新を終えてから依頼を書く順を守ればよい（S5 へ申し送る。§2.8）。依頼の file は `requestId` 以外に対象の値を持たない。
  - Editor が開いている時は数秒以内に始まり、閉じている時は次の起動の後に始まる。Editor を閉じたまま取得を済ませる batch の入口は作らない（Editor が開くまで Play は無いので、待ちの総量は変わらない。batch は Editor と project lock を取り合う。要る時に S5 か別の行が足す）。
  - 依頼の処理は入口の経路が Source でも行う（cache に入れるだけで Play を変えない）。
  - VCS の hook の file は repo に置かない。VCS ごとに置き場が違い、install は利用者の明示の操作で、tracked の hook はこの repo の開発者の checkout の動きを変えるからである。最小の hook は「checkout の後に `pwsh tools/content-acquire-request.ps1` を呼ぶ 1 行」で、README の「試す」に例を書く（Phase D の harvest）。SVN の型も VCS の型も OSM に入らない（program §7 の D8）。手で checkout する人は同じ script か窓のボタンを使い、同じ取得元の列と head の規則で取る。
- **D-7 取得元に依らない:** 3 つのきっかけはどれも `ContentAcquireLauncher` を通り、取得元の列（`ContentOriginSettings`）・取得元の型・`Id` を見ない。
- **D-8 検証の基盤の外部 command（S4-V から移送）:** 本書の hook の case は checkout Y を使う case で script を走らせる（script は Y の `UserSettings` に書く）。checkout を使わない case の外部 command は、基盤が process を作る前に拒む（case の記録に原因を残して非 0）。補助の process と揃えて全ての checkout を隔離する案は採らない。checkout を使わない外部 command の実の使い方が無く、拒めば「確かめられない command が checkout に触れていたかもしれない」状態そのものが起きないからである。使い方が出来た行が、理由と offline test を付けて緩める。
- **D-9 S4-3a の driver は変えない:** U11 の (v) は本書の driver が写さない（`Start` の応答を失った時は、直後に番号と `IsRunning` を 1 回読み、始まっていなければ case を `not-started` で止める）。S4-3a の driver の修正は U11 のまま。
- **D-10（revision 1 の「要求済みで未処理の script の reload」の読み）は revision 2 で削除した。** 保留（D-5）を外したので、保留が作る道（保留の解除の後の reload が、Play に入った直後に起きる）が無い。番号は再利用しない。置いた経緯は §6「差し戻しの B（巡 1）」「スパイク（revision 1 の A の入力）」と §5.1 の revision 1 の段に残る。
- **D-11 押下が script の reload で消える時（revision 2。スパイク 2 の P0）:**
  - 起きる事: 入口は取り消した押下の判定を次の tick で行う（相 `WaitingForTick`。`PlayEntryTransaction.cs:139-148`）。押下の後で tick の前に reload が起きると transaction が消え、record は何も書かれず、押下は理由なしに消える（P0: 同じ `eval` の `RequestScriptReload()` と `EnterPlaymode()` で、reload が起き、Play に入らず、record は空のまま）。
  - 入口の購読: `PlayEntryInterceptor` も static の初期化で `AssemblyReloadEvents.beforeAssemblyReload` を購読し、transaction の reload の前の口（`OnBeforeAssemblyReload`）を呼ぶ。transaction は「相が `WaitingForTick` か」を Unity 無しの関数（`PlayEntryDecision` に置く。例: `PressInterruptedByReload(bool waitingForTick)`）に渡し、その時だけ計画が返る。返れば計画を返し、interceptor が record に保存する（`PlayEntryRecord.MarkBlocked`。record は保存だけ。G-3 と同じ分け方）。reload の直前なので窓は開かない（窓は reload の後に record から出す）。callback の本体の全体を try/catch で囲み、例外（`MarkBlocked` の保存、`Changed` の購読者の Toolbar の更新など）は log に出して外へ出さない（launcher の取消を止めないため。D-5、A2 の G-2）。`MarkBlocked` は今のとおり Console に `[PlayEntry] policy:` の 1 行（`rule=EntryFailed` と D-11 の文）を出す（`PlayEntryRecord.cs:257-262`）。この行は実機の合格の証拠に使う（AC9b）。
  - 計画: `Blocked`、rule `EntryFailed`、回復なし、実効 mode は空、理由は「script の reload でこの Play が入口の判定の前に途切れた。もう一度 Play を押す」の文（`PlayEntryDecision` の internal const。test と判定 C の照合はこの const を照合先にする）。
  - rule と回復の値の理由: この押下はまだ判定表を通っていない（`OnExitingEditMode` の判定は取り消すかどうかにだけ使う仮の判定で、候補を検証していない。経路 Built では候補が無いと読む）。判定表の行（`NoVerifiedCandidate` など）を書くと、行われていない判定を record が主張する。`EntryFailed` は「入口が読み・適用を終えられず、何が起きるか分からない Play を始めない」の既存の行で、新しい enum の値を足さずに済む（`Decide` と record の rule の列は変わらない）。回復は、reload の後にもう一度 Play を押すことで、既存の回復（空の Scene、検証 Play、経路の切り替え）のどれも当たらないので無し。
  - transaction を閉じる（外部計画レビュー P1-1）: reload の前の口は、計画の有無に依らず、どの相でも transaction を「reload で閉じた」状態（`_closedForReload`。メモリの flag で、相の enum の値は足さない）にし、相を `Idle` に戻す。閉じた後の `OnTick`・`OnExitingEditMode`・`AbandonWait`・`RecoverInEmptyScene` は何もせず（`EnterPlaymode`・取得の開始・facts の採取・record の書き込みを呼ばない）、`IsEntryIdle` は偽を返す。flag の寿命は transaction（domain）で、reload の後の新しい domain の transaction は開いている。理由: reload が始まった世代から Play を要求する理由は無く、callback と unload の間に tick が来ても D-3 の ③ の Play の要求や ⑥ の閉じを起こさないため（D-5 の「待ちは初期化だけが閉じる」）。
  - 相ごとの record: 相 `WaitingForTick` だけが上の計画を record に書く。相 `Acquiring` は record を書かず、初期化が閉じる（D-5。launcher の購読との順に依らないため）。相 `Idle` は押下が無い。相 `Entering` は `Proceed` の同期の呼び出しの中だけの相で、reload の callback と重ならない。
  - 扱わない事: 入口の `EnterPlaymode()` の要求（`Proceed`）の後、Play に入る前に reload が先に起きる順（transaction の `_awaitingPlay` が消え、record は `Planned` のまま残りうる）。revision 0 からある順で、保留の撤去と関係しない。N1 の主張から外し、§2.8 へ送る（A2 の V9）。初期化で `Planned` を閉じる案は採らない: Play に入れなかった時の古い `Planned` の record（`PlayEntryTransaction.cs:179-186` の道は record を閉じない）まで、reload の理由で上書きしうるからである。

### 2.4 このスライスの問いと、進める最低条件

- このスライスが答える問い: Play を押した時の取得、Play 入口の先読み、checkout hook が呼ぶ公開入口（U7）を、取得元の種類に依らずに持てるか（program §8 の S4-3c の行）。本書の答えの形: 先読みは revision 全体の配布の下では Play を押した時の取得と同じ操作で（§2.2）、Play を押した時の取得と取得の依頼を、取得元に依らない 1 つの取得の操作の上に、Play の入口の 3 条件と transaction の性質を崩さずに持てるか。

#### 不変条件（起きてはいけないこと）

| ID | 守る主張 | 主張を崩しうる既存の経路と、探索した境界 |
|---|---|---|
| N1 | 1 回の Play の押下は、Play に 1 回入るか、理由つきの `Blocked` で終わるかのどちらかで、2 回入ることも、record が `Acquiring`・`Planned` のまま黙って消えることも無い。ただし、入口の `EnterPlaymode` の要求（`Proceed`）の後、Play に入る前に script の reload が先に起きる順は、この主張から外す（record が `Planned` のまま残りうる。revision 0 からある順で、revision 2 が作った道ではない。§2.8 へ送る。A2 の V9） | transaction の状態はメモリにだけあり reload で消える（`PlayEntryTransaction.cs:87-89`）。待ちの間の 2 度目の押下（`WaitingForTick` と `Acquiring` の扱い `:113-117`。取り消すだけ）。再 Play が Play に至らない（`_awaitingPlay`、`:179-186`）。行番号は revision 0 の実装の後の 425 行の file（revision 2 の A2 の V13 で直した）。取得の終わりと tick の間の reload。検証 Play が待ちの間に Play に入る（`VerifyPlaySequence` は入口と別に `EnterPlaymode` を呼ぶ。`VerifyPlayLauncher.cs:135-136`）。取得の待ちの間の reload（transaction が消える。record は `Acquiring` のまま残り、初期化が閉じる。D-5）。押下の後で tick の前の reload（transaction が消え、record に何も書かれず押下が理由なしに消える。スパイク 2 の P0。revision 2、D-11）。未確認: Unity が `EnterPlaymode` の要求を受理せずに捨てる条件の網羅。主張から外した順（入口の `EnterPlaymode` の要求の後で Play に入る前に reload が先に起きる）は §2.8 |
| N2 | 利用者の明示設定（`content:` の 3 key と上書きの 2 key のどの層の値、手で戻す ledger、Variant profile、コマンドラインの値）を書き換えず、明示設定がある Play で取得を始めない。1 回の ledger は、その Play の `EnterPlaymode` と同じ tick でだけ置く | 判定表の行の順（`PlayEntryDecision.cs:197-246`。明示設定と ledger の行は `NoVerifiedCandidate` より前）。1 回の ledger は idle で戻る（`ContentDeliveryPlayBridge.cs:139-143`）ので、待ちの前に置くと待ちの間に戻り、再 Play が ledger なしで入る。待ちの間に利用者が環境変数・app-config を変える、Delivery の窓で「Use For Next Play」を押す。探索した境界: 入口が置く値は `ApplyForOnePlay` の 1 か所（`PlayEntryInterceptor.cs:36`）。未確認: 他の editor の拡張が待ちの間に process の環境変数を変える経路 |
| N3 | 取得のきっかけと結果を診断できる: 取得を伴った Play の record と Console に、きっかけ・操作の番号・取得の状態・対象・取得元・digest の出所・Play が使った revision が残り、取得の失敗で止まった Play は取得の理由を示す | 取得の結果は static で reload で消え（`ContentAcquireLauncher.cs:178`）、直近の 1 件しか持たない（`:178`、`:323`）。`Start` は拒否の時も番号を返すので、番号だけで待つと始まっていない操作を待つ（`:233-279`）。待っている番号と違う操作の結果を読む（窓のボタンが間に始めた操作）。取得の失敗が「候補なし」の文に埋もれる（`PlayEntryDecision.cs:243-246`） |
| N4 | 取得の途中の script の reload は、取得の終わりを待たない（reload が待つのは、取得が取消を見ない区間だけ）。reload で取得が切れても、cache は壊れず（installed に部分の revision が無く、残った staging は候補にならない）、cache の lock は残らず、以後の Play と取得が `Busy` で止まり続けず、次の取得で取り直せる。取得の install が、Play の入口が検証した候補を Play の登録の前に消さない（revision 2 で主張を書き直した。revision 0 は「取得の task が compile で途中で失われない」） | reload は旧 domain の thread が止まるまで待つ（スパイク 2 の B0: 取消の無い worker が止まらず、reload が 25 分進まなかった）。このため、reload の前の取消（D-5）の後も worker が token を見ない間は reload が止まる。token を見ない区間は Framework の `ContentDeliveryFiles.VerifyTree` の hash、`EnsureCapacityUnsafe` の追い出し、最後の `MoveDirectory`（`ContentInstaller.cs:92,109,114`）。取得元の呼び出しは取消で待ちを打ち切られるが、塞がれた thread はその呼び出しが戻るまで残る（`ContentOriginCallScope`。打ち切った後も続く thread が reload を止めるかは、LAN の 1 経路（content の file の送信の途中で止めた server）を初期 gate の E-C6L で確かめる（AC8b。外部計画レビュー P1-2）。hash・追い出し・rename の全ての組合せと別の PC は後続）。callback が上限で抜けた後も worker が install を続ける（rename の後なら install は完全で、次の取得は `AlreadyInstalled`。rename の前なら印つきで receipt の無い staging が残り、候補にならない。B0 の後始末の観測）。`transaction.lock`（`FileShare.None`、`ContentCacheStore.cs:106`）の handle は reload で離れ（スパイク 2 の L0）、process の死でも離れる（B0）。印を書く前の staging は残る（13 章 `:446`。掃除は S4-3c-2）。reload の前の処理が同じ操作を 2 回終える、旧 domain の続きが新しい操作の状態を書く（D-5 の id の守り）。取得の容量の確保（`MakeRoom`、`ContentCacheStore.cs:184-232`）は今回の対象でも known-good でもない install を消すので、入口の検証から Play の登録までの間に依頼の取得が走ると、検証した候補が消えうる（S4-3b の D-8 の (1)(2) と同じ順の要求）。探索した境界: launcher の始め方と終わり方、Framework の `ContentAcquisition.ExecuteAsync`・`ContentInstaller.InstallCore` の token を見る所、`ContentOriginCallScope` の打ち切りの規則（読んだだけで、Framework は変えない）。未確認: 取消を見ない区間の長さ（大きな content の hash など）、reload の後の次の取得で選んだ base の記録の書き込み（`ContentBaseSelection.cs:115` の `File.Replace`）が「The acquired base could not be recorded」の Warning で失敗した 1 回（スパイク 2 の C0。旧 domain の続きは走っておらず、原因は確かめていない。cache の install は正しく、Play は install の時刻の順で base を選ぶ。A2 の V5）、LAN の取得元の読みを切った時の順、切り所が copy の 1 か所以外の時（スパイク 2 は 1 か所だけ）、Unity の lifecycle API の発火の順と `beforeAssemblyReload` の関係、Unity 7（CoreCLR）での同じ順（いずれも §2.8 の後続） |
| N5 | きっかけの code が取得元の種類で分岐しない | 入口・依頼の code が `ContentOriginSettings`・`ContentOrigins`・`IContentOrigin` を参照すると、取得元を足すたびにきっかけの code が変わる |
| N6 | 取得を使わない Play の動きが変わらない: 経路 Source、明示設定・ledger の Play、検証済みの候補がある経路 Built 系統の Play は、取得元を照会せず、判定の行・置く値・回復の値が今と同じ。依頼の file が無い間、依頼の処理は何もしない。revision 2 の例外は 1 つ: 押下の後で入口の判定の前に script の reload が起きた時、record に理由つきの `Blocked` を残す（D-11。Play に入らないことは今と同じで、record が空のまま押下が消える所だけが変わる） | 判定は `NoVerifiedCandidate` 以外の行で今のまま決まる必要がある（test の完全一致 `PlayEntryDecisionTests.cs:338,462`）。依頼の処理の update の購読は全ての Editor で走る |
| N7 | 公開入口は依頼の file だけを書き、Unity を起動せず、cache・設定・source に触れない。依頼は合流する通知で、積み上がる queue ではない（D-6）。書いた依頼は、取得の操作が 1 回走り終わるか（script の reload で取り消された 1 回は数えず、依頼は戻って処理し直される。revision 2）、始まり方が `Refused` の理由を Warning に出すか、形が読めない理由を Warning に出すか、まだ処理されていない間に後の依頼に集約されるかのどれかで消え、それ以外の道で黙って捨てられない（5 巡目の W-4、6 巡目の R-1 を採用）。集約された後も、後の依頼が処理の時点の checkout で取得を 1 回走らせる | script が project の外の path に書く。Editor が依頼を処理している間に新しい依頼が書かれる（消すと新しい依頼が捨てられる）。依頼の処理が始まらない間に Editor が閉じる（file は残り、次の起動で処理される） |

#### 成立条件（起きなければならないこと）

| ID | 条件 |
|---|---|
| S1 | 経路 Built で、宣言の検証済みの install が cache に無く、取得元に head がある時、Play を押すと取得の操作（きっかけ `PlayEntry`）が走り、終わった後に Play に 1 回入り、初回 Scene の load の記録が取得した revision と digest になる |
| S2 | 取得元が無い・持っていない時、Play を押すと取得の操作が `NotFound` で終わり、Play は `NoVerifiedCandidate` の `Blocked` で、理由に取得の番号・状態・理由があり、回復の値は今と同じ |
| S3 | 取得の操作が走っている間に Play を押すと、入口は取得を新しく始めずにその操作の終わりを待ち、取得した revision で Play に入る（「cache を読めない」で拒否しない） |
| S4 | Editor が開いている時に公開入口の script を実行すると、利用者の操作なしに取得の操作（きっかけ `Request`）が始まって終わり、依頼の file が消え、その後の Play が取得した revision を使う |
| S5 | Editor が閉じている時に script を実行すると依頼の file が残り、次に Editor を起動すると取得の操作（きっかけ `Request`）が始まって終わり、file が消える |
| S6 | 取得の操作の途中で script の reload を求めると（`RequestScriptReload` と実 compile の両方。手元の directory の取得元の copy の途中と、LAN の取得元の送信の途中）、reload は取得の終わりを待たずに起き、reload の後にその操作の id の結果が reload の理由つきの `Canceled` で残り、cache の lock が開け、installed に部分の revision が無く、残った staging は候補にならず、次の取得が `Acquired` で終わる（revision 2 で書き直した。revision 0 は「取得は最後まで走り、reload は取得の終わりの後に起きる」） |
| S7 | 基盤は checkout を使わない case の外部 command を、process を作る前に拒み、case の記録に原因を残す |
| S8 | Play の押下の後で入口の判定の前に script の reload が起きると、Play に入らず、record が reload の理由の `Blocked` になる（押下が理由なしに消えない。revision 2） |

### 2.5 受け入れ条件

| AC | 内容（検証する条件） | 検証 |
|---|---|---|
| AC1 | （S1、N1、N2、N3）tick の判定が `NoVerifiedCandidate` で走っている取得が無い時、入口は取得を 1 回始め、record を `Acquiring`（番号・きっかけ）にする。取得が終わるまで、未保存の asset の確認・複製・上書きの段・`ApplyForOnePlay`・`EnterPlaymode` を呼ばない。終わった後に候補があれば、今と同じ順でそれらを同じ tick に呼び、`EnterPlaymode` は 1 回。record の取得の欄が埋まる。経路 Built・Built + open scenes・Built + local edits の 3 つで同じ | 単体（port の呼び出し順の記録）、実機 E-C1（経路 Built） |
| AC2 | （N1）`Acquiring` の間の `ExitingEditMode` は `CancelPlay` だけを呼び、計画の公開・取得の開始・判定を増やさない。合格例: 待ちの間に 3 回押しても、取得の開始 1 回、`EnterPlaymode` 1 回。不合格例: 2 度目の押下で 2 つ目の取得が始まる、終わった後に `EnterPlaymode` が 2 回 | 単体 |
| AC3 | （S2、N3、N6）取得が `Acquired`・`AlreadyInstalled` 以外（13 章の 6 つ、`Rejected`、`Failed`）で終わり、判定がまだ `NoVerifiedCandidate` なら、`Blocked`、rule `NoVerifiedCandidate`、回復 `VerifyPlayBuild | SwitchToSource`、理由に番号・状態・取得の理由が入り、2 回目の取得を始めない。成功で終わったのに候補が無い（宣言と合わない等）時も同じ形で止まる | 単体、実機 E-C2 |
| AC4 | （S3、N1）判定が `NoVerifiedCandidate` で、tick の時点で取得が走っていれば、入口の `Start(trigger)` は新しい取得を始めない: 合流の key が同じなら `Joined` でその操作の id を待ち、違えば `Deferred` で走っている操作の id を待つ（先行の待ち）。record に「待った操作の番号・id・きっかけ・始まり方」を残す。終わった後に候補があれば Play に入る。`Joined` で待った操作が終わって候補が無ければ、その結果で `Blocked`（自分の取得を始めない）。先行の待ちの後に候補が無ければ自分の取得を 1 回始める（D-3 の ④）。合格例: cache A への取得の間に cache B へ設定を変えて Play → 先行の待ちの後に B への取得が 1 回走る。不合格例: B に候補が無いのに「取得が終わった」で止まる、入口が key を自分で作って比べる（`Admit` の外の比較） | 単体、実機 E-C3 |
| AC4c | （N3、N7）launcher の internal の `Start(trigger)` は始まり方を返す: Editor が忙しい時は待つべき id が空の `Deferred`、合流の key が違う操作が走っている時はその操作の id を持つ `Deferred`、設定の読みが投げた時は `Refused`（操作が無い）、新しく始めた時は `Started`、合流した時は `Joined`。public の `Start()` は今のまま番号を返し、直近の結果に今と同じ `Rejected`・`Failed` を残す（S4-3b の test が変更なしで通る）。入口と依頼の処理は始まり方だけで分け、`reason` の文字列で分けない | 単体（`ContentAcquireLauncherTests`）、`git grep` で入口と依頼の処理の file が `reason` の頭の文字列を比べないこと |
| AC4b | （N3）待っている id の結果は、別の操作（窓・依頼）が後から結果を書いても読める（直近 8 件の範囲）。走っていないのに id の結果が無い時は `OutcomeUnavailable` で、Play に進まず、id と理由つきの `Blocked`。入口が待っている間、窓の「Acquire content」は無効 | 単体 |
| AC5 | （S1 の取消の側、N1）待ちの間の取得の Cancel で取得が `Canceled` で終わり、他に検証済みの base があればそれで Play に入り Warning を出す。無ければ `Blocked`（理由に `Canceled`） | 単体 |
| AC5b | （N1）相 `Acquiring` の間の「Stop waiting for Play」は、transaction を `Idle` にし、record を「待ちをやめた（取得 #<番号> は取り消していない）」の `Blocked` にし、取得の Cancel を呼ばず、`EnterPlaymode`・`ApplyForOnePlay` を呼ばない。その後に取得が終わっても入口は判定も Play もしない。合格例: 依頼の取得に合流して待つ間に押す → record は `Blocked`、取得は `Acquired` で終わり、依頼の file は D-6 のとおり消える。不合格例: 取得が `Canceled` になる、取得の終わりの後に Play に入る。相 `Acquiring` でない時はボタンが押せず、`AbandonWait` 自体も何もしない（eval からも呼べるので、ボタンの無効に頼らない。単体の例: 取得の終わりの後で次の idle の tick の前に呼ぶ → 何もしない。5 巡目の W-11 を採用） | 単体（transaction の port の呼び出しの記録） |
| AC6 | （N2、N3、N6）`NoVerifiedCandidate` より前の行と、候補がある経路 Built 系統の Play では、取得を始めず、走っている取得を待ちもしない。取得の後の判定は D-3 の ①〜⑦ の順で決まる。単体の例: 各段に 1 つずつ（① は待ちの間に別の Play に入って出た後の idle の tick、② は `OnePlayLedger`・`ExplicitSetting`・`ConflictingState`（理由に `ConflictReason`）・素通りの行、⑦ は `BuiltWithReusableScenes` → rule と回復 `EmptyScene` のまま）と、重なりの 4 つ（待っていた取得の key が今の設定と合流にならず再判定が介入 → Play に入る、同じく再判定が `NoVerifiedCandidate` → 「設定が変わった」、先行の待ちの後に再判定が `NoVerifiedCandidate` → 自分の取得を始める（止まらない）、key が合流にならず再判定が `BuiltWithReusableScenes` → rule と回復 `EmptyScene` のまま）と、D-1 の `Refused` と判定から `Start` までの間の `Deferred` の止まり方、先行の待ちの取得が `Canceled` で終わった後に再判定が `NoVerifiedCandidate` → 自分の取得を始めず ⑥ の `Blocked`（理由に `Canceled`）、④ で 2 度目の `Deferred` → ① の `Blocked`。合格例: 待ちの間に検証 Play が ledger を置いて Play に入った → 入口は待ちの後に `Blocked` で、Play に入らない。不合格例: 入口が他の入口の ledger の下で `EnterPlaymode` を呼ぶ、回復 `EmptyScene` を落とす、待ちの後に素通りの行で判定の外の Play を許す。既存の `PlayEntryDecisionTests`・`PlayEntryTransactionTests`・`PlayEntryLocalEditsTransactionTests` が変更なしで通る | 単体、既存 test |
| AC7 | （N2）`ApplyForOnePlay` は、取得の待ちの後の tick で、`EnterPlaymode` の直前にだけ呼ばれる（同じ tick に無い呼び出しは不合格） | 単体（呼び出しの tick の番号の記録） |
| AC8 | （N4、S6）reload の前の取消（D-5）。単体（launcher の port を差し替え、時刻を使わない。reload の前の処理は callback が呼ぶ internal の口を test から呼ぶ）: (1) 走っている操作がある時、reload の前の処理は token を取り消し、worker の task を待つ口を 1 回呼ぶ。worker が取消で終われば、その id の結果は状態 `Canceled`・`interruption` が `CodeUnload`・理由が reload の const の文で、直近の結果も同じ物になり、走っていない状態になり、end の log は 1 行。reload の行に待った ms が出る。(2) 待つ口が偽（上限に届いた）を返せば、id の結果は状態 `Canceled`・`interruption` が `CodeUnload`・理由が上限の const の文で、Warning が 1 回出て、走っていない状態になり、`CancellationTokenSource` を破棄しない。その後も受け付けは閉じたままで、同じ domain の `Start`（きっかけの口）は設定を読まずに待つべき id の無い `Deferred` を返し、public の `Start()` は `Rejected` を直近の結果に残す（外部計画レビュー P1-1）。(3) worker が取消の前に成功で終わっていれば、結果は `Acquired` で、選んだ base の保存が 1 回。(4) worker が `Faulted` で終われば、結果は例外の文の `Failed` で、`Finish` は 1 回。(5) 走っていなければ取消・待ち・結果の保存が無く、受け付けだけを閉じる（その後の `Start` は `Deferred`）。(6) reload の前の処理が終えた操作の続き（`RunAndStore`）が後で動いても、(ii)（選んだ base の保存を含む）・`Finish`（id の結果の保存・直近の結果・end の log）を 2 回目に行わない。続きが動く前に次の操作が始まっていても、その操作の状態を書き換えない。(7) 結果の保存の口が投げても、取消と走っていない状態への移り（`Finish` の残り）が行われ、例外は callback の外へ出ない（A2 の G-2）。(8) 利用者の取消で token が既に取り消されていれば、結果の `interruption` は空で、理由は利用者の取消の理由のまま、reload の文にならない（A2 の V10）。(9) 待つ口の既定の実物は `Faulted`・`Canceled` の task で投げずに真を返す（A2 の G-3・V8）。(10) 受け付けの印は callback の最初に立つ: 結果の保存の口が投げる時も、受け付けは閉じている。(11) 保留が無い: `ContentAcquirePorts` に保留の口が無く、`unity/Assets/SampleGame/` に `LockReloadAssemblies` の呼び出しが無い（`git grep`）。実機（E-C6・E-C6b）の読み方はここだけに書く（§5 の表と照合の規則はここを指す）。取得は barrier の上で走らせ、cache の lock の下で staging を書いている途中に reload の要求が来ることを確実にする: 送る `eval` は reflection で internal の `Start(ContentAcquirePorts)` を、製品の既定の port のうち取得の関数だけを包んだ port（`WithAcquire`）で呼ぶ。包んだ関数は Framework の internal の `ContentAcquisition.AcquireAsync` の hooks を取る overload を reflection で呼び、`ContentAcquisitionHooks.BeforeEndOfFileReturned` の最初の content の file で「入った」の印を置いて、barrier が放されるか token が取り消されるまで待つ（スパイク 2 の B1 と同じ切り所。driver は barrier を token でも起きる形で書く。revision 0 の driver の barrier（`tools/s43c-acquire-triggers.ps1:115-122`）は token を見ないので書き直す。A2 の V3）。hook は戻る直前に、抜けた理由（token か barrier か）の 1 行（hook の行）を log に出す。hook の通知の後に次に token を見るのは次の file の頭なので、P1 の content の file の数を証拠に残し、2 以上であることを観測の条件にする（A2 の V12）。barrier と印は `AppDomain.CurrentDomain.SetData` に置く（Mono の domain に依る検証の道具で、製品は使わない。CoreCLR コメントの A の 1）。順は、barrier の上で始める → 入ったの印を読む → log の offset を取る → reload を要求する（E-C6 は `EditorUtility.RequestScriptReload()`、E-C6b は実 compile: 管理する file の probe の `.cs` を書いて `AssetDatabase.ImportAsset`。置き場と後始末は revision 0 の driver のまま）→ barrier を放さずに、offset の後の `[ContentAcquire] domain initialized` の行を待つ → reload の後の読む `eval` で、その id の結果、cache の `control/transaction.lock` を `FileShare.None` で開けるか、cache の一覧（installed と、staging の各 directory の印・receipt の有無）を読む → 製品の口（public の `Start()`）で次の取得を 1 回走らせ、結果と選んだ base の記録を読む。barrier は放さない（放さずに reload が起きたことが「取得の終わりを待たない」の証拠になる）。log の行は 4 種を使う: Unity の行（Unity 自身の `Reloading assemblies …`。reload が始まった証拠）、reload の行（launcher の reload の前の callback が出す行。番号と待った ms を含む。文は implementation head の code から取る）、hook の行、`domain initialized`。driver の期限（A2 の V4）: reload の要求から Unity の行まで 300 秒（実 compile の待ちを含む。スパイク（revision 1 の A の入力）の SP-B では、保留の間の約 60 秒の読みが全て compile 中だった）、Unity の行から `domain initialized` まで 180 秒（通常の reload は数秒で、スパイク 2 の B0 の止まりは 25 分なので、間の値で分けられる）。判定は case ごとに次の順で決める（観測された反証を、証拠の欠けより先に見る。凍結前レビュー P1-2 と同じ順）: (a) **不合格（D-5 の前提の反証で NO-GO。§4 の「方式の反証」）:** Unity の行の後、期限までに `domain initialized` が出ない（reload が止まった。launcher の行の有無に依らない。driver の barrier が token でも起きる形であることは判定 C が driver の code で確かめる）。E-C6b で Unity の行と `domain initialized` があるのに reload の行が無く、同じ head の E-C6 では reload の行が出ている（実 compile の reload で `beforeAssemblyReload` が来ない）。hook の行が token で抜けたと示す run で、offset の後の同じ番号の end の行が reload の行より前にある（reload が取得の終わりを待った）、Editor が crash する（`Native Crash Reporting`）、reload の後の id の結果の理由が上限の const の文（worker が上限までに止まらなかった。`interruption` は `CodeUnload`）、cache の lock が開けない、installed に P1 の revision がある（切った取得の部分の install）。(b) **不合格（実装か driver の欠陥。B が直す）:** (a) に当たらず、hook の行が無いか barrier で抜けたと示す（driver の barrier の欠陥）、Unity の行と `domain initialized` があるのに reload の行が無い（E-C6 か、E-C6 でも出ない時。購読の欠陥）、id の結果が `Canceled` 以外か `interruption` が `CodeUnload` でない、次の取得が `Acquired` でない、staging に receipt を持つ物が残る、または (c) に要る値が全て取れていて (c) を満たさない（A2 の V5）。(c) **合格:** (a)(b) に当たらず、P1 の content の file が 2 以上、hook の行が token で抜けたと示し、log の順が 取得の start（offset の前）→ Unity の行 → reload の行（待った ms あり）→ 同じ番号の end の行（`state=Canceled`）→ `domain initialized`、id の結果が `Canceled` で `interruption` が `CodeUnload`（理由の文は reload の const）、lock が開ける、installed が空、staging の残りは印つきで receipt の無い物だけ、次の取得が `Acquired`（P1 の revision と digest）。選んだ base の記録が P1 であることは、次の取得に「The acquired base could not be recorded」の Warning が無い run でだけ見る。Warning がある run は Warning を D-5 の合否と別に記録し、この項を合否に使わない（スパイク 2 の C0 と同じ未確認の失敗。N4）。(d) **未観測（合格に数えない）:** (a)(b) に当たらず、入ったの印が読めない（取得の途中を作れていない）、P1 の content の file が 2 未満、reload の要求から期限までに Unity の行が出ない、または (c) に要る値のどれかが取れない。`RequestScriptReload` の合格だけでは実 compile の reload を確かめたと扱わない: AC8 の合格は E-C6 と E-C6b の両方の (c) を要る。LAN の取得元の経路は AC8b | 単体（launcher）、機械検査（`git grep`）、実機 E-C6・E-C6b |
| AC8b | （N4、S6。外部計画レビュー P1-2）LAN の取得元の経路の reload の前の取消（取得元の呼び出しの打ち切り。`ContentOriginCallScope`）。実機（E-C6L）の読み方はここだけに書く: S4-3b の模擬の LAN の server（`tools/s43b-lan-server.ps1`。`Start-ScenarioHelper` で起動。起動の書き方は `tools/s43b-lan-origin.ps1` の `Start-LanServer`（`:201` 付近）を写す）を X の transport の上に立て、Y の取得元の設定（`OSMContentOrigin.json`）の `lanBaseUrl` をその URL にし、手元の directory の取得元の root は無い directory にする（LAN だけから取る）。server の `StateDirectory/program.json` に、P1 の 1 つ目の content の file の path で `stallAfterBytes`（その file の大きさより小さい値）の規則を置く。手順: 製品の口（`ContentAcquireLauncher.Start()`。barrier を使わない）で取得を始める → server の `requests.jsonl` に、その file の `stall-start` が出るのを待つ → log の offset を取る → 送る `eval` で `RequestScriptReload()` を呼ぶ（`release` は置かない）→ offset の後の `domain initialized` を待つ → reload の後の読む `eval` で、その id の結果、cache の lock、cache の一覧を読む → server の `requests.jsonl` の写しを取る（その接続の `stall-start` の後の event）→ `program.json` の規則を外す（空の規則の列）→ 製品の口で次の取得を 1 回走らせ、結果と選んだ base の記録を読む → server を止める。証拠: P1 の file の数と止めた file の path と大きさ、server の `requests.jsonl` の写し、reload の前後の log の行（AC8 の 4 種のうち hook の行を除く 3 種。barrier を使わないので hook の行は無い）、id の結果（取得元の欄が LAN の id であること）、lock、cache の一覧、次の取得の結果。driver の期限は AC8 と同じ。判定は AC8 と同じ順（観測された反証 → 証拠の欠け → 未観測）で、次の点だけが違う: (a) **反証:** Unity の行の後、期限までに `domain initialized` が出ない（取得元の呼び出しを打ち切った後も続く thread が reload を止めた。launcher の行の有無に依らない）。`stall-start` の後に reload を求めた run で、同じ番号の end の行が reload の行より前にある、Editor が crash する、id の結果の理由が上限の const の文、lock が開けない、installed に P1 の revision がある。(b) **欠陥:** (a) に当たらず、id の結果が `Canceled` 以外か `interruption` が `CodeUnload` でない、取得元の欄が LAN の id でない（LAN から取っていない。driver の設定の欠陥）、次の取得が `Acquired` でない、または値が揃っていて (c) を満たさない。(c) **合格:** (a)(b) に当たらず、`stall-start` の後に reload を求め、log の順が Unity の行 → reload の行（待った ms あり）→ 同じ番号の end の行（`state=Canceled`）→ `domain initialized`、id の結果が `Canceled`・`interruption` が `CodeUnload`、lock が開ける、installed が空、staging の残りは印つきで receipt の無い物だけ、次の取得が `Acquired`（P1 の revision と digest。取得元は LAN）。server の接続の終わりの event（`closed` など、`stall-start` の後に出た物）は記録し、合否には使わない（server は `release` か `stop` まで止まり続ける作りで、client が切った後の event の出方は確かめていない）。(d) **未観測:** (a)(b) に当たらず、`stall-start` が期限までに出ない、reload の要求から期限までに Unity の行が出ない、または (c) に要る値のどれかが取れない。選んだ base の記録の項の扱い（Warning の有無）は AC8 と同じ。実施できない時・反証が出た時の扱いは §4 の revision 2 の順の 2 | 実機 E-C6L |
| AC9 | （N1、N3、N4）入口の初期化（Editor の起動と reload の後）で record が `Acquiring` なら `Blocked`（理由に「script の reload」）にする。待っている id の結果が `SessionState` に残っていれば、閉じる前に record の取得の欄へ写す。閉じる判断は Unity 無しの関数の単体で見る（例: 結果が `Canceled`・reload の理由 → 写して閉じる、結果が `Acquired` → 写して閉じる、結果が無い → id だけを持って閉じる、record が `Acquiring` 以外 → 閉じない）。単体には閉じた transaction の例も置く（外部計画レビュー P1-1）: 別の検証済みの base がある状態で取得を待っている時に reload の前の口を呼ぶと、その後の tick で取得の結果（`Canceled`・`CodeUnload`）が読めても `EnterPlaymode`・`Start`・`ApplyForOnePlay` が呼ばれず、record を書かない。閉じた transaction の `OnExitingEditMode` は `CancelPlay` も含めて何もしない。実機（E-C7）の読み方はここだけに書く。手順: 取得を AC8 と同じ barrier の上で始め（きっかけ `Manual`）、入ったの印を読んでから Play を押す（入口は同じ入力の取得に合流する。`Joined`）→ record が `Acquiring` になるまで読む → log の offset A を取る → 1 つの送る `eval` で `IsRunning` と transaction の相を読んでから `RequestScriptReload()` を呼び、読んだ値を返す → barrier を放さずに、offset A の後の `domain initialized` を待つ → 読む `eval` で record・`isPlaying`・待っていた id の結果を読み、最初の押下の証拠として保存する → log の offset B を取る → もう一度 Play を押す → record と Title の load の記録を読み、再押下の証拠として保存する。証拠の区間（凍結前レビュー P2）: 最初の押下の区間は offset A から offset B まで、再押下の区間は offset B の後。`domain initialized` は Editor の起動でも出るので、offset A の後の行だけを数える。最初の押下の証拠は再押下の前に保存し、再押下の結果で上書きしない（証拠の名前の接頭辞を分ける）。log の行の 4 種（Unity の行、reload の行、hook の行、`domain initialized`）と driver の期限は AC8 と同じ。観測の条件: 応答が `True|Acquiring`（X-4）、P1 の content の file が 2 以上（A2 の V12）。期待の枝は 1 つ（D-5 の「待ちは初期化だけが閉じる」。A2 の V6 で足した 2 本目の枝は外部計画レビュー P1-1 で外した）: (i) 最初の押下の区間の log の順が、Unity の行 → reload の行 → 待っていた番号の end の行（`state=Canceled`）→ `domain initialized` で、区間に `Entering Playmode` の行と crash の行（`Native Crash Reporting`）が無い。(ii) reload の後の record の最後の状態が `Blocked` で、理由が初期化の `CloseInterruptedWait` の計画の文、record の取得の欄が待っていた id・状態 `Canceled`、待っていた id の結果の `interruption` が `CodeUnload`、`isPlaying` が偽。照合する文は implementation head の const と計画の文から取る（本書に文を写さない）。(iii) 再押下の区間で、record が `EnteredPlay`、取得の欄がきっかけ `PlayEntry`・始まり方 `Started`・状態 `Acquired`・P1 の revision（取り消した取得は install を残さないので、再押下は自分の取得を始める）、Title の load の記録が P1 の revision・digest・`ContentDirectory`/`VerifiedDigest`、区間に crash の行が無い。(iv) Editor が終了コード 0 で強制なしに終わる。(iii) までの値が全て取れた後の Editor の終了 stall（crash の行が無く、Harness README の停止規則で止めた）は AC14 の受容 (3) と同じく不合格にしない。判定は次の順で決める（凍結前レビュー P1-2）: (1) **観測された反証（不合格。D-5 の前提の反証で §4 の「方式の反証」）を先に見る:** Unity の行の後、期限までに `domain initialized` が出ない（hook の行の有無に依らない）。hook の行が token で抜けたと示す run で、最初の押下の区間に `Entering Playmode` の行がある、最初の押下の record が `EnteredPlay`、区間に crash の行がある、reload の行の前に待っていた番号の end の行がある（reload が取得を待った）。どれかがあれば、他の証拠の欠けに依らず不合格（A2 の V3・V4）。(2) **実装か driver の欠陥（不合格。B が直す）:** (1) に当たらず、hook の行が無いか barrier で抜けたと示す（driver の barrier の欠陥）、Unity の行と `domain initialized` があるのに reload の行が無い（購読の欠陥）、reload の後の record が `Acquiring`・`Planned` のまま、`CloseInterruptedWait` 以外の理由の `Blocked`、取得の欄の状態が `Canceled` 以外か id の結果の `interruption` が `CodeUnload` でない、または (iii) の値が揃っていて満たさない。(3) **合格:** (1)(2) に当たらず、観測の条件が成り立ち、hook の行が token で抜けたと示し、(i)〜(iv) を全て満たす。(4) **未観測（合格に数えない）:** (1)(2) に当たらず、観測の条件が成り立たない、または (i)〜(iii) のどれかの値が取れない（reload の後の読みが通らない、再押下の record が読めない等）。crash した run は record を読めないが、hook の行が token で抜けたと示せば (1) で不合格とする | 単体（`CloseInterruptedWait`、閉じた transaction）、実機 E-C7 |
| AC9b | （N1、N6、S8。revision 2）押下が reload で消える時（D-11）。単体: (1) `PlayEntryDecision` の関数が、相が `WaitingForTick` の時だけ計画（`Blocked`、rule `EntryFailed`、回復なし、理由が D-11 の const の文）を返し、他は null。(2) transaction の reload の前の口は、どの相でも transaction を閉じ、相 `WaitingForTick` の時だけ計画を返す（相 `Acquiring`・`Idle` は null）。閉じた後の tick は facts を集めず、判定も取得の開始も `EnterPlaymode` もしない（外部計画レビュー P1-1）。(3) 配線: `PlayEntryInterceptor.cs` の static の初期化が `AssemblyReloadEvents.beforeAssemblyReload` を購読し、本体を try/catch で囲み、返った計画を record に保存する（`git grep`。A2 の G-2）。実機（E-C9）の読み方はここだけに書く: 空の cache、経路 Built、空の Scene → log の offset を取る → 1 つの送る `eval` で `RequestScriptReload()` と `EnterPlaymode()` を続けて呼び、同じ `eval` で transaction の相を読んで返す（E-C7 の相の読みと同じ形。A2 の V2）→ offset の後の `domain initialized` を待つ → 読む `eval` で record・`isPlaying` を読む。空の cache にするのは、tick が reload より先に来た時も Play に入らない（取得の待ちに入る）ため。観測の条件（A2 の V1・V2）: 応答の相が `WaitingForTick`、かつ offset の後、`domain initialized` より前に tick の道だけが出す行が無い（tick が reload より先に来ていない）。tick の道だけが出す行は、入口の `[PlayEntry] policy:` の行のうち D-11 の const の文を持たない行と、`[ContentAcquire]` の start・deferred・refused の行（E-C9 では他の取得を走らせない）。D-11 の `[PlayEntry] policy:` の行（`rule=EntryFailed` と D-11 の const の文。`MarkBlocked` が出す）は tick の印ではなく、合格の証拠に入れる。判定は次の順: (1) **crash（owner の判断へ戻す）:** offset の後に crash の行がある。B の欠陥ではなく、D-11 の前提の反証か O-5 の観測として、観測を §6 に書いて owner へ戻す。(2) **不合格（B が直す）:** (1) に当たらず、観測の条件が成り立つのに、offset の後に `Entering Playmode` の行がある、reload の後の record が空か `Blocked` 以外か rule が `EntryFailed` でないか理由が D-11 の const の文でない、D-11 の policy の行が無い（値の欠けに依らない）。(3) **合格:** 観測の条件が成り立ち、D-11 の policy の行があり、`Entering Playmode` の行が無く、`isPlaying` が偽、record が `Blocked`・rule `EntryFailed`・理由が D-11 の const の文・取得の欄が空。(4) **未観測:** (1)(2) に当たらず、観測の条件が成り立たない、`domain initialized` に届かない、record が読めない。1 回だけ撃ち直し、撃ち直しても未観測なら観測を §6 に書いて owner の判断へ戻す（押下と reload の順は Unity が決める） | 単体、機械検査（`git grep`）、実機 E-C9 |
| AC10 | （S4、S5、N7）依頼の処理: file が無ければ何もしない。idle なら処理中の名前へ rename して始め、idle でなければ触らない。始まり方が `Deferred` なら戻す。戻すは上書きしない rename の 1 回で、宛先がある失敗の時だけ処理中の file を消し、他の I/O の失敗では処理中の file を残して Warning を出し次の機会に戻し直す（D-6）。`Refused` なら理由の Warning を 1 回出して処理中の file を消し、次の poll で始め直さない。`Started`・`Joined` なら、結果の状態に依らず終わった時に処理中の file を消し、成功以外は Warning を出す（例外は、結果の `interruption` が `CodeUnload` の時で、処理中の file を戻す。revision 2。単体の例: `Started` → 結果が `Canceled`・`interruption` が `CodeUnload` → 処理中の file が元の名前へ戻り、Warning は出さず、次の機会に処理し直す。`Canceled` でも `interruption` が空（利用者の取消。利用者の取消の後の reload を含む）なら今のまま消す。launcher の受け付けが閉じた後の `Start` は `Deferred` なので、処理中の file を戻す。例: `Started` → 結果が `Rejected` → file が消え、次の 1 秒で取得を始め直さない）。`OutcomeUnavailable` なら Warning を出して戻す。処理中に書かれた新しい依頼は元の名前に残り、次に処理される。reload の後と起動の時の処理中の file は戻して処理し直す（`AlreadyInstalled` で bytes を読まない）。形が読めない file は Warning を出して消す。競合を注入する単体（file の操作の port を差し替える）: 戻す rename の直前に元の名前へ新しい依頼が現れる → 新しい依頼が残り、処理中の file が消え、新しい依頼が次に処理される。戻す rename が宛先以外の理由で失敗する → 処理中の file が残り、Warning が 1 回、次の機会に戻る。script: 引数の project（`ProjectSettings/ProjectVersion.txt` がある directory）の `UserSettings/` にだけ、呼び出しごとの一時名から置き換えて書き、project でない path では書かずに非 0 で終わる。script の offline test: 同時に 2 つ起動しても両方が 0 で終わり、一時名が残らず、元の名前に形の読める依頼が 1 つある。実機: 依頼の file の有無は元の名前と処理中の名前の 2 つで記録し、「消えた」は両方が無いことを言う（Y-4 を採用）。Editor が開いている時の script で取得（`Request`）が始まって終わり、両方の file が無くなり、次の Play が取得した revision を使い、Play の取得は起きない。Editor が閉じている時の script で、起動の前に元の名前がある・処理中の名前が無く、起動の後に取得（`Request`、番号 1）が始まって終わり、両方の file が無くなる | 単体（依頼の規則）、script の offline test、実機 E-C4・E-C5 |
| AC11 | （N6）候補がある経路 Built の Play は、取得の操作を始めず、record の取得の欄が空で、Editor の log の Play の区間に `[ContentAcquire]` の start の行が無い | 単体、実機 E-C8 |
| AC12 | （N5）Phase B の commit が変える file のうち、`PlayEntryTransaction.cs`・`PlayEntryInterceptor.cs`・`PlayEntryRecord.cs`・`ContentAcquireRequests.cs` が `ContentOriginSettings`・`ContentOrigins`・`IContentOrigin` を参照しない。`unity/Assets/OneStarMaker/` に差分が無い | 機械検査（`git grep`、`git diff --stat`） |
| AC13 | （S7）checkout を使わない case の `Invoke-ScenarioCommand` は process を作らずに失敗し、case の記録の `base` に原因が出て driver は非 0。checkout を使う case の外部 command は今のまま。既存の driver（S4-2、S4-3a、疎通）の offline test が通り、本書の driver が走査の列と `-DryRun` の順の test に入る | 基盤の offline test |
| AC14 | 全 EditMode 回帰が XML の failed 0 と root result `Passed`。既知の受容（A3 で V-1 を受けて読み方を固定した）: (1) content build の staging の `Directory.Move` の access denied（`<failure><message>` に `Directory.Move`・`Access to the path`・`is denied` の 3 つを全て含む失敗だけ。落ちる test は run ごとに変わる）。この失敗だけで failed が 0 でない run は、同じ head で走らせ直し、落ちた test の全てが他の run で通り、判定必須の class が全て通った時に合格と読む（S3-4b の判定 C の owner の決定と同じ読み）。他の失敗が 1 件でもあれば不合格。(2) `-nographics` の VFX の Inconclusive で `step.json` が `failed`、(3) XML の完成の後の Unity の終了 stall（Harness README の停止規則） | `run-tests.ps1` |
| AC15 | Phase B の commit が変える file は §3 の責務マップの file だけ | 機械検査 |

### 2.6 判定定義と停止規則

- GO: AC1〜AC15（AC4b・AC4c・AC5b・AC8b・AC9b を含む）を全て満たし、問いに致命的な反証が無い。
- NO-GO: どれかを満たさない。AC8・AC8b の実機が (a) に当たった時と、AC9 の実機が (1) に当たった時は、実装の不具合ではなく D-5 の前提（方式そのもの）の反証として §4 の「方式の反証」に当たる（revision 2。revision 0 は保留が効かない時）。方式の反証は、新しい大きな A に自動で入らず、owner に選択肢を示して判断を仰ぐ（§4。外部計画レビュー P2）。AC9b の実機で crash した時は、B の欠陥ではなく D-11 の前提の反証（または O-5 の観測）として owner の判断へ戻す（A2 の V2）。
- 停止規則: 進める最低条件を満たし、現在の問いに致命的な反証がなければ GO で終了する。最低条件未達のまま終了しない。
- 実機の観測が取れなかった項目（例: E-C3 で合流の欄が record に無い）は合格に数えない。
- A3 後の例外承認: なし。決定記録: なし。

### 2.7 スライス分割の判断（A1 の終わり）

- 契機 1（独立した変更理由の混在）:
  - revision 2 で増えた変更は、launcher の reload の前の取消（D-5）と、入口の押下が reload で消える時の record（D-11）の 2 つで、どちらも「script の reload をまたぐ取得と Play の押下の寿命」という 1 つの変更理由に属し、同じ reload の callback の時点で働く（owner が承認した方針の 1 と 2）。D-5 を変えると E-C7（AC9）の期待の枝が変わり、D-11 は D-5 が相 `Acquiring` を初期化に任せることを前提にする（購読の順に依らない分け方）ので、分けると片方が相手なしに順を凍結することになる。Framework の取消の粒度（方針の 3）は変更の場所（Framework）と理由（区間の長さ）が違い、まず実測が要るので分ける（§2.8）。revision 1 の D-10（Unity の非公開の口への依存）は消えるので、変更理由は減った。**分けない。**
  - Play を押した時の取得と取得の依頼は、どちらも「いつ取得の操作を始めるか」で、同じ取得の操作・同じ reload の前の取消（revision 0 では reload の保留）・同じ「入口が idle か」の判断を使う。依頼が処理中の時の Play の合流（AC4）は 2 つの間の順そのものなので、分けると片方の行が相手なしに順を凍結することになる。**分けない。**
  - known-good の昇格の呼び手、cache の掃除の入口、壊れた install を直す操作は、「cache に何を残すか・どう直すか」の変更理由で、取得のきっかけと独立に変わる（昇格は Play の起動の成功の観測に、掃除は budget の方針に、直す操作は破損の種類に依る）。きっかけが無くても今の cache に要る操作で、本書の問いの判定に使わない。**S4-3c-2 に分ける**（印を書く前の staging の残り（U11 の (t)）も直す操作として同じ行）。program の S4-3c の行の gate にある「cache の掃除」を後続へ送るので、§2.10 の O-4 で owner の裁定を待つ。
  - 遊べる Player の入口が base の install を代わりに行うこと（program §8 の「S4-2 から移送した入力」）は、変える所が `PlayerOverlayLaunch` の base の段（S4-3d-2 が持つ file）で、実機の確かめに遊べる Player の build が要る。きっかけとしては Play を押した時の取得と同じ形（Player が指す identity と digest を pin にし、`artifacts/playable/transport` を手元の directory の取得元にした `AcquireAsync`）で書けるが、本書の他の検証は Player を要らない。**本書から外し、遊べる Player の入口と S4-2 の driver の再実行を持つ S4-3d-2（S4-3d の A1 が足した案の行）へ移す案**にする（§2.10 の O-2）。
- 契機 2（別の問いの判定に使う受け入れ条件）: G19、Built の Play の繰り返しの再検証、streaming の cold load は測定で、本書の問いの判定に使わない。S4-3a の A1 の振り分け（owner が凍結）のとおり「取得元が出来た後の調査記録」とし、本書に入れない。LAN の cold の測定は S4-3b の merge の後でないと取れないので、調査記録は S4-3b の Phase D の後に切るのがよい（切る時期は owner）。
- 契機 3（高リスクの初回実機で独立して失敗しうる未知）: 未知は 2 つ。(1) reload の直前の取消で、6000.6.9f1 の `RequestScriptReload` と実 compile の reload が取得の終わりを待たずに起き、worker が上限までに止まるか（E-C6 と E-C6b、LAN の取得元の送信の途中は E-C6L。revision 2 で置き換えた。revision 0 は保留が効くか。スパイク 2 の B1・B1c は製品の外の callback で各 1 回の観測）、(2) Editor を閉じた状態の依頼を起動の後に拾えるか（E-C5、基盤の Editor の再起動の初回の実使用。revision 0 の動作確認で 1 回観測した）。D-11 の押下の順（E-C9）は (1) と独立に合否が出る。(1) が不成立なら §4 の「方式の反証」で owner が選ぶが、(2) と依頼の残りの設計は変わらない。どれも同じ driver の別の case で別に判定できるので、**分けない。**

### 2.8 ここでは答えない問いと所有する後続

| 問い・入力 | 行き先 |
|---|---|
| known-good の昇格の呼び手（Play の起動の成功の後に `MarkKnownGood`）、cache の掃除の入口（`Evict` の呼び手）、壊れた install を直す操作（壊れた receipt で全ての install が `InstallConflict` になる時など）、印を書く前に失われた staging の残り（U11 の (t)） | S4-3c-2（新しい行。§2.10 の O-4） |
| Play に入った直後（初回 Scene の統合の間）に domain reload が起きると、Content Directory の解除（`ContentLoadManager.UnregisterContentDirectory` → `ContentDirectory::UnloadAll`）が native で crash すること。revision 2 は取得の reload の保留を外したので、保留が作る入口（取得の終わりまで遅れた reload が、入口が Play に入った直後に起きる）は無い。残る入口の例: 取得を待たない Play の押下の直後に終わる compile、Play の中から求める reload が Scene の統合と重なる時、入口の `EnterPlaymode` の要求の後に別の理由の reload が重なる時。観測は §6（E-C7 の 2 回は入った直後で crash、スパイクの SP-D は Title の load の 30 秒後で crash なし。各 1 回。SP-D の 1 回は初回 Scene の統合の外の全ての経路の安全を示さない）。S4-4c の結論（reload が登録を全て消す）は Mono の 1 層・Scene なしの観測で、CoreCLR の保証にしない。CoreCLR コメントの B（Content Directory の登録の明示の寿命）も同じ問い | program §8 の後続へ送る入力（revision 1 で決めた。行き先の行は §2.10 の O-5）。本書の Phase D の harvest で、program に項として足し（受領先、未確認の範囲、CoreCLR コメントの B の調査の案と Unity 7 での再検証を移行の gate にすること）、[Content Directory の実測](../unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md)「登録の寿命」の未測定の行と S4-4c の結論の適用範囲を直す。受領先と開始の条件（外部計画レビュー P2）: 受領先は Content Directory の登録の寿命を次に触る行（今の候補は S4-4b）で、開始の条件はその行の A1 の前（S4-4b の前提の調査として） |
| Framework の取得の取消の粒度: token を見ない区間（`ContentDeliveryFiles.VerifyTree` の hash、`EnsureCapacityUnsafe` の追い出し、最後の `MoveDirectory`）と、取得元の呼び出しを打ち切った後も続く thread（`ContentOriginCallScope`。LAN の 1 経路は本書の初期 gate の E-C6L で確かめる。AC8b）。これらの区間の長さが、reload の前の取消の後に reload が待つ時間を決める（D-5 の上限 5 秒を超えた分は Unity が待つ） | program §8 の後続へ送る入力（revision 2。owner が承認した方針の 3）。まず区間の長さの実測から（大きな content の hash、LAN の取得元の読み、切り所を copy の外にも置く）。区間を短くするか token を見せるかは Framework の変更で、本書は変えない（常時の制約のまま）。区間を有界にできないと分かった時だけ、取得専用の別の process を比べる（CoreCLR コメントの A の第二案）。本書の Phase D の harvest で program に項として足す。受領先と開始の条件（外部計画レビュー P2）: 受領先は program §8 の後続の入力で、持ち主は大きな遠い取得を扱う S4-4 側の行。開始の条件は本書の Phase D の後で、その行の A1 の前（本書の判定 C で上限を超える区間が観測された時は、その観測を入力に足す） |
| reload の前の処理を Unity の公開の code の lifecycle API（`Unity.Scripting.LifecycleManagement`）へ移すか。6000.6.9f1 で `OnCodeUnloading` などの属性が public であることはスパイク 2 の L0 で見た。発火の順・thread・署名・`beforeAssemblyReload` との関係、実 compile と `RequestScriptReload` と Play の出入りと Editor の終了の区別は見ていない | Unity 7（CoreCLR）への移行の時の gate（program §8 の後続へ送る入力。CoreCLR コメントの A のうち、本書が答えずに残る所）。本書は 6000.6.9f1 の `AssemblyReloadEvents.beforeAssemblyReload` を使い、取得の中断と取り直し・Play の待ちの閉じ方（CoreCLR コメントの A の本体）は revision 2 が答える。本書の Phase D の harvest で program に項として足す。受領先と開始の条件（外部計画レビュー P2）: 受領先は program §8 の後続の入力（Unity 7 への移行を扱う行）で、開始の条件は Unity 7（CoreCLR）への移行を始める時（alpha では始めない） |
| 入口の `EnterPlaymode` の要求（`Proceed`）の後、Play に入る前に script の reload が先に起きる順で、record が `Planned` のまま残ること（transaction の `_awaitingPlay` が reload で消え、`PlayEntryTransaction.cs:179-186` の閉じが走らない）。revision 0 からある順。初期化で閉じると、Play に入れなかった時の古い `Planned` の record まで reload の理由で上書きしうるので、record の側に「どの押下の `Planned` か」を見分ける材料が要る | program §8 の後続へ送る入力（revision 2。A2 の V9）。持ち主は Play の入口の record の寿命を次に触る行で、今の候補は S5 の「record の突き合わせの強化」（下の行）。S4-3c-2 にしない理由: S4-3c-2 の変更理由は「cache に何を残すか・どう直すか」で、入口の record の寿命と独立に変わる。本書の Phase D の harvest で program に項として足す |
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
- S4-3b（merge 済み。PR #221。program §8 の「S4-3b から移送した入力」の S4-3c の項の (1)）: (1) `Start` の合流は `ContentAcquireKey` と純粋な関数 `Admit` が決める（同じ key は走っている操作の番号を返し、違えば `Rejected`）。本書の始まり方（§2.1）は `Admit` の答えと Editor の忙しさと設定の読みの成否を写すだけで、別の比較を並べない（D-1）。(2) 取得が走っている間の入口の候補の段の拒否（`SelectUnlessAcquiring`）は消さない。本書の transaction は、その拒否で判定が `NoVerifiedCandidate` になった Play を、取得の終わりまで待たせてから判定し直す（S4-3b が許した「合流して取得の終わりを待ってから候補を検証する」への置き換え）。検証から登録までの間に取得の install が入らない順は、入口の検証から `EnterPlaymode` までが 1 つの同期の呼び出しであること（今のまま）、取得が Play の間と移行の間に始まらないこと（今のまま）、依頼の処理が「transaction が `Idle` で再 Play を待っていない」時だけ始めることで保つ（N4）。(3) 取得は thread pool で走り、`RunAndStore` の終わりは main thread の継続で動く（確かめた。§1）。本書はその終わりの処理を 1 つの関数に寄せ、reload の前の callback からも呼ぶ（revision 2 の D-5。revision 0 は reload の保留の解放をそこで行った）。(4) 待ちをやめる側は取消を呼ばずに待ちを捨てる（D-4 の (c)。D-2 の 2 度目の押下も取消を呼ばない）。(5) public の `Start()` の番号の契約と直近の結果の `Rejected`・`Failed` は変えない（AC4c）。
- S4-3d（#222、未凍結）: base の選び方と pin。本書の 3 つのきっかけは pin を渡さず、S4-3d は `ContentAcquireLauncher` の設定の読み（`LoadSettings`）に pin を足せば、きっかけを変えずに済む。合流・待ち・始めるかは `ContentAcquireKey` と `Admit` が決める（D-1）ので、pin を key に足すのは S4-3d が launcher（S4-3d が既に変える file）の中で行い、入口の file（`PlayEntryTransaction`・`PlayEntryDecision`）と依頼の処理の file は変えずに済む（#222 の §2.8 の「S4-3d の比較の関数を呼ぶ」と同じ内容）。**#222 に求める修正（横断計画レビュー P1-1）:** #222 の D-3 は読めない pin を `Start` の中の拒否（id を返さない）にし、§2.8 は本書に `reason` の頭（`The pin file `）で見分けさせる。本書は診断の文字列で制御を分けないので、読めない pin を本書の始まり方の `Refused`（恒久の拒否）として返し、本書の入口と依頼の処理は `Refused` で止まる（入口は `Blocked`、依頼は Warning を出して消す。毎秒の再試行にならない）。#222 の D-3・§2.8 を「読めない pin は `Start(trigger)` の `Refused`」に揃えることを求める（S4-3d の Phase B が `Start(trigger)` の `Refused` の枝に pin の読みの失敗を足す。本書が先に merge するので、枝の置き場所は本書が作る）。pin がある時に既存の候補と pin が違う Play を pin が拘束するか（#222 の D-4。横断計画レビュー P2 の 3 つ目）は S4-3d の問いで、本書の取得のきっかけ（判定が `NoVerifiedCandidate` の時だけ）と D-3 の順はどちらの答えでも変わらない（拘束するなら S4-3d が候補の段で pin と違う候補を候補にせず、判定が `NoVerifiedCandidate` になってから本書の取得が pin で走る）。
- S4-V: `Invoke-ScenarioCommand`、Editor の再起動、読む `eval` の reload をまたぐ読み直し（§9.1 の (b)）。本書が実の使い方を確かめ、D-8 の拒否を足す。S4-4c は本書より先に merge し（PR #226）、基盤を変えずに (b) の読み直しを使った（program §8 の S4-4c の行）。本書の Phase B は基盤のその部分を足さずに使う（X-9 を採用）。
- Phase B の順: program の既定（S4-3b → S4-3c → S4-3d の直列）に従う。S4-3b は merge 済みで、base `f0bad7c0` はその後の `develop`。本書の Phase B は始めに `develop` が `f0bad7c0` から進んでいないかを見て、進んでいれば base を取り直し、§1 の現況と §3 の行数と下の member の一覧を確かめ直す。検証は手元の directory の取得元だけで組み、LAN に依らない。

**Phase B が変える file・member（共有の file は member で書く）:**

- `ContentAcquireLauncher.cs`（S4-3b・S4-3d と共有）: `ContentAcquireOutcome` に `trigger`・`operationId` と合流の key の欄（`ContentAcquireKey` の 5 つの値。⑤ の比べ直しに使う）。新しい internal の始まり方の型（`ContentAcquireStartKind` の `Started`・`Joined`・`Deferred`・`Refused` と、操作（番号と id）・待つべき走っている操作の id（`Deferred` のうち合流の key が違う操作が走っている時だけ。Editor が忙しい時は空）・理由を持つ結果。5 巡目の W-5 を採用）。`ContentAcquirePorts` に worker の task を上限つきで待つ口（`WaitForWorker`、`Func<Task, TimeSpan, bool>`。revision 2。revision 0 の reload の保留の口 `HoldReload` は消す）。`Start(ContentAcquirePorts)` を始まり方を返す `Start(ContentAcquirePorts, string trigger)` にし（`Admit` の `Reject` と Editor の忙しさは `Deferred`、`TakeSnapshot` の例外は `Refused`）、`Started` の時だけ走っている操作の欄（revision 2 では worker の task を含む）を作る。public の `Start()` と internal の `Start(ContentAcquirePorts)`（既存の `ContentAcquireLauncherTests` が約 20 か所で呼ぶ）は、`Manual` で新しい overload を呼んで今と同じ番号と直近の結果を返す wrapper として残す（AC4c。5 巡目の W-2 を採用）。番号を使い、直近の結果に `Rejected`・`Failed` を置き、`#<番号> end state=…` の log を出すのは `Started`・`Joined` の操作と、この 2 つの wrapper の `Deferred`・`Refused` だけで、internal の `Start(trigger)` の `Deferred`・`Refused` は番号を使わず直近の結果を変えず、`[ContentAcquire] <trigger> deferred|refused: <理由>` の 1 行だけを出す（窓の直近の結果を入口や依頼の拒否で上書きしない。5 巡目の W-8 を採用）。終わりの処理（id の結果の `ContentAcquireOutcomes` への保存 → 直近の結果 → 走っていない状態 → end の log）を 1 つの関数 `Finish` に寄せ、`RunAndStore` の続きと reload の前の callback の両方が呼ぶ（操作の id で 2 回走らない。revision 2 の D-5。revision 0 は `RunAndStore` の終わりで保留を離した）。revision 2: static constructor の `AssemblyReloadEvents.beforeAssemblyReload` の購読（本体を try/catch で囲み、受け付けの印と取消を最初に行う）、受け付けを閉じる static の印（`_admissionClosed`。domain の寿命。閉じた後の `Start` は `Deferred`。外部計画レビュー P1-1）、`ContentAcquireOutcome` の欄 `interruption`（`CodeUnload` か空）、reload の前の処理（internal の口。単体 test が呼ぶ。取消の理由を決めて (ii) へ引数で渡す）、走っている操作の欄の worker の task と始めた時の ports、id の守り（`RunAndStore` の (i) と (ii) の間）、reload の行（番号と待った ms）、理由の internal const 2 つ（reload で取り消した、上限までに止まらなかった）、保留を前提にした doc と comment の直し（`WithAcquire`・static constructor・`Start`）。`DefaultPorts`（`WaitForWorker` の実物。保留の実物 `ReloadHold` は消す）。新しい internal の `Start(string trigger)`・`RunningOperationId`（走っている操作の id。無ければ空）・`TryGetOutcome(string operationId)`（`ContentAcquireOutcomes` を読む）・`SameInputsAsNow(string operationId)`（その操作の key と今の設定の key を `Admit` で比べる）。`Admit`・`ContentAcquireKey`・`Fill`・`Describe`・`LoadSettings`・進捗は変えない。`RunAsync` は revision 2 で (i) worker を始めて task を返す部分と (ii) worker の結果から結果の欄を作る同期の関数に分ける（D-5。A2 の G-1）。
- `ContentAcquireOutcomes.cs`（新規）: id ごとの結果を `SessionState` の `OSM.ContentAcquire.Outcomes.v1` に直近 8 件まで保存し読む（§3）。
- `PlayEntryInterceptor.cs`（S4-3b・S4-3d と共有）: `Transaction` の port の初期化（取得の口）、static constructor（record が `Acquiring` なら閉じる）、新しい internal の `IsEntryIdle` と `AbandonWait`（窓の「Stop waiting for Play」が呼ぶ）。`CollectFacts` と `SelectUnlessAcquiring` は変えない（S4-3b の D-8 の条件は残す）。revision 2: static constructor で `AssemblyReloadEvents.beforeAssemblyReload` を購読し、transaction の reload の前の口が返した計画を `PlayEntryRecord.MarkBlocked` で保存する（D-11。窓は開かない。本体を try/catch で囲み、例外を外へ出さない。A2 の G-2）。`IsCompilingOrUpdating` の配線は変えない。
- `PlayEntryTransaction.cs`（revision 2）: internal の `OnBeforeAssemblyReload()`（相が `WaitingForTick` かを `PlayEntryDecision` の関数に渡して計画を受け、どの相でも transaction を閉じて（flag `_closedForReload`、相は `Idle`）計画を返す。他の相では null）。閉じた後の `OnTick`・`OnExitingEditMode`・`AbandonWait`・`RecoverInEmptyScene` は何もせず、`IsEntryIdle` は偽（外部計画レビュー P1-1）。port は足さない。`TickAcquiring` の ① は revision 0 のまま。
- `PlayEntryDecision.cs`（revision 2）: 押下が reload で途切れた計画を返す関数（D-11。相が `WaitingForTick` の時だけ計画、他は null）と、その理由の internal const。`Decide`・`CloseInterruptedWait`・`AcquisitionStateChanged` は変えない。
- `PlayEntryWindow.cs`（S4-3b と共有）: `DrawSelection` の無効の条件（入口が取得を待っている間も RunPurpose と経路を変えさせない）、`DrawDocument` に record の取得の欄の行、`DrawAcquisition` に取得と reload の関係の 1 行（revision 2 で「script の reload は取得を取り消す」に替える。revision 0 は「取得の間は script の reload を保留する」）と、入口が取得を待っている間は「Acquire content」を無効にする条件と「Stop waiting for Play」のボタン（D-4 の (c)）。進捗の行（S4-3b）には触れない。
- `ContentAcquireRequests.cs`（revision 2。A2 の V7）: `CheckWait` で、待っていた取得の結果の `interruption` が `CodeUnload` の時は、`Deferred` と同じく処理中の file を戻す（`PutBack`）。他の結果の扱いは変えない。
- `PlayEntryCandidates.cs`・`ContentBaseSelection.cs`・`ContentOriginSettings.cs`・`PlayerOverlay*.cs` は変えない。

### 2.10 owner の裁定を待つ項目と、決定済みの項目

**owner の裁定（2026-11-30 に全て推奨案のとおり承認）:**

| ID | 何を決めるか | 推奨案 | 理由 | 認めない時にどうなるか |
|---|---|---|---|---|
| O-1 | 目的・利用者の 2 欄の文言（横断計画レビューは「取消の UX の明確化の後に承認」を推奨した） | 今の文言のまま承認する。取消の UX は D-4 の 3 つの操作（2 度目の押下は重複の抑止、窓の取得の Cancel は取得の全体の取消、窓の「Stop waiting for Play」はこの Play の待ちだけを捨てて取得は続ける）に決めた | program の S4-3c の行の問いと §4.3 の入口の 3 条件を、利用者の言葉（取得の操作を覚えなくてよい、取れなければ理由で止まる）で書いた。取消の 3 つの操作は文言の「理由を示して止まる」の中で分けられ、文言を変えずに済む。A2 の目的レビューも文言を問う指摘を出さなかった | 文言を直して目的レビューを 1 回やり直し、設計（§2）を照合し直す。凍結は遅れる。D-4 の (c) を認めない時は、ボタンと AC5b を外し、Play をやめるには取得の Cancel（依頼の取得も消える）を使う形に戻す |
| O-2 | 遊べる Player の入口が base の install を代わりに行うことの行き先（S4-3a の振り分けでは S4-3c） | S4-3d-2（S4-3d の A1 が足した案の行）へ移す。S4-3d の O-1 と一緒に裁定し、受け取る側の記載は #222 の修正で S4-3d-2 の行に足す | 変えるのは S4-3d-2 が持つ `PlayerOverlayLaunch` の base の段で、確かめに遊べる Player の build が要る。本書の他の検証は Player を使わない | 本書か S4-3d の O-1 のどちらかが認められなければ、S4-3c-3 として遊べる Player の build を使う別の行にする。本書に入れると本書の検証に Player の build が加わる |
| O-3 | program §4.2 の 4 行目（`Menu → Game` の先読み）の所有 | revision 全体の先読みは本書の「Play を押した時の取得」で答え、Play を始めてから取る要求の時点の先読みを S4-4b の入力にする。本書の Phase D の harvest で、program の S4-4b の行の入力に 1 項として足し、§4.2 の表の所有の欄を直す（横断計画レビューの条件「後者を S4-4b へ確実に渡す」を harvest の項目にした） | revision 全体の配布では、Play に入れた時点で次の content も手元にあり、ゲーム中に止まる困りごとが起きない。残りを後から取る先読みは要求の時点の install（S4-4）が出来てから意味を持つ | 本書が先読みの仕組みを作ることになり、要求の時点の install を持たない今は試す方法が無い（作っても検証できない） |
| O-4 | program の S4-3c の行の gate にある「cache の掃除」の行き先 | known-good の昇格の呼び手・壊れた install を直す操作・U11 の (t) と一緒に S4-3c-2 へ送る。開始は S4-3c の Phase D の後 | どれも「cache に何を残すか・どう直すか」で、取得のきっかけと独立に変わる。今の install の容量の確保が budget を超える分を消すので、きっかけを足しても cache は際限なく増えない | 本書に掃除の入口・昇格の呼び手・直す操作が加わり、問いが 2 つになる（§2.7 の契機 1）。risk と検証の case が増える |

**revision 1 の owner の裁定（2026-12-01、chat。O-5・O-6 とも推奨案のとおり承認。凍結はまだ行わない、との指示。O-6 は revision 2 で削除した。下の注）:**

| ID | 何を決めるか | 推奨案 | 理由 | 認めない時にどうなるか |
|---|---|---|---|---|
| O-5 | Play に入った直後の domain reload で Content Directory の解除が crash することの行き先（§2.8 の 1 行目） | 本書では直さず、program §8 の「後続へ送る入力」に優先度の低い項として足す（持ち主は、Content Directory の登録の寿命を次に触る行。今の候補は S4-4b）。本書は D-10 で、取得の保留が作る入口だけを閉じる | crash するのは Unity の native と Framework の登録の解除の順で、本書が変えない所（`unity/Assets/OneStarMaker/`）にある。落ち着いた Play の中の reload は crash せず（SP-D）、範囲は「入った直後」に限られる見込み。保留が作る道は、待ちの後（D-10 の (1)）と待たない tick（同 (2)）の両方で閉じる。保留と関係の無い reload は次の frame で処理され、Play の押下と重なる窓は狭い | 本書に Framework の登録の解除の修正と、その検証（Scene を載せた Play の reload の fixture）が加わる。Framework の変更は §4 の owner の判断へ戻す条件に当たり、risk と期限が変わる |

- O-6（D-10 の読みが `Unreadable` の版で、取得を待たない tick を止めずに進める事）は revision 2 で削除した。理由: D-10 の削除で、読みも、読めない版の扱いも無くなり、問いが無くなった。裁定の記録は §0 の owner の決定と §5.1 の revision 1 の段に残る。
- O-5 の理由の欄の D-10 の文（「本書は D-10 で、取得の保留が作る入口だけを閉じる」「保留が作る道は…両方で閉じる」）は revision 1 の時点の物である。revision 2 は保留を外したので、保留が作る入口そのものが無い。O-5 の裁定（行き先は program §8 の後続、本書では直さない）は変わらない。

**revision 2 の owner の承認（2026-12-01、chat）:** owner は「計画は理想を持って当たる。現実的な解で妥協するにしても」として、revision 1 の凍結の前にスパイク 2（§6）を選んだ。スパイク 2 は run の前に固定した規則で G1〜G3 を満たし、規則どおり「案 1（理想を先に）」になった。owner は「この方針でええ。rev.2 を頼む」と次の 4 点を承認した。

| # | 承認した方針 | 本書の反映 |
|---|---|---|
| 1 | D-5 を「保留」から「reload の直前に取得を取り消し、worker の終わりを待つ」に置き換える。D-10 と O-6 を削除する | D-5、D-10 の削除、O-6 の削除、N4・S6・AC8・AC9 |
| 2 | Play の押下が reload で理由なしに消える（スパイク 2 の P0）時に、record に理由を残す | D-11、N1・N6・S8・AC9b |
| 3 | Framework の取消の粒度（token を見ない区間: `ContentDeliveryFiles.VerifyTree` の hash、`EnsureCapacityUnsafe` の追い出し、最後の `MoveDirectory`、取得元の呼び出しの打ち切り）は program §8 の後続へ送る。まず区間の長さの実測から。S4-3c では Framework を変えない（常時の制約のまま） | §2.8 の行、N4 の未確認 |
| 4 | O-5（Play に入った直後の reload で Content Directory の解除が crash する）は今のまま別の行 | §2.8 の 1 行目、O-5 は変えない |

目的・利用者の 2 欄は変えていない（目的レビューのやり直しは無い）。revision 2 の担当の決定（上限 5 秒、押下が消える時の rule と回復の値、自動で再開しないこと）は D-5・D-11 に理由と共に書いた。owner の新しい裁定を待つ項目は無い。

**決定済みの項目（担当の決定と理由）:** Play を押した時の取得は候補が無い時だけ（§2.2）。待ちは tick で番号を見る（D-2）。取得の後は判定をやり直し、介入以外は止める（D-3）。取得の途中の reload は取得を待たず、reload の直前に取得を取り消して worker の終わりを上限 5 秒待ち、取得は自動で再開せず、途切れた Play の待ちは起動と reload の後に閉じる（D-5。revision 2 で置き換えた。revision 0 は reload の保留）。押下が reload で消える時は record に理由を残す（D-11、revision 2）。hook の公開入口は依頼の file を書く script で、Editor が閉じていれば次の起動の後に処理し、batch の入口は作らない（D-6）。VCS の hook の file は repo に置かない（D-6）。基盤は checkout を使わない case の外部 command を拒む（D-8）。S4-3a の driver は変えない（D-9）。測定の 3 項目は調査記録のまま（§2.7 の契機 2）。 A3 の後の再レビュー: G の観点（責務・依存・寿命）は、外部計画レビューの修正が新しい file・状態・公開面を足していない（処理中の file の名前、log の 1 行、launcher の key の関数だけ。key の関数は 4 巡目で S4-3b の `ContentAcquireKey` と `Admit` に置き換えた）ので行わない。V の観点（不変条件・受け入れ条件・検証経路）は、外部計画レビューの 2 巡で同じ観点を見た（§5.1）ので、A2 の V の再レビューは行わない。4 巡目（横断計画レビュー）の修正は新しい file・型・利用者の操作を足したので、G と V を兼ねた確かめを 5 巡目として行う（§5.1）。

### 2.11 本文へ転記した実装制約

- 新規・編集する Unity 側の `.cs` は先頭に `#nullable enable`。既存の file から外さない。
- Unity 側の C# で `record` を使わない。
- Editor の code を Runtime の asmdef に置かない。本書の C# は全て `SampleGame.DependOnAll.Editor` の `Editor/Build/` と、その test の asmdef に置く。
- 公開 API の log は `ILogger<T>`（本書は Framework の公開 API を足さない。SampleGame の Editor の log は今の `Debug.Log` の流儀に揃える）。
- 破棄されうる `UnityEngine.Object` は `== null` / `!= null` で判定する。
- test で `Task.Delay` / `Thread.Sleep` を使わない。取得の終わりは差し替えた口の完了の印で進め、依頼の poll の間隔は時刻の口を注入して進める。reload の前の処理の上限への到達は、worker の task を待つ口（`WaitForWorker`）を偽を返す物に差し替えて作る（revision 2）。
- asmdef の参照を足さない（足す必要が出たら §4 の差し戻し）。
- 参照 0 を削除理由にしない。
- path は `tools/path-budget.json` の予算に従う（新しい file の repo 相対 path の長さを含む）。
- 依存は Game → Framework の一方向。Framework の code は変えない。
- Update は `UpdateSystemRuntime` に登録する契約は Runtime の物で、本書の Editor の poll は `EditorApplication.update` を使う（既存の入口と同じ）。
- 検証の driver は `Scenario.psm1` だけを import し、process の起動と終了、checkout の確認と復元、証拠の退避、patch の適用、fault を入れる時点の制御、git・削除の code を書かない。

### 2.12 未決事項

- revision 0: なし（O-1〜O-4 は 2026-11-30 に承認済み。同日に A3 凍結）。revision 1: O-5・O-6 は 2026-12-01 に承認済みだったが、凍結せずに revision 2 に置き換えた。revision 2: なし（方針は 2026-12-01 に承認済み（§2.10）。A2 と外部計画レビュー（2026-11-30T21:25Z）を反映し、同日に A3 凍結）。
- 取得元の呼び出しを打ち切った後も続く thread が reload を止めるか: LAN の 1 経路を初期 gate の E-C6L で確かめる（AC8b）。hash・追い出し・rename の全ての組合せと別の PC は後続（§2.8 の取消の粒度の行）。
- Unity の `EnterPlaymode` の要求が受理されない条件の網羅（N1 の未確認）。入口の `EnterPlaymode` の要求の後で Play に入る前に reload が先に起きる順は、N1 から外して §2.8 へ送った（未決から外した。A2 の V9）。

## 3. 責務マップ

| file | 責務（1 文） | 変更理由 | 所有者・寿命 | 依存 | 公開面 | テスト境界 | 配置の理由 | 行数（今 → 予想） |
|---|---|---|---|---|---|---|---|---|
| `SampleGame/DependOnAll/Editor/Build/PlayEntryTransaction.cs` | Play の取り消し → 待ち → 判定 → 適用 → 再 Play の順を持つ状態機械 | Play の入口の順の変更（取得の待ちの相） | 入口の 1 回の介入の間（メモリ、reload で消える） | 直接の Unity の I/O は無い。判定（`PlayEntryDecision`）と計画・facts の型を直接使い、副作用は port 越し | internal | 単体で全ての順（port の差し替え） | 既存の順の持ち主。取得の待ちは順の 1 段で、別の class に出すと「いつ再判定するか」が 2 か所に分かれる。待ちを捨てる口（D-4 の (c)）も同じ順の 1 段 | 239 → 約 335（+40%）。500 未満。順の 1 責務 |
| `…/PlayEntryInterceptor.cs` | Unity の Play ボタンの配線と Editor の事実・副作用の実物 | port の実物の追加、reload の後の record の閉じ | Editor の process（static） | `ContentAcquireLauncher`、`PlayEntryRecord`、Unity | internal（`IsEntryIdle`・`AbandonWait` を足す） | 実物は実機（E 系列）、規則は transaction と record の単体 | 今の配線の場所 | 303 → 約 335 |
| `…/PlayEntryRecord.cs` | 1 回の Play の policy と record（`SessionState`） | record の欄（取得の欄、状態 `Acquiring`）と、その保存 | Editor の process（`SessionState`、reload をまたぐ） | Unity の `SessionState` | internal | 欄の読み書きは既存の `PlayEntryRecordTests`（実の `SessionState`）。途切れた待ちを閉じる判断は持たない（下の `PlayEntryDecision` の純粋な関数が決め、record は渡された計画と写す結果を保存するだけ） | record の唯一の持ち主 | 445 → 約 485。500 を超えたら警報。分けない（足すのは欄と保存の口で、既存の保存・表示・log の解釈の混在は既存由来。新しい判断は外に置いた） |
| `…/PlayEntryDecision.cs` | 判定表と計画の型 | D-3 の ①〜⑦ のうち止まる段の計画（状態が変わった（元の rule と理由つき）、設定が変わった、取得の結果つきの `NoVerifiedCandidate`、候補の後の拒否の行に取得の結果を 1 行足す、結果が見えない）と、reload の後に record の値から途切れた待ちを閉じる計画を返す関数 | 値だけ | 直接の Unity の I/O は無い。Framework の Editor・Runtime の型（`ContentInstallResult` など）と `UnityEngine` の型を参照する（`:6-8`、`:78`。既存） | internal | 単体（Unity の I/O 無し） | 止まる計画の文と回復の値を判定表と同じ所に置く（回復の値の完全一致を 1 か所で守る）。閉じる判断も「どの計画で止めるか」の規則 | 360 → 約 400。判定の行（`Decide`）は変えない |
| `…/PlayEntryWindow.cs` | 入口の観測 UI | 取得の欄の表示、選択の無効の条件、「Stop waiting for Play」のボタン | Editor の窓 | record、launcher、入口の `AbandonWait` | internal | 実機の目視は求めない（表示は record の値の写し。ボタンの規則は transaction の単体） | 今の窓 | 241 → 約 270 |
| `…/ContentAcquireLauncher.cs` | 1 回の取得の操作の始め方と結果 | きっかけの名前、始まり方の区別、reload の前の取消（revision 2。revision 0 は reload の保留）、操作の id | 走っている操作は static（domain の寿命。revision 2 では reload の直前に取り消して結果を `SessionState` に残し、reload をまたがない） | Runtime の `ContentAcquisition`、`ContentAcquireOutcomes`、Unity | public の class（足す member は internal） | 単体（`ContentAcquireLauncherTests`。始まり方の 4 種、reload の前の処理を port の差し替えで呼ぶ） | 取得の操作の持ち主。reload の前の取消は操作の終わり方の 1 つ。始まり方は `Admit` と設定の読みの答えを写すだけ | 476 → 約 510（500 を超える。id ごとの結果の保持は寿命（Editor の process）と保存先（`SessionState`）が操作（domain の static）と違うので下の新しい file へ分け、ここに残すのは始まり方・reload の前の取消（revision 0 は保留）・id。超えた分は既存の S4-3b の合流・進捗の code と同じ「1 回の操作の始め方」の責務で、分けない） |
| `…/ContentAcquireOutcomes.cs`（新規） | id ごとの取得の結果を `SessionState` に直近 8 件まで保存し、id で読む | 結果の保持の形と件数 | Editor の process（`SessionState`、reload をまたぐ）。書くのは launcher の `Finish` だけ（revision 2。A2 の G-7。revision 0 は `RunAndStore`）で、待ち手は読むだけ。解放は件数で押し出す | Unity の `SessionState`（読み書きの口を差し替えられる） | internal | 単体（保存の口を差し替えて「後の操作の後でも前の id を読める」「9 件目で最古が押し出される」） | launcher の static の状態と寿命が違い、record（`PlayEntryRecord`）とも持ち主が違う（取得の結果は 3 つのきっかけに共通） | 新規 約 70 |
| `…/ContentAcquireRequests.cs`（新規） | 取得の依頼の file を処理中の名前へ rename して取り、idle の時に取得の操作を 1 回始め、終わったら処理中の file を消す。（reload の行は launcher の初期化が出す） | 依頼の形と処理の規則 | 依頼の file（元の名前と処理中の名前。`UserSettings/`、処理の終わりまで。reload と起動の後は処理中の file を元の名前へ戻して処理し直す）。メモリに持つのは待っている操作の id だけ（reload で消えても file が残る） | launcher、入口の `IsEntryIdle`、Unity | internal | 規則は単体（file の口・時刻の口・idle の口・launcher の口を差し替え）、実物は実機 E-C4・E-C5 | 入口とも launcher とも変更理由が違う（依頼の形と消す規則）。Unity の配線と規則を同じ file の ports の型で分ける（`ContentAcquirePorts` の流儀） | 新規 約 180 |
| `tools/content-acquire-request.ps1`（新規） | 依頼の file を project の `UserSettings/` に別名から置き換えて書く公開入口 | 依頼の形 | 呼び出しの間 | なし（pwsh だけ） | script の引数 `-ProjectPath` | offline test | U7 の「`tools/` の script」。host の file の形なので SampleGame の checkout の `tools/` | 新規 約 60 |
| `tools/content-acquire-request.tests.ps1`（新規） | 上の offline test | 同上 | — | — | — | Unity 無し | `tools/<名前>.tests.ps1` の既存の置き方 | 新規 約 100 |
| `tools/Harness/Scenario.psm1` | 実機の検証の基盤の公開関数 | `Invoke-ScenarioCommand` の checkout を使わない case の拒否（D-8） | run | — | 公開関数の引数は変えない | 基盤の offline test | 基盤の契約の持ち主 | 879 → 約 885（既に 500 超。既存。今回の増分は 1 関数の数行で、分ける理由にならない） |
| `tools/Harness/README.md` | 基盤の契約 | 「scenario の書き方」の外部 command の行（`:174`）と実機で通した操作の行（`:173`） | — | — | — | — | 契約の正本 | 数行 |
| `tools/Harness/tests/Scenario.Tests.ps1`・`ScenarioDriver.Tests.ps1` | 基盤と driver の offline test | 拒否の test、本書の driver の走査の列と `-DryRun` の順 | — | — | — | Unity 無し | 既存の置き場 | 587 → 約 617（既に 500 超。基盤の外部 command の test の隣に 1 件足すだけで、分けると基盤の test の fixture が 2 か所になる。分けない）、509 → 約 540（既に 500 超。driver の走査の列に 1 行と `-DryRun` の順の 1 件で、既存の driver の test と同じ形。分けない） |
| `tools/s43c-acquire-triggers.ps1`（新規） | 本書の E 系列の case の列 | 本書の検証 | run | `Scenario.psm1` だけ | driver の引数（`-RunId`・`-Only`・`-DryRun`・`-Commit`・`-XRoot`・`-YRoot`） | `-DryRun` の offline test | S4-3a の driver と同じ置き場と形 | 新規 約 450 |
| test（新規）`SampleGame/Tests/Editor/Build/PlayEntryAcquisitionTransactionTests.cs`、`ContentAcquireRequestsTests.cs`、`ContentAcquireOutcomesTests.cs` | 取得の待ちの順、依頼の規則、結果の保持の単体 | — | — | — | — | Unity の Play 無し | `PlayEntryTransactionTests.cs`（503 行）に足さず、`PlayEntryLocalEditsTransactionTests.cs` の前例で分ける | 各 約 280・200・60 |
| test（変更）`ContentAcquireLauncherTests.cs`、`PlayEntryRecordTests.cs` | 始まり方、保留の回数ときっかけ（revision 2 で reload の前の処理の単体に替える）、record の欄 | — | — | — | — | — | 既存 | 455 → 約 520（500 を超える。S4-3b の合流・進捗の test と同じ fixture（signal で止める偽の取得の口）を使うので分けない）、294 → 約 340 |

- **revision 2 の増分（上の表の「行数」は revision 0 の A1 の予想。今の行数は `27d6fb0c` の `wc -l` で、revision 0 の実装 `67d77564` の後と同じ。revision 1 の増分の表は、revision 1 が実装されずに置き換わったので消した）:**

| file | revision 2 が足す物・消す物 | 配置の理由 | 行数（今 → 予想） |
|---|---|---|---|
| `…/ContentAcquireLauncher.cs` | 足す: static constructor の `beforeAssemblyReload` の購読（try/catch、受け付けの印と取消を最初に）、受け付けを閉じる static の印と閉じた後の `Start` の `Deferred`、`ContentAcquireOutcome` の欄 `interruption`、reload の前の処理（取消の理由を決める → 取消 → worker の task を上限つきで待つ → (ii) → `Finish`）、`RunAsync` の (i)・(ii) への分け、走っている操作の欄の worker の task と始めた時の ports、終わりの処理の関数 `Finish`（worker が終わった時だけ `CancellationTokenSource` を破棄）と id の守り、reload の行（待った ms）、port `WaitForWorker`（投げない既定の実物）、理由の const 2 つ。消す: `ContentAcquirePorts.HoldReload`・`NoHold`、`ReloadHold`、`RunAndStore` の保留の解放。直す: 保留を前提にした doc と comment 3 か所 | 取得の操作の寿命の持ち主が、reload の時点の終わり方も持つ。終わりの処理を別の file に出すと、走っている操作の static の状態（key・id・token・worker の task）が 2 か所に分かれる | 682 → 約 730（保留の約 25 行を消し、約 75 行を足す。500 超は revision 0 の実装の時から（§6）。分けない: 足す物は「1 回の操作の終わり方」で、今の責務の中） |
| `…/PlayEntryTransaction.cs` | `OnBeforeAssemblyReload()`（相を判定の関数に渡して計画を受け、どの相でも transaction を閉じる）と、閉じた後に何もしない入口の守り（`OnTick`・`OnExitingEditMode`・`AbandonWait`・`RecoverInEmptyScene`・`IsEntryIdle`） | 相と順の持ち主 | 425 → 約 450 |
| `…/PlayEntryInterceptor.cs` | static constructor の `beforeAssemblyReload` の購読と、返った計画の record への保存 | Unity の配線の場所（`playModeStateChanged` の購読の隣） | 336 → 約 350 |
| `…/PlayEntryDecision.cs` | 押下が reload で途切れた計画の関数と const | 止まる計画の文と rule・回復の値の持ち主 | 454 → 約 470 |
| `…/PlayEntryWindow.cs` | 取得の欄の reload の 1 行の文 | 今の行の文を替えるだけ | 275 → 275 |
| `…/ContentAcquireRequests.cs` | `CheckWait` の `interruption` が `CodeUnload` の結果を戻す枝（A2 の V7） | 依頼の消し方の規則の持ち主 | 246 → 約 252 |
| test（変更）`ContentAcquireRequestsTests.cs` | AC10 の `interruption` が `CodeUnload` の例（戻す）と、利用者の取消の `Canceled` の例（消す） | 依頼の規則の単体の置き場 | 298 → 約 330 |
| test（変更）`ContentAcquireLauncherTests.cs` | 足す: AC8 の単体の (1)〜(10)。消す: `ReloadHold_IsReleasedOnceOnEveryEnding` と fixture の `HoldCounter`、port の作りの `hold` の引数 | 同じ fixture（signal で止める偽の取得の口）を使う | 617 → 約 650（既に 500 超。分けない: 同じ fixture） |
| test（変更）`PlayEntryAcquisitionTransactionTests.cs` | AC9b の (1)(2)、AC9 の `CloseInterruptedWait` の例（`Canceled`・`interruption` が `CodeUnload` の結果を写す）と、閉じた transaction の例（AC9 の単体） | 取得の待ちと record を閉じる判断の単体の置き場（同じ fixture の port を使う） | 568 → 約 620（既に 500 超。分けない: 同じ fixture） |
| `tools/s43c-acquire-triggers.ps1` | E-C6・E-C6b の barrier（切り所を content の最初の file の EOF の前にし、token でも抜ける）、reload の印の削除、reload の後の読み（id の結果・lock・cache の一覧）と次の取得。E-C7 の手順（barrier を放さない、offset A・B、最初の押下と再押下の証拠の分け、再押下）。E-C9（新設）。E-C6L（新設。S4-3b の模擬の LAN の server を `Start-ScenarioHelper` で起動し、`program.json` で止め、`requests.jsonl` を読む。起動の書き方は `tools/s43b-lan-origin.ps1` の `Start-LanServer` を写す） | 本書の driver（server の script は S4-3b の物を変えずに使う） | 667 → 約 840 |
| `tools/Harness/tests/ScenarioDriver.Tests.ps1` | E-C9・E-C6L の走査の列と `-DryRun` の順 | 既存の置き場 | 536 → 数行 |

- revision 2 は、新しい file・保存先・公開面・asmdef の参照を足さない。足す状態は、走っている操作の欄の worker の task と、その操作を始めた時の ports（domain の static。操作と同じ寿命。A2 の G-4）、launcher の受け付けを閉じる印（domain の static。domain の寿命）、transaction の「reload で閉じた」の flag（メモリ。domain の寿命）、結果の欄 `interruption`（`SessionState` の id ごとの結果に入る。外部計画レビュー P1-1）。取消の理由は static の印に持たず、callback が引数で渡す（A2 の G-5）。足す購読は `AssemblyReloadEvents.beforeAssemblyReload`（公開の Unity の API。launcher と interceptor の static constructor で domain ごとに 1 回）。消す依存は Unity の reload の保留（`LockReloadAssemblies`・`UnlockReloadAssemblies`）。revision 1 の Unity の非公開の口（reflection）は code に無いので、消す code は無い。
- namespace: 新しい C# は既存の `SampleGame.DependOnAll.Editor.Build`、test は `SampleGame.Tests.Editor.Build` を継ぐ（同じ入口と取得の操作の仲間で、asmdef も同じ）。
- 新しい公開 API: なし（Framework）。SampleGame の public の class `ContentAcquireLauncher` に足す member は internal で、public の `Start()`・`Cancel()`・`LastResultJson`・`LastOperation`・`IsRunning` の契約は変えない。
- asmdef の参照: なし。
- 新しい状態: transaction の相 `Acquiring`（メモリ）、record の状態 `PlayEntryState.Acquiring` と取得の欄（待っている id と始まり方を含む。`SessionState`。enum は名前で保存し末尾に足す）、結果の欄 `trigger`・`operationId`・合流の key の 5 つの値、始まり方の型（戻り値だけで保存しない）、id ごとの結果（`SessionState` の `OSM.ContentAcquire.Outcomes.v1`、直近 8 件）、依頼の file（`UserSettings/OSMContentAcquireRequest.json` と処理中の名前 `OSMContentAcquireRequest.processing.json`）、走っている操作の worker の task と始めた時の ports（revision 2。domain の static。revision 0 の reload の保留は外す）。`SceneState` には触れない。

## 4. 実装計画

- 変更対象: §3 の file。
- 順序（revision 0 の順。`67d77564` までに実行済み。1 の reload の保留と 2 の初期 gate は revision 2 で置き換えた。下の「revision 2 の実装」）:
  1. `ContentAcquireLauncher` と `ContentAcquireOutcomes`: 始まり方（AC4c）、`trigger`・`operationId`・合流の key の欄、id ごとの結果の保存、`RunningOperationId`、`TryGetOutcome`、`SameInputsAsNow`、reload の保留と解放（結果の保存の後）、単体 test。
  2. **初期 gate（横断計画レビュー P1-3、6 巡目の R-2 を採用。この段の (a)〜(d) は revision 0 の AC8 の分類で、revision 2 の AC8 の記号とは意味が違う）:** driver `tools/s43c-acquire-triggers.ps1` の S0・P1・E-C6・E-C6b だけを先に作り、B の session が E-C6 と E-C6b を 1 回ずつ走らせる（発見用。判定の入力にしない。読み方と barrier は AC8）。**3 以降へ進むのは、両方の case が AC8 の (b) に当たった時だけ。** どちらかが (a) か (d) の印の不一致に当たったら、3 以降に進まず §4 の差し戻しの最初の条件で Phase A へ戻す。(c)（未観測）か、印の不一致でない (d)（end が `Acquired` 以外、end の後に reload の行が出ない）なら、case の手順を直してその case を 1 回だけ撃ち直す。撃ち直しても (b) にならなければ、前提が未確認のまま投資しないため 3 以降に進まず、観測と理由を §6 に書いて owner の判断へ戻す（停止。B の範囲で gate を外さない）。S4-3b の merge から取得の本体は thread pool の上で走るので、保留の無い今の製品でも取得の途中の reload の窓はある。この gate は本書の保留が窓を閉じるかを、他の段を作る前に見る。
  3. 基盤: `Invoke-ScenarioCommand` の拒否と offline test、README の 2 行。
  4. `PlayEntryRecord`: 状態 `Acquiring`、取得の欄、渡された計画と結果の保存、単体 test。閉じる判断は置かない。
  5. `PlayEntryDecision` の止まる計画（取得の結果つきの `NoVerifiedCandidate`、状態・設定が変わった、結果が見えない、`Refused`、待ちをやめた）と、reload の後に閉じる計画を返す関数、`PlayEntryTransaction` の相 `Acquiring`・待ちを捨てる口・port、単体 test（新しい file）。
  6. `PlayEntryInterceptor` の配線と初期化の閉じ、`PlayEntryWindow`。
  7. `ContentAcquireRequests` と単体 test、公開入口の script と offline test。
  8. driver の残りの case、走査の列と `-DryRun` の test。
- **revision 2 の実装（revision 0 の実装 `67d77564` の上。上の 1〜8 はやり直さない。revision 1 の順は実装されずに置き換わった）:**
  1. launcher: 保留を外し（§2.9 の member）、`RunAsync` を (i)・(ii) に分け、受け付けを閉じる印と閉じた後の `Start` の `Deferred`、結果の欄 `interruption`、reload の前の処理・`Finish` と id の守り・`WaitForWorker`・理由の const・保留を前提にした doc の直しを入れる。`ContentAcquireLauncherTests` に AC8 の単体の (1)〜(10) を足し、保留の test と fixture を消す。窓の取得の欄の 1 行を替える（5 秒は worker を待つ口の上限で、reload の全体の上限でないと読める文。D-5）。依頼の処理の `CheckWait` の `interruption` が `CodeUnload` の結果を戻す枝と `ContentAcquireRequestsTests` の例（AC10。A2 の V7）。
  2. **初期 gate（revision 2。revision 0 の gate（保留が効くか）は役目を終えた）:** driver の E-C6・E-C6b を AC8 の revision 2 の手順に直し（barrier の切り所、token でも起きる barrier と hook の行、reload の印の削除、P1 の content の file の数の証拠、Unity の行から数える期限、reload の後の読みと次の取得）、E-C6L（AC8b。S4-3b の模擬の LAN の server）を足し、B の session が E-C6・E-C6b・E-C6L を 1 回ずつ走らせる（S0・P1 は X の transport が無ければ先に、終わりに Cleanup。発見用で、判定の入力にしない）。**3 以降へ進むのは、3 つの case が AC8・AC8b の (c) に当たった時だけ。** 分類は AC8 の順に従う（観測された反証を、証拠の欠けより先に見る。凍結前レビュー P1-2）: (a)（D-5 の前提の反証）に当たったら、3 以降に進まず、下の「方式の反証」の規則で owner の判断へ戻す（E-C6L の反証も後続へ送らず、範囲の縮小を含めて owner が決める。外部計画レビュー P1-2）。(b)（実装か driver の欠陥）は B が直してその case を走らせ直す（直した物と理由を §6 に書く）。(d)（未観測）は case の手順を直して 1 回だけ撃ち直し、撃ち直しても (c) にならなければ、前提が未確認のまま投資しないため 3 以降に進まず、観測と理由を §6 に書いて owner の判断へ戻す（停止。B の範囲で gate を外さない）。E-C6L を今の fixture（S4-3b の server と driver の型）で組めない・重すぎると B が判断した時は、組まずに理由を §6 に書いて owner に限定の受容を求め、受容されたら「LAN の取得元の経路の reload は未検証」と §6 と §7 に明記して進む（受容が無ければ進まない）。この gate は、D-5 の置き換えがスパイク 2 の製品の外の callback と同じく製品の中でも成り立つか、LAN の実の送信の待ちでも成り立つかを、他の段を作る前に見る。
  3. 入口: `PlayEntryDecision` の押下が reload で途切れた計画と const、`PlayEntryTransaction.OnBeforeAssemblyReload` と閉じた transaction の守り、`PlayEntryInterceptor` の購読と保存。`PlayEntryAcquisitionTransactionTests` に AC9b の (1)(2) と AC9 の `CloseInterruptedWait` の例と閉じた transaction の例を足す。
  4. driver の E-C7（AC9 の revision 2 の手順: barrier を放さない、offset A・B と最初の押下・再押下の証拠の分け（凍結前レビュー P2）、`Invoke-Play` の証拠の名前の接頭辞（同じ case で 2 回呼ぶと、基盤が同じ名前の保存を拒むため）、`domain initialized` の行を待ってから読む、log の行を待つ段は Editor の process の終了を見て抜ける（crash の時に期限まで待たない）、crash した時もそれまでの値と log の該当の行を証拠に残す。barrier と期限は AC8 と同じ）と E-C9（新設。AC9b。送る `eval` が `EnterPlaymode()` の後に transaction の相を返す）。`ScenarioDriver.Tests.ps1` の走査の列と `-DryRun` の順。
  5. Editor の compile の確認と、発見用の E-C7・E-C9 の各 1 回（B の session。判定の入力にしない）。分類は AC9・AC9b の順に従う: AC9 の (1)（D-5 の前提の反証）なら 6 へ進まず、下の「方式の反証」の規則で owner の判断へ戻す。AC9 の (2) と AC9b の不合格は B が直して走らせ直す。AC9b の crash は owner の判断へ戻す（§2.6）。未観測は手順を直して 1 回だけ撃ち直し、それでも未観測なら観測を §6 に書いて owner の判断へ戻す（E-C9 の観測の条件が 2 回とも成り立たない時も同じ）。
  6. 票を動作確認へ向ける。動作確認は E-C1・E-C2・E-C3・E-C4・E-C7・E-C8・E-C9 を走らせ直す（launcher の終わりの処理を変えたので、取得を伴う case を全て通す。E-C5 は依頼を起動の後に拾う道が変わらないので revision 0 の動作確認の観測のまま。E-C6・E-C6b・E-C6L は判定 C）。
- 収束の規則（外部計画レビュー P2。owner の判断）: A2 と外部計画レビューの 2 件（P1-1・P1-2）の反映で A3 を凍結する。以後は実機の反証を中心に判断し、新しい観点の全体レビューや無関係の改善を足さない。初期 gate が成立すれば、revision 0 の実装を活かして B・C・D へ進む。失敗が実装・driver の修正で済むなら、B の限定の修正（上の (b)）。方式そのものの反証なら、下の規則で大きな A に入る前に owner へ選択肢を示す。
- 方式の反証（D-5 の前提の反証）の時（revision 2。revision 0 は保留が効かない時に、revision 1 は D-10 の後も E-C7 で Play に入る時に Phase A へ戻した）: AC8・AC8b の実機の (a)（E-C6・E-C6b・E-C6L。初期 gate を含む）か、AC9 の実機の (1)（E-C7）に当たった時は、B を止め、観測を §6 に書き、新しい大きな A に自動で入らず、owner に選択肢を示して判断を仰ぐ。選択肢には、外部計画レビューの担当の推奨を 1 つとして書く: Play を押した時の取得と hook をいったん縮小・延期し、取得の安全な code lifecycle を独立の前提スライスにする。PR を延々と改造しない。reflection の回避策（revision 1 の D-10）に自動で戻らない。今の実装・スパイク・判定の結果は資産として保つ。他の選択肢（範囲の縮小、限定の受容と未検証の明記、Phase A の新しい revision）も並べ、どれにするかは owner が決める。
- Phase B を止めて owner の判断へ戻す条件: 上の方式の反証。初期 gate の撃ち直しの後も E-C6・E-C6b・E-C6L のどれかが AC8・AC8b の (c) にならない時、E-C6L を組めず限定の受容が要る時（revision 2 の順の 2）。E-C7・E-C9 の未観測が撃ち直しの後も続く時、E-C9 が crash した時（順の 5）。
  - Framework（`unity/Assets/OneStarMaker/`）、asmdef、新しい公開 API の変更が要る時。
  - 判定表の行（`PlayEntryDecision.Decide`）を変える必要が出た時。
  - `ContentAcquireLauncher` が、§2.9 の member の一覧の外（`Admit`・`ContentAcquireKey` の意味を含む）を変えないと本書の口を足せない時。
  - §3 に無い file・状態・所有者が要る時。
- 対象外を維持する方法: `PlayEntryCandidates.cs`・`ContentBaseSelection.cs`・`ContentOriginSettings.cs`・`PlayerOverlay*.cs`・Framework に差分が無いことを AC12・AC15 の機械検査で見る。pin を渡さない（`ContentAcquisitionRequest` を入口と依頼が作らない）。

## 5. テストとレビュー計画

- 単体テスト:
  - `PlayEntryAcquisitionTransactionTests`: AC1（3 経路）、AC2、AC3（10 の終わり方の表）、AC4（同じ key の `Joined`・key が違う先行の待ちの後の自分の取得）、AC4b（結果が見えない、窓のボタンの無効）、AC5、AC5b（待ちを捨てる。取得の Cancel を呼ばない、後の取得の終わりで Play しない）、D-1 の `Refused`・判定から `Start` までの `Deferred`、AC9 の閉じる関数（revision 2: `Canceled`・`interruption` が `CodeUnload` の結果を写して閉じる例）、閉じた transaction の例（AC9 の単体。revision 2）、AC9b の (1)(2)（revision 2）、AC6（前の行の全てで始めず待たない、D-3 の ①〜⑦ の各段に 1 つと重なりの 4 つ。具体は AC6 の単体の例）、AC7（tick の番号）。
  - `ContentAcquireLauncherTests`: AC4c の始まり方（Editor が忙しい → id の無い `Deferred`、key が違う操作が走っている → その id を持つ `Deferred`、internal の `Deferred`・`Refused` が番号を使わず直近の結果を変えない、設定の読みが投げる → `Refused`、`Started`、同じ key → `Joined`、public の `Start()` の番号と直近の結果が今と同じ）、AC8 の単体の (1)〜(10)（revision 2。reload の前の処理: 受け付けを閉じた後と上限を超えた後の `Start` が `Deferred`、`interruption` の値、取消で終わる、上限に届く、取消の前に成功、`Faulted` → `Failed`、走っていない、続きが 2 回目を行わない、保存の口が投げても取消と `Finish` が行われる、利用者の取消の理由を保つ、待つ口の既定の実物が投げない。revision 0 の保留の取得と解放の test は消す）、`trigger`、`RunningOperationId`、`SameInputsAsNow`（cache root を変えた後は偽、設定の読みが投げたら偽）。
  - `ContentAcquireOutcomesTests`: 後の操作が結果を書いた後でも前の id を読める、9 件目で最古が押し出される、読めない値は無いとして読む。
  - `PlayEntryRecordTests`: 取得の欄、閉じた結果の保存と読み（閉じる判断の単体は `PlayEntryAcquisitionTransactionTests` に置く）。
  - `ContentAcquireRequestsTests`: AC10 の規則（revision 2: 結果の `interruption` が `CodeUnload` → 処理中の file を戻す、利用者の取消の `Canceled`（`interruption` が空）→ 消す。無い、idle・idle でない各条件、rename して始める、`Deferred` → 元の名前へ戻す（元の名前に新しい依頼がある時は処理中を消す）、`Refused` → 処理中を消して Warning・次の poll で始めない、`Started`・`Joined` → 結果 `Rejected`・`Failed` → 処理中を消して Warning・次の poll で始めない、`OutcomeUnavailable` → Warning と元の名前への戻し、待っている id の結果を poll の間隔に依らず次の tick で読む、処理中に書かれた新しい依頼が次に処理される、戻す rename の直前に新しい依頼が現れる競合と、宛先以外の rename の失敗（AC10 の競合を注入する単体）、起動と reload の後の処理中の file の戻し、形が読めない、版の違い、poll の間隔、）。
  - `tools/content-acquire-request.tests.ps1`: 書く場所、呼び出しごとの一時名からの置き換え、同時の 2 つの起動（AC10）、project でない path の拒否、欄。
  - 基盤: `Scenario.Tests.ps1` に AC13 の拒否、`ScenarioDriver.Tests.ps1` に本書の driver の走査と `-DryRun` の case の順。
- 差し戻し中の起点 `-Filter`: `SampleGame.Tests.Editor.Build.(PlayEntryAcquisitionTransactionTests|PlayEntryTransactionTests|PlayEntryLocalEditsTransactionTests|PlayEntryDecisionTests|PlayEntryRecordTests|ContentAcquireLauncherTests|ContentAcquireOutcomesTests|ContentAcquireRequestsTests|ContentBaseSelectionTests|PlayEntryCandidatesTests)`。基盤と script の offline test（pwsh）。
- 判定必須テスト（GO 候補 head）: 上の filter の全て、基盤と script の offline test、E 系列（下表）、全 EditMode 回帰（AC14）。
- 全 EditMode 回帰の適用除外: なし。
- 統合・Unity テスト: E 系列（実 Editor）。PlayMode テストは足さない（入口は batch と `InitTestScene` の Play を素通りするので、`run-tests.ps1` の Play では入口の判定を通らない）。
- 操作・実行時・目視条件の検証経路: 担当は Phase C の実行担当（判定 C の判断担当が実行できない時は、判定 C 用の実行担当の session）。環境はこの PC 1 台、検証用の checkout X と Y（別の `Library`）、手元の directory の取得元だけ（network なし）。driver `pwsh tools/s43c-acquire-triggers.ps1 -RunId <id> -Commit <implementation head>`（`-XRoot`・`-YRoot` は省けば基盤が用意）。各 case は Y の窓のある Editor を起動し、入口の設定（RunPurpose `spring-full`、経路）を S4-3a の driver と同じく製品の setter の reflection で置き、空の Scene を開いてから操作する。cache root は case ごとの外部 root（`Get-ScenarioDirectory`）を Delivery の設定（`Set-ScenarioFile`）で渡し、取得元の root は `OSMContentOrigin.json`（`Set-ScenarioFile`）で X の `artifacts/bs2b/transport` を指す。Play は `eval` の `EditorApplication.EnterPlaymode()`（Play ボタンと同じ `ExitingEditMode` を通る）で押し、移行の間は `-QuietMs` で `eval` を送らない。保存する証拠は各 case の record の JSON（`SessionState` の `OSM.PlayEntry.Record.v1` を読む `eval`）、取得の結果の JSON（`LastResultJson` と `OSM.ContentAcquire.Outcomes.v1`）、cache の一覧、依頼の file の有無、Editor の log（基盤が保存）、Title の load の記録。Title の load の記録は S4-3a の driver と同じ経路で読む: Play の中で `eval` から App の initializer の instance と `_sceneDirector`（private）に reflection で届き、`SceneDirector.GetContentLoadRecord("Title")` の revision・digest・`SourceKind`・provider・受け入れ根拠を読む（18 章「観測の注意」`:528`、`tools/s43a-local-origin.ps1` の `Read-LoadRecord`。A3 で V-3 を採用）。

| case | checkout | 初期状態 → 操作 | 観測と合否 |
|---|---|---|---|
| S0 | Y | 事実の採取（HEAD、設定の file） | 記録だけ |
| P1 | X | batch の publish（`SampleGameContentBatch.BuildAndPublish`、`-osmPurpose spring-full`。S4-3a の P1 と同じ） | head の file と `transport.json` の SHA-256 を保存（期待値の出所）。`transport.json` の content の file の数も残す（E-C6・E-C6b・E-C7 の観測の条件。AC8） |
| E-C1 | Y | 空の cache、取得元 X、経路 Built → Play | record が `EnteredPlay`、取得の欄が `PlayEntry`・`Acquired`・P1 の revision と digest、Title の load の記録が P1 の revision・digest・`ContentDirectory`/`VerifiedDigest`、入口の計画の公開 1 回（AC1） |
| E-C2 | Y | 空の cache、取得元の root が無い directory → Play | record が `Blocked`・rule `NoVerifiedCandidate`・回復 `VerifyPlayBuild, SwitchToSource`・理由に番号と `NotFound`、`isPlaying` が偽、cache に `installed/` の revision が無い、1 回の ledger が無い（AC3） |
| E-C3 | Y | 空の cache、取得元 X → 1 つの送る `eval` で `ContentAcquireLauncher.Start()` と `EnterPlaymode()` を続けて呼ぶ | record の取得の欄が「待った操作の番号（きっかけ `Manual`、始まり方 `Joined`）」、`EnteredPlay`、Title の記録が P1、「取得が走っている」「cache を読めない」の理由が無い（AC4）。待った操作の欄が無ければ未観測（合格にしない） |
| E-C4 | Y | 空の cache、取得元 X、Editor は idle → `Invoke-ScenarioCommand` で Y の `pwsh tools/content-acquire-request.ps1` → 取得の結果が `Request`・`Acquired` になるまで読む → Play | 依頼の file が元の名前・処理中の名前とも無い（AC10）、取得の結果が `Request`・`Acquired`・P1、続く Play の record の取得の欄が空で `EnteredPlay`・Title が P1（AC10、AC11 の非退行の側） |
| E-C5 | Y | 空の cache、取得元 X、Editor を起動しない → script → 2 つの名前の file の有無を保存 → Editor を起動 → 取得の結果を読む → Editor を止める | AC10 の実機の条件（起動の前に元の名前がある・処理中の名前が無い、起動の後の取得の結果が `Request`・番号 1・`Acquired`、両方の file が無い）（基盤の Editor の再起動の初回の実使用） |
| E-C6 | Y | 空の cache、取得元 X → AC8 の barrier の上で取得を始める（送る `eval`）→ 入ったの印を読む → log の offset を取る → 送る `eval` で `EditorUtility.RequestScriptReload()` を呼ぶ → barrier を放さずに offset の後の `[ContentAcquire] domain initialized` の行を待つ → reload の後の読む `eval` で、その id の結果・cache の lock・cache の一覧を読む → 製品の口で次の取得を 1 回走らせ、結果と選んだ base の記録を読む（revision 2） | AC8 の (a)〜(d)（本書での reload をまたぐ読み直しの実使用。Phase B の初期 gate でも 1 回走らせる。§4） |
| E-C6b | Y | E-C6 と同じ。ただし reload の要求は実 compile（管理する file の probe の `.cs` を書いて `AssetDatabase.ImportAsset`。置き場と後始末は revision 0 の driver のまま） | AC8 の (a)〜(d)（実 compile の reload。Phase B の初期 gate でも 1 回走らせる。§4） |
| E-C6L | Y | 空の cache、取得元は S4-3b の模擬の LAN の server（X の transport の上。`Start-ScenarioHelper`）だけ（手元の directory の取得元の root は無い directory）。server の `program.json` で P1 の 1 つ目の content の file を途中で止める → 製品の口で取得を始める → `requests.jsonl` の `stall-start` を待つ → offset → 送る `eval` で `RequestScriptReload()`（`release` は置かない）→ offset の後の `domain initialized` を待つ → id の結果・lock・cache の一覧を読む → `requests.jsonl` の写し → 規則を外して次の取得 → server を止める（revision 2。外部計画レビュー P1-2） | AC8b の (a)〜(d)（Phase B の初期 gate でも 1 回走らせる。§4） |
| E-C7 | Y | 空の cache、取得元 X → AC8 と同じ barrier の上で取得を始める（きっかけ `Manual`）→ 入ったの印を読む → Play（入口は同じ入力の取得に合流する。`Joined`）→ record が `Acquiring` になるまで読む → offset A → 1 つの送る `eval` で `IsRunning` と transaction の相を読んでから `RequestScriptReload()` を呼び、読んだ値を返す → barrier を放さずに offset A の後の `domain initialized` を待つ → 読む `eval` で record・`isPlaying`・待っていた id の結果を読み、最初の押下の証拠として保存する → offset B → もう一度 Play → record と Title の load の記録を読み、再押下の証拠として保存する（revision 2。手元の取得元の取得は数秒で終わるので、barrier で待ちの間を作る。AC9 はきっかけを問わない） | AC9 の実機の条件 (i)〜(iv) と判定の順 (1)〜(4)。crash した run も、それまでの値と log の該当の行を証拠に残す |
| E-C8 | Y | E-C1 の cache（P1 が install 済み）→ Play | record の取得の欄が空、log の Play の区間に `[ContentAcquire] … start` が無い、`EnteredPlay`（AC11） |
| E-C9 | Y | 空の cache、取得元 X、経路 Built、空の Scene → offset → 1 つの送る `eval` で `RequestScriptReload()` と `EnterPlaymode()` を続けて呼び、transaction の相を読んで返す → offset の後の `domain initialized` を待つ → 読む `eval` で record・`isPlaying` を読む（revision 2。スパイク 2 の P0 と同じ操作に相の読みを足した） | AC9b の実機の条件（観測の条件、判定の順） |
| Cleanup | なし | 外部 root を消し、管理する file を戻す | 記録だけ（外部 command を走らせない） |

  - 実機の観測が取れなかった項目は理由つきで record に残し、合格に数えない。driver は合否を判定しない。
- 未知の操作経路の疎通結果と、必要な検証支援・確認地点: (1) Editor を閉じた状態からの再起動（E-C5）と、読む `eval` の reload をまたぐ読み直し（E-C6・E-C7）は、基盤の (b) の拡張点で実機では未確認。**未確認。初回確認は Phase C**（理由: Unity の起動を要する。担当: 判定 C の実行担当。確認地点: E-C5・E-C6 の最初の run。不成立の時: 基盤の不備なら本書の Phase B の範囲で基盤を直して offline test を付け、§9.1 を直す。製品の不成立なら §4 の差し戻し）。(2)（revision 2）reload の直前の取消で、6000.6.9f1 の `RequestScriptReload` と実 compile の reload が取得の終わりを待たずに起き、worker が上限までに止まり、cache が壊れないか: **部品は凍結の前のスパイク 2 で見た**（§6「スパイク 2」の B1・B1c。製品の外の一時の callback で各 1 回。13・16 ms で終わり、lock が開け、次の取得が `Acquired`）。製品の launcher を通した確かめは **未確認。初回確認は Phase B の初期 gate**（§4 の revision 2 の順の 2。B の session が E-C6・E-C6b・E-C6L を 1 回ずつ走らせる発見用の確認で、判定は Phase C の E-C6・E-C6b・E-C6L。gate を通らなければ B は先へ進まない。理由: D-5 は設計の前提なので、他の段を作る前に反証を見つける。不成立なら §4 の「方式の反証」で owner の判断へ戻す）。LAN の取得元の実の送信の待ち（`ContentOriginCallScope` の打ち切りの後も続く thread）はスパイク 2 で見ていないので、E-C6L が初回の確認（外部計画レビュー P1-2。fixture は S4-3b の模擬の server と driver の型で、本書の driver に case を 1 つ足す。組めない時は §4 の順の 2 の限定の受容）。revision 0 の問い（`LockReloadAssemblies` が reload を保留するか）は revision 0 の初期 gate と bfix1 で効くと見て、revision 2 で役目を終えた。(1) の読む `eval` の reload をまたぐ読み直しは、program §8 の S4-4c の行によれば S4-4c の実機で使われたが、Harness README の実機の行は直っていないので、本書でも未確認として扱い、E-C6 の最初の run で確かめる。(3) 送る `eval` の中で `Start()` の後に `EnterPlaymode()` を続けた時に、取得が同じ `eval` の中で終わってしまわないか（空の cache の revision の全体の copy は非同期の読み書きを伴う）: E-C3 の record と log で分かり、終わってしまった時は未観測として扱う（E-C6・E-C6b・E-C7 は barrier で取得の途中を作るので当たらない。AC8）。(4)（revision 2）取得の待ちの間の reload で、待ちが初期化だけで閉じるか（reload の前の口が transaction を閉じるので、callback と domain の unload の間に tick が来ても ③・⑥ に進まない。D-5・D-11）と、押下の後で tick の前の reload を入口の callback が拾うか（D-11）: **部品は凍結の前のスパイク 2 で見た**（B1 の log の順と P0。各 1 回）。製品の入口を通した確かめは **未確認。初回確認は Phase B の revision 2 の順の 5**（B の session の発見用の E-C7・E-C9 の各 1 回。判定は Phase C。E-C7 の反証は §4 の「方式の反証」で owner の判断へ戻す。E-C9 で tick が reload より先に来る run は未観測で、撃ち直しても同じなら owner の判断へ戻す）。revision 1 の (4)（D-10 の読み）は D-10 の削除で対象が無い。
- 人間の判断が必要な条件: なし。
- 高コスト証拠: なし（Player の build、実 R2、人の観察を使わない。E 系列は判定 C の通常の実行）。
- A3 の照合の試行（phase-a.md）: **対象外。** 本書は合成 fixture の期待を A3 で凍結しない（期待値は判定 C の run の P1 の head の file から導き、期待値 file を作らない）。試行の条件「A3 で合成 fixture の期待を凍結するスライス」に当たらない。
- 判定 C の照合 script の方式: **判定 C の offline 実行**。判定 C の担当が、保存された原記録（record の JSON、取得の結果の JSON、cache の一覧、Editor の log、依頼の file の有無（元の名前と処理中の名前の 2 つ））の複製に対して自分の環境で照合する（資格情報・network を使わない）。期待値の導出規則: revision と digest は P1 の head の file の `revision` と `manifestSha256` から、`transport.json` の SHA-256 と一致することを確かめてから使う。E-C6・E-C6b・E-C6L・E-C7・E-C9 の合否と未観測の読み方は AC8・AC8b・AC9・AC9b に従う（log の順は行番号の大小で決め、観測された反証を証拠の欠けより先に見る）。照合する文（reload の 2 つの理由、`CloseInterruptedWait` の計画の文、D-11 の理由）は implementation head の code の const から取る。回復の値は `PlayEntryDecisionTests.cs:338` の値。期待値 file は作らない。
- 機械検査: `pwsh tools/docs-audit.ps1`、`pwsh tools/contract-audit.ps1`、AC12 の `git grep`、AC8 の (11) と AC9b の (3) の `git grep`、AC15 の `git diff --name-only <base> <head>` と §3 の照合、`unity/Assets/OneStarMaker/` の `git diff --stat` が空。
- program §9.1 の利用者表の自分の行の確かめ直し: 構成を「2 つの worktree、X の batch の publish、Y の窓のある Editor の Play を押した時の取得、compile と domain reload をまたぐ取得、hook の公開入口（Editor が開いている時と閉じている時）」に、基盤に要る操作に batch の起動・設定 file の書き込み・Play 中の読み・静かな待ちと「checkout を使わない case の外部 command の拒否（本書が足す）」を、利用者が持つ物を「case の列、Play を押した時の取得と hook の case、照合する値」に直した（A1、2026-11-28）。
- A0/A1 主担当・モデル・ベンダー: Claude Code の subagent（Anthropic、Claude Opus 5.5）。行の境界と制約の決定・A3 の統合の確認は進行役の session（Anthropic、Claude Fable 5.2）。`develop` の取り込みと外部計画レビューの 4 巡目の反映（2026-11-30）は別の進行役の session（Anthropic、Claude Opus 5.5）。revision 1 のスパイク・起草・統合（2026-12-01）は進行役の session（Anthropic、Claude Fable 5.2）。revision 2 の A1 の起草（2026-12-01）は Claude Code の subagent（Anthropic、Claude Opus 5.5）。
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

**revision 2（2026-12-01）:**

- 入力: スパイク 2（§6）の結果と owner の承認（§2.10）、PR #223 の 2 つのコメント（2026-11-30T19:08Z の「Phase A revision 1 凍結前レビュー」、19:23Z の「Unity 7 / CoreCLR を見据えた D-5・D-10 の負債解消計画」。以下「凍結前レビュー」「CoreCLR コメント」）。起草は revision 1 の統合案 `27d6fb0c` の本書の上で行った。
- revision 1 の A2（G1〜G4、V1〜V6）と外部計画レビュー（E1〜E4）の指摘は D-10 と AC6b・AC6c・AC9 の枝 (a) についての物で、D-10 の削除で対象が無くなった。E1 が挙げた入口（取得が reload を保留している間に素通りで入った Play）は、保留が無いので無い（§2.8 の 1 行目を書き直した）。
- 凍結前レビュー（対象は `27d6fb0c`。owner が PR に貼った静的な計画レビュー）の採否:

| 指摘 | 要旨 | 採否 | 反映 |
|---|---|---|---|
| P1-1 | AC9 が D-10 による `Blocked` の枝 (a) と初期化の枝 (b) の両方を合格にするので、B と C がどちらも (b) なら新設のガードを製品の実経路で一度も通らずに GO になる | 対象が無くなった | D-10 を削除した。保留が無いので、保留の解除の後の tick が未処理の reload を読む道そのものが無く、E-C7 の期待の枝は初期化の 1 つ（AC9）。「自然な順と制御した順を分けて記録する」の考えは、AC9b の観測の条件（tick が reload より先に来た run を未観測として分ける）に使った |
| P1-2 | 観測済みの反証（最初の Play の `EnteredPlay`、crash、意味の反証）が、後の証拠の欠けで未観測に落ちる。B の順 4 に進み先が無い | 採用 | AC8・AC9・AC9b の判定を「観測された反証 → 実装か driver の欠陥 → 合格 → 未観測」の順にし、反証は証拠の欠けに依らず不合格にした。§4 の revision 2 の順の 2 と 5 は同じ分類を参照し、D-5 の前提の反証は A へ、実装・driver の欠陥は B が直し、未観測は 1 回の撃ち直しと owner の判断に分けた。終了 stall の受容は AC9 の (iv) に独立の条件として書いた |
| P2 | E-C7 の最初の押下と再押下の証拠の区間と log の offset を分け、最初の異常が再押下の成功で上書きされないようにする | 採用 | AC9 の手順に offset A・B と 2 つの区間、`domain initialized` は offset A の後の行だけを数えること、最初の押下の証拠を再押下の前に保存して上書きしないことを書いた。§4 の revision 2 の順の 4 の driver の作業に入れた |
| 末尾 | O-5 の残る crash の経路を program へ送る時、受領先と未確認の範囲を残す（SP-D の 1 回は初回 Scene の統合の外の全ての経路の安全を示さない） | 採用 | §2.8 の 1 行目に SP-D の範囲と、harvest で残す物（受領先、未確認の範囲）を書いた |

- CoreCLR コメント（revision 1 を暫定の回避策として受け入れる前提の、後続の計画の提案）の採否: owner はこのコメントの後に revision 1 を暫定で凍結せず、理想までの距離を先に測ることを選んだ（スパイク 2）。スパイク 2 が規則どおり案 1 になったので、コメントの A の本体（取得の中断・取り直しと Play の待ちの閉じ方）は revision 2 が本書で答え、lifecycle API への移行だけが後続に残る。

| 項 | 要旨 | 採否 | 反映 |
|---|---|---|---|
| §2 の A・§3 | 取得の中断・再実行と code lifecycle を独立の小スライス（仮 S4-3c-3）にし、取得の全期間の `LockReloadAssemblies` を廃止する。中断で cache が壊れず、lock が残らず、次の取得・Play が成り立つ | 本体を本書で採用（別のスライスにしない） | owner の承認した方針の 1 として D-5 を置き換えた（§2.10）。受け入れ条件案の 1 つ目は N4・S6・AC8 に当たる |
| §3 の 3 | 同期の unload callback で `RunAndStore`・`Running` の全体を待つと main thread の続きと止まりうる。worker の完了と完了の処理を分ける。`Cancel()` を呼んだだけ、timeout の後の放置、lock の file の強制削除を安全の証明にしない | 採用 | D-5 の (b): 待つのは worker の task だけ。(c): 完了の処理は callback の中で同期に行う。上限に届いた run は AC8 の (a) で反証として扱い、合格にしない。lock は reload の後に別の handle で開けるかを見る（AC8）。lock の file を消さない |
| §3 の 4 | 旧世代の完了の続きが新しい操作の結果や状態を書き換えない。Play の待ちを理由つきで閉じ、reload の後に自動で `EnterPlaymode` しない。依頼の通知の契約と矛盾させない | 採用 | D-5 の id の守り（AC8 の (5)）、初期化の閉じ（AC9）、自動で再開しない（D-5）、依頼は D-6 の今の規則で処理し直す（D-5） |
| §3 の 1 | 6000.6.9f1 で公開の lifecycle API の発火の順と thread を確かめる。`AppDomain.SetData` の印は Mono 限定の診断にする | 一部採用 | 本書は公開の `AssemblyReloadEvents.beforeAssemblyReload` を使い、lifecycle API への移行の確かめは Unity 7（CoreCLR）への移行の時の gate として後続へ送る（§2.8）。`SetData` は検証の barrier だけに使い、Mono の domain に依る道具と書いた（AC8）。revision 0 の reload の印（`OSM.S43c.ReloadMark`）は要らなくなったので外す |
| §3 の 2 | token が全ての経路（I/O、hash、容量の確保、commit、lock の解放）でどう効くかを、取得の前・lock の保持中・staging の書き込み・検証・commit の前後・worker の終わりの後で切って確かめる | 一部採用 | 本書の切り所は copy の途中の 1 か所（AC8 の実機）と、取消の前に成功で終わった worker（AC8 の単体の (3)）。他の切り所と区間の長さは、owner の承認した方針の 3 として program §8 の後続へ送る（§2.8） |
| §3 の停止規則 | 有界にできなければ取得専用の別の process を比べる。数 tick 待ち、内部 API の置き換え探し、古い worker を生かすことを恒久の案にしない | 採用（第二案は後続へ） | §2.8 の取消の粒度の行に、区間を有界にできないと分かった時だけ別の process を比べると書いた。本書は数 tick 待ちも内部 API も使わない（D-10 を削除） |
| §3 の停止規則の最後 | 保留を外しても、Play の始まりの直前に未処理の reload が無いことは保証されない。D-10 の撤去は E-C7 に当たる競合と通常の Play の安全を実測して決める | 一部採用 | 保留が無ければ、取得の待ちの間の reload はその間に起き（取得は取り消され、待ちは初期化が閉じる）、待ちの後の Play まで遅れない。E-C7（AC9）がこの競合を実測する。取得と関係の無い reload が Play の始まりと重なる道は保留の前からある道で、O-5 の行き先（§2.8）。D-10 を残す理由が無いので削除した |
| §4 の B | Content Directory の登録・解除の明示の寿命を、S4-4b の前提の調査として program に置く | 採用（後続へ） | O-5 と同じ行き先（§2.8 の 1 行目） |
| §5 | harvest で D-5・D-10 を期限つきの回避策として記録し、S4-4c の結論の適用範囲を Mono に限る | 一部採用 | D-5・D-10 は revision 2 で回避策ではなくなった（置き換えと削除）ので、期限つきの記録は要らない。S4-4c の結論の適用範囲は §0 の harvest 先と §2.8 の 1 行目に書いた |

- revision 2 の A2（2026-12-01）:
  - 入力版: 固定 base `67d77564171f6fb956a7bb135a31ddd22ea8ff22`（検証用の checkout `osm-v/s43b-X` の clean な detached。branch の head との差は `develop` の streaming の benchmark の file だけ）と、本書の固定 copy（SHA-256 `55cf8ce5fcaee0440b1a19b956ee0216c86ce243b66fd24f44358e329f789fca`）。`27d6fb0c` からの差分の SHA-256 は `2306a2e4e2be7e79919fb392d5dbc6f558357926c8e3d64a3c3edddc8ab5ca01`。対象は revision 2 の差分だけ。2 件は互いの指摘を見ていない。
  - 目的レビュー: 行わない（目的・利用者の 2 欄を変えていない）。
  - 担当: G（アーキテクチャゲート）と V（不変条件・受け入れ条件・検証経路）。どちらも Claude Code の subagent（Anthropic、Claude Opus 5.5）。起草の担当と同じ系列なので `独立性制約あり`。
  - 結果: G は 7 件（阻害 0、要修正 3、提案 4）。V は 13 件（阻害 1、要修正 8、提案 4）。採否は主担当が決めた（全件を採用。V9 は範囲を変えて採用）。

| 指摘 | 要旨 | 採否 | 反映 |
|---|---|---|---|
| G-1（要修正） | §2.9 の「`RunAsync`・`Fill` は変えない」が D-5 と食い違う。worker の task・選んだ base の保存・Play の revision の確かめ・warning は `RunAsync` の中にある | 採用 | D-5 と §2.9・§3 に `RunAsync` の (i)（worker を始めて task を返し、最初の `await` の前に走っている操作の欄へ入れる）と (ii)（結果の欄を作る同期の関数）への分けを書いた。続きと callback が (ii) を呼び、id の守りは `RunAndStore` の (i) と (ii) の間の 1 か所。`Fill` は変えない |
| G-2（要修正） | 「購読の順に依らない」は両方の callback が例外を外へ出さない時だけ成り立つ。D-11 の保存の道は投げうる。例外で launcher の取消が呼ばれないと reload が B0 のように止まる | 採用 | D-5 と D-11: callback の本体の全体を try/catch で囲み、外へ出さない。launcher は例外を出しうる処理より先に取消を行う。AC8 の単体の (7)、AC9b の (3) |
| G-3（要修正）・V8（要修正） | `Task.Wait(TimeSpan)` は `Faulted`・`Canceled` の task で投げる | 採用 | D-5 の (b): 口の意味を「上限までに終わったか（`Faulted`・`Canceled` も真）」とし、既定の実物を投げない待ち方にした。(c): `Faulted` は例外の文の `Failed`、取消の後に `Canceled` 以外で終わればその状態のまま。AC8 の単体の (4)・(9) |
| G-4（提案） | 走っている操作の欄に始めた時の ports を持ち、callback はその ports を使う | 採用 | D-5 の (b)、§3 の足す状態 |
| G-5（提案） | 「reload で取り消した」の印を static に持たず、理由を引数で渡す | 採用 | D-5 の (a)・(c)、§3（V10 と合わせた） |
| G-6（提案） | 上限で抜けた時は `CancellationTokenSource` を破棄しない | 採用 | D-5 の終わりの処理の 1 本化、AC8 の単体の (2) |
| G-7（提案） | §3 の `ContentAcquireOutcomes.cs` の書き手、保留を前提にした doc 3 か所 | 採用 | §3 の行を「書くのは `Finish` だけ」に直し、D-5 の保留を外す一覧に doc と comment の 3 か所を足した |
| V1（阻害） | D-11 の `MarkBlocked` は `[PlayEntry] policy:` の行を出すので、AC9b の観測の条件（policy の行が無い）は成功の run でも崩れる | 採用 | AC9b の観測の条件を、tick の道だけが出す行（D-11 の文を持たない policy の行、`[ContentAcquire]` の start・deferred・refused の行）で見る形にし、D-11 の policy の行を合格の証拠に入れた。D-11 に行が出ることを書いた |
| V2（要修正） | E-C9 は `EnterPlaymode()` の後に相を読んで `WaitingForTick` を観測の条件にする。crash は B の欠陥ではない | 採用 | AC9b の手順と観測の条件、AC9b の判定 (1) と §2.6（crash は D-11 の前提の反証か O-5 の観測として owner へ） |
| V3（要修正） | 今の driver の barrier は token を見ない。抜けた理由の行が要る | 採用 | AC8: driver が token でも起きる barrier を書き、hook が抜けた理由の行を出す。AC8 の (a) と AC9 の (1) の反証は token で抜けた行がある run に限り、無ければ driver の欠陥 |
| V4（要修正） | Unity 自身の `Reloading assemblies` の行を分類に使い、期限を Unity の行から数える | 採用 | AC8: log の 4 種の行と期限（要求から Unity の行まで 300 秒、Unity の行から `domain initialized` まで 180 秒）。Unity の行の後に期限まで `domain initialized` が無ければ (a)。reload の行が無い時は購読の欠陥 (b)、E-C6b だけで無く E-C6 では出る時は (a)。AC9 も同じ |
| V5（要修正） | AC8 の (b) に「値が揃っていて (c) を満たさない」の受け皿が無い。スパイク 2 の C0 の `File.Replace` の Warning | 採用 | AC8 の (b) に足した。N4 の未確認に C0 の Warning を書き、選んだ base の記録の項は Warning の無い run でだけ見る |
| V6（要修正） | callback と unload の間に tick が来ると、⑥ の取得の結果つきの `Blocked` で閉じる。これも N1 を保つ | 採用（期待の枝を 2 つにした。外部計画レビュー P1-1 で置き換えた） | D-5 の「待ちの閉じ方」を 2 つの枝にし、AC9 の (ii) をどちらかで合格、どちらだったかを判定 C の記録に残すとした。単体に枝 2 の例を足した。外部計画レビュー P1-1 で transaction を閉じることにしたので、2 本目の枝は起きず、期待を 1 つに戻し、枝の記録も外した（下の表） |
| V7（要修正） | 依頼の処理は、reload の理由の `Canceled` を消さずに戻す | 採用 | D-5・D-6・N7・AC10、§2.9 に `ContentAcquireRequests.cs` の行、§3 に file と test の行 |
| V9（要修正） | `Proceed` の `EnterPlaymode` の要求の後、Play に入る前の reload で record が `Planned` のまま残る | 範囲を変えて採用 | 初期化で閉じる案は採らない（Play に入れなかった時の古い `Planned` の record まで reload の理由で上書きしうる）。N1 の主張からこの順を外し、§2.8 に行を足した（行き先は program §8 の後続。持ち主の候補は S5 の record の突き合わせ。S4-3c-2 は変更理由が違う）。§2.12 の未決から外した |
| V10（提案） | token がまだ取り消されていない時だけ reload の理由を使う | 採用 | D-5 の (a)、AC8 の単体の (8) |
| V11（提案） | reload の行に待った ms を出す | 採用 | D-5 の (a)、AC8 の (c) と単体の (1) |
| V12（提案） | P1 の content の file の数を残し、2 以上を観測の条件にする | 採用 | AC8・AC9 の観測の条件、§5 の P1 の行 |
| V13（提案） | N1 の `PlayEntryTransaction.cs` の行番号が古い | 採用 | N1 を今の 425 行の file の番号（`:87-89`、`:113-117`、`:179-186`）に直した。D-11 の `:139-148` と `:179-186` は今の番号。§1 の現況の表の行番号は base `f0bad7c0` の時点の物と表に書いてあるので直していない |

  - 再レビューの要否: 反映は D-5 の実装の形（`RunAsync` の分け、待つ口の意味、例外の扱い）、受け入れ条件の実機の読み（AC8・AC9・AC9b の分類と観測の条件）、依頼の戻し（D-6・AC10）、N1 の主張の範囲で、新しい公開面・asmdef・Framework の変更は無い。A2 の担当は置かず、owner の外部計画レビューで G と V の両方の観点に当たる確かめを行う（判断は owner）。
- A3（統合）: 主担当が A2 の採否を決めて本書に反映した（上の表）。続いて Draft PR の外部計画レビュー（下）を反映した。owner の凍結は未実施。
- revision 2 の外部計画レビュー（owner が PR #223 に投稿、2026-11-30T21:25Z、対象 `003b457c`。PR 本文・過去のレビュー・本書 §2/§4/§5/§6 の該当の所の静的な計画の確かめで、Unity の実行・原ログの再検証・code の全体の網羅は行っていない）: 判定は「revision 2 の方針に賛成。限定の修正の後に凍結し、Phase B の初期 gate に進む」。3 件とも主担当が採用した。

| 指摘 | 要旨 | 採否 | 反映 |
|---|---|---|---|
| P1-1 | 上限で終わらない worker でも `Canceled` を保存して走っていない状態に移り、次の操作が始まりうる。callback の後に tick が来ると、別の検証済みの base で D-3 の ③ が Play を要求しうる。code unload の取消は利用者の取消と意味が違い、reload が始まった世代から新しい取得も Play も要求する理由は無い。理由の文で制御しない | 採用 | D-5: callback の最初にその domain の受け付けを閉じる印（`_admissionClosed`）を立て、閉じた後の `Start` は `Deferred`。上限を超えた時は「診断の保存」と「排他の解放・再 admission」を分け、この domain では再び受け付けない。D-11: どの相でも transaction を閉じ（`_closedForReload`）、以後の tick・`ExitingEditMode` は何もしない。待ちは初期化だけが閉じ、AC9 の期待の枝を 1 つに戻した（A2 の V6 の 2 本目の枝を置き換えた）。`ContentAcquireOutcome` に欄 `interruption`（`CodeUnload` か空）を足し、依頼の処理（D-6・AC10）と AC9 の照合はこの欄で判定する（理由の文の const は利用者向けの文と test の照合先に残す）。AC8・AC9・AC9b・AC10 の単体に、上限の後の `Start` が `Deferred`、別の base がある待ちで reload の後に `EnterPlaymode`・`Start` を呼ばない、閉じた transaction の `OnExitingEditMode` が何もしない、依頼が `CodeUnload` で戻し利用者の取消で消す、を足した。N1 から外した「`EnterPlaymode` を要求済みの後の reload」は今回直さない（レビューも同意。§2.8 の行のまま） |
| P1-2 | B1・B1c の 13・16 ms は token で起きるよう作った copy の barrier での観測で、LAN の実の I/O が止まることは示さない。`ContentOriginCallScope` の打ち切りの後も続く thread は outer worker の完了だけでは reload の完了を保証しない。5 秒は worker を待つ口の上限で、reload 全体・`Cancel()`・同期の保存の上限ではない | 採用 | AC8b と E-C6L を新設した（S4-3b の模擬の LAN の server で content の file の送信の途中に止め、`stall-start` の後に reload を求める。release は置かない。reload の完了、`interruption`、lock、部分の install が無いこと、次の取得を見る。判定の順は AC8 と同じ）。§4 の初期 gate を E-C6・E-C6b・E-C6L の 3 件にし、組めない・重すぎる時は owner に限定の受容を求めて LAN の reload を未検証と明記、反証は後続へ送らず範囲の縮小を含めて owner へ戻す、と書いた。N4・§2.8・§2.12 の「打ち切りの後の thread は未確認」を「LAN の 1 経路を初期 gate で確かめる。hash・追い出し・rename の全ての組合せと別の PC は後続」に直した。D-5 に 5 秒の意味の区別を書き、窓の 1 行と Warning の文もこの区別を保つとした。§3・§4 の driver の行に LAN の server の起動を足した |
| P2 | 収束の規則: この 2 件の対応で A3 を凍結し、以後は実機の反証を中心に判断する。初期 gate が成立すれば revision 0 の実装を活かして B・C・D へ進む。方式の反証なら大きな A に入る前に owner に選択肢を示す。O-5・Framework の取消の粒度の全体・Unity 7 の lifecycle API は既定の後続で、Phase D の受領先と開始の条件を明記する | 採用 | §4 に「収束の規則」と「方式の反証」の段を足し、方式の反証は Phase A へ自動で戻さず owner に選択肢を示すとした（担当の推奨: Play を押した時の取得と hook をいったん縮小・延期し、取得の安全な code lifecycle を独立の前提スライスにする。PR を延々と改造しない。reflection の回避策に自動で戻らない。今の実装・スパイク・判定の結果は資産として保つ、を選択肢の 1 つとして書いた）。§2.6 と AC8・AC9 の反証の行き先を §4 の「方式の反証」に揃えた。§2.8 の O-5・取消の粒度・lifecycle API の 3 行に受領先と開始の条件を書いた |

- 再レビューの要否: A2 の再レビューは行わない。理由: owner の収束の判断（P2）があり、変更は道を閉じる小さな追加（受け付けを閉じる印 1 つ、transaction を閉じる flag 1 つ、結果の欄 1 つ、実機の case 1 件）で、単体（AC8・AC9・AC9b・AC10）と初期 gate（E-C6・E-C6b・E-C6L）が確かめる。新しい公開面・asmdef・Framework の変更は無い。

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

### スパイク 2（理想までの距離。revision 1 の凍結の前）

- 経緯: owner が 2026-12-01 に「計画は理想を持って当たる」とし、D-5（取得の全期間の reload の保留）と D-10（保留の副作用への手当て）の代わりに、理想の形にどれだけ近いかを先に測ることを選んだ（chat「スパイクを先に」）。理想は (1) 取得は reload を止めず、どこで切れても cache は壊れず lock は残らず、次の機会に取り直せる、(2) Play の入口は Unity 自身の順（Play の前に reload を済ませる）を乱さない、(3) Content Directory の登録は明示の寿命を持つ（O-5）。このスパイクは (1) と (2) の一部を見る。判定の入力ではない。製品の code は変えていない。各 round 1 回の観測。
- 判定の規則（run の前に固定）: 案 1（理想を先に: 保留を外し、reload の直前に取得を取り消す）に進むのは、G1（B1 と B1c で、reload の直前の callback の中で worker が 5 秒以内に終わり、callback の終わりと新しい domain の両方で lock が開け、installed に部分の revision が無く、残った staging が候補にならず、次の取得が `Acquired`）、G2（C0 で final が有効で、次の取得が `AlreadyInstalled`、lock が開ける）、G3（取消を入れた round で crash・hang が無い）を全て満たす時。B1 だけ満たして B1c が違えば案 2（compile の経路を外挿しない）。worker が上限で終わらない・lock が残る・installed が壊れるなら案 2（妥協を先に: revision 1 を D-5・D-10 で閉じ、撤去の条件を書く）。切り所に届かない round は未観測（撃ち直しは 1 回）。L0・B0・P0 は情報で、合否に使わない。
- 対象 commit `67d77564`（X・Y を detach。X の transport は opcheck1 の P1 の R）。run `spike2`（L0〜B0）と `spike2p`（P0・Cleanup）。driver は一時の script（`tools/s43c-spike-ideal.ps1`、commit していない）で、保留なしの ports（`ContentAcquirePorts` の hold に null）を reflection で作って `Start(ports)` を呼ぶ。切り所は、B が installer の content の 1 file 目の EOF の直前（Framework の internal の `ContentAcquisitionHooks.BeforeEndOfFileReturned`。cache の lock の下で staging を書いている途中）、C が worker の task の完了の後で main thread の続きの前。取消は `AssemblyReloadEvents.beforeAssemblyReload` で `ContentAcquireLauncher.Cancel()` を呼び、worker の task を上限 5 秒待つ。lock の読みは `control/transaction.lock` を `FileShare.None` で開けるか。原記録はこの worktree の `TestResults/scenario/s43c/spike2`・`spike2p`（ローカルだけ）。
- L0（dispose しない cache の lock を持ったまま `RequestScriptReload()`）: 同じ domain の中の読みは `held:32`。reload の後は `free`。6000.6.9f1 に `Unity.Scripting.LifecycleManagement` があり、`OnCodeInitializing`・`OnCodeDeinitializing`・`OnCodeLoaded`・`OnCodeUnloading`・`ClearCacheBetweenCodeLoads`・`AutoStaticsCleanup`・`NoAutoStaticsCleanup` の属性が public（発火の順と署名は見ていない）。
- C0（worker の完了の後、続きの前で reload）: 切り所の読み `worker-done:RanToCompletion:Acquired`・lock `free`。reload の後、installed に R が 1 つ、staging は空、lock `free`。次の取得は `AlreadyInstalled`（再検証済み）。その取得で「The acquired base could not be recorded（置換されるファイルを削除できません。）」の Warning が 1 回出た（`ContentBaseSelection.cs:115` の `File.Replace`。旧 domain の続きは走っておらず、この file を書いていない。B1・B1c の次の取得の保存は成功。原因は確かめていない）。
- B1（lock の下の staging の途中、取消あり）: 切り所の読み `content:content/044a2c5c….cf`・lock `held:32`。callback の log `cancel=True waitedMs=13 done=True inner=RanToCompletion lock=free`。reload の後、installed と staging は空、lock `free`。次の取得は `Acquired`。
- B1c（B1 と同じで、reload を実 compile で起こす）: `Reloading assemblies after finishing script compilation.`、callback `waitedMs=16 done=True lock=free`。reload の後、installed と staging は空、lock `free`。次の取得は `Acquired`。
- B0（B1 と同じ切り所、取消なし）: callback `cancel=False … inner=WaitingForActivation lock=held:32` の後、Editor の log は 19:49:56 から進まず（`domain initialized` 無し）、基盤が期限で止めた（20:14:58、`forced`・終了コード -1。body は「読む eval が期限までに通りませんでした」）。止めた後の cache: lock `free`、installed なし、staging に owner の印つき・receipt なしの 1 つ（候補にならない）。
- P0（保留なしで `RequestScriptReload()` と `EnterPlaymode()` を同じ eval）: reload が起き（`domain initialized`）、Play に入らず（`isPlaying` 偽）、crash なし。入口の record は空のまま（押下は理由なしで消えた）。
- 判定（規則のとおり）: G1・G2・G3 を満たす。案 1。
- 読み（担当の解釈）: (1) D-5 が防ぐとした「lock の handle が残る」は、reload では起きない（L0）。(2) 防ぐべきは「worker が止まらないと reload が止まる」こと（B0。Unity は旧 domain の thread の終わりを待ち、25 分進まなかった）。reload の直前の取消と、worker の全ての待ちが token で起きることが要る。(3) process の死でも lock は離れ、印の前の staging は候補にならない（B0 の後始末）。(4) reload が先に勝つ時、入口の押下は理由なしで消える（P0）。理想 (2) に足りないのは record に理由を残す所だけ。
- 確かめていない事: 切り所は copy の 1 か所だけで、token を見ない区間（`ContentDeliveryFiles.VerifyTree` の hash、`EnsureCapacityUnsafe` の追い出し、最後の `MoveDirectory`）と LAN の取得元の読みは見ていない。これらの区間の長さが、reload が待つ時間の上限を決める。lifecycle API の発火の順と、`beforeAssemblyReload` との関係。Unity 7（CoreCLR）での同じ順。

### revision 2 の Phase B（2026-12-01）

- 引き継いだ commit `cb1f87ae`（revision 2 の凍結版）。HEAD・§0 の欄（`未固定`）・凍結の記録・票の次担当 B を照合して始めた。`develop` は `4ab02489` から進んでいる（`19d345c6`）が、base は取り直していない（revision 2 の A は base を `4ab02489` のままにした。merge は Phase C の前に owner が決める）。
- 実装（§4「revision 2 の実装」の順。implementation head `daa3dbd4`）:
  1. launcher（commit `5ba646b2`）: 保留（`HoldReload`・`NoHold`・`ReloadHold`・`RunAndStore` の解放・保留の test と `HoldCounter`）を消し、保留を前提にした doc と comment を直した。走っている操作の欄を 1 つの型（`RunningOperation`。番号・id・きっかけ・snapshot・始めた時の ports・取消の source・始めた時刻・worker の task）にまとめ、worker の task は `Start` の同期の区間で入る。`RunAsync` は (i) `StartWorker` と (ii) `Complete`（`verifyPlay` の flag）に分け、終わりは `Finish` の 1 本（worker が終わっている時だけ取消の source を破棄）。id の守りは `RunAndStore` の (i) の `await` と (ii) の間の 1 か所。static constructor が `beforeAssemblyReload` を購読し、internal の `BeforeAssemblyReload()` は受け付けの印 → 取消（理由は引数で渡す）→ reload の行 → `WaitForWorker`（既定は投げない `WaitWithoutThrowing`）→ 待った ms の行 → (ii) と `Finish` の順で、全体を囲んで外へ出さない。理由の const は `ReloadCanceledReason`・`ReloadUnstoppedReason` と、受け付けを閉じた後の `ReloadAdmissionClosedReason`。結果の欄 `interruption`（`ContentAcquireInterruptions.CodeUnload` か空）。test から受け付けを開け直す internal の `ReopenAdmissionForTests()`（製品は呼ばない。下の B 適応）。依頼の処理の `CheckWait` に `interruption` が `CodeUnload` の結果を戻す枝。窓の取得の欄の 1 行を「reload は取得を取り消す（止まるのを最大 5 秒待つ。止まらなければ reload が待つ）」に替えた。単体: AC8 の (1)〜(10) を `ContentAcquireLauncherTests` に、AC10 の 3 例を `ContentAcquireRequestsTests` に足した。
  2. 初期 gate: driver の E-C6・E-C6b を AC8 の手順に直し（hooks の `BeforeEndOfFileReturned` の最初の content の file で止め、token でも抜ける barrier と hook の行、barrier を放さない、reload の印の削除、Unity の行から数える期限、reload の後の読みと次の取得）、E-C6L を足した。走らせた結果は下の「初期 gate の観測（revision 2）」。3 件とも AC8・AC8b の (c) に当たったので 3 以降へ進んだ。
  3. 入口（commit `daa3dbd4`）: `PlayEntryDecision.PressInterruptedByReload` と `PressInterruptedByReloadReason`、`PlayEntryTransaction.OnBeforeAssemblyReload` と閉じた transaction の守り（`OnTick`・`OnExitingEditMode`・`AbandonWait`・`RecoverInEmptyScene` は何もせず、`IsEntryIdle` は偽）、`PlayEntryInterceptor` の購読と `MarkBlocked` への保存（全体を囲む）。単体: AC9b の (1)(2)、閉じた transaction の例、`CloseInterruptedWait` の `CodeUnload` の例を `PlayEntryAcquisitionTransactionTests` に足した。
  4. driver の E-C7 を AC9 の revision 2 の手順に直し（barrier を放さない、offset A・B、最初の押下の証拠 `first-press.json` と再押下の `second-` の接頭辞、`domain initialized` を待ってから読む）、E-C9 を足した。log の行を待つ段（`Wait-LogPattern`）は Editor の process の終了を見て抜ける。`ScenarioDriver.Tests.ps1` の走査の列と `-DryRun` の順に E-C6L・E-C9 を足した。
  5. 発見用の E-C7・E-C9 を各 1 回走らせた（下の「E-C7・E-C9 の観測（revision 2）」）。Editor の compile は各 case の起動で通った（`daa3dbd4` の Editor で eval が通った）。
- B 適応（凍結の範囲の実装詳細。Phase A は再開しない）:
  - `ReopenAdmissionForTests()`: 受け付けの印は domain の寿命で、単体 test が `BeforeAssemblyReload()` を呼ぶと test の domain の受け付けが閉じたままになり、後の全ての test の取得が `Deferred` になる。test の TearDown だけが呼ぶ internal の口で、製品の道は変わらない。
  - driver: (a) 二重引用の文字列の中の `$(...)` に置いた eval の code は `""` が 1 つに畳まれて compile できない（gate2b の E-C6 の 2 回目が止まった原因）ので、code を変数に置いた。(b) reload を挟む case（E-C6・E-C6b・E-C6L・E-C7・E-C9）は試行ごとの cache にした（止めた試行の staging の残りを次の試行が「空の cache」として引き継がない）。(c) 空の `requests.jsonl` の読みが `$null` に展開されたので、単項の `,` で 1 つの配列として返した。
- 行数（§3 の予想との差）: `ContentAcquireLauncher.cs` 682 → 901（予想は約 730。走っている操作の型、(ii) の `verifyPlay` の枝、callback の例外の道の結果の作り、reload の行と理由の comment で増えた。責務は「1 回の操作の始め方と終わり方」のまま）、`ContentAcquireLauncherTests.cs` 617 → 774（予想は約 650。AC8 の単体を 9 件にした）、`PlayEntryTransaction.cs` 425 → 445、`PlayEntryInterceptor.cs` 336 → 357、`PlayEntryDecision.cs` 454 → 468、`PlayEntryWindow.cs` 275 → 277、`ContentAcquireRequests.cs` 246 → 254、`ContentAcquireRequestsTests.cs` 298 → 336、`PlayEntryAcquisitionTransactionTests.cs` 568 → 642、`tools/s43c-acquire-triggers.ps1` 667 → 974（予想は約 840。LAN の server の段と log の抜き出し）、`ScenarioDriver.Tests.ps1` 536 → 536。
- 初期 gate の観測（revision 2。B の session の発見用で、判定の入力にしない。原記録はこの worktree の `TestResults/scenario/s43c/<run>`、ローカルだけ。X・Y は `osm-v/s43b-X`・`s43b-Y` を各 commit に detach、X の transport は opcheck1 の P1 の R（`20261130T141128249Z-c4df4aa2…`、digest `e6a35cdf…`、content の file 253））:
  - gate2a: `-Only` の渡し方と、渡した checkout の HEAD が対象の commit と違うことで、何も書かずに拒まれた（driver の起動の誤り）。
  - gate2b（`5ba646b2`）: E-C6 の 1 回目は、別の session の Editor（`osm-s9-1`）が走っていて仮想メモリの空きが約 0.9 GB になり、eval の CLI が `Failed to create CoreCLR, HRESULT: 0x80070008` で通らず、Editor の終了を確かめられずに Y が隔離された。製品の段には届いていない（未観測）。この session が起動した Editor（PID 40756。command line が `s43b-Y` の project、作成が run の開始より後、record の PID）を Harness README の手順で CIM の `Terminate` で止め（note は run の root の `stop-note-E-C6-pid40756.json`）、`release` した。2 回目は barrier の上の開始までは通った（応答 `1|<id>|True|True|held:32|content:content/044a2c5c….cf`）が、driver の読みの eval が compile できず（上の B 適応 (a)）、期限で基盤が Editor を止めた（未観測）。
  - gate2c（`16a4da7b`）: **E-C6** は (c): 入ったの印 `content:content/044a2c5c….cf`、lock `held:32`。log の順は `#1 start`（486 行）→ `Reloading assemblies due to reload request.`（518）→ reload の行（521）→ hook の行 `left the barrier by token`（534）→ `waited 16 ms, stopped=True`（589）→ `#1 end state=Canceled … interruption=CodeUnload`（602）→ `domain initialized`（626）。reload の後: id の結果は `Canceled`・`CodeUnload`・理由は `ReloadCanceledReason`、走っていない、lock `free`、installed と staging は空。次の取得は `Acquired`（R、`e6a35cdf…`）、Warning なし、installed に R が 1 件。**E-C6b** は (c): 同じ形で、Unity の行は `Reloading assemblies after finishing script compilation.`（640）、reload の行（644）→ hook の行 token（657）→ `waited 18 ms`（712）→ end `Canceled`・`CodeUnload`（725）→ `domain initialized`（745）。reload の後の値と次の取得も E-C6 と同じ。E-C6L は driver の欠陥（上の (c)）で case が止まった。
  - gate2c の Cleanup は、`-Only` の続きの事前確認（管理する file が基盤の書いた物のままか）が、E-C6b が AssetDatabase で消した probe の `.cs` を「変わった」と見て拒んだ（基盤の `Restore` は「書く前と同じく無い」を通すが、続きの確認は通さない）。Y の予約は `unreserve` で外し、外部 root（`D:\ovr\s43c\gate2b`・`gate2c`。印の runId を確かめた）は手で消した。driver は直していない（E-C6b の後に同じ run を `-Only` で続ける時だけ当たる。全 case を 1 回で走らせる判定 C の run では Cleanup が同じ呼び出しの中で走る）。
  - gate2d（`8a79e0f2`、`-Only E-C6L,Cleanup`）: **E-C6L** は (c): 止めた file は P1 の 1 つ目の content の file（17484 bytes、`stallAfterBytes` 8742）、content の file 253。`stall-start`（bytesSent 8742）の後に reload を求め、log の順は `#1 start`（490）→ Unity の行（521）→ reload の行（524）→ `waited 19 ms`（537）→ end `Canceled`・`CodeUnload`（550）→ `domain initialized`（574）。id の結果の取得元は `samplegame-lan`（attempts は local `NotFound` → lan `Target` → local `NotFound` → lan `Canceled`）、lock `free`、installed と staging は空。規則を外した次の取得は `Acquired`（R、`e6a35cdf…`、bytes は `samplegame-lan`）。server の `stall-start` の後の event は記録した（合否に使わない）。Cleanup は `base` ok。
- E-C7・E-C9 の観測（revision 2。発見用。run `b2disc1`、`daa3dbd4`、`-Only E-C7,E-C9,Cleanup`）:
  - **E-C7** は AC9 の (3): barrier の上の開始の後に Play を押し、待ちの record（`(Manual, Joined)`）の後の送る eval の応答は `True|Acquiring`。最初の押下の区間の log は Unity の行（724）→ reload の行（727）→ hook の行 token（740）→ `waited 14 ms`（795）→ `#1 end state=Canceled … interruption=CodeUnload`（808）→ `domain initialized`（832）→ 初期化の閉じの policy の行（845）で、`Entering Playmode` と crash の行は無い。reload の後の record は `Blocked`・rule `NoVerifiedCandidate`・理由は `CloseInterruptedWait` の文、取得の欄は id・`Canceled`・reload の理由、id の結果の `interruption` は `CodeUnload`、`isPlaying` 偽、lock `free`、cache は空。再押下は自分の取得（`(PlayEntry, Started)`）が `Acquired` で終わり、record は `EnteredPlay`（R）、Title は R・`e6a35cdf…`・`ContentDirectory`・`VerifiedDigest`。Editor は終了コード 0・強制なし。
  - **E-C9** は AC9b の (3): 送る eval の応答は `requested|WaitingForTick`。offset の後、`domain initialized`（568）より前の行は Unity の行（529）、launcher の `reload: no acquisition is running`（532）、D-11 の policy の行（545、`rule=EntryFailed`、D-11 の文）だけで、tick の道だけが出す行（D-11 の文を持たない policy の行、`[ContentAcquire]` の start・deferred・refused）は無い。reload の後の record は `Blocked`・`EntryFailed`・回復なし・D-11 の文・取得の欄は空、`isPlaying` 偽、`Entering Playmode` の行は無い。
- 実行した検証: `pwsh tools/contract-audit.ps1`（errors 0）。`tools/Harness/tests/ScenarioDriver.Tests.ps1`（18、failed 0）。AC8 の (11): `git grep` で `unity/` に `LockReloadAssemblies` と `HoldReload` が無い。AC12 の一部: `unity/Assets/OneStarMaker/` に `4ab02489..daa3dbd4` の差分が無い。
- 未実行: Unity の test（起点 filter と全 EditMode。Phase B では走らせない。Phase C の判定必須）。新しい単体（AC8 の (1)〜(10)、AC9・AC9b、AC10）は compile は通ったが走らせていない。`tools/content-acquire-request.tests.ps1` と `tools/Harness/tests/Scenario.Tests.ps1` は revision 2 で変えていないので走らせていない。E-C1〜E-C5・E-C8 は走らせていない（動作確認が走らせ直す）。
- 走らせた run の外部 root は各 run の Cleanup か手で消した。X・Y は `daa3dbd4` に detach したまま clean。
- Phase B 担当・モデル・ベンダー: Claude Code の session（Anthropic）。

### 動作確認（revision 2）

- 対象 head: `daa3dbd4ce370bf4defeaf3ce1489c7c33b4e3ff`（implementation head）。引き継いだ commit `9ccf830f`。HEAD・clean・implementation head からの差分が本書だけ・PR の状態ブロックを照合して始めた。
- 実行担当・環境・コマンド:
  - 実行担当: 動作確認の担当（Claude Code の session。Phase A・B の session ではない）。この PC 1 台、Unity 6000.6.9f1。全 case を同じ担当が走らせた。
  - checkout: 登録済みの検証用 checkout（`osm-v/s43b-X`・`s43b-Y`）。両方とも既に `daa3dbd4` に detach・clean、`DeveloperVariantSettings.asset` なし、走っている Unity なしを確かめた。X に transport が無かったので P1 も走らせた。
  - コマンド: `pwsh -NoProfile -Command "& tools/s43c-acquire-triggers.ps1 -RunId opcheck2 -Commit daa3dbd4ce370bf4defeaf3ce1489c7c33b4e3ff -XRoot <s43b-X> -YRoot <s43b-Y> -Only S0,P1,E-C1,E-C2,E-C3,E-C4,E-C7,E-C8,E-C9,Cleanup"`（`Start-Process` で切り離し、1 回の呼び出しで最後まで走った）。
  - E-C5 は revision 0 の動作確認の観測のまま、E-C6・E-C6b・E-C6L は判定 C（票のとおり。走らせていない）。
- 生の観測（合否は書かない）と保存先・状態:
  - 保存先: この worktree の `TestResults/scenario/s43c/opcheck2`（ignore される。ローカルだけ。Artifact Storage の許可が無いので publish していない。evidence bundle は未生成のまま）。
  - 全 case の `base` は ok。Editor を起動した case の終了コードは全て 0・強制なし。
  - S0: Editor の識別 `6000.6.9f1|<s43b-Y>\unity`、入口の設定 `spring-full|Built`。
  - P1: log に `[SampleGameContentBatch] published …` と `origin head written …`（log の最後の書き込みは 09:28:08、端末の時刻）。head の revision `20261201T002727247Z-5e030184aaac42ec9f73e94c5b1eef46`（以下 R2）、`manifestSha256` `a5a24345…`、driver の `transportSha256` も `a5a24345ba7ffa317a5990a6458b907d33e38b372011ee0c75e15f6d2327f7d0`、content の file 253。**batch の Unity は log の終わりの後に終わらず**（thread 1、CPU 時間が増え続けた）、Harness README の停止規則で 09:45 頃に CIM の `Terminate` で止めた（PID 38160。command line が `s43b-X` の project、作成 09:25:09 は run の開始 09:24:21 の後、PID は driver の `batch-start` の PID、親はこの run の driver の pwsh。note は run の root の `stop-note-P1-pid38160.json`）。driver の `case-end` は `status=exited`・`exitCode 0`・`forced false` と書くが、これは `Terminate` が終了コード 0 を返したためで、自然終了ではない。
  - E-C1: record `EnteredPlay`・revision R2、取得の欄 `PlayEntry`・#1・`Started`・`Acquired`・R2・`a5a24345…`・`Declared`・`playRevision` R2。`isPlaying` 真。Title `R2|a5a24345…|ContentDirectory|registered-content-directory|VerifiedDigest`。log の Play の区間: `#1 start`（533）→ 待ちの policy の行 `state=Acquiring`・`(PlayEntry, Started)`（550）→ `#1 end state=Acquired`（565）→ `Entering Playmode`（585）→ `EnteredPlay` の policy の行（657）。`[ContentAcquire] … start` 1 行、`[PlayEntry] policy:` 2 行、`Entering Playmode` 1 行（revision 0 の動作確認と同じ形。計画の公開の数え方は判定に任せる）。
  - E-C2: 最後の行 `action=Reject rule=NoVerifiedCandidate … reason="No verified installed content for 'spring-full'. Content acquisition #1 (PlayEntry, Started) ended NotFound: No origin named a target for spring-full/StandaloneWindows64-Player.." recovery=[VerifyPlayBuild, SwitchToSource] | record: state=Blocked`。`isPlaying` 偽、ledger は空、後の cache は `installed`・`staging` とも空。log に `Entering Playmode` の行は無い。
  - E-C3: 送る eval の応答 `1|True`。log: `#1 start`（528）→ `#1 joined by a request with the same settings (PlayEntry).`（563）→ 待ちの行 `reason="No verified installed content yet; Play waits for content acquisition #1 (Manual, Joined). …"`（579）→ `#1 end state=Acquired`（594）→ `Entering Playmode`（614）→ `EnteredPlay`（686）。最後の record の取得の欄 `Manual`・#1・`Joined`・`Acquired`・R2。Title は R2・`a5a24345…`・`ContentDirectory`/`VerifiedDigest`。Editor の log に `Content acquisition is running` と「cache を読めない」の文は 0 件。
  - E-C4: script の前の 2 つの名前は両方なし、script exit 0、取得の結果 `operation 1`・`trigger Request`・`Acquired`・R2・`a5a24345…`、その後の 2 つの名前は両方なし。続く Play の record は `EnteredPlay`・R2 で取得の欄は空、log の Play の区間に `[ContentAcquire]` の行なし、Title は R2。
  - E-C7: barrier の上の開始の応答 `1|404a9a75…|True|True|held:32|content:content/044a2c5c….cf`、content の file 253。待ちの行 `(Manual, Joined)`・`state=Acquiring` の後、送る eval の応答 `True|Acquiring`。最初の押下の区間（offset A の後）の log: `Reloading assemblies due to reload request.`（623）→ `#1 reload: canceling …`（626）→ hook の行 `left the barrier by token`（639）→ `waited 13 ms, stopped=True`（694）→ `#1 end state=Canceled … interruption=CodeUnload`（707）→ `domain initialized`（731）→ 初期化の閉じの policy の行（744）。reload の後の record は `Blocked`・rule `NoVerifiedCandidate`・回復なし・理由 `A script reload interrupted Play's wait for content acquisition; press Play again. Content acquisition #1 (Manual, Joined) ended Canceled: …`、取得の欄は id `404a9a75…`・`Canceled`・reload の理由、id の結果は `Canceled`・`interruption` `CodeUnload`・`selectionSaved` 偽、走っていない、lock `free`、cache は `installed`・`staging` とも空、`isPlaying` 偽。最初の押下の区間に `Entering Playmode` と crash の行は無い。再押下（offset B の後）: `#1 start`（1180。新しい domain の番号）→ `(PlayEntry, Started)` の待ち（1197）→ `#1 end state=Acquired`（1212）→ `Entering Playmode`（1232）→ `EnteredPlay`・R2（1304）、`isPlaying` 真、Title は R2・`a5a24345…`・`ContentDirectory`・`VerifiedDigest`。log 全体の `Entering Playmode` は再押下の 1 行だけ。
  - E-C8: Play の前の cache は E-C1 の cache（R2 が install 済み）。record `EnteredPlay`・R2、取得の欄は全て空、`isPlaying` 真、Title は R2。log の `[ContentAcquire]` の行は Editor の起動の `domain initialized`（296）だけで、Play の区間には無い。`[PlayEntry] policy:` 1 行、`Entering Playmode` 1 行。
  - E-C9: 送る eval の応答 `requested|WaitingForTick`。offset の後、`domain initialized`（570）より前の行は Unity の行（531・532）、`[ContentAcquire] reload: no acquisition is running; admission is closed until the reload.`（534）、D-11 の policy の行（547、`rule=EntryFailed`、理由 `A script reload interrupted this Play before the Play entry decided it; press Play again.`）だけ。reload の後の record は `Blocked`・`EntryFailed`・回復なし・同じ理由・取得の欄は空、`isPlaying` 偽、cache は無い（`absent`）。log に `Entering Playmode` と crash の行は無い。
  - Cleanup: `base` ok。外部 root `D:\ovr\s43c\opcheck2` は無くなった。X・Y は `daa3dbd4` のまま clean、Y の `UserSettings` に driver の管理する file は残っていない（`OSMContentBaseSelection.json` は run の前からあった）。走っている Unity は 0。
  - 行番号は driver が保存した log の抜き出し（`play.json`・`first-press.json`・`second-play.json`・`reload-press.json` の `log.lines`）の番号。
- 検証経路の期待と違う観測と、B への差し戻し: なし（S0・E-C1・E-C2・E-C3・E-C4・E-C7・E-C8・E-C9・Cleanup で §5 の表と AC9・AC9b の読み方との差を観測していない）。P1 の batch の Unity の終了 stall は製品の段の外（publish と head の書き込みの後）で、Harness README の既知の事象として止めた。
- `未実施` の条件と理由・担当: なし。E-C5 は revision 0 の動作確認の観測（§6「動作確認」）、E-C6・E-C6b・E-C6L は判定 C の実行担当が走らせる（§4 の revision 2 の順の 6）。
- 動作確認の担当・モデル・ベンダー: Claude Code の session（Anthropic）。

## 7. Phase C

### 発見 C（revision 2、2026-12-01）

- 種別: 発見 C（GO 判定はしない。C' は起こさない）。引き継いだ commit `2d9c59c4`。HEAD・clean・implementation head（`daa3dbd4`）が HEAD の祖先で差分が本書だけ・PR #223 の状態ブロック（引き継ぐ commit、base / head）を照合して始めた。
- 使用したevidence bundle の取得案内・状態: 未生成。固定した入力は commit（base `4ab02489` / head `daa3dbd4`）の完全 diff と下の機械検査・テストの原記録で、原記録はこの worktree の `TestResults/discovery-c`（ローカルだけ。Artifact Storage の許可が無いので stage していない）。
- 読んだ範囲: §0〜§8（§5.1 を除く）、`4ab02489..daa3dbd4` の diff の name-status と stat、C# の製品の file の全体か差分（`ContentAcquireLauncher.cs` の全体、`PlayEntryTransaction.cs` の全体、`ContentAcquireRequests.cs` の全体、`ContentAcquireOutcomes.cs` の全体、`PlayEntryInterceptor.cs`・`PlayEntryDecision.cs`・`PlayEntryRecord.cs`・`PlayEntryWindow.cs` の差分）、`ContentAcquireLauncherTests.cs` の AC8 の単体と fixture、driver の barrier（`tools/s43c-acquire-triggers.ps1:113-140`）。
- 構造適合:
  - 変更の file は §3 の file と、§6 に B 適応として書いた差（D-8 の offline test を `ScenarioUnity.Tests.ps1` に置いた。`Scenario.Tests.ps1` は変えていない）と、Phase A の commit が変えた `PLAY_CONTENT_RESOLUTION_PROGRAM.md` だけ。`unity/Assets/OneStarMaker/` の差分は無い。asmdef・新しい公開 API は無い（`ContentAcquireLauncher` に足した member は internal）。namespace と置き場は §3 のとおり（Editor の asmdef の `Editor/Build/` と test の asmdef）。
  - 責務の照合: launcher は「1 回の操作の始め方と終わり方」（始まり方、`RunningOperation`、(i) `StartWorker`・(ii) `Complete`・`Finish`、reload の直前の処理）で、D-5 の分け方どおり (i) の `await` と (ii) の間の 1 か所に id の守りがある（`ContentAcquireLauncher.cs:576-583`）。受け付けの印は callback の最初（`:733`）、取消は例外を出しうる log より前（`:743-748`）、待つのは worker の task だけ（`:757`）。結果の保持は `ContentAcquireOutcomes` に分かれ、書くのは `Finish` だけ（`:699`）。transaction は順の持ち主のままで、閉じた後の入口の守りは `OnTick`・`OnExitingEditMode`・`AbandonWait`・`RecoverInEmptyScene`・`IsEntryIdle` の 5 か所（`PlayEntryTransaction.cs:111,128,188,197,427`）。待ちを閉じる判断と押下の計画は Unity 無しの `PlayEntryDecision`（`CloseInterruptedWait`・`PressInterruptedByReload`）、record は保存だけ。依頼の処理は始まり方と `interruption` の欄で分け、`reason` の文で分けない（`ContentAcquireRequests.cs:131-151`）。
  - 行数の警報: `ContentAcquireLauncher.cs` 901 行（§3 の予想 約 730）。中身は結果の型・ports・設定・key・始まり方の型と launcher 本体で、増分は §6 の説明のとおり「操作の終わり方」の内に収まり、独立に変わる理由は混ざっていないと読んだ（分割の命令にしない）。`PlayEntryRecord.cs` 521 行（§3 が 500 超を警報にした）は、増分が取得の欄・保存の 2 つの口・Console の部分で、閉じる判断を外に置いた §3 の形のまま。`PlayEntryTransaction.cs` 239 → 445 は相と順の 1 責務。どれも阻害しない。
  - Unity の偽 null: 変更の C# は破棄されうる `UnityEngine.Object` を `?.`・`??`・`is null` で判定していない（launcher の `?.` は C# の型（`RunningOperation`・`ContentAcquireOutcome`）だけ）。
- 現在の問いを阻害する findings: なし（差し戻しなし）。
- 判定 C への確認事項（阻害しない。判定 C が凍結の読みで決める）:
  1. AC8 の (7)(10) の単体は「結果の保存の口が投げても」と書くが、test（`Reload_WhenBuildingTheOutcomeThrows_StillCancels_ClosesAdmission_AndStopsRunning`）が投げさせるのは時計の口（`UtcNow`）で、結果の欄を作る途中の例外の道を通す。id の結果の保存（`ContentAcquireOutcomes.Save`）は口ではなく差し替えられず、`Finish` の try/catch（`ContentAcquireLauncher.cs:699-700`）で囲まれ、選んだ base の保存の口（`SaveSelection`）の例外は `Complete` が Warning にする（`:632-643`）。保証の中身（例外が外へ出ず、取消と受け付けの印と走っていない状態への移りが行われる）は時計の例で見ていると読んだ。
  2. E-C1 の「入口の計画の公開 1 回」: 動作確認の log の `[PlayEntry] policy:` 2 行のうち 1 行目は待ちの record（`BeginAcquiring`、`state=Acquiring`）で、`PublishPlanned` の行は 2 行目だけと読んだ。
  3. 判定 C の run は全 case を 1 回の呼び出しで走らせる（§6 の gate2c: E-C6b の後に同じ run を `-Only` で続けると、Cleanup の事前確認が probe の消えた管理する file を「変わった」と見て拒む。driver は直していない）。
- 後続スライスへ移送する findings（違反根拠なし。現スライスの範囲を広げない）:
  - F-1（低）: reload の直前の処理で結果の欄を作る途中に例外が出た時の代わりの結果は、利用者の取消で token が既に取り消されていた時も `interruption` を `CodeUnload` にする（`ContentAcquireLauncher.cs:767-771`。通常の道は AC8 の (8) どおり空）。依頼の処理はこの時だけ処理中の file を消さずに戻す（取り直しの側に倒れる）。持ち主は launcher を次に触る行（S4-3d）。
  - F-2（低）: launcher の file は結果の型・ports・key・始まり方の型を同じ file に持ち 901 行。型を別の file へ分けるかは、launcher を次に触る行（S4-3d）が構造の判断として決める。
- 実行したテストコマンドと `-Filter`、対象を選んだ理由:
  - Unity: `pwsh tools/run-tests.ps1 -Filter '<§5 の起点 filter>' -OutputRoot <この worktree の TestResults/discovery-c/filter1>`。登録済みの検証用 checkout `osm-v/s43b-Y`（`daa3dbd4` に detach・clean、走っている Unity なしを確かめた）の `tools/run-tests.ps1` を sandbox 外で `Start-Process` で起動した。理由: §0 の票と §5 の差し戻し中の起点 filter。全 EditMode と E 系列は判定 C の判定必須で、発見 C では走らせない。
  - pwsh: `tools/Harness/tests/*.Tests.ps1` の 7 本、`tools/content-acquire-request.tests.ps1`、`pwsh tools/contract-audit.ps1`、`pwsh tools/docs-audit.ps1`。
  - 機械検査: AC8 の (11)（`git grep` で `unity/` に `LockReloadAssemblies`・`HoldReload` が無い）、AC12（入口・依頼の 4 file が `ContentOriginSettings`・`ContentOrigins`・`IContentOrigin` を参照しない、`unity/Assets/OneStarMaker/` の差分なし）、AC4c（入口と依頼の処理の file に `reason` の `StartsWith`・`Contains` の比較なし）、AC15（name-status と §3 の照合。上の構造適合）。
- テスト結果:
  - 起点 filter: XML の root `Passed`、total 252、passed 252、failed 0、skipped 0、inconclusive 0（fixture: `ContentAcquireLauncherTests` 34、`ContentAcquireOutcomesTests` 5、`ContentAcquireRequestsTests` 23、`ContentBaseSelectionTests` 8、`PlayEntryAcquisitionTransactionTests` 49、`PlayEntryCandidatesTests` 18、`PlayEntryDecisionTests` 48、`PlayEntryLocalEditsTransactionTests` 16、`PlayEntryRecordTests` 25、`PlayEntryTransactionTests` 26）。step は `passed`・exit 0、Unity は自分で終わった（終了の後に走っている Unity は 0、Y は clean のまま）。revision 2 の新しい単体（AC8 の (1)〜(10)、AC9・AC9b、AC10 の `CodeUnload`）が初めて走り、全て通った。
  - pwsh: Harness 38、Scenario 25、ScenarioDriver 18、ScenarioUnity 29、UnityGate 21、UnityObservation 16、UnityTestRunner 31、content-acquire-request 5、どれも failed 0・exit 0。contract-audit は errors 0・warnings 0（checks 1〜9）。docs-audit は errors 0、warnings 2（他の HANDOFF の既存）。
  - 機械検査: 該当なし（上の 4 つとも違反なし）。
- 判定必須のうち未実行: 全 EditMode 回帰（AC14）、E-C6・E-C6b・E-C6L（判定 C の実行担当が走らせる）、判定 C の run の E 系列の全体（E-C1〜E-C5・E-C7〜E-C9 は動作確認の観測があるが、判定は判定 C の run で行う）。
- 重い検証を発見段階で限定実行した場合の理由と範囲: なし。
- 未確認事項: E 系列の原記録の offline の照合（判定 C）。
- 担当・モデル: 発見 C の担当（Claude Code の session。Phase A・B・動作確認の session ではない）。

### 判定 C

#### 実行担当の記録（2026-12-01。合否は判定しない）

- 引き継いだ commit `90f7c6e1`。HEAD・clean・implementation head（`daa3dbd4`）が HEAD の祖先で差分が本書だけ・PR #223 の状態ブロック（引き継ぐ commit、base / head）を照合して始めた。PR の timeline に凍結の後の新着は無い（最後は 2026-11-30T21:25Z の外部計画レビュー）。
- checkout: 登録済みの検証用 checkout `osm-v/s43b-X`・`s43b-Y`。両方とも既に `daa3dbd4` に detach・clean、走っている Unity なし、空きメモリ約 19 GB を確かめてから始めた。
- 原記録（この worktree だけ。Artifact Storage の許可が無いので stage も publish もしていない）:
  - `TestResults/judgment-c/full/39afc9f1-…/`（全 EditMode の `results.xml`・`unity.log`・`step.json`）と `full.stdout.txt`。
  - `TestResults/judgment-c/offline/`（pwsh の offline test の出力 8 本と `Harness.Tests.rerun.txt`、`contract-audit.txt`、`docs-audit.txt`、機械検査の原出力 `machine-checks.txt`）。
  - `TestResults/scenario/s43c/judgec2/`（E 系列の run の root。`driver.jsonl`・`base/`・`evidence/`・`managed/`。751 file）と driver の標準出力 `TestResults/judgment-c/driver-judgec2.console.txt`。`TestResults/scenario/s43c/judgec1/` は下の S0 で止まった run。
  - `TestResults/judgment-c/P1-stall-note.txt`（P1 の batch の強制終了の note）。
- 実行したコマンド（すべて sandbox 外、`Start-Process` で切り離し、10 分以内の前景の確かめを繰り返した）:
  1. 全 EditMode 回帰（AC14）と起点 filter: Y の `pwsh -NoProfile -File tools/run-tests.ps1 -OutputRoot <この worktree の TestResults/judgment-c/full>`（空 filter）。起点 filter の 10 fixture は同じ platform・graphics の条件なので別の process に分けず、この run の XML で収録を確かめた（phase-c.md の 1 プロセスへの集約）。
  2. offline: `tools/Harness/tests/*.Tests.ps1` の 7 本、`tools/content-acquire-request.tests.ps1`、`pwsh tools/contract-audit.ps1`、`pwsh tools/docs-audit.ps1`（この worktree。HEAD と implementation head は本書の他に差が無い）。
  3. 機械検査（§5）: AC8 の (11)（`git grep LockReloadAssemblies` を `unity/Assets/SampleGame/` に、`ContentAcquireLauncher.cs` に hold・LockReload の大小文字を問わない grep）、AC9b の (3)（`PlayEntryInterceptor.cs` の `beforeAssemblyReload`）、AC12（4 file の `ContentOriginSettings|ContentOrigins|IContentOrigin`、`unity/Assets/OneStarMaker/` の `git diff --stat`）、AC4c（入口と依頼の 6 file の `reason….StartsWith|Contains(`）、AC15（`git diff --name-status 4ab02489 daa3dbd4`）。どれも `daa3dbd4` に対して。
  4. E 系列: `pwsh -NoProfile -Command "& tools/s43c-acquire-triggers.ps1 -RunId judgec2 -Commit daa3dbd4ce370bf4defeaf3ce1489c7c33b4e3ff -XRoot <s43b-X> -YRoot <s43b-Y>"`（`-Only` なし、全 14 case を 1 回の呼び出しで。§7「発見 C」の確認事項 3）。
- 結果（原値。読み方と合否は判断担当）:
  - 全 EditMode: XML の root `Passed`、total 2973、passed 2913、failed 0、skipped 35、inconclusive 25（25 件とも `SampleGame.Tests.Rendering.Vfx`）。`step.json` は `status=failed`・exit 1、`failure` は `Inconclusive のテストがあります` と `Unity process が正常終了しませんでした: 2`。Unity は XML の完成（01:43:28Z）の後に自分で終わった（`process.exitCode` 2、終了 10:43:36 端末時刻、終了 stall なし、強制終了なし）。起点 filter の 10 fixture はこの XML に全て入り、計 252・failed 0（`ContentAcquireLauncherTests` 34、`ContentAcquireOutcomesTests` 5、`ContentAcquireRequestsTests` 23、`ContentBaseSelectionTests` 8、`PlayEntryAcquisitionTransactionTests` 49、`PlayEntryCandidatesTests` 18、`PlayEntryDecisionTests` 48、`PlayEntryLocalEditsTransactionTests` 16、`PlayEntryRecordTests` 25、`PlayEntryTransactionTests` 26。発見 C の起点 filter の run と同じ件数）。
  - offline: Harness は 1 回目 38 executed・1 failed（`ac-i1-d: a root changed`。test が実の store root（UserProfile の `OneStarMaker` と旧 root）の tree を前後で比べる case で、同じ account の他の session が同時に動いていた）、そのまま再実行して 38・0。本スライスの差分は `tools/Harness/` のうち `README.md`・`Scenario.psm1`・`ScenarioDriver.Tests.ps1`・`ScenarioUnity.Tests.ps1` だけで、この test と store の code には触れていない。2 つの出力とも残した。Scenario 25、ScenarioDriver 18、ScenarioUnity 29、UnityGate 21、UnityObservation 16、UnityTestRunner 31、content-acquire-request 5、どれも failed 0・exit 0。contract-audit は exit 0（違反なし）。docs-audit は errors 0、warnings 2（他の HANDOFF の既存の検査 3）。
  - 機械検査の原出力: `LockReloadAssemblies` の hit なし。launcher の hold の grep の hit は `ContentAcquireLauncher.cs:668` の文字列 1 行だけ（`"Not checked: scripts were reloaded, and checking the installed content would hold the reload. …"`）。`beforeAssemblyReload` は `PlayEntryInterceptor.cs:81` の `+=` 1 行。AC12 の参照の hit なし、`unity/Assets/OneStarMaker/` の diff は空。AC4c の hit なし。AC15 の name-status は 27 file（`machine-checks.txt`）。
  - E 系列: `judgec2` は 14 case（S0・P1・E-C1・E-C2・E-C3・E-C4・E-C5・E-C6・E-C6b・E-C6L・E-C7・E-C8・E-C9・Cleanup）とも試行 1 回で `case-end` の `base` が `ok`、driver は最後まで走った。`quarantine` の行なし。process の終了は 16 個とも `signaled`（Editor 12、batch 1、command 2、helper 1）。Cleanup の `managed-restore` は `OSMContentDelivery.json`・`OSMContentOrigin.json`・`S43cCompileProbe.cs`。P1 の head は revision `20261201T014557660Z-da8a753cef8f4e42b3b3a8738906b734`・`manifestSha256` `5a02824e…`、`publish.json` の `transportSha256` も `5a02824e…`、content の file 253（`evidence/P1/1/`）。run の後、X・Y は `daa3dbd4` のまま clean、外部 root `D:\ovr\s43c\judgec2` は無くなり、走っている Unity は 0。
- 実行中の事象（判断担当が読む所）:
  - `judgec1`: S0 の body が `Y に unity/UserSettings/OneStarMaker/DeveloperVariantSettings.asset があります。checkout の外へ退避してから新しい RunId で走らせます` で止まった（何も起動していない。S0 の restore は一致）。この file は 1 の全 EditMode の run の最中（10:30:14）に作られた物で（中身は `_activeProfileGuid` が空の既定）、run の前には無かった。driver の文のとおり scratchpad へ移し、新しい RunId `judgec2` で全 case を走らせた。Y には戻していない（run の前の状態のとおり無い）。
  - P1 の batch の終了 stall: publish と head の書き込み（01:46:29Z）と log の終了処理の行（`Cleanup mono` の後の `MemoryLeaks`）の後、Unity（PID 3096）が thread 1・CPU が 10 秒に約 10 秒増える状態で残った。Harness README の停止規則で、command line が X の project・作成時刻が run の開始の後・親がこの run の driver の pwsh であることを CIM で確かめ、11:04:43（端末時刻）に `Terminate` した。基盤の `process-exit` の行は `signaled`・`exitCode` 0・`forced` false と記録したが、基盤の外で止めたので自然終了ではない（note に時刻・PID・確かめた値）。動作確認の P1 と同じ事象で、製品の段の外。
- 判定必須のうち実行担当が走らせなかったもの: なし（判定 C の照合は判断担当の作業）。
- 担当・モデル: 判定 C の実行担当（Claude Code の session。Phase A・B・動作確認・発見 C の session ではない）。

#### 判断担当の記録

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
