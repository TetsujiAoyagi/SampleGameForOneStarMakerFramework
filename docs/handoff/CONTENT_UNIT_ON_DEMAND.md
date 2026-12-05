# まだ取っていない単位を、Play の途中の要求で取得して足す — S4-4b-2

## 0. メタデータ

このtracked文書の全Phase欄では、各成果物の取得案内を渡す既存の引渡し先・担当と状態（未生成／未保存／ローカル固定済み（未昇格）／引渡し未完了／確認済み）を、公開可能な範囲で記録する。取得に使うreference・期待packageSha256の実値、ローカルpath、内部catalog/receiptはこの文書へ転記しない。空欄を保存済み・引渡し済みと扱わない。

- type: `slice`（[program](PLAY_CONTENT_RESOLUTION_PROGRAM.md) §8 の S4-4b-2。分割の計画 `CONTENT_UNIT_DELIVERY_PLAN.md` revision 1（owner 採用 2026-12-04）の S4-4b-2 の分は本書 §1・§2 に取り込み、計画書は本書の A3 の統合案の commit で削除した（計画書の harvest 先の指定どおり。中身は git の履歴にある）。分け方の判断は §2.5）
- status: `D`（判定 C GO・最終 C' PASS（`336f2005`）。Phase D の Evidence の確認・突合・harvest は §9 に済んだ。次は進行役の本書の削除・push・merge）
- branch: `claude/content-unit-on-demand`（`develop` の `22ea0570` から切った。PR の base は `develop`）
- implementation base commit: `22ea0570`（`develop`、2026-12-04。S4-4b-1 の merge（PR #238）の後）。Phase B の開始の時（2026-12-04）`develop` は `22ea0570` から進んでいなかったので取り直していない
- implementation head commit: `336f2005`
- A3 凍結記録: owner（root）、2026-12-04、Phase A の revision 1（凍結版はこの記録を含む commit。凍結した内容は、外部計画レビュー 1 巡目・2 巡目・再確認の反映（§5.2）と照合の試行の結果の反映（§5.3）を入れた本書）。根拠: owner の会話「コメント来てるので確認して そのたいおう終わったら凍結しよ」（外部計画レビューの再確認（2026-12-04T11:41Z、対象 `f2d3511e`）の「停止の受け渡しと判定条件が揃えば照合の試行・凍結に進んでよい」の後）
- risk: `high`（Runtime の登録の契約（13 章「時点」）を単位に限って解く。並行処理（取得の合流と Play の停止）、寿命（取得から登録までの lease、途中の登録の解除の順）、要求時解決の供給元と loader を変える）
- owner: root（依頼者）
- created: 2026-12-04
- expires: 2027-01-31、または Phase D で harvest・削除した時点
- harvest to: [13 章](../../unity/Assets/Docs/Architecture/13-resource-system.md)「base と上書きの登録契約」の「時点」、「単位の索引と取得」、「単位に分けた revision の登録」、「登録した directory の供給元」、「まだ保証しないこと」、[program](PLAY_CONTENT_RESOLUTION_PROGRAM.md) §5.3 と §8 の S4-4b-2・後続の行（§2.6）と「S4-4b-2 から移送した入力」、[実測の事実](../unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md)（製品の経路で単位を Play の途中に足した実測）
- Phase A snapshot の取得案内・状態: 作らない（§5 の合成の場合 C-1〜C-26 と期待の答えは、本書の人間が読む規則として凍結した。機械向けの期待値 file と A3 凍結 script は無い。判定 C の照合 script は offline 実行で、判定 C が凍結版から書く）
- Phase B result snapshot の取得案内・状態: 未保存（動作確認の run `b-opcheck-1`（`e2fa2749`）・`b-opcheck-2`（`383b34e3`）・`b-opcheck-3`（`a280ffaf`）の record・XML・log と、B 2 巡目と C' の差し戻しの B の `-Filter` の XML・log は B の手元（run の外部 root、`TestResults/scenario/s44b2/<run id>/`、`TestResults/<invocation id>/`）にだけある。Artifact Storage へは上げていない。判定 C は自分の run で取り直す）
- evidence bundle の取得案内・状態: ローカル固定済み（未昇格）。判定 C の判断担当（3 回目）が作った（base `22ea0570` / head `139d3cfe`。全 EditMode 回帰の 2 run、Play の検証の run `c-judge-2`、照合 script と出力、固定 diff、機械検査。中身は §7「判定 C（3 回目）」）。取得案内は main checkout の git 管理外の取得案内の置き場にあり、判断担当が別 process の `fetch` で取得と閲覧を確かめた（2026-12-05）。読み手は Phase D（C と C' の突合）。C' には渡さない（`383b34e3` の判定 C は NO-GO で head が変わったので、その head の bundle は作っていない）。C' の差し戻しで head が `a280ffaf` に変わったので、この bundle は前の head の物。`a280ffaf` の分は進行役が owner の裁定（判定 C 4 回目）の後に作った（取得案内の置き場にある）。外部実装レビューの差し戻しで head が `336f2005` に変わり、**`336f2005` の bundle は判定 C 5 回目の判断担当が作った**（ローカル固定済み（未昇格）。106 file: 起点 filter の回帰 `32fe5fd4…`、Play の検証 `c-judge-5` 一式、照合 script と出力、固定 diff（`docs/handoff/` を除く base..head と `a280ffaf..336f2005`）、機械検査。中身は §7「判定 C（5 回目。判断担当）」）。判断担当が別 process の `fetch` で取得と閲覧を確かめた（2026-12-05）。読み手は Phase D。C' には渡さない
- C' blind bundle の取得案内・状態: ローカル固定済み（未昇格）。1 巡目（head `139d3cfe`）と 2 巡目（head `336f2005`、最終 C' の入力）を進行役が作った。2 巡目は判定 C 5 回目と同じ head・同じ生の証拠から作り、所見を入れていない。進行役が別 process の `fetch` で取得と閲覧を確かめた（2026-12-05）。取得案内は所見から分離して、main checkout の git 管理外の取得案内の置き場にある（`a280ffaf` の分は使っていない。§8 の進行役の記録）
- 引継ぎ票:
  - owner の裁定（2026-12-05）: 判定 C 4 回目の全 EditMode 回帰の failed 1（`SourceClosurePublishTests…`。slice の差分の外）は、この slice の失敗でないので受容する。`develop` の test の修正と取り込みは行わない（判定 C 4 回目の「判定 C の後の進め方」の (1)(2) を取り消す）。外部レビューのため branch を push する（公開点の例外: owner の明示の指示）。
  - 判定 C 5 回目（判断担当、2026-12-05）: head `336f2005` は GO（§7「判定 C（5 回目。判断担当）」）。evidence bundle は固定済み（取得案内は git 管理外の置き場）。
  - 次の Phase・役割: Phase D の進行役（本書の削除・push・PR 本文の Phase D の要約と状態ブロック・merge・後始末）。保存・引渡し確認、突合、harvest は §9 に済んでいる（harvest は下の「次の作業」の 1〜3 を行った記録が §9「決定記録と harvest」）。マージの判断は owner が済ませた（「外部レビューblockerなし phaseDやってマージして後始末して」）。
  - 次の作業:
    1. **移送:** 後続の入力を program（`docs/handoff/PLAY_CONTENT_RESOLUTION_PROGRAM.md`）へ理由つきで書く。対象: §7・§8 の「後続スライスの入力」、DR-2（公開の `AcquireAsync` が写しの後の読み直しで選んだ単位の欠けを見ても `Acquired` を返しうる。取得の契約の後続）、非決定の test 2 件（`SourceClosurePublishTests.RecordThatExceedsTheManifestLimit_IsDroppedToVersionZero_WithOneWarning`・`SceneDirectorTelemetryTests.BodyFailure_IsReplacedByExistingSpanAlertFailure` を決定的にする）、`ContentUnitCases.cs` の `sameInstance` に残る `ReferenceEquals`（S4-4b-1 の行）、§2.6 の後続（S4-4b-3〜5、S4-3b-2）の入力。
    2. **harvest:** §0 の harvest to のとおり、恒久的に残す知見だけを公開文書へ移す（[ドキュメント方針](../../.agents/skills/osm-workflow/references/docs-policy.md) を先に全文読む）。13 章（「base と上書きの登録契約」の「時点」を単位の追加に限って解いたこと、「単位の索引と取得」、「単位に分けた revision の登録」（追加の区間・待ち・巻き戻し・止めた状態・停止）、「登録した directory の供給元」（単位の session の route と準備）、「まだ保証しないこと」）、program §5.3 と §8 の S4-4b-2（完了に）・後続の行、`docs/unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md`（製品の経路で単位を Play の途中に足した実測と、測り直しの driver `tools/s44b2-content-unit-demand.ps1` の起動）。host の規約（直接の読みの content は読む時点で登録済みの単位に在ること。D-8 の (a)(b)）も 13 章に書く。凍結済みの契約を緩める読みを残さない。code の comment が本書を指していれば、harvest 先を指すように直してよい（comment だけ。製品の振る舞いを変えない）。
    3. `pwsh tools/docs-audit.ps1`（errors 0）と `pwsh tools/contract-audit.ps1` を通し、§9 の「決定記録と harvest」に何をどこへ移したかを書いて commit する。本書の削除・push・merge はしない（進行役が行う）。
  - 読む範囲: 本書の全節。harvest 先の文書は該当の節を全文。
  - 引き継ぐ commit: この票を含む commit（SHA は起動指示で渡す）。implementation head は §0 の欄の SHA で、そこから引き継ぐ commit までの差は本書だけ。harvest の commit は `docs/` と `unity/Assets/Docs/` の文書と code の comment だけを変え、製品の振る舞い・テスト・asmdef を変えない。
  - 必要な権限: repo の読み書き（自分の worktree で commit まで）。Unity は要らない。Artifact Storage・資格情報は要らない。
  - 停止規則: harvest で凍結済みの契約（§2）を変える必要が出たら書かずに止まる。製品の code の変更が要ると分かったら止まる。
  - 引き渡さないもの: なし。
  - push と PR: 進行役が行う（本書の削除・push・PR 本文の Phase D の要約・merge）。
  - 進行の条件（Phase C 一式、2026-12-05 から。進行役が書いた。各担当は従う）:
    - owner は答えられない。担当は確認を求めず、止める時は停止規則に従い、理由と一次証拠をこの HANDOFF に書いて終える。
    - 担当は他の担当（session・CLI・subagent の担当）を起こさない。次の担当は進行役が起こす。担当の出口は、記録 commit と、この票の次の担当への更新まで。
    - push と PR の状態ブロックの更新は進行役が行う。担当は push せず、PR 本文を編集しない。
    - 発見 C・判定 C・差し戻しの B の担当が Phase B と同じモデルの別 session である時は、§7（B は §6）に「独立性制約あり（owner 受容）」と記録する。
    - 判定 C は実行担当と判断担当を別の session にする。実行担当は凍結済みのコマンドだけを実行し、判断担当は実行しない。Unity の長い run は実行担当が `Start-Process` で切り離し、10 分以内の確かめを繰り返して待つ（turn を終えると session が終わるため）。終了の stall は Harness README の停止規則で扱う。
    - 取得案内（Evidence の reference と hash）は、これまでのスライスと同じ main checkout の git 管理外の置き場に置く（path はこの文書に書かない）。担当が別の worktree で動く時は同じ相対 path を使う。

### 実測の方法

- base `22ea0570` の main checkout（clean）で code と文書を読んだ。行数は `wc -l`。Unity は起動していない。
- 計画の入力は、計画書 revision 1 の §2〜§5、program の §4・§5.3・§6・§8（S4-4b-2・S4-4d の行）・§9 の G25、「S4-3b から移送した入力」の S4-4 の (1)〜(3)、「S4-3c から移送した入力」の S4-4b の項、「S4-4b-1 から移送した入力」の S4-4b-2 の (1)〜(8)。13 章「base と上書きの登録契約」「単位の索引と取得」「まだ保証しないこと」。

## 1. 目的と対象外（A0）

- 目的: 単位に分けた revision で、bootstrap の単位だけを登録して Play を始め、まだ取っていない単位の Scene と asset を既存の要求時解決（loader）で要求した時に、その単位と欠けた祖先を取得・検証・install・登録してから読み、返る実体と版、所有・由来・失敗・終了の契約を、全ての単位を起動の時に登録した場合と変えずに保つ。同じ単位への同時の要求は 1 回の取得と登録にまとめ、失敗と取消は半端な単位を登録しない。単位に分けない revision の登録・解決・上書きは今のまま変えない。
- 利用者: (a) OSM の上で game を作る host の開発者。game の code は今の要求の口（loader・`SceneDirector`）のまま、どの単位に在るかを知らずに要求する。(b) 単位に分けた content を取得して Editor の Play をする開発者・遊ぶだけの人。まだ要求していない単位を Play の前に取らなくてよい。
- 目的・利用者の改訂の記録: A0 の文言のまま（改訂なし）。
- このスライスが答える問い: 同じ単位を、既存の要求時解決から使えるか。bootstrap の単位だけを最初の load の前に登録した Editor の Play で、まだ取っていない単位の Scene と asset を loader で要求すると、その単位（と欠けた祖先）を取得・検証・install・登録してから読み、既存の所有・由来・失敗・終了の契約と、全単位を起動の時に登録した場合と同じ答えを保てるか。同じ単位への同時の要求は 1 回の取得と登録に合流し、失敗・取消・Play の停止は半端な単位を登録しないか（計画書 §4 の S4-4b-2 の行。G25 の合流・取消は単位の範囲で含める。§2.5）。
- 対象外（所有は §2.6）:
  - Play の入口（Play ボタン・`ContentAcquireLauncher`・pin の file・取得元の head）と起動の設定の key（`AbstractApplicationInitializer`）から単位の revision を使うこと、bootstrap の単位の取得を Play の入口が行うこと、要求の前に残りの単位を取る先読みの policy（S4-4b-3）。本書の Play は検証の driver が internal の口で bootstrap の単位を登録し、route を組む。
  - 単位に分けた base に上書きを重ねること（S4-4b-4。今の拒否を変えない）。
  - SampleGame の宣言を単位に分けること、SampleGame の置き場を 27 章の軸 B に合わせる作業、単位の間で id が同じで bytes の違う shader の file の描画（S4-4b-5）。
  - HTTP の取得元から単位を取ること（S4-3b-2）。
  - Play の途中に単位を外すこと（S4-4a の答え 2「外すのは終わりだけ」のまま。作らない）。
  - Player。Domain Reload 有効の Play と Play の中の script の compile（reload の窓は S4-4d。§2.8 の評価）。
- 現況（base `22ea0570`。R は `unity/Assets/OneStarMaker/Scripts/Runtime` の略。Runtime は全て 1 つの asmdef `OneStarMaker.Runtime`）:

| 事実 | 場所 | 本書に効く点 |
|---|---|---|
| 単位の session は `RegisterVerifiedUnits(VerifiedRevisionUnits)` で、選んだ単位とその祖先の組を 1 回の口で登録する。層は作った後に足せない（「時点」の構造上の強制） | `R/BuildContent/ContentDirectorySession.cs`（548 行。:170-196）、`R/BuildContent/ContentDirectoryLayers.cs`（410 行。:106-125・:127-150） | Play の途中に足す口が無い。足す口を単位の session にだけ作る |
| 単位の session の解決は、索引の `FindUnitOf` で key の単位を決め、登録していなければ `UnregisteredUnit`（単位の名前）を返し、content 入口は `EntryMissing`（理由に単位の名前）で拒む。1 つの key の全ての表現は 1 つの単位にあり、root の key は単位の間で重ならない | `ContentDirectoryLayers.cs`（`Resolve` :257-272）、`ContentDirectorySession.cs`（:94-109） | 「未登録なら失敗」を「取得して登録してから読む」に変えても、答える entry は変わらない（S4-4b-1 の D-13） |
| 登録の後の検査（root の件数と identity、root の entry の集合と索引の一覧、宣言の名前、単位の間の root の entry の native の id）は、全ての単位を native に登録した後に全ての組で行い、落ちれば逆順に巻き戻す。`VerifyInsideLease` は祖先を欠いた組を拒む（`R/BuildContent/Distribution/InstalledRevisionUnits.cs` :88-95） | `ContentDirectoryLayers.cs`（`RegisterLayer` :218-234、`RegisterNativeUnits` :182-216） | 途中の追加の検査は足した単位だけについて行い、巻き戻せるのは未公開で何も載っていない単位だけにする（D-5・D-6）。足す分の検証の口が要る（D-4） |
| gate は process に 1 件の登録だけを許し、層ごとに OS の read lease を取る。登録の後に層を足す member は無い | `R/BuildContent/ContentRevisionGate.cs`（303 行。`Reserve` :89-137） | 足した単位の lease を同じ登録に加える口が要る（D-3） |
| 取得（`ContentUnitAcquisition.AcquireAsync`）は、1 回の呼び出しの間だけ組の単位を自分の追い出しから守り、終わりから登録までは登録の予約の中の再検証で検出するだけである。`Finish` は写しの保存の予約が選んでいない単位を追い出しても cache の状態を読み直さない | `R/BuildContent/Distribution/ContentUnitAcquisition.cs`（248 行。:124-200）、program「S4-4b-1 から移送した入力」の (3)・(8) | 取得の最後に read lease を取り、登録の予約へ渡す（D-4）。写しの後に読み直す（D-4） |
| 要求時解決の route は `VerifiedRevision` が null の session（単位の session）に作らず、理由「単位の session は要求時解決に未配線」を返す | `R/ContentResolution/Directory/RegisteredDirectoryRoute.cs`（158 行。:104-113） | 単位の session に route を作る（D-8） |
| 供給元は session の層の解決から候補を作り、`IsLoadedBy` で候補が今読む directory の層の物かを照合する。loader は照合と content 入口の呼び出しの間に `await` を置かない | `R/ContentResolution/Directory/RegisteredDirectoryProvider.cs`（190 行）、`R/ContentResolution/ContentRequestLoader.cs`（189 行。:47-71・:161-172） | 取得と登録は採用の後・照合の前に `await` で済ませる（D-8）。照合から load までの同期の区間は変えない |
| 起動は検証済みの pair・上書き・directory の path の 3 つから session を作り、`InstallContentDirectory` と `WireContentResolution` を呼ぶ。単位の session を作る分岐は無い | `R/Bootstrap/AbstractApplicationInitializer.cs`（1494 行。:840-930、:1234-1300） | 起動の key からの単位の登録は S4-4b-3（§2.5）。本書は変えない |
| `AssetManagement` は session を 1 つだけ install する。content の読み口は logical key と表現で引く | `R/AssetManagement/AssetManagement.ContentDirectory.cs`（178 行） | 足した単位は同じ session の層になるので、install と読み口は変えない |
| 取得元の破棄の待ちは呼んだ thread の同期の待ちで、main thread から取得を呼ぶと塞がりうる。Framework の調停は同時の取得を合流しない | 13 章「まだ保証しないこと」、program「S4-3b から移送した入力」の S4-4 の (1)〜(3) | 要求の時点の取得は thread pool で走らせ、合流は単位の供給の中に置く（D-7） |
| S4-4a: load の後に登録した B の後勝ち、途中の解除が B の後に載せた物を壊す。S4-4c: reload は登録を全て消す（1 層・Scene なし）。S4-4b-0: 状態を持つ共通の物を祖先の単位だけに置き key で引く形（D1）は、単位を load の後に足しても 1 つに保たれた（製品の口を通さない native の登録） | program §5.3 の 3 つの実測の項 | 途中の追加は足すだけで外さない（D-1・D-6）。製品の口で単位を load の後に足すのは本書の Play の検証が初めて通す |
| S4-4b-1 の合成 fixture: 単位の木 `common` → `boot` → `group` → `u1`、`boot` → `u2`。`ProbeState`（`common`）と `GroupData`（`group`）は key で引く状態を持つ物 | `unity/Assets/OneStarMaker/Tests/Editor/ContentUnits/`（`ContentUnitFixture.cs` 254 行 ほか）、`tools/s44b1-content-units.ps1` | Play の検証は同じ fixture を使い、bootstrap を `{common, boot}` にする（§5） |

- 制約（本書へ転記した常時契約と program の不変条件）:
  - 依存は Game → Framework。asmdef の参照を足さない（§3。全て `OneStarMaker.Runtime` の中と、既存の test の asmdef の中）。
  - Editor の API を Runtime の asmdef に入れない。Unity 側の C# で `record` を使わない。新規・編集する `.cs` は先頭に `#nullable enable`。破棄されうる `UnityEngine.Object` は `== null` / `!= null` で判定する。
  - テストで `Task.Delay` / `Thread.Sleep` を使わない（取得の待ちは test の取得元が持つ signal で進める）。
  - path は `tools/path-budget.json` に従う。
  - 1 つの `UpdateSystem` の例外で他の `Tick` を止めない（本書は Update に登録しない。取得の worker は thread pool と UniTask で動かす）。
  - program §6 の I1（provider は要求の identity・kind・表現を変えない）、I2（検証を通るまで bytes を Unity に使わせない）、I4（所有を不明瞭にしない）、I6（Play の準備で全論理 Scene の download を必須にしない）、I7（OSM の契約に SampleGame の名前を入れない）、I8（AssetManagement 単独・BuildSystem 単独は resolver なしで動く）。
  - 13 章「base と上書きの登録契約」の順序・同じ id の物・id による影と、単位に分けない session の個数・時点は変えない。
- 未決事項（A0 の時点）: 計画書 §5.3 の 5 つ（進め方、上書きとの順、S4-4d の評価、cache の競り、S4-4b の行の入力）と、program の S4-4b-2 の行の入力・「S4-4b-1 から移送した入力」の (1)〜(8)。本書 §2.2 で決め、所有を §2.6 に書いた。
- UC ごとの利用者の入力:

| UC | 利用者が選ぶ・入れるもの | 機械が決めるもの（誰がいつ） | 目的からの正当化 |
|---|---|---|---|
| U1 Play の途中に、まだ取っていない単位の content を要求する（利用者 (a) の code、(b) の操作） | 今の要求（logical key・kind・表現）。実行時の操作。新しい入力は無い | key の単位（索引の `FindUnitOf`。自動）、欠けた祖先、取得・検証・install・登録の順（親 → 子）、同じ単位の要求の合流、record の由来（単位の identity・manifest の digest・索引の digest）（全て実行時の自動導出） | 目的の「どの単位に在るかを知らずに要求する」。単位の選び方を利用者に渡さない |
| U2 bootstrap の単位だけで Play を始める（利用者 (b)。本書では検証の driver が代わる） | 索引の digest と bootstrap の単位（S4-4b-1 の取得と同じ入力）。実行時の操作 | 祖先を足すこと、登録の順、検証（自動） | 目的の「bootstrap の単位だけを登録して Play を始め」。製品の入口からの供給は S4-4b-3 |
| U3 要求の時点の取得元を渡す（host の起動の配線。本書では検証の driver が代わる） | 取得元の列と disk の予算（bootstrap の取得に渡す物と同じ。実行時の配線） | 取得元の列の進み方・pin（単位の identity と索引の manifest の digest）・保護（今の取得の規則。自動） | 目的の「取得・検証・install」。新しい種類の値を求めない |

自己点検: 目的が求める利用者の入力は今の要求だけで、単位・祖先・順・合流・由来は機械が決める。U2・U3 の値は S4-4b-1 の取得が既に受ける物と同じ種類で、本書は新しい種類の入力を足さない。目的の「全ての単位を起動の時に登録した場合と変えずに」は、Play の検証の対照の round（§5 の R2）と offline の比較で確かめる。対照は検証の側に置き、製品の mode にしない（計画書 §4）。

## 2. 意思決定と受け入れ境界

### 2.1 用語

- **単位・単位の木・索引・単位の identity:** S4-4b-1 の語のまま（13 章「単位の索引と取得」）。
- **bootstrap の組:** 起動の時（最初の load の前）に登録する単位の組。索引の bootstrap の単位に限らず、呼び手が選んだ単位とその祖先（`WithAncestors`）。
- **追加:** 最初の load の後に、同じ session に単位の層を足すこと。
- **単位の供給（supply）:** 1 つの単位の session に属し、要求された単位の欠けた組を取得・検証・install して追加する部品（D-7）。
- **準備（preparation）:** loader が採用した候補を読む前に、供給元に読める状態を整えさせる段（D-8）。

### 2.2 設計の決定（担当が決めた物。理由つき）

- **D-1 13 章の「時点」の禁止を、同じ検証済みの索引の単位の追加に限って解く。** 単位の session（`VerifiedUnits` を持つ session）にだけ、internal の追加の口（`ContentDirectorySession` と `ContentDirectoryLayers` に 1 対 1 で置く。名前は B が決める）と、供給を付ける `AttachUnitSupply`（D-7）を置く。追加の口が受けるのは、session を登録した時と同じ索引の digest で、まだ登録していない単位の組と、その組を lease の中で検証した結果（D-4）と取得の lease だけで、登録済みの単位を渡すと無視せず `InvalidConfiguration` で拒む（供給が渡す組は欠けた分だけなので、正しい呼び手は当たらない）。session の検証済みの組（`VerifiedUnits`）は追加のたびに「登録済み ∪ 足した単位」の値へ差し替える（今は constructor で固定の値。A2 ゲートの 1）。base・上書き・directory の path の session は追加の口を持たない（呼ぶと `InvalidConfiguration`）。層を外す口は作らない。理由: S4-4a の答え 2（途中で足せるが、外すのは終わりだけ）と S4-4b-0 の D1（祖先の単位だけが状態を持つ物を持ち、子は key で引く）の範囲で、単位の root の key は重ならず（S4-4b-1 の索引の検査）、足した単位は既に登録した単位の root の entry を隠さない（D-6 の native の id の検査）。base と上書きの順（O-B・R）に触れる追加は作らない（上書きは単位の session に重ねない。§2.6 の S4-4b-4）。
- **D-2 追加の順と組は索引が決める。** 要求された単位 X に対し、供給は `index.WithAncestors({X})` から登録済みの単位を除いた組を、登録の順（親 → 子、同じ深さは名前の ordinal 順）で追加する。子を祖先より先に足さない（祖先を欠いた組を作らない）。理由: 子は祖先の物を key で引きうる（S4-4b-1 の D-7）。答えは登録した単位の集合と順に依らない（S4-4b-1 の D-13）ので、bootstrap の組と追加の順の違いで要求の意味は変わらない。
- **D-3 gate の登録を、同じ 1 件のまま層で広げ、取り消せるようにする。** `ContentRevisionGate` の登録に、単位の登録かどうかの印を `Reserve` の時に持たせる（単位の列の登録の口が渡す。A2 ゲートの 9）。internal の `Extend(layers)` は、登録が現役で単位の登録である時だけ、足す単位の層の OS の read lease を取り、同じ登録（process に 1 件）に加え、延長の handle を返す。削除中の revision・path、既に在る層と path か revision が同じ層は、lease を取る前に拒む（今の `Reserve` と同じ判定）。登録の現役の確認と層の追加は gate の lock の中で行い、登録の返却と原子的に排他する（返却の後の `Extend` は拒み、lease を漏らさない。A2 ゲートの 7）。延長の handle は、`Commit` で本体の lease の集合に併合されて終わりの返却で一緒に返るか、`Dispose`（commit の前）で自分の層を登録から外して自分の lease を返す（A2 ゲートの 2、代替の (b)）。`Dispose` を呼べるのは、延長の全ての層の native の登録が無い（一度も登録していないか、解除に成功した）時だけで、区間の中の巻き戻しの解除が失敗した時は `Commit` する（D-6 の (iv)。外部計画レビュー 1 巡目の 1）。登録の返却は、全ての層（bootstrap の組と追加した単位）を解除した後に 1 回で行う（今の規則）。理由: 登録の基数（process に 1 件）と、層の削除の許可を登録の間ずっと拒む規則を変えずに、足した単位を Play の終わりまで守り、native の登録の前の失敗で台帳と lease を残さない（残すと同じ単位の取り直しが永久に拒まれ、`TryAcquireDelete` も拒まれ続ける）。
- **D-4 取得から登録まで lease を切らさない。検証は取得の lease の中で worker が行う。写しの後に cache を読み直す。** `ContentUnitAcquisition` に、検証済みの索引を受け取って索引を取得元から読み直さない internal の取得の口を足す（Play の中の取得は単位の file だけを開く。A2 ゲートの 8、代替の (d)）。この口は組の最後の読み直しの後に、組の各単位の read lease（`ContentRevisionGate.AcquireRead`）を取って結果に持たせる。供給（worker の thread）は、その lease の中で、足す単位を索引の digest と単位の manifest の digest で検証する。検証は internal の新しい版 `InstalledRevisionUnits.VerifyAppendInsideLease(index, cacheRoot, registered, appended)` で行い、祖先の欠けを「登録済み ∪ 足す単位」に対して見て、content の hash は足す単位だけ取る（今の `VerifyInsideLease` は祖先を欠いた組を拒むので、足す分だけの組には使えない。A2 ゲートの 1）。検証の hash を main thread に置かない（Play の途中のフレームを止めない）。read lease は削除の許可を拒む（今の方式）ので、「lease の中の検証 → gate の `Extend`」は今の「予約の中の再検証」と同じ強さである。main thread の追加の区間（D-5）で `Extend` が足す単位の登録の lease を取った後に、取得の lease を返す。取得の lease の持ち主は、組ごとの **受け渡しの物** 1 つが状態で決める（外部計画レビュー 2 巡目の 1、再確認の Major）。状態は 3 つで、移り変わりは受け渡しの物の lock の中の比較と交換で行う。(a) **worker の所有**（取得・lease の中の検証・保留点）: 停止を見たら worker が自分の thread で取得の lease を返し、組を停止の失敗で終える。(b) **main thread へ渡した・区間の前**（main thread の継続を待つ間と、追加の待ち（D-5）の間）: 停止の経路（main thread の同期の処理）が受け渡しの物を「放棄」に替えて、その場で取得の lease を返し、待ち手を停止の失敗で終える。main thread の PlayerLoop が再開しなくても lease は返る。後で古い継続が走っても、受け渡しの物が「放棄」なので何もしない。継続は自分の session と供給だけを持ち、「今の session」を探さないので、次の Play の新しい session には作用しない。(c) **区間の所有**（main thread の同期の区間）: 停止の経路も main thread なので区間と重ならない。区間は最後まで走り（成功なら公開、失敗なら D-6 の巻き戻し）、終わりに取得の lease を返す。その後の停止は今の終わりの解除で扱う。(a) から (b) への移り変わりは、供給が止まっていないことを同じ lock の中で確かめて行い、止まっていれば (a) の終わり方をする（worker が渡そうとした時に既に止まっていた場合）。cache 全体を通信の間 lock する形は採らない。あわせて、`Finish` は索引の写しを保存した後に cache の状態を必ず読み直してその値を返す（program の「S4-4b-1 から移送した入力」の (8)）。public の `AcquireAsync` の型と意味は変えない。理由: S4-4b-1 の (3) の見込みの形で、今の lease と transaction の順を変えずにつなげる。
- **D-5 追加は main thread の 1 つの同期の区間で行い、同じ session の native の load と重ねない。** 追加の区間は、(1) 受付と供給の停止の確認、(2) gate の `Extend`、(3) 親 → 子の順に 1 単位ずつ native の登録とその単位の検査（D-6）、(4) 層の列と単位の辞書の copy-on-write の差し替えと session の検証済みの組（`VerifiedUnits`）の差し替え（登録済み ∪ 足した単位）、(5) 延長の `Commit` と取得の lease の返却、を `await` を挟まずに行う（代替の (a)）。区間の前に session は **追加の待ち** に入る: 新しい native の load・instantiate を待たせ（待ちは session の `BeginOperation` の前に置く）、発行中の native の処理（今の `_pendingOperations`）が 0 になってから区間に入る。待ちに入った時点から新しい load を止める（writer 優先。load が絶えない Scene で追加が始まらない飢えを作らない）。待たされた load は、区間の後に session の受付をもう一度確かめ（`EnsureAccepting`）、解決をやり直してから native へ渡す（A2 ゲートの 3・12）。待ちは session の中だけに置く。待たされた load は、区間が終わるか、受け渡しの物が放棄されるか、session が止まる（停止の 4 経路と、明示 close の始めの停止の通知 `BeginStop`。D-11）と待ちから戻り、受付を確かめ直す。止まっていれば受付の拒否で終わり、native へ渡らない（停止・取消で待ちは必ず終わる）。AssetManagement の content 入口は今、load の gate を持ったまま session の load を呼ぶので、待たされた load は gate を持ったまま待つ。明示 close は gate を取る前に停止を通知する（D-11）ので、その load は待ちから戻って gate を返し、close は gate を取れる（外部計画レビュー再確認の close の順序）。content の Scene の load は activation の保留を受けない（今の `AssetManagement` の拒否）ので、発行中の処理は必ず終わる。理由: 「load の途中の登録」（program の S4-4b の行の入力）は未測定で、重ねると Unity が id で引く物の版が load の途中で変わりうる（S4-4a の後勝ち）。測ってから許すのではなく、重ねない形で閉じる。外す条件は、重なりを測って害が無いと分かった時。待つ時間は要求の待ちに数え、短くする最適化は後続の入力にする（§2.6）。
- **D-6 追加の失敗は、区間を all-or-nothing にし、巻き戻せる物は巻き戻し、巻き戻せない層は lease ごと終わりまで持つ。** 1 つの区間（1 つの組）の追加は、全ての単位が検査を通った時だけ公開し、どれかが落ちればその区間で足した全ての単位を逆順に巻き戻す（外部計画レビュー 1 巡目の 2）。(i) `Extend` の前の失敗（取得の失敗・取消、lease の中の検証の失敗、停止）: 何も登録せず、要求を失敗で返す。(ii) `Extend` の後・ある単位の native の登録の成功（層の `Registered` が真になる）の前の失敗（native の登録の例外）と、(iii) 層の `Registered` が真になった後の全ての失敗（root の件数・`GetRoots` の例外・root の identity、root の entry の集合と索引の一覧、宣言の名前、既に登録した全ての単位と同じ区間で足した単位の root の entry との native の id の重なり。今の `RegisterLayer`・`RegisterNativeUnits` の検査を、足した単位だけについて 1 単位ずつ。登録済みの id は集合で持ち 2 重の繰り返しにしない）: 同じ区間の中で、この区間で `Registered` が真になった単位を逆順に解除する（A2 ゲートの 6、代替の (f)）。全て解除できたら延長を `Dispose` で取り消し、取得の lease を返す。区間は同期で、追加の待ち（D-5）で発行中の native の処理は 0 で、層はまだ公開していない（解決はこの区間で足した単位を指さない）ので、その単位から載った物も、その単位の id で載った物も無い。S4-4a の「途中の解除が足した後に載せた物を壊す」には当たらない。(i)〜(iii) の後は、登録済みの単位と session はそのまま使え、次の要求は取り直しから始める（失敗を覚えて拒み続けない）。(iv) (ii)(iii) の巻き戻しの解除が失敗した: 逆順の解除をその層で止め（それより前に足した層＝親を先に解除しない）、解除に成功した層は 2 回呼ばない（今の `TryUnregisterAll` と同じ規則）。延長は取り消さず `Commit` して session の登録の lease の集合へ移し、取得の lease はその後に返す（未解除の層の lease を、native の登録が残る間ずっと持つ。返すと native が生きたまま削除の許可が通る。今の `TryUnregisterAll`・`CloseNowForPlayStop` が解除の成功まで予約を返さないのと同じ理由。外部計画レビュー 1 巡目の 1）。session は **止めた状態**（専用の flag。今の `_accepting` とは別で、token 0 の自動の close を起こさない。A2 ゲートの 4）になり、以後の load を受け付けない（`IsAccepting` を偽、供給元は `Unavailable`、content 入口は受付の拒否、照合は偽）。供給も停止の 4 経路と同じく止め、待ちの列の組を始めない（外部計画レビュー 2 巡目の 4）。解決に使う公開の状態（層の列と単位の辞書）には未解除の層を入れず、後始末の台帳（解除の順と済みの印を持つ層の列）には入れる。2 つを混ぜない。未解除の層は終わりの解除（明示 close・Play 停止）が台帳の逆順に解除し直す。process に 1 つの巻き戻しの保留（`DeferRollback`）は区間の中の巻き戻しの失敗には使わないが、終わりの解除（Play 停止を含む）の再試行も失敗した時は、今の契約のまま保留に引き渡す（gate の登録はその時も返さない）。理由: id で他の単位の物を隠しうる単位を読ませ続けない（fail-closed）が、巻き戻せる時は session を止めずに回復させる（目的の「失敗は半端な単位を登録しない」と、目的レビューの「再要求でやり直せる」）。巻き戻せない時は、native の寿命と lease・台帳の寿命を一致させる。
- **D-7 単位の供給は 1 つの部品で、取得を thread pool で走らせ、同じ単位の要求を 1 回にまとめる。作るのは起動の配線、止めるのは session。** `ContentUnitSupply`（internal、`R/BuildContent/ContentUnitSupply.cs`）は、単位の session、取得の入力（取得元の列、cache の store、disk の予算）を持つ。索引は session の検証済みの組から読む。
  - **所有と寿命（A2 ゲートの 5）:** 供給は起動の配線（本書では検証の driver、S4-4b-3 では起動）が作り、session の internal の `AttachUnitSupply(supply)` で session に 1 回だけ付ける（単位の session 以外、2 回目、受付を止めた session は `InvalidConfiguration`）。作る時に、store の cache root と索引の digest が session の `VerifiedUnits` の値と等しいことを確かめ、違えば `InvalidConfiguration`（R1・R2 の 2 つの cache root の取り違えで別の root の単位を足さない）。session は停止の 4 経路（`StopAndDrainAsync`・`CloseAsync`・`BeginSynchronousShutdown`・`CompletePlayStop`）の最初で供給を止める。供給を付けない単位の session は今の S4-4b-1 のまま（追加しない）。
  - **口:** `EnsureRegisteredAsync(unitName, CancellationToken waitToken)` は、その単位が登録済みなら即座に終わり、そうでなければ欠けた組の追加が終わるまで待つ。完了は main thread で返す（D-8 の準備の後の照合と content 入口を main thread で走らせる。代替の (e)・N6 の案）。
  - **合流:** 取得と追加は session ごとに 1 本の worker が 1 組ずつ直列に行う。走っている組に要求の単位が含まれれば、その組の終わりを待つ（合流）。含まれなければ待ちの列に入る。次の組は、待ちの列の要求のうち、欠けた組（その単位とまだ登録していない祖先）が他の待ちの要求の欠けた組を真に含まない物（同着は早い物）の欠けた組で作り、その組に含まれる単位だけを求める他の待ち手もその組に入る（祖先だけを求める要求は、先に並んだ子孫の要求より先に、祖先だけの組で走る。健全な祖先が壊れた子の組に繰り返し巻き込まれない。外部計画レビュー 2 巡目の 2。独立した要求の単位を 1 つの組にまとめない。組は all-or-nothing（D-6）なので、まとめると 1 つの壊れた単位が関係の無い要求まで失敗させる。外部計画レビュー 1 巡目の 2）。同じ単位を 2 回取得・登録しない（N3）。並列の取得は作らない（速さは後続の入力。§2.6）。
  - **取消:** 待ち手の token の取消は、その待ち手の待ちだけを止め（`OperationCanceledException`）、組の取得は止めない。待ち手が 0 になっても、走っている組は完了まで走らせる（取り消した要求はすぐ出し直されることが多く、組を止めて取り直すより単純で、取消で半端な install を公開しないのは今の installer の規則）。組の取得を止めるのは供給の停止（D-11）だけである。
  - **thread:** 取得と lease の中の検証は thread pool で、供給が持つ token で走らせる（program「S4-3b から移送した入力」の S4-4 の (1)）。installer と guard には同じ token を渡す（同 (2)。今の調停の形のまま）。追加の区間（D-5）は main thread。
  - **失敗の伝え方:** 組は all-or-nothing（D-6）なので、組が成功すればその組の全ての待ち手が成功し、失敗すれば全ての待ち手が組の失敗（取得の結果の状態と理由、または追加の失敗の例外）を受ける。祖先の単位だけを待つ待ち手も、組が巻き戻されれば失敗する（未登録に戻った単位の待ち手を成功にしない）。同じ単位を後で独立に要求すれば、新しい組として取り直す。祖先と子孫が同じ組に入って失敗を共有するのは、走っている組に後から合流した待ち手だけで、これはこの単純な方式（組ごとの all-or-nothing と直列の worker）の制約として受け入れる（外部計画レビュー再確認）。組の前から登録済みの単位を待つ待ち手は、組に入らず即座に成功する。供給の停止で終わった待ち手は、停止を理由にした失敗を受ける（D-8 で `CandidatePreparationFailed`、内の例外に停止の理由。待ち手自身の token の取消だけが `OperationCanceledException`。A2 ゲートの 11 の (b)）。
  - **検証用の保留点:** 取得と lease の中の検証の後、受け渡しの物を (a) から (b) へ移す前に、internal の保留点を 1 つ置く。test だけが signal を設定し、製品の配線は設定しない（設定しなければ待たない。製品の振る舞いは変わらない）。保留点は test の signal だけで抜け、供給の停止の token では抜けない（外部計画レビュー 2 巡目の 1。停止の後に放した worker が受け渡しへ進み、そこで停止を見る経路を通すため）。実 Play の停止の case（§5 の R3）が使う。
  - **組の記録（internal の観測）:** 組ごとに、番号、単位の名前、受け渡しの物の最後の状態（成功・失敗・停止・放棄）、区間に入った回数、区間の中の native の登録の呼び出しの回数を持つ。判定の材料にする（§5）。
  - **保護:** 取得の request の保護の key に、組の単位と登録済みの全ての単位を入れる（登録済みの単位は gate の lease で消せないので、追い出しの候補から外して予算の判定を正しくする）。予算が足りなければ取得の失敗（今の `BudgetUnsatisfied`）で、要求は失敗する。
  - 理由: 合流（G25）と停止を 1 か所に置き、resolver と loader は「準備を待つ」だけにする。供給は resolver を参照しない（I8）。Scene も host も知らない。
- **D-8 単位の session を要求時解決に配線する。準備は loader が採用の後・照合の前に待つ。** `RegisteredDirectoryRoute.TryCreate` は、単位の session（供給を付けた物も付けない物も）に route を作る。供給元は 1 つの `RegisteredUnitsProvider`（internal、`R/ContentResolution/Directory/`、id `registered-content-units`、由来 `ContentDirectory`、受け入れ根拠 `VerifiedDigest`、load の経路 `ContentDirectory`）。
  - **候補:** 索引の `FindUnitOf` が答える key に、その単位が登録済みでもまだでも、候補を返す（`FindAsync` は取得しない。副作用を持たない）。表現は単位の中の今の規則（要求の表現が無ければ `Full`）で、未登録の単位は索引の root の一覧で決める（登録の後の root の entry の集合が索引と等しいことは D-6 の (iii) が確かめる）。identity は (contentSet、単位の identity、target、索引の単位の manifest の digest)。事実は索引の Unity の版と root schema と、新しい事実の key `osm.compat.unitRevisionIndexSha256`（索引の digest）。互換の基準は contentSet・target が索引の値、engine と root schema が Distribution の定数、revision は固定しない（単位ごとに identity が違う。1 つの session の候補は全て 1 つの索引の digest の単位なので、要求をまたぐ revision の一貫は構成で保たれる）。要求の expected identity は単位の identity と単位の manifest の digest で書く（revision の値で書くと今の規則のとおり不一致。代替の弱点 8）。
  - **準備:** ContentResolution に internal の interface `IContentCandidatePreparation`（`PrepareAsync(candidate, IAssetManagement, CancellationToken)`）を足し、`RegisteredUnitsProvider` が実装する（供給の `EnsureRegisteredAsync` を呼ぶ）。loader は解決の `await` の後、経路の確認の後に、候補の供給元が準備を持てば `await` し（完了は main thread）、その後に今の照合（同期）と content 入口の呼び出しをする。照合と content 入口の間に `await` を置かない規則は変えない。準備の失敗は `ContentResolutionException`（新しい値 `ContentLoadRejection.CandidatePreparationFailed`、内の例外に失敗の理由）で、待ち手自身の token の取消は `OperationCanceledException` のまま通す。供給を付けない単位の session の route では、未登録の単位の候補の準備は失敗（理由「供給が無い」）。準備を持たない供給元の候補では `await` を足さない（今の経路の非退行）。
  - **照合:** `IsLoadedBy` は、session がその AssetManagement に install され受け付けていて、候補の供給元・由来・根拠・経路が一致し、今の層の解決が候補の単位の登録済みの層を指し、identity がその層の検証済みの値と等しい時だけ真。
  - **AssetManagement と session の受付の再確認:** 照合の後、AssetManagement の content 入口は今の load の gate の待ちの後に受付を確かめ（今の `EnsureAccepting`）、session の load は追加の待ち（D-5）の後に受付と解決をやり直す。照合から native の load までの間に層が足されても、層は増えるだけで、key の単位は索引で決まるので、解決の答えは変わらない（N1）。session が止まれば（D-6 の (iv)）native へ渡らない。
  - **直接の経路は取得しない。直接の読みが要る content は、読む時点で登録済みであればよい（外部計画レビュー 1 巡目の 4）:** 準備を通るのは loader（と loader を使う `SceneDirector`）の要求だけである。content 入口を直接呼ぶ利用は、未登録の単位の key に今の `EntryMissing`（理由に単位の名前）を返し、取得しない（代替の N9）。そのため、直接の読みの content は、読む時点で登録済みの単位に在る必要がある。(a) 起動の時に直接読む物（UICommon・SceneResourceMap）は bootstrap の組に在る必要がある。(b) `SceneBase` の付随 asset は、その Scene の node か祖先の node が宣言した物だけを読み（`SceneBase.cs:176-198`）、単位の木は SceneGraph の木から作り（S4-4b-1 の D-1）、asset の持ち主は 27 章の軸 B の置き場（宣言した node の folder）から決まるので、その Scene の単位か祖先の単位に在る。Scene を loader で準備した時点でその単位と祖先は登録済みなので、付随 asset を起動の前に取る必要は無い。軸 B に反して付随 asset を兄弟の node の folder に置いた時は、兄弟の単位に入り、読む時点で未登録なら `EntryMissing` になる（host の置き場の規約の違反として 13 章に書く）。本書は host の規約として (a)(b) を 13 章に書き、起動の時の検査は作らない。
  - **route の値:** `Provider`（base の層の供給元）は単位の route では null にし、`UnitsProvider` を足す。今の呼び手（起動の log、test）は単位の session に route を作らないので、意味は変わらない。
  - 理由: 採用した候補だけを準備する（probe の副作用で取得しない。snapshot が先頭にある配線や、loader を通さず resolver を呼ぶ利用で、採られない候補の単位を取らない。代替は `FindAsync` の中で待つ形を出したが、副作用のある probe になるので採らない）。resolver の採否と互換の判定は今の規則のまま（`ContentDirectory` + `VerifiedDigest` の組は今の固定表にある）。record は今の形のままで、候補の identity と事実が単位と索引の digest を言う。
- **D-9 由来の範囲は今のまま。** record が言うのは採用した root の entry の単位の層までで、その Scene から見える依存（祖先の単位の写し・共有の file）の版は言わない（13 章「まだ保証しないこと」の record の項）。
- **D-10 所有と解放は今のまま。単位の層は Play の終わりまで保持し、全ての層を逆順に解除する。** 足した単位から載せた Scene と asset の所有・解放は AssetManagement の今の content 入口と owner の規則で、新しい解放の口を足さない。層の解除は session の解除の 3 経路（明示 close・Play 停止・登録の巻き戻し）の `TryUnregisterAll` だけで行い（例外は D-6 の、追加の区間の中の未公開の単位の巻き戻し）、順は登録の逆（最後に足した単位が先）。層の列は登録の順に伸び、祖先は常に子より先に足すので、逆順は常に子 → 親になる。gate の登録はその後に返す。理由: S4-4a の答え 2、S4-4c の答え A（今の巻き戻しの再試行の方式を変える証拠は無い）。
- **D-11 停止の後に追加しない。停止は取得を待たない。明示 close は gate を取る前に停止を通知する。** session の停止の 4 経路（`StopAndDrainAsync`・`CloseAsync`・`BeginSynchronousShutdown`・`CompletePlayStop`）と、新しい internal の `BeginStop`（`IContentDirectoryBackend` に足す。受付を止め、供給を止め、追加の待ちの load を起こす。何度呼んでもよい）は、最初に供給を止め（供給の token を取消し、以後の組を始めない）、受け渡しの物が (b) なら放棄して取得の lease を返す（D-4）。`AssetManagement.CloseContentDirectoryAsync` は、content の load の gate を取る **前に** `BeginStop` を呼ぶ（今は gate の後に `StopAndDrainAsync` を呼ぶので、追加の待ちの load が gate を持ったまま待ち、close が gate を待つ形になりうる）。その後は今のまま、gate を取り、`StopAndDrainAsync` で発行中の native の処理の終わりを待ち（今の native の load の終わりの待ちは止めない）、供給の worker の終わりを待ち、Scene を unload して層を解除する。明示 close が待つのは、発行中の native の処理の終わり、待たされた load が受付の拒否で終わること、供給の worker の終わり（取消の後）である。Play 停止と同期の終了（待てない経路）は worker を待たず、(a) の worker は取消を見て自分の thread で lease を返し、(b) は停止の経路がその場で返す。追加の区間（D-5）は区間の最初に受付と供給の停止を見て、止まっていれば `Extend` も native の登録もしない。gate の `Extend` は登録の返却と lock の中で排他する（D-3）。理由: 停止と追加の競りを main thread の順と受け渡しの物の状態と gate の lock で閉じ、停止を通信で塞がず、close を待ちの load で塞がない。
- **D-12 cache の競り。** 登録済みの単位は gate の lease で、取得中の組は取得の保護と取得の lease（D-4）で守る。それ以外（別の revision、選んでいない単位）は今の追い出しの規則のまま。同じ cache root を使う別の process との競りは保証しない（13 章「まだ保証しないこと」のまま）。
- **D-13 公開の面の追加は 2 つ。** `ContentLoadRejection.CandidatePreparationFailed`（public の enum の値）と `ContentCompatibilityFactKeys.UnitRevisionIndexSha256`（public の定数 `osm.compat.unitRevisionIndexSha256`。`osm.compat.` の下の未知の key は判定に使わないので、今の互換の判定は変わらない）。他は全て internal。理由: loader の失敗の理由を呼び手が区別でき、record から索引の digest を読めることが目的の「由来」に要る。`IContentProvider` に member は足さない（準備は internal の別の interface）。
- **D-14 program の行の入力の始末。** (a) `IContentProvider.Id` / `SourceKind` の getter の契約: resolver は 1 回の解決で複数回読むので、供給元の寿命の間は一定であることを `IContentProvider` の文書に書く（`RegisteredUnitsProvider` は一定）。(b) 要求をまたぐ pin と revision の一貫: 1 つの session の候補は 1 つの索引の digest の単位だけ（D-8）。(c) 片方の directory の file が disk から消えた時の読み先: 測らない。製品の操作による削除は登録の lease が拒み、製品の外の削除は保証しない（S4-3c-2 の cache の修理の入力へ移す）。(d) load の途中の登録: 重ねない（D-5）。(e) 「S4-3b から移送した入力」の S4-4 の (1)〜(3): D-7 で閉じる（(3) の合流は単位の供給の中だけ。Editor の host の取得の操作の合流は変えない）。(f) 「S4-3c から移送した入力」の S4-4b の項（要求の時点の先読み）: 先読みの policy と入口は S4-4b-3（§2.6）。本書の供給の口（`EnsureRegisteredAsync`）は要求の無い単位にも呼べるので、先読みはその上に置ける。(g) 「S4-4b-1 から移送した入力」: (1)(2)(3)(8) は本書、(4) は S4-4b-4、(5) は S4-4b-3（取得の合流は本書の供給の範囲、進捗の集計は S4-4b-3）、(6) と shader の描画は S4-4b-5、(7) は S4-3b-2。

### 2.3 このスライスの問いと、進める最低条件

問いは §1 のとおり。進める最低条件は、次の不変条件と成立条件の全てが、§2.4 の受け入れ条件で示されること。

#### 不変条件（起きてはいけないこと）

- **N1 要求の答えが、登録の経緯で変わらない。** 同じ索引の同じ key・kind・表現の要求に返る entry（単位と root の entry）と値は、bootstrap の組と追加の順・時点に依らず、全ての単位を起動の時に登録した場合と同じである。key で引く状態を持つ物（S4-4b-0 の D1 の形。祖先の単位だけが持ち、どの Scene も直接参照しない物）は、どの経路からも同じ 1 つの実体である。足す前に載せて保持している物は、追加の後も壊れない（`== null` にならず、値が変わらない）。
  - 保証の範囲: root でない写し（祖先の単位の持ち主の asset を子が直接参照した写し、持ち主の無い asset、script をまとめた file）の実体の同一性は保証せず、値の同等までとする（S4-4b-1 の D-14 の (ii) と同じ。代替の弱点 7）。祖先の root の asset を子が直接参照した時、子を足した後に祖先の root の key から載せた物が子の写しの新しい実体になりうる（S4-4b-0 の A2 の後勝ち。全単位を起動の時に登録した場合も子の写しが後に登録される）。この時も値は同じで、状態を持つ物をこの形に置くことは S4-4b-1 の (c)（保証しない）のまま。本書の Play の検証はこの形を測らない（fixture の `ProbeState`・`GroupData` は D1 の形）。build で拒む規則にするかは後続の入力（§2.6）。
  - 崩しうる経路: (i) 追加した単位の root の entry の native の id が、登録済みの単位の root の entry と重なる（後勝ちで隠す。S4-4a）。(ii) 表現の fallback が単位をまたぐ。(iii) 供給元が登録済みの単位だけから候補を作り、未登録の単位の key を `NotFound` にして次の供給元へ進む。(iv) 追加の native の登録が load の途中に入る。(v) 追加の失敗の後始末が、公開した単位を Play の途中に解除する。(vi) 追加の待ちに入った load が、待ちの後に解決をやり直さず、待つ前の答えで native へ渡る。
  - 塞ぐ手段: (i) D-6 の (iii)、(ii) 索引の規則（1 つの key の全ての表現は 1 つの単位）と `FindUnitOf`、(iii) D-8 の候補、(iv) D-5、(v) D-6（巻き戻すのは未公開の単位だけ）・D-10、(vi) D-5。
  - 探索した境界: `ContentDirectoryLayers.Resolve`・`RegisterLayer`・`RegisterNativeUnits`、`ContentDirectorySession` の `ResolveForLoad`・`Load*Async`・`BeginOperation`、`AssetManagement.ContentDirectory` の content 入口、`RegisteredDirectoryProvider`、`ContentRequestLoader`、`RegisteredDirectoryRoute`、`BuildUnitPlanner`（祖先の asset の直接参照を許す規則）。未確認: root でない写しの native の id の衝突が、製品の口の追加の後に既載の物へ及ぶか（S4-4b-0 は製品の口を通さずに測った。本書の Play の検証が `TexCommon` の値と既載の Scene の値で見る）。
- **N2 半端な単位・検証していない単位を登録しない。** 祖先が未登録の単位、索引の digest と単位の manifest の digest の検証を lease の中で通っていない単位、取消・失敗した取得の半端な install を、native に登録しない。
  - 崩しうる経路: (i) 供給が組の順を守らず子を先に足す。(ii) 取得の終わりから登録までの間に別の操作が単位を消し、別の bytes が同じ場所に入る。(iii) 取得の結果の cache の状態の読み違い（program の (8)）を、組が揃った根拠にする。(iv) 取消で止めた取得の staging を登録する。
  - 塞ぐ手段: (i) D-2 と `VerifyAppendInsideLease` の祖先の検査、(ii) D-4（取得の lease から登録の lease への受け渡し）、(iii) D-4（写しの後の読み直し。登録の根拠は lease の中の検証だけ）、(iv) 今の installer の規則。
  - 探索した境界: `ContentUnitAcquisition`、`InstalledRevisionUnits`、`ContentCacheStore`（`MakeRoom`・`TryAcquireDelete` の呼び手）、`ContentRevisionGate`。未確認: 同じ cache root を使う別の process（D-12。保証しない）。
- **N3 供給を通る要求の間で、同じ単位を 2 回取得・登録しない。** 同時・重なった要求が同じ単位を求めても、その単位の取得（取得元の file を開くこと）と native の登録は 1 回である（Editor の host の取得の操作との合流は変えない。A2 ゲートの 15）。
  - 崩しうる経路: (i) 要求ごとに取得を始める。(ii) 走っている組に含まれない要求が、同じ単位を含む次の組を作り、前の組の追加の前に取得を始める。(iii) 待ち手の取消で組を止め、残りの待ち手が取り直す。(iv) 失敗した組の取り直しが、前の組で登録済みになった祖先を組に入れる。
  - 塞ぐ手段: D-7 の合流（1 本の worker、組の和、組の後に未登録の単位だけで次の組を作る）と取消の範囲。
- **N4 公開した単位を Play の途中に解除しない。解除は終わりに逆順で、lease はその後に返す。** 例外は、追加の区間の中の、まだ公開していない単位の巻き戻し（D-6 の (ii)(iii)）だけである。
  - 崩しうる経路: (i) D-6 の (iv) の止めた状態が token 0 の自動の close を起こし、Play の途中に全ての層を解除する（A2 ゲートの 4）。(ii) 追加の巻き戻しが、前の区間で公開した単位まで解除する。(iii) 解除の順が登録の順の逆でない。
  - 塞ぐ手段: D-6（止めた状態は専用の flag で、自動の close を起こさない。巻き戻すのは同じ区間で足した単位だけ）、D-10（終わりの解除は `TryUnregisterAll` だけ、層の列の逆順）。
- **N5 停止の後に追加しない。停止を取得で塞がない。lease を漏らさない。** 停止の経路（`StopAndDrainAsync`・明示 close・Play 停止・同期の終了）が始まった後に native の登録をしない。取得の途中の Play 停止は、取得の終わりを待たずに進み、取得の lease と延長の lease は誰かが必ず返す（Play の後に全ての単位の削除の lease が取れる）。
  - 崩しうる経路: (i) worker が停止の後に main thread へ戻って登録する。(ii) worker の thread で `Extend` を呼び、停止の返却と競って lease が漏れる（A2 ゲートの 7）。(iii) Play 停止の後に main thread へ戻れず、取得の lease が返らない。(iv) Play 停止が worker の終わりを同期で待つ。
  - 塞ぐ手段: D-11、D-5（`Extend` は main thread の区間の中）、D-3（返却と `Extend` の排他）、D-4（lease の持ち主の受け渡し）。
- **N6 単位に分けない経路と、上書きの拒否を変えない。** base・base と上書き・directory の path の session の登録・解決・record・route・起動の log の値と振る舞い、単位の session に上書きを渡した時の拒否は今と同じである。
  - 崩しうる経路: (i) 追加の口が単位でない session からも呼べる。(ii) gate の `Extend` が単位でない登録にも効く。(iii) loader の準備の段が、準備を持たない供給元の候補の経路を変える。(iv) route の `Provider` の意味の変更が今の呼び手に及ぶ。
  - 塞ぐ手段: D-1（口は単位の session だけ）、D-3（単位の登録の印）、D-8。
- **N7 由来を偽らない。** 成功した record の候補の identity と索引の digest の事実は、実際に読んだ単位の層の検証済みの値で、`SourceBindingVerified` は真である。
  - 崩しうる経路: (i) 未登録の単位の候補を照合が真にする。(ii) 準備の失敗を握って読む。(iii) 照合の後・native の load の前に session が止まり（D-6 の (iv)）、止めた単位の id で載る（A2 ゲートの 3 の順序 A）。
  - 塞ぐ手段: D-8（照合は今の層の解決と層の検証済みの値で比べる）、AssetManagement と session の受付の再確認（D-5・D-8）。

#### 成立条件（起きなければならないこと）

- **P1 bootstrap の組だけで始めて、未取得の単位を要求で足して読める。** bootstrap の組を登録して Scene を載せた後に、loader でまだ取っていない単位（とその欠けた祖先）の Scene と asset を要求すると、その組を取得・検証・install・追加してから読み、値が正しい。
- **P2 足した後も、状態を持つ物は 1 つで、答えは対照と同じ。** D1 の形の状態を持つ物は、bootstrap の単位の Scene からも足した単位の Scene からも同じ 1 つの実体で、各要求の答え（単位・root の entry・値）は全単位を起動の時に登録した対照の round と同じ。
- **P3 同時の要求は 1 回にまとまる。** 同じ単位を求める 2 つ以上の要求を、その単位の取得の途中に出すと、取得と追加は 1 回で、全ての要求が成功する。待ち手の 1 つの取消は他の待ち手の成功を妨げない。
- **P4 失敗と停止は理由つきで、後に回復できる。** 取得の失敗・追加の失敗（巻き戻せた物）は要求の失敗（`CandidatePreparationFailed` と理由）で、層を足さず、原因を直した後の同じ要求は成功する。取得の途中の Play 停止は追加をせず、層を逆順に解除し、半端な install を残さない。
- **P5 終わりに残らない。** Play の終わりに native の一覧は 0 件、gate の登録・保留は無く、足した単位を含む全ての単位の削除の lease が取れる。EnterPlayMode の後から ExitPlayMode の完了までの Unity の log の Error・Exception は 0 件。

### 2.4 受け入れ条件

offline（Unity の content build なし。fake の native・fake の取得元・一時の cache root）:

- **AC-1（N1・P2、offline）:** fake の native と索引で、全単位を起動の時に登録した session と、bootstrap の組 `{common, boot}` で始めて要求の順を変えて単位を足した session（順 2 通り以上）で、索引の全ての root の key・kind・表現（索引に無い表現の要求を含む）の解決の答え（単位、root の entry）が等しい。合格例: `u1` の key を `u2` の追加の前と後で引いて同じ entry。不合格例: 追加の前に `u1` の key が別の単位の entry を返す。
- **AC-2（N1・N4・P4、offline、失敗経路）:** 追加する単位の root の entry の native の id が登録済みの単位の root の entry と重なる fake では、追加は D-6 の (iii) で、同じ区間の中でその単位と同じ区間で先に足した単位が逆順に解除され、延長が取り消され（gate の登録の層は追加の前と同じ）、要求は `CandidatePreparationFailed` で失敗し、session は受け付けたまま（登録済みの単位の key は読める）。fake を直した後の同じ要求は成功する。前の区間で公開した単位の解除の呼び出しは 0 回。
- **AC-3（N2・P4、offline、失敗経路）:** (i) 祖先が未登録の単位だけを `VerifyAppendInsideLease` に渡すと検証の失敗で、`Extend` と native の登録は 0 回。(ii) 取得の後・追加の前に別の操作（test の `Evict` か掃除の呼び出し）で単位を消そうとすると、取得の lease で拒まれる（`TryAcquireDelete` が偽）。(iii) lease の中の検証に落ちる組（receipt の digest を索引と違う値にした fake）は `Extend` と native の登録が 0 回で要求が失敗し、fake を直した後の同じ要求は成功する。(iv) native の登録が例外を投げる fake（D-6 の (ii)）では延長が取り消され、次の同じ要求の `Extend` は拒まれず、成功する。(v) 全単位が cache に在り索引の写しだけが無い状態で一部の組を取り、写しの予約が選んでいない単位を追い出すと、結果の cache の状態が `Partial`（program の (8)）。
- **AC-4（N3・P3、offline）:** signal で止める fake の取得元で、同じ単位を求める要求を 3 つ（asset 1 つと、同じ単位の Scene 2 つ）出してから取得を進めると、その単位の content の file の open は file ごとに 1 回、索引の open は 0 回（検証済みの索引を渡す）、組は 1 つ、native の登録は 1 回、3 つとも成功する。走っている組に含まれない単位を求める要求は次の組になり、次の組に前の組で登録済みの単位は入らない。待ちの列に独立した 2 つの要求（`u2` と、`group`・`u1`）があると、別々の組になり、片方の組の失敗はもう片方の待ち手を失敗させない。待ち手の 1 つの token を取り消すと、その待ち手だけが `OperationCanceledException` で、他の待ち手は成功する。走っている組 `{group, u1}` に後から合流した `group` だけの待ち手は、`u1` の追加が失敗すれば失敗し（組の巻き戻しで `group` は未登録）、その後に `group` を独立に要求すると成功する。取得を止めた間に待ちの列へ `u1` の要求、`group` の要求の順で並べると、次の組は `{group}` で先に走って成功し、その後の `{u1}` の組が失敗しても `group` の待ち手は成功している（組の選び方）。
- **AC-5（N4・N5、offline、失敗経路）:** (i) bootstrap の組の後に 2 回追加した session の close で、native の解除の順は登録の逆（最後に足した単位が先）で、gate の登録の返却はその後に 1 回。(ii) 組 `{group, u1}` で `u1` の検査が落ち、`u1` の巻き戻しの解除も失敗する fake では: `group` の解除は呼ばれない（親を先に解除しない）、session は受け付けず（供給元は `Unavailable`、照合は偽）、`group`・`u1` の `TryAcquireDelete` は拒まれる、最後の token を離しても自動の解除は起きない。終わりの解除（明示 close と Play 停止の両方の経路）で `u1`・`group`・bootstrap の組の順に解除され、解除に成功した層は 2 回呼ばれず、全て解除した後にだけ gate の登録が返り、`TryAcquireDelete` が通る。(iii) (ii) の終わりの解除の再試行も `u1` で失敗する fake では、gate の登録は返らず（`TryAcquireDelete` は拒まれたまま）、今の巻き戻しの保留に引き渡され、次の登録の前の再試行で解除できた後に返る。
- **AC-6（N5・P4、offline、失敗経路）:** native の登録の呼び出しは fake の native で直接数える（最後の一覧だけで読まない。一時的に登録して巻き戻した実装を通さない）。(i) 受け渡しの物が (a) の間（取得を signal で止めた間）に Play 停止（`BeginSynchronousShutdown` と `CompletePlayStop` の経路）を呼ぶと、停止は取得の終わりを待たずに返り、取得を進めた後も `Extend` と native の登録の呼び出しは 0 回で、取得の lease は worker の thread で返り、待ち手は `CandidatePreparationFailed`（内の例外に停止の理由）を受ける。(ii) 受け渡しの物を (b) へ移した後（main thread の継続を進めない fake の scheduler）に Play 停止を呼ぶと、停止の呼び出しの中で取得の lease が返る（`TryAcquireDelete` が通る）。その後に新しい session を登録してから古い継続を進めても、`Extend` と native の登録の呼び出しは 0 回で、新しい session の層は変わらない。(iii) 追加の待ちの間（発行中の native の処理が残る間）に停止すると、待たされた load は受付の拒否で終わって native へ渡らず、区間は走らない。(iv) 追加の待ちの load が AssetManagement の load の gate を持っている間に `CloseContentDirectoryAsync` を呼ぶと、close は `BeginStop` で待ちの load を終わらせて gate を取り、完了する（死鎖しない）。完了の時に worker は終わっていて、close の後の native の登録の呼び出しは 0 回。(v) 登録を返した後の `Extend` は拒まれ、lease を取らない。(vi) cache に半端な staging が公開されない（今の installer の検査を使う）。
- **AC-7（P4、offline、失敗経路）:** 単位 `u2` の公開物が無い取得元で `u2` の Scene を要求すると、loader は `ContentResolutionException`（`CandidatePreparationFailed`、内の例外に取得の状態と理由）を投げ、層は足されない。取得元に `u2` を戻した後の同じ要求は成功する。
- **AC-8（N6、offline）:** base・base と上書き・directory の path の session で、追加の口と `AttachUnitSupply` が `InvalidConfiguration`、gate の `Extend` が単位でない登録を拒む。今の `RegisteredDirectoryProvider`・`ContentRequestLoader`・`RegisteredDirectoryRoute` の test は変えずに通る。単位の session に上書きを渡す拒否の test も変えずに通る。供給の cache root か索引の digest が session と違うと `AttachUnitSupply` の前（供給を作る時）に `InvalidConfiguration`。
- **AC-9（N7、offline、失敗経路）:** (i) 未登録の単位の候補を `IsLoadedBy` に渡すと偽。(ii) 照合の後・native の load の前に D-6 の (iv) を別の要求で起こすと、待っていた load は native へ渡らず受付の拒否で失敗する。(iii) 成功した record の候補の identity は (contentSet、単位の identity、target、索引の単位の manifest の digest) で、事実 `osm.compat.unitRevisionIndexSha256` が session の索引の digest と等しい。(iv) content 入口を直接呼んだ未登録の単位の key は `EntryMissing`（理由に単位の名前）で、取得しない。
- **AC-10（N1、offline）:** 追加の待ちに入った後に来た native の load は、発行中の native の処理が 0 になって追加の区間が終わるまで native へ渡らず、区間の後に解決をやり直して渡る。追加の待ちに入った後に load が続けて来ても、追加は発行中の処理の終わりの後に始まる（飢えない）。fake の native の呼び出しの順の記録で見る。

Play の検証（Editor の Play、`[Explicit]` の case、§5）:

- **AC-P1（P1・P2・N1、Scene の要求で欠けた祖先を足す）:** round R1（bootstrap の組 `{common, boot}` だけを cache root A に取得して登録）で、`Boot` の Scene を載せた後に、loader で `SceneU1`（単位 `u1`、祖先 `group` が未登録）を要求すると、`group`・`u1` が 1 つの組として取得・追加されて読め、Scene の probe の値と texture（`TexCommon`）の値が fixture の固定値と等しい。続けて `GroupData` と `TexU1` を key で要求すると追加なしに読める。`ProbeState` は `Boot` と `SceneU1` から同じ 1 つの実体で、書いた状態を読める。`GroupData` も `SceneU1` の probe と key の要求で同じ実体。追加の後も、先に載せた `Boot` の Scene の probe の値と `ProbeState` の実体は変わらない。
- **AC-P2（P1・P3・N3、asset の要求が取得を始め、Scene の要求が合流する）:** R1 で、`u2` が未登録で cache root A に無いことを確かめた後、最初に `TexU2` を key で要求する（asset の要求が取得を始める）。test の取得元の包みが `u2` の最初の content の file の open で止まったことを確かめ、その間に `SceneU2` の要求を 2 つ出し、3 つの要求がどれも終わっておらず `u2` が未登録であることを確かめてから、包みを放す。`u2` は 1 つの組として取得・追加され（組の記録で 1 回）、`u2` の各 content の file の open は 1 回、3 つとも成功する。`TexU2` の record の所有者は要求に渡した owner で、候補の identity は `u2` の単位の値。
- **AC-P3（P2・対照）:** round R2（全単位を cache root B に取得し、起動の時に全て登録）で同じ要求の列を出し、各要求の答え（単位の名前、root の entry の key と表現、Scene と asset の値、`ProbeState`・`GroupData` の同一性）が R1 と等しい。R2 は追加 0 回。
- **AC-P4（P5・N4）:** R1・R2 とも、登録中の native の一覧の件数が登録した単位の数と等しく（一覧の観測の陽性の対照）、`AssetManagement.CloseContentDirectoryAsync` の後・ExitPlayMode の前の native の一覧は 0 件、解除の順は登録の逆（R1 は `u2`・`u1`・`group`・`boot`・`common`）、EnterPlayMode の後から ExitPlayMode の完了までの Unity の log の Error・Exception は 0 件で、同じ窓の始めと終わりに test が出した印の log の行の捕捉は 1 件ずつ（log の捕捉の陽性の対照）。登録中は cache root A の `u2` の `TryAcquireDelete` が拒まれ、Play の後は全ての単位で通る。
- **AC-P5（N2・I6）:** R1 の登録の直前の cache root A の installed の単位は `{common, boot}` だけで、R1 の終わりには `{common, boot, group, u1, u2}`。R1 の取得の照会と open は、Play の前（Acquire の case）は `common`・`boot` の単位と索引だけ、Play の中は要求した組の単位の照会と file だけで、Play の中の索引の open は 0 回。
- **AC-P6（N5・P4・P5、実 Play の停止）:** round R3（cache root C に bootstrap の組だけを取得。R1・R2 と同じく source を遮断した状態）で、Play に入り bootstrap の組を登録し、`TexU2` を要求する。供給の検証用の保留点で止まったことを確かめ、その間に `u2` の `TryAcquireDelete` が拒まれる（取得の lease の陽性の対照）ことを記録し、明示 close をせずに ExitPlayMode する。Play を出た後に保留点を放し（保留点は停止では抜けないので、worker はここで初めて受け渡しへ進む）、worker の終わり（受け渡しの物の最後の状態が「停止」、区間に入った回数 0、区間の中の native の登録の呼び出し 0。組の記録から）を確かめてから: native の一覧は 0 件、gate の登録・保留は無い、`u2` の `TryAcquireDelete` が通る、`TexU2` の要求は `CandidatePreparationFailed`（内の例外に停止の理由）で終わっている。続けて **同じ process・同じ test の中で** もう一度 Play に入り、bootstrap の組を登録して `SceneU2` を要求すると成功し（process の static な gate・保留の台帳・古い継続が次の Play を妨げない）、close の後の native の一覧は 0 件。2 回の Play の窓とも Unity の log の Error・Exception は 0 件で、始めと終わりの印の log の行の捕捉は 1 件ずつ。通常の close の成功を停止の経路の成功と見なさない（外部計画レビュー 1 巡目の 3、再確認の補足）。

### 2.5 スライス分割の判断（A1 の終わり）

- **契機:** (a) 独立した変更理由の混在: program の S4-4b-2 の行と「S4-4b-1 から移送した入力」は、Runtime の途中の登録と要求時解決（本書の問い）のほかに、Editor の Play の入口と起動の設定（Play ボタン・launcher・pin・head・起動の key）、単位に分けた base への上書き（上書きの計画の入力が単位に散る）、SampleGame の宣言と置き場の修正と描画、HTTP の取得元を含む。それぞれ別の部品で別の理由で変わる。(b) 高リスクの初回実機スライスで独立して失敗しうる未知が複数ある: 途中の追加が製品の口で成り立つか、Play の入口で単位の revision を見つけられるか、上書きと単位の順、SampleGame の境界が軸 B に合うか。
- **判断: 分割する。** 本書は Runtime の縦断（bootstrap の組で始め、要求で単位を足す。合流・失敗・停止を含む）だけを持ち、次の行へ移す（program §8 を同じ変更で直す。提供する機能・保証・優先順位は変えず、S4-4b の元の問いの中の割り当ての移し替え）:
  - **S4-4b-3** Play の入口と起動の key で単位の revision を使う: Play ボタン・launcher・pin の file・取得元の head から索引の digest を見つけること、bootstrap の組を Play の入口が取ること、起動の key と `AbstractApplicationInitializer` が単位の session を作り本書の route と供給を配線すること、要求の時点の先読みの policy と入口、取得の進捗の集計。開始の条件: 本書の Phase D の後。
  - **S4-4b-4** 単位に分けた base に上書きを重ねる: 上書きの記録の照合、影の範囲、上書きの計画の入力（`sourceFiles`・`sourceClosure`）を単位から集めること、上書きのある Play で上書きに要る base の単位を起動の時に揃えること（計画書 §5.3 の推奨と撤去の条件）。開始の条件: 本書の Phase D の後（S4-4b-3 と独立）。
  - **S4-4b-5** SampleGame の単位の宣言と描画: SampleGame の境界の node と bootstrap の node、置き場を 27 章の軸 B に合わせる作業（S4-4b-1 の (6)）、単位の間で id が同じで bytes の違う shader の file の描画。開始の条件: S4-4b-3 の Phase D の後（Play の入口から SampleGame を単位で遊ぶ縦断で見る）。
  - HTTP の取得元から単位を取ること（S4-4b-1 の (7)）は、HTTP の取得元を次に触る S4-3b-2 へ移す。
- **分けなかった物:** G25 の合流・取消と Play の停止は本書に残す。合流が無いと同時の要求で同じ単位を 2 回登録しようとし（Unity は同じ build 名の 2 回目を拒む。S4-4b-0 の R）、停止との競りは途中の登録の寿命そのもので、問いの成立から切り離せない。

### 2.6 ここでは答えない問いと所有する後続

| 問い | 所有 |
|---|---|
| Play の入口・pin・head・起動の key から単位の revision を使う。bootstrap の組の取得を入口が行う。先読みの policy。取得の進捗の集計 | S4-4b-3（§2.5） |
| 単位に分けた base に上書きを重ねる | S4-4b-4 |
| SampleGame の宣言・置き場・shader の描画 | S4-4b-5 |
| HTTP の取得元から単位を取る | S4-3b-2 |
| 別の単位の並列の取得、追加と load を重ねない待ち（D-5）の短縮 | S4-4b-3 の A1 が測って決める（要求の待ちの実測と一緒に） |
| Domain Reload 有効の Play、Play の中の script の compile の間の取得と追加 | S4-4d（§2.8） |
| 製品の外で installed の file が消えた時の読み先 | S4-3c-2（cache の保持と修理） |
| Player の要求時解決 | program §10 の U10 のまま（対象外） |
| 祖先の root の asset を子が直接参照する形（子を足すと祖先の root の key が子の写しの新しい実体になりうる）を build で拒むか | S4-4b-5 の A1（SampleGame の実データでこの形の量を見て決める。N1 の保証の範囲） |
| 追加の待ち（D-5）を外すための、load の途中の登録の実測 | 所有なし（program §10 の U11）。待ちの費用が問題になった時に S4-4b-3 の A1 が測るかを決める |

### 2.7 判定定義と停止規則

- **GO:** §2.3 の不変条件と成立条件の全てが、§2.4 の受け入れ条件と §5 の判定必須テストで示される。
- **NO-GO:** どれかの受け入れ条件が未達か、判定必須の証拠が欠ける。
- **成立の範囲:** Windows の Editor の Play、Unity 6000.6.9f1、Domain Reload 無効、`-nographics`、同じ `Library`、合成 fixture 1 つ、手元の directory の取得元。HTTP の取得元・描画・Player・実データ（SampleGame）・Domain Reload 有効へ広げない。
- 停止規則: 進める最低条件を満たし、現在の問いに致命的な反証がなければ GO で終了する。最低条件未達のまま終了しない。

### 2.8 S4-4d の窓と、後段から逆算した接続面

- **S4-4d を前提に戻すかの評価（program の S4-4d の行の条件）:** 本書が作る新しい窓は、(i) thread pool で走る取得の途中の domain reload、(ii) 追加の native の登録の途中、(iii) 取得の途中の Play 停止である。(ii) は main thread の同期の区間で、reload が割り込まない。(iii) は D-11 で閉じる。(i) は Domain Reload 有効の Play と Play の中の compile の時だけ起き、本書の成立の範囲の外である（§2.7）。S4-4d の crash の窓（Play に入った直後の初回 Scene の統合の間の reload）は登録の時点に依らず（program の S4-4d の行）、本書は bootstrap の組の登録の時点を変えない。したがって S4-4d を本書の前提に戻さない。(i) と、追加した層を含む解除が reload の窓で crash するかは、S4-4d の入力に足す（§4）。
- **S4-4b-3 への接続面:** 起動は bootstrap の組を `RegisterVerifiedUnits` で登録し、本書の route と供給を作る（取得の入力は bootstrap の取得と同じ）。先読みは供給の `EnsureRegisteredAsync` を要求の無い単位に呼べばよい。
- **S4-4b-4 への接続面:** 上書きを重ねる Play で上書きに要る base の単位を起動の時に揃える形なら、追加は上書きの層より下に入る。S4-4b-0 の O-B（後から足した層が上書きを root の要求から隠す）に当たるので、S4-4b-4 は上書きのある session で追加を許すかを自分の A1 で決める（本書は単位の session に上書きを重ねない今の拒否のまま）。

### 2.9 owner の裁定を待つ項目と、決定済みの項目

- owner の裁定を待つ項目: なし。§2.5 の分割は program の S4-4b の元の問いの中の割り当ての移し替えで、提供する機能・保証・優先順位を変えない（phases-and-handoff.md「Phase A の内部フロー」の分割の段落で主担当が決める）。凍結の承認で推奨のとおりまとめて承認されることを想定する。
- 決定済み: §2.2 の D-1〜D-14。

### 2.10 本文へ転記した実装制約

- 新規・編集する `.cs` の先頭に `#nullable enable`。`record` を使わない。Editor の API を Runtime に入れない。
- test で `Task.Delay` / `Thread.Sleep` を使わない。取得の途中を作るのは、test の取得元の包みが持つ signal（`TaskCompletionSource` 等）。
- 破棄されうる `UnityEngine.Object` の判定は `== null` / `!= null`。
- loader の照合と content 入口の呼び出しの間に `await` を置かない（今の規則）。準備の `await` は照合の前に置く。
- 層の解除は `ContentDirectoryLayers.TryUnregisterAll` だけで行う。追加の失敗で層を解除しない（D-6）。
- 取得は main thread で `await` しない（thread pool で走らせる）。native の登録は main thread。
- asmdef の参照を足さない。

## 3. 責務マップ

| file | 責務 | 変更理由 | 所有者・寿命 | 依存 | 公開面 | テスト境界 | 現在行数 → 予想 |
|---|---|---|---|---|---|---|---|
| `R/BuildContent/ContentUnitSupply.cs`（新規） | 単位の session の欠けた組の取得・lease の中の検証・追加の依頼、同じ単位の要求の合流、停止、lease の持ち主の受け渡し | 要求の時点の供給（D-4・D-7・D-11）、検証用の保留点 | 起動の配線（本書では検証の driver）が作り、`AttachUnitSupply` で session に 1 回付ける。session の停止の 4 経路が止める | `ContentUnitAcquisition`、`InstalledRevisionUnits`、`ContentDirectorySession`、UniTask | internal | fake の取得元・fake の native で offline（AC-2〜AC-7） | 0 → 約 260 |
| `R/BuildContent/ContentDirectorySession.cs` | 追加の口、追加の待ち（writer 優先、`BeginOperation` の前、待ちの後の受付と解決のやり直し。D-5）、`VerifiedUnits` の差し替え、`AttachUnitSupply` と停止の 4 経路での供給の停止（D-7・D-11）、D-6 の (iv) の止めた状態（専用の flag） | 時点を単位に限って解く | 今のまま | 今のまま + 供給 | internal | 既存の session の test + AC-2・AC-5・AC-6・AC-9・AC-10 | 548 → 約 630 |
| `R/BuildContent/ContentDirectoryLayers.cs` | 単位の層の追加（1 単位ずつ native の登録と足した単位だけの検査、登録済みの native の id の集合、同じ区間の巻き戻し、層の列と辞書の copy-on-write） | 同上 | 今のまま | 今のまま | internal | AC-1・AC-2・AC-5 | 410 → 約 490 |
| `R/BuildContent/ContentRevisionGate.cs` | 単位の登録の印、登録を層で広げる `Extend` と延長の handle（`Commit` / 取消）、返却との排他 | D-3 | 今のまま | 今のまま | internal | AC-3・AC-6・AC-8 | 303 → 約 370 |
| `R/BuildContent/Distribution/ContentUnitAcquisition.cs` | 検証済みの索引を受けて取得の lease を持たせる internal の口、写しの後の読み直し | D-4 | 今のまま | 今のまま + gate | internal（public の `AcquireAsync` の型と意味は変えない。結果の cache の状態は (8) の修正で正しくなる） | AC-3 の (ii)(v)、AC-4、既存の取得の test | 248 → 約 300 |
| `R/BuildContent/Distribution/InstalledRevisionUnits.cs` | 足す単位の組の lease の中の検証 `VerifyAppendInsideLease`（祖先は登録済み ∪ 足す単位で見る、hash は足す単位だけ） | D-4 | — | 今のまま | internal | AC-3 の (i)(iii) | 110 → 約 150 |
| `R/AssetManagement/AssetManagement.ContentDirectory.cs`、`R/AssetManagement/Internal/IContentDirectoryBackend.cs` | 明示 close の始めに gate を取る前の `BeginStop`、internal の interface の member 1 つ | D-11 | 今のまま | 今のまま | internal | AC-6 の (iv)、既存の AssetManagement の test | 178 → 約 182、約 +3 |
| `R/ContentResolution/Directory/RegisteredUnitsProvider.cs`（新規） | 単位の session の候補、準備、照合 | D-8 | route と同じ | session、索引、供給、`IContentCandidatePreparation` | internal | AC-7・AC-9 | 0 → 約 170 |
| `R/ContentResolution/Directory/RegisteredDirectoryRoute.cs` | 単位の session の route（`UnitsProvider`、`Provider` は null） | D-8 | 今のまま | 今のまま + 新しい供給元 | internal | AC-8・AC-9 | 158 → 約 200 |
| `R/ContentResolution/IContentCandidatePreparation.cs`（新規） | 準備の internal の interface | D-8 | — | — | internal | loader の test | 0 → 約 25 |
| `R/ContentResolution/ContentRequestLoader.cs` | 採用の後・照合の前に準備を待つ | D-8 | 今のまま | 今のまま | public の型（member の追加なし） | 既存の loader の test + AC-7・AC-9 | 189 → 約 215 |
| `R/ContentResolution/Core/ContentLoadRejection.cs` | `CandidatePreparationFailed` | D-13 | — | — | public の enum の値 1 つ | 既存の test | 26 → 約 32 |
| `R/ContentResolution/Core/ContentCompatibilityFactKeys.cs` | `UnitRevisionIndexSha256` | D-13 | — | — | public の定数 1 つ | 既存の互換の test | 41 → 約 47 |
| `R/ContentResolution/Core/IContentProvider.cs` | `Id`・`SourceKind` の getter の契約の文書 | D-14 の (a) | — | — | 文書だけ | なし | 26 → 約 30 |
| `Tests/BuildContent/Distribution/`、`Tests/Editor/Build/Units/`、`Tests/ContentResolution/` | offline の AC-1〜AC-10 | — | — | 既存の test の asmdef | — | — | 新規 file 2〜3 本、約 700 |
| `Tests/Editor/ContentUnits/`（S4-4b-1 の fixture と case） | Play の検証の case（bootstrap の取得、R1・R2・R3）と record | §5 | — | 既存 | — | `[Explicit]` | 既存 4 file（1088 行）→ 約 +480（case と record。fixture の asset は変えない） |
| `tools/s44b2-content-unit-demand.ps1`（新規） | Play の検証の case の列の driver（基盤の上） | §5 | — | `tools/Harness/Scenario.psm1` | — | — | 0 → 約 120（`s44b1` と同じ形） |

- **行数の警報:** `ContentDirectorySession.cs` は既に 500 行を超える（548 行）。新しい責務（取得・合流・lease の受け渡し・停止の競り）は `ContentUnitSupply` に置き、session に足すのは追加の口と追加の待ちと止めた状態と停止の呼び出しだけにする（分割しない理由: session の token・発行中の処理・受付の数え方は 1 組で、追加の排他はその数え方の上にしか書けない。別の file に出すと数え方を 2 か所で持つ）。`ContentRequestLoader` と route の増分は 50% 未満。
- **配置の理由:** 供給は Distribution の取得と session の登録をつなぐ物で、resolver を知らない（I8）ので `BuildContent/` に置く。供給元と準備は要求時解決の連携部分なので `ContentResolution/` に置く。asmdef は全て `OneStarMaker.Runtime` で、参照の追加は無い。

## 4. 実装計画

- 変更対象: §3 の表。
- 順序: (1) gate の `Extend` と取得の lease・写しの後の読み直し（D-3・D-4）と offline の test。(2) 層と session の追加の口・排他・D-6（D-1・D-2・D-5・D-6・D-10）と test。(3) 供給（D-7・D-11）と test。(4) 供給元・準備・route・loader（D-8・D-13・D-14）と test。(5) Play の検証の case と driver（§5）。(6) 全 EditMode 回帰と機械検査。
- Phase B は開始の時の `develop` に base を取り直す（凍結の後に develop が進んでいれば rebase し、§0 の implementation base を更新する）。
- Phase B から Phase A へ差し戻す条件: 凍結した条件を満たすために、計画外の公開 API（D-13 の 2 つ以外）、asmdef の参照、状態、所有者・寿命の変更が要る時。D-5 の追加の待ちが activation の保留などで成り立たない時。追加の区間（`Extend`・native の登録・検査・巻き戻し）を main thread の 1 つの同期の区間に置けない時。D-6 の区間の中の巻き戻しで、既載の物か発行中の load が壊れると分かった時。Play の検証で、製品の口の途中の追加が既載の物を壊した時（N1 の反証。条件を変えずに A へ返す）。
- 対象外を維持する方法: 起動（`AbstractApplicationInitializer`）、Editor の Play の入口、SampleGame、上書きの拒否、HTTP の取得元の code は変えない（変えたら構造レビューで差分として出る）。program §8 の行の移し替え（§2.5）と S4-4d の入力の追記（§2.8）は本書の A3 の統合案の commit で program に書く。

## 5. テストとレビュー計画

- 単体テスト: §2.4 の AC-1〜AC-10 を、`Tests/BuildContent/Distribution/`（取得の lease・読み直し・供給）、`Tests/Editor/Build/Units/`（層と session の追加・排他・解除の順。fake の native）、`Tests/ContentResolution/`（供給元・準備・loader・route）に置く。Unity の content build を使わない。
- 差し戻し中の起点 `-Filter`: `OneStarMaker.Tests.BuildContent`、`OneStarMaker.Tests.Editor.Build.Units`、`OneStarMaker.Tests.ContentResolution`、`OneStarMaker.Tests.Editor.Build.ContentDirectorySessionTests`、`OneStarMaker.Tests.Editor.Build.RegisteredDirectoryProviderTests`、`OneStarMaker.Tests.Editor.Build.OverlayDirectoryProviderTests`、`OneStarMaker.Tests.SceneSystem`（C が根拠付きで変えてよい。受け入れ条件の追加ではない）。
- 判定必須テスト（GO 候補 head）: (1) 全 EditMode 回帰（`pwsh tools/run-tests.ps1`。合格は XML の failed 0 と root result `Passed`。`-nographics` の VFX テストの Inconclusive は既知で、XML の root result で読む）。(2) Play の検証の `[Explicit]` の case（下の Build・Acquire・R1・R2・R3）。
- 全 EditMode 回帰の適用除外: なし。
- 統合・Unity テスト: Play の検証（下）。
- 操作・実行時・目視条件の検証経路:
  - 担当: 動作確認は B の出口（B の session が実行できる。別の環境は要らない）。判定 C は判定 C の担当か、判定 C 用に新しく開いた実行担当。
  - 環境・初期状態: S4-4b-1 と同じ。1 つの検証用 worktree（[Harness README](../../tools/Harness/README.md)「実機の検証の scenario」の基盤）、Unity 6000.6.9f1、Active Build Target は StandaloneWindows64、Enter Play Mode は Domain Reload 無効、`-nographics` の batch。driver は `tools/s44b2-content-unit-demand.ps1`（基盤の上の case の列で、process の起動と終了・worktree の確認・証拠の退避を自分で書かない）。各 case を `run-tests.ps1 -Filter '^<case の完全名>$' -ExpectedTotal 1` で呼び、run の外部 root（環境変数 `S44B2_ROOT`。取得元 `o`・cache root A `a`・cache root B `b`・cache root C `c`・record `rec/<case>.json`）を全ての case で共有する。
  - 合成 fixture: S4-4b-1 の `Tests/Editor/ContentUnits/Fixture/` と `Tests/ContentUnitProbes/` をそのまま使う（asset と GUID を変えない）。単位の木は `common` → `boot` → `group` → `u1`、`boot` → `u2`。
  - 操作（それぞれ別の Unity process。driver が順に呼ぶ）:
    1. Build: S4-4b-1 の build の case と同じ製品の経路で、fixture を単位に分けて build し、取得元 `o` へ publish する。索引の digest・単位の identity と manifest の digest を record に書く。
    2. 遮断: driver は Build の後に、基盤の固定 patch の適用で fixture の payload の source（`Fixture/` の Scene・texture・`ProbeState`・`GroupData`・SceneResourceMap と `.meta`）を消す（S4-4b-1 と同じ patch の形）。R3 の後に基盤が復元する（Build と Acquire の後の R1・R2・R3 は全て遮断した状態で走る）。
    3. Acquire: 照会と open を記録する test の取得元の包みで、cache root A と cache root C に `{boot}` を選んで取り（祖先 `common` は自動）、cache root B に全単位を取る。3 つの installed の単位の一覧と cache の読み口の答えと、単位ごとの照会と open の列を record に書く。
    4. R1（cache root A）: 遮断の確認（fixture の GUID が `AssetDatabase` で読めない）を record に書いた後、test の中で Play に入り、`{common, boot}` を `RegisterVerifiedUnits` で登録し、`AssetManagement` に install し、取得元 `o` を指す取得元の包み（照会と open を記録し、`u2` の最初の content の file の open で test の signal を待つ）と cache root A で供給を作って `AttachUnitSupply` で付け、internal の口で route を組む。`Boot` の Scene を loader で載せた後、(a) `SceneU1` を要求（欠けた祖先 `group` を足す）、(b) `GroupData` と `TexU1` を key で要求、(c) `u2` が未登録で cache root A に無いことを観測してから `TexU2` を key で要求し、包みが `u2` の open で止まったことを観測し、`SceneU2` の要求を 2 つ出し、3 つの要求の task がどれも終わっておらず `u2` が未登録であることを観測してから signal を放す。
    5. R2（cache root B）: 全単位を起動の時に登録し、R1 と同じ要求の列（(c) の signal と途中の観測は使わない）を出して同じ値を record に書く。
    6. R3（cache root C、実 Play の停止）: 遮断の確認を record に書いた後、Play に入り `{common, boot}` を登録し、R1 と同じ形で供給を付ける（包みは止めない）。供給の検証用の保留点（D-7）に test の signal を設定し、`TexU2` を要求する。保留点で止まったことを観測し、`u2` の `TryAcquireDelete` の結果を記録し、明示 close をせずに ExitPlayMode する。Play を出た後に保留点を放し（停止では抜けない）、供給の worker の task の終わりを frame の上限つきで待ち（上限に達したら「worker が終わらない」を record に書いて NO-GO の材料にする。`Task.Delay` は使わない）、組の記録（受け渡しの物の最後の状態、区間に入った回数、区間の中の native の登録の呼び出しの回数）、`TexU2` の要求の結果（例外の型・理由の値・内の例外の型）、native の一覧の件数、gate の登録・保留の有無、`u2` の `TryAcquireDelete` の結果を記録する。続けて同じ test の中でもう一度 Play に入り、`{common, boot}` を登録して `SceneU2` を要求し、結果と close の後の native の一覧の件数を記録して Play を出る。2 回の Play の窓ごとに Error・Exception の件数と印の行の捕捉を記録する。
  - 観測と合否: 構造・値の検査だけ（画像は使わない）。合否は §2.4 の AC-P1〜AC-P6 と、下の照合の方式。
  - **record の値の出所（判定 C がこの区別で読む）:** record の各欄は、製品の状態を観測した値か、test の取得元の包みが見た事実かのどちらかで、test が自分の意図（「足したはず」「1 回のはず」）を書き写した値を合否の材料にしない。追加の列と組の記録は供給の組の記録（internal の観測。組の番号と単位の名前と結果）と session の層の列から、登録の有無は session の層の列と native の一覧から、照会と open は包みから、要求の結果は loader の戻り値か例外から、同一性は `EntityId` と書いた状態の読みから取る。R1・R3 の要求・組の記録・包みの事象には、round の中で共通の通し番号を付ける（「後にだけ」「止まっている間に」の前後を判定するため）。fixture の固定値（Scene の probe の値と texture の幅・高さ・pixel の hash）は、Build の case が遮断の前の source から観測して Build の record に書き、判定はそれを正とする。単位の identity は `<revision>.u.<unit>`（`ContentRevisionIndex.UnitIdentity`）で、Build の record の索引の値と、この式で作った値の両方と比べる。contentSet と target の期待は Build の record の索引の値。
  - **陽性の対照（0 件・0 回・拒否の観測が壊れていないことを示す）:** 登録中の native の一覧の件数（R1 は追加の前に 2、(c) の後・close の前に 5。R2 は登録の後に 5。R3 は保留中に 2）、Play の窓の始め（EnterPlayMode の直後）と終わり（ExitPlayMode の直前）に test が出す印の log の行の捕捉（各 1 件。窓の境界は印の行で読む）、登録中・保留中の `TryAcquireDelete` の拒否、R1 (c) の「止まっている間は要求が終わっていない」の観測。陽性の対照が期待と違えば、その対照が支える 0 件・0 回の観測は判定に使えず NO-GO とする。
  - **判定できない形を残さない:** 必須の欄が無い・null・型が違う record、上限つきの待ちの上限に達した record は、その欄を使う条件の NO-GO とする（未判定や GO に読み替えない）。test は途中で失敗しても、それまでの record を Play を出る前に書き出す。Unity の終了の stall は [Harness README](../../tools/Harness/README.md#unity終了時の既知native-stallと調査の停止規則) の規則で扱い、record と XML が揃っていれば判定に使う。
  - 保存する証拠と受け渡し: run ごとの外部 root の record（JSON）、`run-tests.ps1` の XML と Unity の log。判定 C は evidence bundle（Artifact Storage、[レビュー証拠](../../.agents/skills/osm-workflow/references/review-evidence.md#保存先とリモートへの配布)）で受け、C' の blind bundle に同じ生の record を入れる。
- 未知の操作経路の疎通結果と、必要な検証支援・確認地点: 新しい操作経路は無い（S4-4b-1 と同じ `run-tests.ps1` の batch の `[Explicit]` と test の中の Play、同じ fixture と基盤の patch）。Play の中で thread pool の取得から main thread へ戻って追加の区間を走らせる形は、batch（`-nographics`）の test の中の Play で UniTask の main thread への戻りが進むかに依る。未確認。初回確認は Phase B の動作確認（B が R1 を 1 回通す）。進まなければ B は Phase A へ返す（検証の形を変えるので）。Play を出た後の lease の返却は main thread に依らない（D-4・D-11）。R3 の、1 つの test の中で Play を出た後に thread pool の worker を進め、もう一度 Play に入る形も未確認で、初回確認は同じく Phase B の動作確認（B が R3 を 1 回通す）。2 回目の Play は同じ process で行う（process の static な gate・保留の台帳・古い継続が次の Play を妨げないことを示すのが目的で、別の process は等価でない）。同じ process で 2 回目の Play に入れない、または Play を出た後の観測が取れない時は、B は条件を変えずに Phase A へ返す。
- 人間の判断が必要な条件: なし。
- 高コスト証拠: なし（Player・人間の観察を使わない）。
- 判定 C の照合 script の方式: **判定 C の offline 実行。** 判定 C の担当が、record（Build・Acquire・R1・R2・R3 の JSON）を読み、§2.4 の受け入れ条件と下の導出の規則で期待を導いて照合する script を自分で書き、record の複製に対して資格情報・通信の無い環境で実行する。合成の場合（下）を A3 で固定するので、凍結の直前（外部計画レビューの反映の後）に照合の試行を 1 回行う（phase-a.md）。
  - 導出の規則（人間が読む規則。期待値の file は作らない）: (0) Build・Acquire・R1・R2・R3 の record の索引の digest が全て同じ。R1・R2・R3 の遮断の確認が真（偽か欠けは NO-GO）。Acquire の cache の読み口の答えは root A と root C が `Partial`、root B が `Whole`。(1) R1 の登録の直前の cache root A の installed の単位は `{common, boot}`、R1 の終わりは全 5 単位。R3 の登録の直前の cache root C は `{common, boot}`。(2) R1 の組の記録は `{group, u1}`（(a) の後）と `{u2}`（(c) の後）の 2 つだけで、どちらも成功。`group`・`u1` の単位の照会と open は要求 (a) を出した後にだけ、`u2` の照会と open は要求 (c) の `TexU2` を出した後にだけあり、`u2` の各 content の file（`<u2 の identity>/content/` の下）の open は 1 回、`<u2 の identity>/transport.json` の open の回数は Acquire の record の root B の `u2` の取得の回数と同じ（1 回とは限らない。guard と installer が開く）、`u2` の単位の file の一覧（Build の record）の全てが 1 回ずつ開かれ、Play の中の索引（`<revision>/revision.json`）の open は 0 回（索引の照会は数えない）。Play の中の照会と open に `common`・`boot` の物は無い。(3) R1 (c) の途中の観測で、`TexU2` の要求の後・signal を放す前に、包みが止まっていて、3 つの要求の task がどれも終わっておらず、`u2` が未登録。この観測が無ければ合流は示せていない（NO-GO）。(4) R1 の (a)〜(c) の 6 つの要求が全て成功し、record の候補の identity の revision は要求した key の単位の identity（索引の単位の名前から作った値）、digest は Build の record のその単位の manifest の digest、事実の索引の digest は (0) の値。`TexU2` の所有者は要求に渡した owner（R1・R2 とも）。contentSet と target は Build の record の索引の値。(5) R1・R2 の Scene と asset の値（`TexCommon`・`TexU1`・`TexU2` を含む）は fixture の固定値と等しく、`ProbeState`・`GroupData` の同一性は真で、書いた状態を読める。R1 の追加の後の `Boot` の Scene の probe の値と `ProbeState` の `EntityId` は追加の前と同じ。(6) R1 と R2 の各要求の答え（単位の名前、root の entry の key と表現、値）が等しい。R2 の組の記録は 0。(7) R1・R2 の登録中の native の一覧の件数は 5、close の後は 0、R1 の解除の順は `u2`・`u1`・`group`・`boot`・`common`、R2 の解除の順は R2 の record の登録の順の逆、Error・Exception は 0 で始めと終わりの印の行の捕捉は 1 ずつ、登録中の `u2` の `TryAcquireDelete` は拒否、Play の後は全て通る。(8) R3: 保留点で止まった観測があり、保留中の native の一覧は 2、保留中の `u2` の `TryAcquireDelete` は拒否、`u2` を含む組はちょうど 1 つ、worker は上限の前に終わり、組の記録の `u2` の組は最後の状態が「停止」・区間に入った回数 0・区間の中の native の登録の呼び出し 0（最後の一覧の 0 だけで読まない）、その後の native の一覧は 0・gate の登録と保留は無し・`u2` の `TryAcquireDelete` は通る、`TexU2` の要求は `ContentResolutionException` で理由の値 `CandidatePreparationFailed`、内の例外は `OperationCanceledException`（供給の停止の token による。待ち手の token は取り消していない）、同じ process の 2 回目の Play の `SceneU2` の要求は成功し close の後の一覧は 0、2 回の Play の窓とも Error・Exception は 0 で始めと終わりの印の行の捕捉は 1 ずつ。(9) 必須の record と欄が全てある。
  - 合成の場合（照合の試行に使う。A3 で固定する）: C-1 全て期待どおり（GO）。C-2 R1 の `u2` の content の file の open が 2 回（NO-GO、AC-P2）。C-3 R1 の組の記録に `u2` を含む組が 2 つ（NO-GO、AC-P2）。C-4 R1 の `ProbeState` の同一性が偽（NO-GO、AC-P1）。C-5 R1 の登録の直前の cache root A に `group` がある（NO-GO、AC-P5）。C-6 R1 の `SceneU1` の候補の digest が Build の record の `u1` の digest と違う（NO-GO、AC-9 の (iii) と AC-P1）。C-7 R2 の `SceneU2` の値が R1 と違う（NO-GO、AC-P3）。C-8 R1 の解除の順で `boot` が `u1` より先（NO-GO、AC-P4）。C-9 R1 の Error が 1（NO-GO、AC-P4）。C-10 R2 の record が無い（NO-GO、必須の証拠の欠落）。C-11 R1 の Play の前の open に `u1` の file がある（NO-GO、AC-P5）。C-12 R2 の record の索引の digest が Build と違う（NO-GO、導出 (0)）。C-13 R1 の (b) の `GroupData` の要求が失敗（NO-GO、AC-P1）。C-14 R2 の組の記録が 1 つ（NO-GO、AC-P3）。C-15 R1 の Play の中の open に `<revision>/revision.json` が 1 回ある（NO-GO、AC-P5）。C-16 R1 (c) の途中の観測で、signal を放す前に `SceneU2` の要求の 1 つが既に終わっている（NO-GO、導出 (3)。合流を示せない）。C-17 R1 の印の log の行の捕捉が 0（NO-GO、陽性の対照の不成立。Error 0 を使えない）。C-18 R1 の登録中の native の一覧が 0（NO-GO、陽性の対照の不成立）。C-19 R3 の worker の終わりの欄が「上限に達した」（NO-GO、導出 (8)）。C-24 R3 の record が無い（NO-GO、必須の証拠の欠落）。C-25 R3 の 2 回目の Play の `SceneU2` の要求が失敗（NO-GO、AC-P6）。C-26 R3 の `u2` の組の区間の中の native の登録の呼び出しが 1 で、最後の一覧は 0（NO-GO、導出 (8)。一時的な登録と巻き戻し）。C-20 R3 の Play を出た後の native の一覧が 1（NO-GO、AC-P6）。C-21 R3 の保留中の `TryAcquireDelete` が通った（NO-GO、取得の lease の陽性の対照の不成立）。C-22 R3 の `TexU2` の要求の理由の値が `SourceBindingMismatch`（NO-GO、導出 (8)）。C-23 C-1 と同じ record で、`<u2 の identity>/transport.json` の open が R1 で 2 回、Acquire の root B の `u2` でも 2 回（GO。transport.json の複数回の open を NO-GO と読まないことの確認。比べるのは回数の一致）。
- 機械検査: `pwsh tools/contract-audit.ps1`（path の予算の検査 9 を含む）、`pwsh tools/docs-audit.ps1`。
- A0/A1 主担当・モデル・ベンダー: Phase A の主担当（Anthropic の session）。
- C' 用に予約した担当・モデル・ベンダー: OpenAI（Codex CLI）。Phase A では使っていない。C' の時点で使えなければ、Phase A〜C に関与していない Anthropic の新しい session とし `独立性制約あり` と記録する（2026-12-05 以降、xAI の経路は使えない）。
- 独立性の強化条件を満たせない場合の理由: A2 は全て Anthropic の、起草と会話を共有しない別の担当で行う（§5.1）。xAI は 2026-12-05 以降使えず、OpenAI は C' に予約するので、Phase A の A2 の独立性は「同じ系列の別の担当」に留まる（`独立性制約あり`）。

### 5.1 A2 の独立レビューと A3 の採否

- A2 独立レビュー（2026-12-04。3 件とも Anthropic の、起草と会話を共有しない別の担当。起草と同じ model なので `独立性制約あり`。互いの指摘は渡していない）:
  - **目的レビュー:** 入力は A1 終了時点の §1 の目的・利用者の 2 欄の原文だけ（sha256 `6b0967542ca0e29cce963a6e54f63d35ebd339edd987cde13ea88cfcd7c3ae19`）。問いは「何を保証すべきか」「何を作らないべきか」の 2 つ。
  - **アーキテクチャゲート:** 入力は固定 base `22ea05702295fbba652ea841e750eb22de274f2c` の clean な detached checkout と、本書の固定 copy（sha256 `c5359fb1da75bf8600645bcd44dbd0356ce5adfa3c963864f564de77d13b13e6`）。計画の対象は実装済みと仮定する枠を指示した。指摘 15 件（major 8、minor 7）。不変条件 N2・N3・N6 は破れず、N1・N7・N4・N5 と P4 の回復に順序つきの破れを示した。
  - **A0 だけからの代替構成（high risk）:** 入力は同じ固定 base と、本書の §1 から A0 の欄だけを抜き出した copy（UC の表と自己点検、現況の表の第 3 列、A1 が決めた対象外の振り分けを除き、program の S4-4b-2 の行・計画書の §2 と §5.3・移送した入力の 2 項を付録にした物。sha256 `49ce8012c65f3643afce89ade4199bd11155b8c053c596907497cb7d4b4ccf31`）。初稿は読ませていない。
- A3 統合担当: Phase A の主担当。採否:

| 出所・# | 指摘（要約） | 採否 | 反映 |
|---|---|---|---|
| 目的（保証） | 単位を知らずに要求、一括登録との同値、祖先を先に、検証の後に登録、同時の要求の合流と同じ結果、失敗と取消の原子性と再要求でのやり直し、取消は要求者ごと、終了との競り、bootstrap だけで始める、単位に分けない経路は今のまま | 採用（初稿に在る物と、やり直しの強化） | N1〜N6、D-7。再要求でのやり直しは、初稿の D-6 の (iii)（session を止める）を「区間の中で巻き戻して session を止めない」に変えて強めた（代替の (f) と合わせて） |
| 目的（保証） | 失敗は今の失敗契約の形で返し、新しい失敗の種類を作らない | 一部採用 | 失敗は今の型（`ContentResolutionException`）と経路で返す。理由の値 `CandidatePreparationFailed` は 1 つ足す（D-13）。準備の失敗（取得・検証・停止）は今のどの理由（経路・照合）とも違い、呼び手が区別できないと再要求か諦めるかを決められない |
| 目的（作らない） | game から単位を指定する API と先読みの口、取得状態の公開イベントと進捗 UI、利用者の設定、追い出し・容量管理、別の解決層、game 向けの再試行、粒度の細分、祖先の手書き | 採用（初稿に在る） | 公開の追加は D-13 の 2 つだけ。供給の口は internal で、先読みの policy と進捗は S4-4b-3（目的の外の能力として後続に置き、本書では作らない）。追い出しは作らず、今の規則で登録済みと取得中の単位を守るだけ（D-12） |
| ゲート 1 | `VerifyInsideLease` は祖先を欠いた組を拒むので足す分の組を検証できない。`VerifiedUnits` は固定 | 採用 | D-4 に `VerifyAppendInsideLease`、D-1 に `VerifiedUnits` の差し替え、§3 に行 |
| ゲート 2 | `Extend` に取消が無く、native の登録の前の失敗で台帳と lease が残り、取り直しが永久に拒まれる | 採用 | D-3 の延長の handle（`Commit` / 取消）、D-6 の (ii)、AC-3 の (iii)(iv) に「直した後の同じ要求が成功」 |
| ゲート 3 | 追加の待ちの位置と待ちの後の受付の再確認が無く、止めた session から id で読む順序（N1・N7）と死鎖の順序がある | 採用 | D-5（待ちは `BeginOperation` の前、writer 優先、待ちの後に受付と解決をやり直す）、D-8 の受付の再確認、N7 の (iii)、AC-9 の (ii)・AC-10 |
| ゲート 4 | 受付の停止を `_accepting` で行うと token 0 の自動の close が Play の途中に全ての層を解除する | 採用 | D-6 の (iv) を専用の flag にし、N4 の (i)・AC-5 に自動の解除が起きないことを足した |
| ゲート 5 | 供給の所有が矛盾し、停止が届く口が無い | 採用 | D-7 の所有と寿命（起動の配線が作り `AttachUnitSupply` で付け、session が止める。cache root と索引の digest の照合）、§3 |
| ゲート 6 | (ii)/(iii) の境界 | 採用 | D-6 で `Registered` が真になる前後で分けた |
| ゲート 7 | `Extend` と検証の thread が未定で、worker の `Extend` が停止の返却と競って lease が漏れる。Play を出た後に main thread へ戻れないと取得の lease が返らない | 採用 | D-5（`Extend`・native の登録・検査を main thread の 1 つの同期の区間）、D-3（返却との排他）、D-4（lease の持ち主の受け渡し、worker が自分の thread で返す）、検証の hash は main thread に置かない（代替の (d)） |
| ゲート 8 | 取得が組ごとに索引を開くので AC-P5・AC-4 の字面と食い違う | 採用 | D-4 で検証済みの索引を渡して読み直さない。AC-4・AC-P5・導出 (2)・C-15 |
| ゲート 9 | gate が単位の登録かを持たない | 採用 | D-3 の単位の登録の印 |
| ゲート 10 | 明示 close は `StopAndDrainAsync` の後の最後の `ReleaseToken` で自動の close が先に走りうる | 採用 | D-11 で `StopAndDrainAsync` でも供給を止めて待つ、AC-6 の (ii) を「`StopAndDrainAsync` の後の登録 0 回、close の完了の時に worker は終わっている」に直した |
| ゲート 11 | 組の一部が失敗した時の待ち手の結果、停止の後の例外が判定にならない | 採用 | D-7 の失敗の伝え方、AC-4・AC-6 の (i) |
| ゲート 12 | 追加の飢え | 採用 | D-5 の writer 優先、AC-10 |
| ゲート 13 | §1 の表の行番号のずれ | 採用 | 直した |
| ゲート 14 | 合成の場合の不足 | 採用 | C-12〜C-14（C-15 はゲート 8 から） |
| ゲート 15 | N3 の範囲 | 採用 | N3 を「供給を通る要求の間で」に限った |
| ゲート（分割） | §2.5 は妥当。所有者の未決は本書で閉じる | 採用 | ゲート 5 で閉じた |
| 代替 (a) | 追加は main thread の 1 つの同期の区間、足した単位だけの検査、登録済みの id は集合、層の列の copy-on-write | 採用 | D-5・D-6 |
| 代替 (b) | 延長の handle は成功で併合、巻き戻しで自分だけ返す | 採用 | D-3 |
| 代替 (c) | 合流と 1 本ずつの取得 | 採用（初稿と同じ） | D-7 |
| 代替 (c) | 待ち手が 0 になり登録の区間の前なら組を取り消す | 不採用 | 取り消した要求はすぐ出し直されることが多く、組を止めて取り直すより完了まで走らせる方が単純。取消で半端を公開しないのは今の installer の規則（D-7） |
| 代替 (d) | 取得の lease の中で worker が検証し、main thread の `Extend` の後に lease を返す。持ち主を受け渡しで決める | 採用 | D-4 |
| 代替 (e) | `FindAsync` の中で取得を待って候補を返し、loader を変えない | 不採用 | probe が副作用（通信と登録）を持つ。snapshot が先頭の配線や、loader を通さず resolver を呼ぶ利用で、採られない候補の単位を取る。準備は採用した候補だけに loader が行う（D-8）。完了を main thread にする指摘は採用（D-7） |
| 代替 (e) | 起動の key の分岐をこのスライスに入れる | 不採用（後続へ） | key の形は Play の入口（pin・head・取得元の渡し方）と一緒に決める方が二度手間にならない（代替の弱点 10 と同じ理由）。S4-4b-3 |
| 代替 (f) | native の登録の後の検査の失敗は同じ区間で巻き戻し、巻き戻しの失敗だけ faulted | 採用 | D-6 の (iii)(iv)。初稿は (iii) で session を止めていた |
| 代替 (h) | 登録の barrier（load と重ねない）、外す条件は測って害が無い時 | 採用（初稿と同じ。外す条件を足した） | D-5、§2.6 |
| 代替 §4 N1 | 祖先の root の asset を子が直接参照すると、子を足した後に祖先の root の key が子の写しになりうる | 採用（保証の範囲の明記と後続へ） | N1 の保証の範囲。build で拒むかは S4-4b-5（§2.6）。本書の検証は D1 の形を測る |
| 代替 §4 N6 | bind と content 入口は main thread で走る | 採用 | D-7 の完了は main thread、D-8 |
| 代替 §4 N9 | 直接の経路（content 入口の直接の呼び出し、起動の時の読み込み、`SceneBase` の付属）は取得しない | 採用 | D-8 の「直接の経路は取得しない」、AC-9 の (iv)、13 章の host の規約（harvest） |
| 代替 §3 | 分割（入口・上書き・SampleGame・HTTP を後続へ） | 採用（初稿と同じ。起動の key だけ違う） | §2.5 |
| 代替 弱点 8 | record の identity を単位の値にすると revision で pin した要求は不一致 | 採用（明記） | D-8 の expected identity の書き方 |
| 代替 弱点 3 | main thread の区間の所要（native の登録と `GetRoots`） | 後続へ | 本書の検証の fixture では小さい。実データでの所要は S4-4b-5（§2.6）。検証の hash は main thread から外した |

- A2 の観点の再レビューの要否: D-3〜D-8 の書き直しはアーキテクチャゲートと代替構成の指摘の取り込みで、責務の置き場（`BuildContent/` の供給、`ContentResolution/` の供給元と準備、asmdef の追加なし）は変えていない。外部計画レビューで同じ観点を見てもらうので、A2 の再レビューは行わない。外部計画レビューの指摘で設計を変える時は、影響する観点の再レビューの要否をその採否に書く。
- 目的・利用者の 2 欄は変えていない（目的レビューのやり直しは要らない）。
- 照合の試行（phase-a.md）は、外部計画レビューの反映の後、凍結の直前に行う（§5.3）。

### 5.2 外部計画レビューの採否

- **1 巡目（2026-12-04、owner が PR #240 にコメント、対象 head `d5faddc5`）。** 結論は「方向性・分割を支持。A3 凍結前に下記の設計と判定の条件を直す」。4 件を全て採用した。どれも目的・利用者・優先順・公開契約を変えず、owner に返す判断は増えない。あわせて owner の問い（判定 C が成功を成功と判断できるか、失敗を正しく検知できるか、判断できない物が無いか）で主担当が判定の設計を見直し、5 件を足した（下の表の「主担当」）。

| # | 指摘（要約） | 採否 | 反映 |
|---|---|---|---|
| 1 [Major] | 巻き戻しの解除の失敗の時に、延長の handle の帰属が無い。延長を取り消して取得の lease も返すと native が生きたまま削除が通る。最初の解除の失敗で止め、未解除の層の gate の lease を session に移し、成功した解除を 2 回呼ばず、公開の状態と後始末の台帳を混ぜない。終わりの再試行も失敗したら今の保留に渡す | 採用 | D-3（`Dispose` は native の登録が残らない時だけ、残れば `Commit`）、D-6 の (iv)、AC-5 の (ii)(iii) |
| 2 [Major] | 区間の all-or-nothing（D-5・D-6）と、`group` の待ち手だけ成功（AC-4）が矛盾する。独立した要求の失敗も同じ組に伝わる | 採用（前者） | D-6 を all-or-nothing に揃え、D-7 の失敗の伝え方（巻き戻された単位の待ち手は失敗、独立の再要求で成功）、D-7 の合流（次の組は待ちの列の最も早い要求の欠けた組で、独立した要求をまとめない）、AC-4 |
| 3 [Major] | 実 Unity で asset の要求が取得を始める経路と、取得の途中の実 Play の停止の証拠が無い。通常の close の成功を停止の経路の成功と見なさない | 採用 | R1 の (c) を `TexU2`（`u2` の root の asset）の要求で始め、Scene の要求 2 つを合流させる（AC-P2）。`SceneU1` の欠けた祖先の場合は残す（AC-P1）。R3（実 Play の停止。供給の検証用の保留点で止め、明示 close なしに Play を出て、後から worker を進め、登録 0・lease の返却・次の Play を確かめる。AC-P6、D-7 の保留点）。fixture の asset は変えない |
| 4 [設計境界] | 直接の読みの content は bootstrap に固定ではなく、読む時点で登録済みであればよい。起動の時に直接読む物と、遅延の Scene の付随 asset を分ける | 採用 | D-8 の「直接の経路」（(a) 起動の時の物は bootstrap、(b) `SceneBase` の付随 asset は Scene の単位か祖先に在る。根拠は `SceneBase.cs:176-198` の宣言の範囲と、単位の木が SceneGraph の木であること、軸 B の置き場） |
| 主担当 1 | 合流の証拠: 要求を順に出しても取得は 1 回になるので、「組が 1 つ」だけでは合流を示せない | 採用 | R1 (c) で、包みが止まっている間に 3 つの要求が終わっておらず `u2` が未登録であることを観測する。導出 (3)、C-16 |
| 主担当 2 | 成功を NO-GO にしない: transport manifest は guard と installer が開くので「各 file を 1 回」は正しい実装を落とす | 採用 | content の file は 1 回、`transport.json` は Acquire の 1 単位の取得の回数と同じ、と分けた（導出 (2)、C-23） |
| 主担当 3 | 失敗を見逃さない: 0 件・0 回・拒否の観測は、観測の口が壊れていても同じ値になる | 採用 | 陽性の対照（登録中の native の一覧、印の log の行の捕捉、登録中・保留中の `TryAcquireDelete` の拒否）と、対照が外れた時は NO-GO（§5、C-17・C-18・C-21） |
| 主担当 4 | 失敗を見逃さない: R3 で worker が終わる前に「登録 0」を読むと、まだ走っていないだけでも通る | 採用 | worker の終わりを上限つきで待って状態を記録し、上限に達したら NO-GO（§5 の R3、導出 (8)、C-19） |
| 主担当 5 | 判断できない形を残さない: record の値が観測か test の意図の写しかが決まっていない。欠けた欄・null の扱い | 採用 | 「record の値の出所」と「判定できない形を残さない」（§5）。欠け・null・上限は NO-GO |

- A2 の観点の再レビューの要否: 1・2 は D-3・D-6・D-7 の失敗の経路の規則を詰めた物で、責務の置き場・依存・公開面は変えていない。3 と主担当の 5 件は検証の case と判定の規則で、設計を変えない。4 は文書の境界の明確化。再レビューは行わず、外部計画レビューの再確認で見てもらう。

- **2 巡目（2026-12-04、owner が PR #240 にコメント、対象 head `f2d3511e`）と再確認（同日、同じ head）。** 結論は「1 巡目の 4 件は反映済み。凍結の前に停止・受け渡しの契約とその証明を直す」。全て採用した。どれも目的・利用者・優先順・公開契約を変えない。

| # | 指摘（要約） | 採否 | 反映 |
|---|---|---|---|
| 2 巡目 1・再確認 [Major] | 保留点が停止の token で抜けるので、R3 で Play の後に放しても受け渡しの側の停止を通らない。worker の所有・main thread へ渡した後で区間の前（追加の待ちを含む）・区間の所有の 3 つの段の持ち主と停止の終わり方を決める。(b) は PlayerLoop が再開しなくても lease を返し、古い継続は新しい session に作用しない。待たされた load は停止・取消で必ず終わる | 採用 | D-4 の受け渡しの物の 3 つの状態、D-5 の待ちの終わり方、D-7 の保留点（test の signal だけで抜ける）と組の記録、AC-6 の (i)〜(iii)、AC-P6、§5 の R3 |
| 再確認 [Major] | 明示 close は gate を取った後に `StopAndDrainAsync` を呼ぶので、追加の待ちの load が gate を持ったまま待つと close が gate を待つ。close が何を待つかを整理する | 採用 | D-11（gate を取る前に `BeginStop` で停止を通知。close が待つ物を列挙）、§3 に AssetManagement と internal の interface の行、AC-6 の (iv) |
| 2 巡目 4 | D-6 の (iv) で session を止めた時に供給を止める | 採用 | D-6 の (iv) |
| 2 巡目 2 [Medium] | 健全な祖先が、先に並んだ壊れた子の組に繰り返し巻き込まれる。欠けた組が他の要求の欠けた組を真に含まない要求から組を作る | 採用 | D-7 の合流（組の選び方）と失敗の伝え方（合流した待ち手の失敗の共有は方式の制約として明記）、AC-4 |
| 再確認 補足 1 | 「native の登録 0 回」と「組の成功 0・最後の一覧 0」は違う。一時的に登録して巻き戻した実装も後者を満たす | 採用 | offline は fake の native で呼び出しを直接数える（AC-6）。実 Play は組の記録の区間に入った回数と区間の中の native の登録の呼び出しで読む（AC-P6、導出 (8)、C-26） |
| 再確認 補足 2 | R3 の 2 回目の Play を別 process に分けるのは等価でない | 採用 | 同じ process で行い、入れなければ Phase A へ返す（§5 の疎通の記述） |
| 再確認 補足 3 | source の遮断の復元を R3 の後に、R3 の Error・Exception と捕捉の陽性の対照を揃える | 採用 | §5 の遮断、AC-P6、導出 (8) |
| 2 巡目 3 | 導出 (2) の「組の後」の字面、R2 の解除の順、照合の方式の record の列挙に R3 が無い、R3 の合成の場合、§0 の節番号 | 採用 | 導出 (2)(7)、照合の方式、C-24・C-25、§0 |

- A2 の観点の再レビューの要否: D-4・D-5・D-7・D-11 の停止と受け渡しの規則を詰め、AssetManagement の close の順を 1 か所変える（`BeginStop` を gate の前に）。責務の置き場と依存の向きは変えず、internal の member が 1 つ増えるだけなので、A2 の再レビューは行わない（owner の再確認がこの観点を見た）。

### 5.3 照合の試行（phase-a.md。凍結の直前）

- 実施: 2026-12-04、外部計画レビュー 2 巡目と再確認の反映の後。担当は起草・統合をしていない Anthropic の新しい担当（起草と同じ model。`独立性制約あり`）。C' 用に予約した担当（OpenAI）は使っていない。
- 入力: 試行した版の本書の固定 copy（sha256 `f83bd5fc79af4555f90d1151f9191402443c1d59c19ca1ca2e6183890788352e`）から、§2.3・§2.4（不変条件・成立条件・受け入れ条件）、§2.7（判定定義）、§5 の検証経路と照合の方式（導出の規則と合成の場合）を抜いた物（sha256 `2fa1184f7c05177894edb427ee126f57415cf9cb445ab1be1a518ccb1768abb5`）だけ。レビューの記録・会話・他の file は渡していない。合成の場合の文に期待する答え（GO / NO-GO）が含まれるので、**盲検ではない**。
- 結果（試行した版の結果で、凍結版の検証ではない）: 26 件中、一致 26、不一致 0、未実施 0。担当が書いた script・合成の record は直す前の版に対して作った物なので、git にも Phase A snapshot にも入れない。
- 答えを変える読みの分かれ（1 件）: C-23（transport.json の複数回の open）。「transport.json の open は 1 回」と読むと C-1 と C-23 が NO-GO に変わる。回数の一致を比べる読みを採り、導出 (2) に「root B の `u2` の取得の回数と同じ（1 回とは限らない）」、C-23 の条件を「R1 で 2 回、root B の `u2` でも 2 回（GO）」に直した。
- 判定できない所（11 件）を本文で閉じた（どれも期待の答えを変えない。C-1〜C-26 の期待の文言は C-23 の条件の具体化だけを変え、答えは変えていない）: fixture の固定値の出所（Build の record）、単位の identity の式、contentSet・target の期待の出所（Build の record）、R3 の内の例外（`OperationCanceledException`）、Acquire の cache の読み口の答え（A・C は `Partial`、B は `Whole`）、登録中の native の一覧の観測の時点と件数、transport.json の基準の回数（root B の `u2`）、Error・Exception の窓の境界（始めと終わりの印の行）、Play の中の索引の照会（数えない）、R2 の `TexU2` の所有者（R1・R2 とも見る）、前後関係の判定（round の中の共通の通し番号）。あわせて、担当が規則の外として足した検査（遮断の確認、R3 の保留点の観測と `u2` の組が 1 つ、Play の中の `common`・`boot` の照会が無いこと）を導出の規則に書き入れた。
- 影響する A2 観点の再レビューの要否: 判定の規則の文言の具体化だけで、設計・受け入れ条件の意味を変えないので不要。

## 6. Phase B 実装結果

- 実装 commit: `e2fa2749`（base `22ea0570`。rebase なし）。§3 の責務どおりに、gate の予約と追加（`ContentRevisionGate.Reserve`・`Extend`・`ContentRegistrationExtension`）、取得の lease の口（`ContentUnitAcquisition.AcquireLeasedAsync`・`ContentUnitLeasedAcquisition`）と公開の取得の写しの後の cache の読み直し、追加の検証（`InstalledRevisionUnits.VerifyAppendInsideLease`・`Append`）、層の追加（`ContentDirectoryLayers.AppendUnits`。公開の層の列は copy-on-write、解除の台帳は別）、session の追加の区間・待ち・停止（`ContentDirectorySession` の `AppendUnitsInSection`・`BeginAppendWait`/`EndAppendWait`・`BeginStop`・`_faulted`）、供給（新規 `ContentUnitSupply`）、供給元（新規 `RegisteredUnitsProvider`）、準備の口（新規 `IContentCandidatePreparation`）と loader の準備、公開の追加（`ContentLoadRejection.CandidatePreparationFailed = 4`・`ContentCompatibilityFactKeys.UnitRevisionIndexSha256`）。
- test: offline の AC-1〜AC-10 は `Tests/BuildContent/Distribution/ContentUnitLeasedAcquisitionTests.cs` と `Tests/Editor/Build/Units/ContentUnitDemandTests.cs`（組み立ては `UnitDemandHarness.cs`）。Play の検証は `Tests/Editor/ContentUnits/ContentUnitDemandCases.cs`（Build・Acquire・R1・R2・R3）と `ContentUnitDemandRecords.cs`、driver は `tools/s44b2-content-unit-demand.ps1`。
- B 適応（設計の意味を変えない実装の選択。発見 C はここを読む）:
  1. 単位の route の `RegisteredDirectoryRoute.Provider` は例外を投げる（単位の route の供給元は `UnitsProvider`）。
  2. `BeginStop` は単位でない session では何もしない（N6 の既存の停止の順を変えないため）。`IContentDirectoryBackend` には既定実装つきの member として足した（既存の実装を変えない）。
  3. 供給が索引の root の schema を取得の口へ渡すため、`ContentRevisionIndex.RootSchemaVersion` を internal で足した。
  4. AC-3 の (iii)（取得の後・区間の前の停止）を作るため、供給に test 用の seam `AfterAcquiredForTest` を足した（D-7 の保留点 `InstallHoldForTest` とは別）。
  5. 供給・loader・供給元の offline の test は、§5 の `Tests/BuildContent/Distribution/`・`Tests/ContentResolution/` ではなく `Tests/Editor/Build/Units/` に置いた（fake の native と session の internal に届く asmdef がそこだけ。asmdef の参照は足していない）。
  6. S4-4b-1 の test「単位を足す member が無い」は D-1 と矛盾するので、`LayersAndSession_AddUnitsOnlyThroughTheAppendMembers_AndRemoveNone`（追加の member は `AppendUnits`・`AppendUnitsInSection`・`AttachUnitSupply` だけ、除く member は無い）に変えた。
  7. `VerifyAppendInsideLease` の引数は（登録済みの検証結果, 足す単位）。祖先は両方の和で確かめ、hash は足す単位だけ。
  8. S4-4b-1 の Play の case の部品（`BuildCore`・`AcquireSide`・`RecordCutoff`・`MaterialTexture`・`TextureOf`・`Describe`・`QuietGameBootstrap`）を internal にして共有し、`ContentUnitRun.FromEnvironment` に環境変数の頭（`S44B1`/`S44B2`）の引数を、log の捕捉に印の行（`[osm-mark] `）の計数を足した。
  9. 公開の `ContentUnitAcquisition.AcquireAsync` は、写しを書いた後に必ず cache を読み直す（写しの予約が選んでいない単位を追い出すと、写しの前の読みが Whole を返していた。`CacheState_IsReadAgainAfterTheIndexCopyEvictsUnchosenUnits`）。
- 起点 filter（§5）: 849 件中 848 件成功、1 件失敗（`SceneDirectorTelemetryTests.BodyFailure_IsReplacedByExistingSpanAlertFailure`。この slice は触っていない。単独で流すと成功し、順序に依る。原因は調べていない）。
- 機械検査: `pwsh tools/contract-audit.ps1` errors 0。`pwsh tools/docs-audit.ps1` errors 0（警告 2 件は別の HANDOFF の既存の物）。
- 流していない物: 全 EditMode 回帰（判定 C）。

### 動作確認

run id `b-opcheck-1`（commit `e2fa2749`、2026-12-04、driver `tools/s44b2-content-unit-demand.ps1`）。Build・Acquire・R1・R2・R3 の 5 case が全て XML で Passed 1/1（driver の終了 0）。合否は書かない。下は生の観測と、§5 の導出の規則の期待との差。

- **初回確認の問い（§5「未知の操作経路」）:** batch（`-nographics`）の test の中の Play で、thread pool の取得から main thread へ戻って追加の区間が走った（R1 の 2 つの組が区間に 1 回ずつ入り、native の登録が起きた）。R3 の、Play を出た後に worker を進め、同じ process でもう一度 Play に入る形も通った。Phase A へ返す条件には当たらなかった。
- **Build:** 終了の stall（[Harness README](../../tools/Harness/README.md#unity終了時の既知native-stallと調査の停止規則)）。XML は完成（Passed 1/1）。`Test run completed` の後に Unity の process（1 thread、CPU が増え続ける）が約 2 時間残り、CIM で command line・作成時刻（case の開始の 1 秒後）・親（その run の `run-tests.ps1` の pwsh）を確かめてから止めた。停止の note は run の `base/Build/1/runner-1/forced-stop-note.txt`。他の 4 case に stall は無い。固定値: Scene の probe は Boot `boot`/101、U1 `u1`/201、U2 `u2`/301。texture は TexCommon 8x4（`b5d3b503`）、TexU1 4x4（`07b1aab0`）、TexU2 4x8（`8c601dab`）。U1・U2 の material の texture は TexCommon と同じ hash。
- **Acquire:** root A・C は `Partial`、root B は `Whole`。root B の `u2` の `transport.json` の open は 2 回。
- **R1:** 遮断の確認は全 asset で読めない。登録の直前の root A は {Boot, common}、終わりは全 5 単位。8 つの要求（Boot と (a)〜(c) の 7）が全て成功し、索引の digest は全て `cc9c0295…`、候補の revision は要求の key の単位の identity（U1 `43671f23…`、U2 `fb0cce96…`）。組の記録は [{Group, U1} 成功・区間 1・登録 2]、[{U2} 成功・区間 1・登録 1] の 2 つ。`group`・`u1` の照会（seq 8・16）は (a) の始め（seq 7）の後、`u2` の照会（seq 42）は `TexU2` の始め（seq 41）の後。Play の中に `common`・`boot` の照会と open は無く、索引の open は 0。`u2` の content の file は Build の一覧の全てが 1 回ずつ開かれ、`u2` の `transport.json` は 2 回（Group・U1 も各 2 回）。途中の観測（seq 49）: 包みが止まっていて、3 つの要求はどれも終わっておらず、`u2` は未登録（`u2` の登録は seq 58、3 つの要求の終わりは seq 59〜61）。値は fixture の固定値と等しく（Scene 101・201・301、TexU1・TexU2 の hash、U1・U2 の material は TexCommon）、`ProbeState`・`GroupData` の同一性は真で書いた値（7001・7002）を probe から読めた。native の一覧は追加の前 2・close の前 5・close の後 0。解除の順は U2・U1・Group・Boot・common。登録中の `u2` の `TryAcquireDelete` は拒否、Play の後は全て通る。窓の Error・Exception は 0/0、印の行は始め・終わりとも 1。
- **R2:** 組の記録は 0。登録の順は common・Boot・Group・U2・U1、解除はその逆。要求の答えと値は R1 と同じ。Play の中の照会と open は 0。一覧は登録の後 5・close の後 0。窓は 0/0、印の行は 1/1。
- **R3:** 遮断の確認は全 asset で読めない。登録の直前の root C は {Boot, common}。保留点に 464 frame で達し、保留中の一覧は 2、保留中の `u2` の `TryAcquireDelete` は拒否。worker は上限の前に 223 frame で終わった。組の記録は [{U2} 停止・区間 0・登録 0] の 1 つ。停止の後の一覧は 0、gate の登録と保留の台帳は無し、全単位の `TryAcquireDelete` が通る。`TexU2` の要求は `ContentResolutionException`・`CandidatePreparationFailed`、内の例外は `OperationCanceledException`（「The unit supply of the content directory session has stopped.」）。同じ process の 2 回目の Play の `SceneU2` は成功（値 301、material は TexCommon）、close の後の一覧は 0。2 つの窓とも 0/0、印の行は 1/1。
- **期待との差（判定 C が読む）:**
  1. 導出 (5) の「`Boot` の Scene の probe の値と `ProbeState` の `EntityId` は追加の前と同じ」: probe の値は追加の前後とも 101 だが、record の `bootProbe` の `stateEntityId` は前後とも 0（Boot の Scene の probe は `ProbeState` を参照していないので、この欄は同一性の材料にならない）。`ProbeState` の同一性は別の欄（`identities` の driver と probe が同じ `EntityId`、`sameState`）で真。
  2. R3 の record の `requests` に `TexU2` の要求の entry が 2 つある（同じ内容）。test の書き出しが Play の中と Play の後の 2 回 entry を足すため（test の不具合。製品の要求は 1 つで、事象の列の `request-start`/`request-end` は 1 組）。
  3. R3 の終わりの root C の installed に `u2` がある（worker が停止の前に取得を終えていた。組は区間に入っていない）。導出の規則はこの欄を見ない。
- 証拠の場所（B の手元。上げていない）: run の外部 root の `units/rec/`（build・acquire・r1・r2・r3 の JSON）、`TestResults/scenario/s44b2/b-opcheck-1/`（XML・Unity の log・driver の jsonl・Build の停止の note）。

### 差し戻しの B 1 巡目（2026-12-05）

- 担当: Anthropic の、Phase B と同じ model の新しい session。独立性制約あり（owner 受容）。
- 開始の照合: HEAD は起動指示の `f2e173bf` と一致し、作業ツリーは clean。`e2fa2749..f2e173bf` の差分は本書だけ。
- 修正 commit: `383b34e3`（親 `f2e173bf`。rebase なし。Runtime 2 file、test 3 file）。指摘は §7 の番号で指す。
  - C-F1: `ContentDirectorySession.StopSupply` の最初で受付を止め（`_accepting = false`）、その後に供給を止めて追加の待ちを起こす。停止の 4 経路（`StopAndDrainAsync`・`BeginSynchronousShutdown`・`CompletePlayStop`・`BeginStop`）は全て `StopSupply` を通るので、各経路の `StopSupply` の後の `_accepting = false` は消した。単位でない session では `_supply` も追加の待ちも無いので、受付を止める時点が `StopSupply` の中に移るだけで、観測できる違いは無い（N6）。
  - C-F2: `ContentUnitSupply.EnsureRegisteredAsync` の合流を、走っている組の記録の状態が `Running` の時だけにした（§7 の修正の方向のとおり）。終わった組の単位を求める要求は待ちの列に入り、worker が次の組で取り直す（`_running` が残っている間は worker が動いているので、新しい worker は要らない）。
  - C-F3: DR-1 のとおり、R1・R2 で `Boot` の Scene の後・(a) の前に driver が `ProbeState` を key で要求して handle を close まで保持し、(c) の後に同じ物を観測する。record の新しい欄 `heldState`（前: `seqBefore`・`loaded`・`entityIdBefore`・`tagBefore`・`valueBefore`・`runtimeBefore`。後: `seqAfter`・`aliveAfter`（`!= null`）・`entityIdAfter`・`tagAfter`・`valueAfter`・`runtimeAfter`。(b) の driver の `driverEntityId` と `SceneU1` の probe の `probeEntityId`、参照の同一性 `sameAsDriver`・`sameAsProbe`）。この要求は `requests` に label `held.ProbeState`、`identities` に `held.before`・`held.after` として入る。fixture の asset は変えていない。
  - C-F4: R3 の Play の後に `texU2.Result` を `requests` へ足し直す行を消した（entry は `AssetAsync` が始めに足した物で、終わりの値もその entry に入る）。
- test（`Tests/Editor/Build/Units/ContentUnitDemandTests.cs`）:
  - C-F1: `StopDuringTheAppendWait_EndsTheWaitingLoadWithoutTheNativeLoad_AndRunsNoSection` を停止の経路を引数にした 4 case（`BeginStop`・`CompletePlayStop`・`BeginSynchronousShutdown`・`StopAndDrainAsync`）にした。どれも、停止の呼び出しが返った時に待ちの load が終わっていて（受付の拒否 `DirectoryNotRegistered`）、common の native の load の回数が増えず、区間に入った回数が 0、`u2` の登録が 0、終わりに gate の予約が残らないことを見る。
  - C-F2: `ARequestRightAfterTheBatchFailed_DoesNotJoinTheFinishedBatch_AndSucceedsInTheNextBatch`。`u2` の組を区間の検査（native の id の重なり）で失敗させ、Boot の発行中の load を放す呼び出しの中で、区間が組を失敗で終えた（Finish の）後に同期に再開する待ちの load の継続から、同じ `u2` を要求する。要求の時点の組の状態が `Failed` であること、その要求が 2 つ目の組で成功し、組の記録が [Failed, Succeeded] であることを見る。**窓の決定性:** main thread の側（Finish の後に要求を出すこと）は決定的に作れた。worker の thread が `_running` を外す時機（thread pool の継続）は test から止められないので、直す前の code がこの test で必ず落ちるとは言えない（落ちる時は合流した待ち手が終わらず、安全網の token の取消（30 秒）で落ちる。時間で合否を決めない）。直す前の code に対してこの test は流していない。
- 起点 filter（§5）: `pwsh tools/run-tests.ps1 -Filter '<§5 の 7 つの名前を | でつないだ正規表現>'`（修正 commit と同じ作業ツリー、commit の前）。853 件全て成功（step `passed`・exit 0、XML の failed 0・inconclusive 0。前回から増えた 4 件は上の C-F1 の 3 case と C-F2 の 1 件）。前回 1 件落ちた `SceneDirectorTelemetryTests.BodyFailure_IsReplacedByExistingSpanAlertFailure` は今回は成功した。
- 機械検査: `pwsh tools/contract-audit.ps1` errors 0・warnings 0。`pwsh tools/docs-audit.ps1` errors 0・warnings 2（別の HANDOFF の既存の物。§7 の進行役への連絡の §0 の error は `f2e173bf` で解消済み）。
- 流していない物: 全 EditMode 回帰（判定 C）。

#### 動作確認（差し戻しの B 1 巡目）

run id `b-opcheck-2`（commit `383b34e3`、2026-12-05、driver `tools/s44b2-content-unit-demand.ps1 -Head 383b34e3…`）。Build・Acquire・R1・R2・R3 の 5 case が全て XML で Passed 1/1、driver の終了 0（基盤の `case-end` は全て `ok`）。合否は書かない。下は生の観測と、§5 の導出の規則（C-F3 の欄は DR-1 の読み方）の期待との差。

- **Build:** 終了の stall（前回と同じ症状）。XML は完成（Passed 1/1、end-time 16:19:53Z）し、log に `Test run completed. Exiting with code 0 (Ok).` がある。その後 Unity の process が 1 thread で残り、20 秒で約 20 秒分の CPU が増えた。command line（checkout X の project、Build の filter）・作成時刻（case の開始の 1 秒後）・親（その case の `run-tests.ps1` の pwsh）を CIM で確かめて、Harness README の停止規則のとおり調査せずに `Terminate` で止めた（16:20:55Z）。停止の note は run の `base/Build/1/runner-1/forced-stop-note.txt`。強制終了した取得なので、この case の step の `passed` は自然終了を示さない。他の 4 case は自然終了（`terminationConfirmed`・Unity の終了コード 0）。固定値は前回と同じ: Scene の probe は Boot 101、U1 201、U2 301。texture は TexCommon 8x4（`b5d3b503`）、TexU1 4x4（`07b1aab0`）、TexU2 4x8（`8c601dab`）。索引の digest は `63da59a8…`（Build・Acquire・R1・R2・R3 で同じ）。
- **Acquire:** root A・C は `Partial`（installed は common・Boot）、root B は `Whole`。root B の `u2` の `transport.json` の open は 2 回。
- **R1:** 遮断の確認は 8 asset とも load できず、file と `.meta` も無い（GUID からの path は前回の R1 と同じく残っている。R2・R3 では空）。登録の直前の root A は {Boot, common}、終わりは全 5 単位。要求は 9 つ（Boot、`held.ProbeState`、(a)〜(c) の 7）で全て成功し、索引の digest は全て `63da59a8…`、候補の revision は要求の key の単位の identity（U1 の digest `f960c0e0…`、U2 `d709204b…`）。組の記録は [{Group, U1} 成功・区間 1・登録 2]、[{U2} 成功・区間 1・登録 1] の 2 つ。`group`・`u1` の照会（seq 12・20）は (a) の始め（seq 11）の後、`u2` の照会（seq 46）は `TexU2` の始め（seq 45）の後。Play の中に `common`・`boot` の照会と open は無く、索引の open は 0。`u2` の content の file は Build の一覧の 9 つが 1 回ずつ開かれ、`transport.json` は 2 回。途中の観測（seq 53、122 frame）: 包みが止まっていて（seq 50）、3 つの要求はどれも終わっておらず、`u2` は未登録（`u2` の登録は seq 62、3 つの要求の終わりは seq 63〜65）。値は fixture の固定値と等しい（Scene 101・201・301、TexU1・TexU2 の hash、U1・U2 の material は TexCommon）。`sameState` の `ProbeState`・`GroupData` は同一で、書いた値（7001・7002）を probe から読めた。**`heldState`（DR-1）:** 前（seq 9）は読めて `EntityId` 1099511667618・tag `common-state`・値 11・runtime 0、後（seq 67）は `!= null` で `EntityId` 1099511667618・値 11・runtime 7001（(b) で書いた値）。(b) の driver と `SceneU1` の probe の `EntityId` も 1099511667618 で、`sameAsDriver`・`sameAsProbe` は真。Boot の Scene の probe の値は追加の前後とも 101。native の一覧は追加の前 2・close の前 5・close の後 0。解除の順は U2・U1・Group・Boot・common。登録中の `u2` の `TryAcquireDelete` は拒否、Play の後は全て通る。窓の Error・Exception は 0/0、印の行は始め・終わりとも 1。
- **R2:** 遮断の確認は 8 asset とも読めない。組の記録は 0。登録の順は common・Boot・Group・U2・U1、解除はその逆。要求の答えと値は R1 と同じ（9 つ。`heldState` は前後とも `EntityId` 1099511667609・値 11、後の runtime 7001、`sameAsDriver`・`sameAsProbe` は真）。Play の中の照会と open は 0。一覧は登録の後 5・close の前 5・close の後 0。窓は 0/0、印の行は 1/1。
- **R3:** 遮断の確認は全 asset で読めない。登録の直前の root C は {Boot, common}。保留点に 504 frame で達し、保留中の一覧は 2、保留中の `u2` の `TryAcquireDelete` は拒否。worker は上限の前に 283 frame で終わった。組の記録は [{U2} 停止・区間 0・登録 0] の 1 つ。停止の後の一覧は 0、gate の登録と保留の台帳は無し、全単位の `TryAcquireDelete` が通る。`requests` の `TexU2` の entry は 1 つ（C-F4）で、`ContentResolutionException`・`CandidatePreparationFailed`、内の例外は `OperationCanceledException`（「The unit supply of the content directory session has stopped.」）。同じ process の 2 回目の Play の `SceneU2` は成功（値 301、material は TexCommon）、close の後の一覧は 0。2 つの窓とも 0/0、印の行は 1/1。
- **期待との差（判定 C が読む）:**
  1. Boot の Scene の probe の `stateEntityId` は前回と同じく前後とも 0（Boot の probe は `ProbeState` を引かない）。導出 (5) の `ProbeState` の `EntityId` は DR-1 のとおり `heldState` で読む欄で、上のとおり前後で等しい。
  2. R1・R2 の `requests` に (a)〜(c) の外の要求 `held.ProbeState` が 1 つ増えた（DR-1 が求める保持の要求。owner は `Manual`、候補は `common` の単位）。導出 (4) の「(a)〜(c) の 6 つの要求」はこの entry を含まない。
  3. R3 の終わりの root C の installed に `u2` がある（前回と同じ。§7 で設計どおりと読まれた）。
- 証拠の場所（B の手元。上げていない）: run の外部 root の `units/rec/`（build・acquire・r1・r2・r3 の JSON）、`TestResults/scenario/s44b2/b-opcheck-2/`（`evidence/<case>/1/` の record の写し、`base/` の XML・Unity の log・step、driver の jsonl、Build の停止の note）。

### 差し戻しの B 2 巡目（2026-12-05）

- 担当: Anthropic の、Phase B と同じ model の新しい session。独立性制約あり（owner 受容）。
- 開始の照合: HEAD は起動指示の `e293c91c1e5bf5f7b73f5c24d5e63e3715170c5c` と一致し、作業ツリーは clean。`383b34e3..e293c91c` の差分は本書だけ。PR の状態ブロックは進行の条件により読んでいない（照合は進行役）。
- 修正 commit: `139d3cfe`（親 `e293c91c`。rebase なし。test 1 file だけ。Runtime は変えていない）。
  - J-F1（B 適応。§6 の B 適応 6 と同じ種類）: S3-2 の `ContentOverlaySessionTests.SessionAndLayers_HaveNoMemberToAddOrRemoveALayer` を、D-1・D-5 の契約に合わせて `SessionAndLayers_HaveNoMemberToRemoveALayer_AndAddOnlyThroughTheUnitAppendMembers` に直した（重複を消さずに直した。S4-4b-1 の `LayersAndSession_AddUnitsOnlyThroughTheAppendMembers_AndRemoveNone` は public・internal の member だけを見るのに対し、この test は private を含む全ての member と `Push`・`Pop` の verb、層の field の全てを見るので、残す方が検査が広い）。(i) 層を外す verb（`Remove`・`Detach`・`Pop`）の member は 0。(ii) 層を足す verb（`Add`・`Attach`・`Push`・`Insert`・`Append`）の member は、session が `AppendUnitsInSection`・`AttachUnitSupply`、層が `AppendUnits` と完全に一致する（verb の判定は元の test と同じ: 名前の頭、または `<verb>Layer`・`<verb>Overlay` を含む）。(iii) 層の instance の field（型が `ContentDirectoryLayers`・`Layer[]`・`List<Layer>`）は在り、copy-on-write の公開の列 `ContentDirectoryLayers._published` を除いて readonly（session の `_layers` と解除の台帳 `_ledger`）。static の `_pendingRollback` を見ない理由は元の comment のまま。
  - 同じ「member が無い」形の test の確認: `Tests/` の `GetMethods(` と `DeclaredOnly` の grep で当たるのは、この 2 つの test と、初期化子の発見（`ContentUnitCases.cs:445`・`ObservationReloadTests.cs:112`。`RuntimeInitializeOnLoadMethod` の有無を見るだけ）で、他に直す物は無い。
  - 失敗 2（`SourceClosurePublishTests`）は §7 の扱いのとおり直していない。
- test: `pwsh tools/run-tests.ps1 -Filter 'OneStarMaker.Tests.Editor.Build.ContentOverlaySessionTests|OneStarMaker.Tests.Editor.Build.Units'`（修正 commit と同じ作業ツリー、commit の前、main checkout、sandbox の外）。invocation `2d4f8527-fdd3-4e02-a303-373879ed82c3`。XML の root result `Passed`・113 件（passed 113、failed 0、inconclusive 0、skipped 0）、直した test は `Passed`。step は `passed`・exit 0。Unity は自然終了した（終了の stall は無かった。background の `run-tests.ps1` が exit 0 で返った）。XML と log は main checkout の `TestResults/<invocation id>/` にあり、上げていない（判定 C の証拠ではない）。
- 機械検査: `pwsh tools/contract-audit.ps1` errors 0・warnings 0（検査 1〜9）。`pwsh tools/docs-audit.ps1` errors 0・warnings 2（別の HANDOFF の既存の物）。
- 動作確認（Play の検証の driver）: 流していない。修正は test の 1 file だけで、Play の検証の case と Runtime を変えていない（§0 の票の条件のとおり）。
- 流していない物: 全 EditMode 回帰と Play の検証（判定必須。判定 C の実行担当）。
- Phase A へ返す条件: 当たらない（test の主張を凍結済みの D-1・D-5 に合わせただけで、状態・依存・所有者・寿命・公開 API を変えていない）。

### 差し戻しの B（C' 1 巡目。2026-12-05）

- 担当: Anthropic の、Phase B と同じ model の新しい session。独立性制約あり（owner 受容）。
- 開始の照合: HEAD は起動指示の `9b1ec842f33c7685b92fd834d45713cd11796e3c` と一致し、作業ツリーは clean。implementation head `139d3cfe` は HEAD の祖先で、`139d3cfe..9b1ec842` の差分は本書だけ。PR #240 の状態ブロックの `引き継ぐ commit`（`9b1ec842`）と implementation base / head（`22ea0570` / `139d3cfe`）は §0 と一致した。
- 修正 commit: `a280ffaf`（親 `9b1ec842`。rebase なし。test 1 file だけ。Runtime は変えていない）。指摘は §8 の番号で指す。
  - CP-1（B 適応。凍結済みの §2.10「破棄されうる `UnityEngine.Object` の判定は `== null` / `!= null`」を満たす修正で、状態・依存・所有者・寿命・公開 API を変えない）: `ContentUnitDemandCases.cs` の `HeldAfter` の `sameAsDriver`・`sameAsProbe` と、`SameStateAsync` の `sameInstance` の `ReferenceEquals` 3 か所を Unity の `==` にした。`state != null`（`HeldAfter`）と `driver != null && throughProbe != null`（`SameStateAsync` の囲む if）を先に確かめる形は元のまま。生きている 2 つの物では `==` は参照の同一性と同じ答えで、片方が破棄済みなら偽になるので、破棄済みの物を同じ実体として記録しない。`throughBoot` が破棄済みの時は `throughBoot == null` の側（比べない）に入り、同じ実体とは記録しない。record の欄と導出の規則の読み方は変えていない。
  - 同じ形の確認: 本スライスの base..head で変わった `.cs` の `ReferenceEquals` は、上の 3 か所の他に Runtime の 5 か所（`AssetManagement.ContentDirectory.cs:33`、`ContentDirectorySession.cs:226`・`:603`、`ContentRevisionGate.cs:141`・`:327`）と `ContentUnitCases.cs:397` に当たった。Runtime の 5 か所は session・供給・completion・gate の登録の C# の型で、`UnityEngine.Object` ではない。`ContentUnitCases.cs:397`（`entry.sameInstance = ReferenceEquals(driver, throughProbe);`。`ProbeState` の同一性）は同じ形だが、この行は S4-4b-1 の `c4b0e163` のままで本スライスでは変えていない（base..head の diff にこの行は無い）ので直していない（事実だけ書く）。
- test: `pwsh tools/run-tests.ps1 -Filter 'OneStarMaker.Tests.Editor.Build.Units'`（修正 commit `a280ffaf` の main checkout、sandbox の外）。invocation `1b5cc475-302e-4c29-b131-a7e5dcb3a4cd`。step は `passed`・exit 0。XML の root result `Passed`・87 件（passed 87、failed 0、inconclusive 0、skipped 0）。log に `error CS` は無く、`Test run completed. Exiting with code 0 (Ok).` の後に Unity は自分で終わった（step の process の終了コード 0）。この filter は変えた file（`Tests/Editor/ContentUnits/`）の test を含まないが、同じ process で全 assembly を compile するので compile の確認を兼ねる。
- 機械検査（修正 commit `a280ffaf`）: `pwsh tools/contract-audit.ps1` errors 0・warnings 0（検査 1〜9）。`pwsh tools/docs-audit.ps1` errors 0・warnings 3（検査 3。本書・`DEBUG_COMMAND_VISION.md`・`PLAY_CONTENT_RESOLUTION_PROGRAM.md` の §7・§8 が両方埋まっている。本書の分は C' の記録が入って新しく出た物で、harvest の頃合いを知らせるだけ）。

#### 動作確認（差し戻しの B（C' 1 巡目））

run id `b-opcheck-3`（commit `a280ffaf`、2026-12-05、driver `pwsh tools/s44b2-content-unit-demand.ps1 -RunId b-opcheck-3 -Head a280ffaf…`）。Build・Acquire・R1・R2・R3 の 5 case が全て XML で Passed 1/1、driver の終了 0（基盤の `case-end` は全て `ok`、`restore` は全て一致）。合否は書かない。下は生の観測と、§5 の導出の規則（`heldState` は DR-1 の読み方）の期待との差。

- **Build:** 終了の stall（前 2 回と同じ症状）。XML は完成（Passed 1/1、end-time 21:04:05Z）し、log に `Test run completed. Exiting with code 0 (Ok).` がある。その後 Unity の process が 1 thread で残り、20 秒で約 20 秒分の CPU が増えた。command line（checkout X の project、Build の filter）・作成時刻（case の開始の 1 秒後）・親（その case の `run-tests.ps1` の pwsh）を CIM で確かめて、Harness README の停止規則のとおり調査せずに `Terminate` で止めた（21:04:52Z）。停止の note は run の `base/Build/1/runner-1/forced-stop-note.txt`。強制終了した取得なので、この case の step の `passed` は自然終了を示さない。他の 4 case は自然終了（`terminationConfirmed`・Unity の終了コード 0）。固定値は前回と同じ: Scene の probe は Boot 101、U1 201、U2 301。texture は TexCommon 8x4（`b5d3b503`）、TexU1 4x4（`07b1aab0`）、TexU2 4x8（`8c601dab`）、U1・U2 の material の texture は TexCommon と同じ hash。索引の digest は `17722623…`（Build・Acquire・R1・R2・R3 で同じ）。
- **Acquire:** root A・C は `Partial`（common・Boot を取得）、root B は `Whole`（全 5 単位）。
- **R1:** 遮断の確認は前回と同じ形（8 asset とも load できない）。登録の直前の root A は {Boot, common}、終わりは全 5 単位。要求は 9 つ（Boot、`held.ProbeState`、(a)〜(c) の 7）で全て成功。組の記録は [{Group, U1} 成功・区間 1・登録 2]、[{U2} 成功・区間 1・登録 1] の 2 つ。途中の観測（seq 53、125 frame）: 包みが止まっていて、3 つの要求はどれも終わっておらず、`u2` は未登録。値は fixture の固定値と等しい。**CP-1 で変えた欄:** `sameState` の `ProbeState`・`GroupData` の `sameInstance` は真で、書いた値（7001・7002）を probe から読めた。`heldState` は前（seq 9）が読めて `EntityId` 1099511667618・tag `common-state`・値 11・runtime 0、後（seq 67）が `aliveAfter` 真・`EntityId` 1099511667618・値 11・runtime 7001、driver と probe の `EntityId` も 1099511667618 で、`sameAsDriver`・`sameAsProbe` は真。native の一覧は追加の前 2・close の前 5・close の後 0。登録中の `u2` の `TryAcquireDelete` は拒否（`RevisionBusy`）、Play の後は全て通る。窓の Error・Exception は 0/0、印の行は始め・終わりとも 1。`problems` は空。
- **R2:** 組の記録は 0。要求の答えと値は R1 と同じ（9 つ。`sameInstance` は 2 つとも真、`heldState` は前後とも `EntityId` 1099511667609・値 11、後の runtime 7001、`sameAsDriver`・`sameAsProbe` は真）。一覧は登録の後 5・close の前 5・close の後 0。窓は 0/0、印の行は 1/1。
- **R3:** 登録の直前の root C は {Boot, common}。保留点に 502 frame で達し、保留中の一覧は 2、保留中の `u2` の `TryAcquireDelete` は拒否。worker は上限の前に 286 frame で終わった。組の記録は [{U2} 停止・区間 0・登録 0] の 1 つ。停止の後の一覧は 0、gate の登録と保留の台帳は無し、全単位の `TryAcquireDelete` が通る。`TexU2` の要求は `ContentResolutionException`・`CandidatePreparationFailed`、内の例外は `OperationCanceledException`（「The unit supply of the content directory session has stopped.」）。同じ process の 2 回目の Play の `SceneU2` は成功。2 つの窓とも 0/0、印の行は 1/1。`heldState`・`sameState` は R3 では使わない（空・未読込のまま。前回と同じ）。
- **前回（`b-opcheck-2`、`383b34e3`）の record との機械の突合:** 5 つの record を欄ごとに比べ、revision の文字列・content の file 名・byte 数・build の時間（新しい build で変わる物）を除くと差は 0 件（R2 は除く前から 0 件）。
- **期待との差（判定 C が読む）:** 前回の §6「動作確認（差し戻しの B 1 巡目）」の 1〜3 と同じ（Boot の probe の `stateEntityId` は前後とも 0、R1・R2 の `held.ProbeState` の要求、R3 の終わりの root C の installed に `u2`）。新しい差は無い。
- 証拠の場所（B の手元。上げていない）: run の外部 root の `units/rec/`、`TestResults/scenario/s44b2/b-opcheck-3/`（`evidence/<case>/1/` の record の写し、`base/` の XML・Unity の log・step、driver の jsonl、Build の停止の note）。`-Filter` の XML・log は main checkout の `TestResults/1b5cc475-302e-4c29-b131-a7e5dcb3a4cd/`。
- 流していない物: 全 EditMode 回帰と、判定 C としての Play の検証（判定必須。判定 C の実行担当）。
- Phase A へ返す条件: 当たらない。

### 差し戻しの B（外部実装レビュー 1 巡目。2026-12-05）

- 担当: Anthropic の、Phase B と同じ model の新しい session。独立性制約あり（owner 受容）。
- 開始の照合: HEAD は起動指示の `44a925fcf37683977ec2cf6b62cdbba29c2e83c5` と一致し、作業ツリーは clean。implementation head `a280ffaf` は HEAD の祖先で、`a280ffaf..44a925fc` の差分は本書だけ。PR #240 の状態ブロックの `引き継ぐ commit`（`44a925fc`）と implementation base / head（`22ea0570` / `a280ffaf`）は §0 と一致した。
- 修正 commit: `336f2005`（親 `44a925fc`。rebase なし。Runtime 1 file、test 1 file）。指摘は §7「外部実装レビュー 1 巡目」の番号で指す。
  - 指摘 1（B 適応。D-4 の受け渡しの物の状態で lease の持ち主を決める規則を、凍結済みの 3 状態と「放棄」のまま例外経路にも当てた不具合修正で、状態・依存・所有者・寿命・公開 API を変えない）: `ContentUnitSupply.RunBatchAsync` の `_postToMain` の呼び出しを try で囲み、例外の時は `_sync` の中で受け渡しの物が `HandedToMain` なら `Abandoned` に替え、替えた時だけ worker がその場で取得の lease を返し、組を `Failed`（渡す口の例外）で終えて return する。替えられなかった時（停止が先に `Abandoned` にした、または口が継続を同期に走らせて区間が `SectionOwned` にした）は奪わず、今までどおり `batch.Done` を待つ（lease と組の終わりはその側が持つ）。口が継続を保存してから投げた場合、後で走る継続は `RunSectionAsync` の最初の確認で `Abandoned` を見て何もしない（`BeginAppendWait` にも入らない）。成功経路・同期の区間・停止の経路は変えていない。
  - 指摘 2: 直していない（§7 の決定記録 DR-2）。
- test（`Tests/Editor/Build/Units/ContentUnitDemandTests.cs`）: `DispatchToTheMainThreadThrows_ReturnsTheLease_FailsTheRequest_AndALateContinuationDoesNothing` を、渡す口が (i) 継続を受け取らずに投げる（`false`）、(ii) 継続を保存してから投げる（`true`）の 2 case で足した。口は最初の 1 回だけ投げ、2 回目からは test の main thread の `SynchronizationContext` へ渡す。見る物: `EnsureRegisteredAsync` が渡す口の例外そのもので終わる、worker が終わる（`WhenWorkerDoneAsync` の後 `IsWorkerRunning` が偽）、組の記録が `Failed`・区間 0・登録 0、fake の native の log に登録の行が増えない、`u2` の `TryAcquireDelete` が通る。(ii) では保存した継続を後から走らせても log が増えず、`u2` は未登録で区間 0 のまま。最後に同じ供給で `u2` を要求し直すと次の組で成功し、`u2` の native の登録はちょうど 1 回（供給が塞がらない）。直す前の code に対してこの test は流していない（直す前は例外が `RunAsync` の catch に届いて組を `Failed` で終えるだけで lease を返さないので、`TryAcquireDelete` の assert で落ちるはずだが、流して確かめてはいない）。
- 起点 filter（§5）: `pwsh tools/run-tests.ps1 -Filter '<§5 の 7 つの名前を | でつないだ正規表現>'`（修正 commit と同じ作業ツリー、commit の前、main checkout、sandbox の外）。invocation `a822611b-8ba3-44c6-baf9-8b5adf4a7e89`。XML の root result `Passed`・855 件（passed 855、failed 0、inconclusive 0、skipped 0。前回の 853 件から増えた 2 件は上の 2 case）。step は `passed`・exit 0。log に `error CS` は無く、`Test run completed. Exiting with code 0 (Ok).` の後に Unity は自分で終わった（`run-tests.ps1` が自分で exit 0 で返った。終了の stall は無かった）。XML と log は main checkout の `TestResults/<invocation id>/` にあり、上げていない（判定 C の証拠ではない）。
- 機械検査（修正 commit と同じ作業ツリー）: `pwsh tools/contract-audit.ps1` errors 0・warnings 0（検査 1〜9）。`pwsh tools/docs-audit.ps1` errors 0・warnings 3（検査 3。本書・`DEBUG_COMMAND_VISION.md`・`PLAY_CONTENT_RESOLUTION_PROGRAM.md`。前回と同じ）。
- 動作確認（Play の検証の driver）: 流していない。Play の検証の case と driver は変えていない。変えた供給の経路は成功経路と停止の経路の挙動を変えず、Play の検証で渡す口が例外になる形は作れない（§0 の票の条件のとおり）。
- 流していない物: 判定 C の (1)（OD-2 の起点 filter）と (2) Play の検証（判定必須。判定 C の実行担当）。
- Phase A へ返す条件: 当たらない（D-4 の状態の規則を例外経路に当てただけで、新しい状態・所有者・寿命・公開 API は無い）。

## 7. Phase C

### 発見 C 1 巡目（2026-12-05）

- 種別: 発見 C。GO 判定はしない。
- 対象: base `22ea0570`・implementation head `e2fa2749` の commit の差分（`git diff 22ea0570 e2fa2749`。Runtime 20 file、test 15 file、driver 1）と §6 の動作確認の観測。evidence bundle は使っていない（未生成。発見 C は commit で固定した差分で行った）。
- 担当: Anthropic の、Phase B と同じ model の新しい session。独立性制約あり（owner 受容）。
- 開始の照合: HEAD は起動指示の `00fb39fc` と一致し、作業ツリーは clean。`e2fa2749` は HEAD の祖先で、`e2fa2749..HEAD` の差分は本書だけ。PR の状態ブロックは進行の条件により読んでいない（照合は進行役）。
- 実行した検査: `pwsh tools/contract-audit.ps1` は errors 0・warnings 0。`pwsh tools/docs-audit.ps1` は errors 1・warnings 2。error は本書の §0 の 37 行（検査 2「公開面が手元層（git 管理外）を参照している」）で、進行役が `00fb39fc` で書いた進行の条件の行（実装の差分ではない。§6 の時点の docs-audit は 0）。warnings は別の HANDOFF の既存の物。変更・追加した `.cs` の先頭の `#nullable enable` と、`record` の型・`Task.Delay`・`Thread.Sleep`・`ZLogger` の追加は grep で 0 件。
- 流したテスト: なし。下の指摘で差し戻しが決まったので、起点 filter も判定必須テストも流していない。指摘は全て code の行と順序で示した（C-F1 は UniTask の継続が同期で走ることを package の source で確かめた）。修正後の head で B が起点 filter を流す。
- 構造適合: §3 の責務と実際の member は一致する（供給・層・session・gate・取得・検証・供給元・準備・route・loader）。asmdef の参照の追加は無く、Editor の API は Runtime に無い。行数は計画より多い（`ContentUnitSupply.cs` 473（計画 約 260）、`ContentDirectoryLayers.cs` 574（約 490。500 を越えた）、`ContentDirectorySession.cs` 680（約 630）、`ContentRevisionGate.cs` 440（約 370））。層の増分は `AppendUnits` と、その検査の部品（`NativeIds`・`AppendResult`）で、変わる理由は単位の層の登録と検査の 1 つなので、分けない。供給の増分は入れ子の状態の型（受け渡し・待ち手・組・保留点）と観測の記録で、責務は 1 つ。どれも阻害しない。
- §6 の B 適応 1〜9: 全て B 適応として受け入れる（設計の逸脱ではない）。1 は D-8 の「`Provider` は null」と字面が違うが、internal の getter で、単位の session に route を作る今の呼び手は `Provider` を読まないので意味は変わらない。
- §6 の動作確認の期待との差: 1 は C-F3（証拠の欠落。決定記録 DR-1）。2 は C-F4。3（R3 の終わりの root C に `u2` が在る）は設計どおり。保留点は取得と lease の中の検証の後に在り（D-7）、install は完了した物で半端ではなく（N2）、導出の規則はこの欄を見ない。
- §6 の起点 filter の 1 件の失敗（`SceneDirectorTelemetryTests.BodyFailure_IsReplacedByExistingSpanAlertFailure`）: この slice の変更集合に SceneSystem の file は無い。判定 C の全 EditMode 回帰で見る。阻害の根拠は無い。

#### 現在の問いを阻害する指摘

| # | severity・category | 指摘 | 違反する条件 | 一次証拠 | 修正先 |
|---|---|---|---|---|---|
| C-F1 | major・semantic | Play 停止と同期の終了で、追加の待ちの load が受付の拒否を受けずに native へ渡る | D-5（待たされた load は session が止まると待ちから戻り、受付を確かめ直し、止まっていれば native へ渡らない）、D-11、AC-6 の (iii)、N5 | 下の C-F1 | B 適応 |
| C-F2 | major・semantic | 終わった組に後から合流した待ち手が、成功も失敗も受けずに残る | D-7 の失敗の伝え方（組が失敗すれば全ての待ち手が失敗し、後の独立の要求は新しい組で取り直す。停止で終わった待ち手は停止の失敗を受ける）、P4 | 下の C-F2 | B 適応 |
| C-F3 | major・証拠 | AC-P1 の「`ProbeState` は `Boot` と `SceneU1` から同じ 1 つの実体」「追加の後も `ProbeState` の実体は変わらない」を示す観測が record に無い | AC-P1、§5 の導出 (5)、§5「判定できない形を残さない」（必須の証拠の欠落） | 下の C-F3 | B 適応（DR-1） |
| C-F4 | minor・test | R3 の record の `requests` に、1 つの `TexU2` の要求が 2 つの entry で入る | §5「record の値の出所」「判定できない形を残さない」（1 つの要求が 2 つに読める） | `ContentUnitDemandCases.cs:426`（`AssetAsync` は始めに entry を足す）と `:220`（同じ物を `texU2.Result` でもう一度足す） | B 適応 |

- **C-F1 の一次証拠と順序:** `ContentDirectorySession.cs:653-654`（`CompletePlayStop` は `StopSupply()` の後に `_accepting = false`）、`:476`（`BeginSynchronousShutdown` も同じ順）、`:462-463`（`StopAndDrainAsync` も同じ順。AssetManagement の明示 close は先に `BeginStop` が受付を止めるので当たらないが、session の `CloseAsync`・`StopAndDrainAsync` を直接呼ぶと当たる）、`:309-313`（`StopSupply` は `EndAppendWait` で `UniTaskCompletionSource.TrySetResult` を呼ぶ）。UniTask（`com.cysharp.unitask` の `UniTaskCompletionSource.TrySignalCompletion`）は継続をその場で同期に呼び、`WaitWhileAppendingAsync`（`:316-320`）の継続も load の `async UniTask` も同期で再開する。順序: (1) 供給を付けた単位の session で、`Boot` の Scene の load を native で保留する（発行中 1）。(2) `u2` を要求し、組が main thread へ渡り、`RunSectionAsync` が `BeginAppendWait` の後に `WaitForOperationsDrainedAsync` で待つ。(3) 登録済みの単位の asset の load が `WaitWhileAppendingAsync` で待つ。(4) `AssetManagement.CompleteContentDirectoryPlayStop` → `CompletePlayStop` → `StopSupply` → `EndAppendWait` の中で (3) の load が再開し、`_accepting` がまだ真なので `EnsureAccepting` を通り、`BeginOperation`・`ResolveForLoad`・native の load を始める。(5) その後に `_accepting = false`。test の穴: `StopDuringTheAppendWait_EndsTheWaitingLoadWithoutTheNativeLoad_AndRunsNoSection`（`ContentUnitDemandTests.cs:425`）は、受付を先に止める `BeginStop` だけを通す。修正の方向: 停止の各経路で、受付を止めてから待ちを起こす（例: `StopSupply` の中で `EndAppendWait` の前に `_accepting = false`）。確かめ: 同じ test を `CompletePlayStop`・`BeginSynchronousShutdown`・`StopAndDrainAsync` の直接の呼び出しでも通す。
- **C-F2 の一次証拠と順序:** `ContentUnitSupply.cs:115-116`（合流は `_running` に単位が含まれるかだけを見て、組の記録の状態を見ない）、`:341-351`（`Finish` は状態を `_sync` の中で変え、待ち手の一覧の写しを lock の外で取って終える）、`:221-223`（`_running` を外すのは worker の thread で、`Finish` の後。区間の失敗では `Done` の継続が thread pool へ回った後）、`:161`（`Stop` は、handoff が `SectionOwned` の組の待ち手を終えない）。順序: (1) 組 `{u2}` の区間で追加が失敗し（例: AC-2 の native の id の重なり）、main thread の `RunSectionAsync` が `Finish(Failed)` で待ち手を失敗させて `Done` を終える。worker の継続（`_running = null`）は thread pool に回る。(2) 同じ main thread で、worker の継続より前に、別の loader の要求が `TexU2` を求める（`FindAsync` は同期で終わるので、`PrepareAsync` まで await を挟まない）。`HasUnit("u2")` は偽で、`_running` はまだ (1) の組なので、`AddWaiter` で合流する。(3) その待ち手は (1) の写しに入っていないので完了しない。(4) 後の `Stop` も、`_running` が外れていれば、または handoff が `SectionOwned` なら、この待ち手を終えない。要求は待ち手の token の取消でしか終わらない。worker の thread の失敗（取得の失敗、lease の中の検証の失敗）でも、`Finish` と `_running = null` の間に同じ窓がある。修正の方向: 合流は、走っている組の記録の状態が `Running` の時だけにする（`Finish` は状態の変更を `_sync` の中で先に行うので、それより後の要求は待ちの列に入り、次の組になる）。
- **C-F3 の一次証拠:** fixture の `Boot` の probe は key を持たない（`Tests/Editor/ContentUnits/Fixture/Boot/Boot.unity:153-154` の `_stateKey`・`_groupKey` は空。key を持つのは `SceneU1.unity:155-156` だけ）。`UnitProbe` は key が空なら何も引かない（`Tests/ContentUnitProbes/UnitProbe.cs:45`）。R1 の `Probe(round, "before-add"/"after-add", bootProbe)`（`ContentUnitDemandCases.cs:315`・`:336`）の `stateEntityId` は前後とも 0（§6 の期待との差 1）。`SameStateAsync` の `throughBoot` も null（`:322-323`）で、`sameInstance` は driver と `SceneU1` の probe だけを比べる。追加の前に `ProbeState` を載せて保持した物が無いので、0 と 0 の一致は何も示さない。修正の方向: DR-1 のとおり、R1・R2 とも `Boot` の Scene の後・(a) の前に、driver が `ProbeState` を key で要求して handle を保持し、`EntityId` と値を記録する。(c) の後に、保持した物が `== null` でないこと、`EntityId` と値が変わらないこと、(b) の driver と `SceneU1` の probe の `EntityId` と等しいことを記録する。fixture の asset は変えない。

#### 決定記録

- **DR-1（発見 C 1 巡目、2026-12-05。適用はこの差し戻しの後の判定 C から）:** §5 の導出 (5) の「`ProbeState` の `EntityId` は追加の前と同じ」と、AC-P1 の「`ProbeState` は `Boot` と `SceneU1` から同じ 1 つの実体」「追加の後も `ProbeState` の実体は変わらない」は、`Boot` の Scene の probe ではなく、`Boot` の Scene を載せた後・最初の追加の前に driver が key で読んで保持した `ProbeState` で読む。`Boot` の probe の値（追加の前後の比較）は今のまま使う。理由: fixture の `Boot` の probe は `ProbeState` を引かない（fixture の asset は変えない約束）ので、凍結した字面の観測元はこの fixture で値を持たない。条件が守る主張は N1 の「足す前に載せて保持している物は、追加の後も壊れない」と P2 の「状態を持つ物は 1 つ」で、追加の前に載せて保持した物はこの主張を直接に観測する。観測できない欄を観測できる欄に替えるだけで、合否の意味は変えない。

#### 後続スライスの入力

- なし。

#### 進行役への連絡（実装の指摘ではない）

- §0 の 37 行（進行の条件の取得案内の置き場）が docs-audit の検査 2 の error になる。担当は進行の条件を書き換えないので、進行役が直す。B の出口の機械検査はこの 1 件で error 1 になる。

### 発見 C 2 巡目（2026-12-05）

- 種別: 発見 C（B と発見 C の間の 2 巡目。1 巡目の差し戻しの後の head の再レビュー）。GO 判定はしない。
- 対象: implementation head `383b34e3` の修正の差分 `git diff e2fa2749 383b34e3`（Runtime 2 file、test 3 file）と、§6「差し戻しの B 1 巡目」の test・動作確認 `b-opcheck-2` の生の観測（本書の記述。record の写しは読んでいない）。evidence bundle は使っていない（未生成）。
- 担当: Anthropic の、Phase B と同じ model の新しい session。独立性制約あり（owner 受容）。
- 開始の照合: HEAD は `27276ac8e9fb7b5cebf633f3f204e95703eb7ae4` で、作業ツリーは clean。起動指示の 40 桁の値（`27276ac8a5ba…`）は repo に無い object で、先頭 8 桁 `27276ac8` だけが HEAD と一致した。PR #240 の状態ブロックの `引き継ぐ commit` も `27276ac8` で、8 桁はこの repo で 1 つの commit に決まり、他の commit を指しうる値ではないので、起動指示の後半を短縮形の展開の誤りと読み、HEAD を引き継ぐ commit とした。状態ブロックの implementation base / head（`22ea0570` / `383b34e3`）は §0 の欄と一致する。`383b34e3` は HEAD の祖先で、`383b34e3..HEAD` の差分は本書だけ。
- 実行した検査: `pwsh tools/contract-audit.ps1` は errors 0・warnings 0。`pwsh tools/docs-audit.ps1` は errors 0・warnings 2（別の HANDOFF の既存の物）。修正の差分の 5 つの `.cs` の先頭は `#nullable enable`。追加行に `record` の型・`Task.Delay`・`Thread.Sleep`・`ZLogger` は無く、`?.` は delegate（`onDriver?.Invoke`）だけ。
- 流したテスト: 下の「テスト」。
- 構造適合: 修正は §3 の責務の中（session の停止の順、供給の合流の条件、Play の検証の case と record）。新しい型は record の `ContentUnitDemandHeldState` だけ（test の asmdef の中）。asmdef・公開の面の変更は無い。

#### 1 巡目の指摘の確認

- **C-F1（直った）:** `StopSupply`（`ContentDirectorySession.cs:310-315`）は `_accepting = false` → `_supply?.Stop()` → `EndAppendWait()` の順になり、停止の 4 経路（`StopAndDrainAsync` `:464`、`BeginSynchronousShutdown` `:477`、`CompletePlayStop` `:654`、`BeginStop` `:304`）は全てこれを通る。`_accepting = false` を書く場所は `:312` だけになった。待ちから同期に再開した load は `EnsureAccepting`（`:473`）で拒まれ、`BeginOperation` の前なので発行中の数も token も増えない。新しい欠陥の有無: (i) D-6 の (iv) の止めた状態の経路（`AppendUnitsInSection` `:289-293`。`_faulted = true` は `:291`）は `StopSupply` ではなく `_supply.Stop()` を直接呼ぶので、`_accepting` は真のまま残り、token 0 の自動の close（`:546`・`:548`）を起こさない（N4 の崩しうる経路 (i) は開かない）。(ii) 単位でない session: `BeginStop` は `_verifiedUnits == null` で先に返るので今のまま。他の 3 経路は `_supply` も待ちも無いので、受付を止める時点が同じ呼び出しの中で前に移るだけで、観測できる違いは無い（N6）。(iii) 受付を止めた後の `_supply.Stop()` の中で待ち手の継続が token を返して自動の close が走りうるが、`BeginStop` は直す前からこの順で、close の後の `Extend` は gate が拒み（D-3）、区間は受付と供給の停止で入らない（D-11）ので、lease の漏れも登録も作らない。test の 4 case は、直す前の順なら待ちの load が `EnsureAccepting` を通って common の native の load を始めるので、`LoadCount` の検査で決定的に落ちる形である。
- **C-F2（直った）:** 合流の条件（`ContentUnitSupply.cs:118-120`）は、`_running` の組の記録の状態が `Running` であることを `_sync` の中で見る。`Finish`（`:345-356`）は状態の変更を `_sync` の中で先に行い、待ち手の写しはその後に取るので、合流は状態の変更より前か後のどちらかに決まり、前なら写しに入り、後なら待ちの列に入る。待ちの列の要求を拾うのは: worker は組の後に `_sync` の中で `_running = null`（`:227`）にしてから、次の周の `_sync` の中で `NextBatch` が列を読み、列が空の時だけ `_workerActive` を偽にする（`:209-222`）。要求の側は同じ `_sync` の中で `_workerActive` を見て、偽なら worker を起こす（`:125-130`）ので、列に入った要求を拾い損ねる順は無い。止めた後の要求は `_stopped`（`:114`）で先に拒まれるので、`Stop` が走っている組（受け渡しが (a) の間は記録の状態が `Running` のまま）に合流させることも無い。成功した組の単位は、区間が公開してから `Finish` するので `HasUnit`（`:110`）で即座に終わる。新しい欠陥は見つからなかった。test `ARequestRightAfterTheBatchFailed_DoesNotJoinTheFinishedBatch_AndSucceedsInTheNextBatch` は §6 のとおり直す前の code で必ず落ちるとは言えない（worker の後始末の時機を test から止められない）。直した後の振る舞い（`Finish` の後の要求は次の組で取り直して成功し、記録は [Failed, Succeeded]）は決定的に見ている。修正の正しさは上の lock の順で示せ、凍結済みの条件が「直す前に落ちる test」を求めているわけではないので、阻害しない。
- **C-F3（直った。DR-1 の読み方で）:** R1・R2 とも `Boot` の Scene の後・(a) の前に `HoldStateAsync`（`ContentUnitDemandCases.cs:448-465`）が `ProbeState` を key で要求して handle を `round.Handles` に持ち、(c) の後に `HeldAfter`（`:467-485`）が同じ物を `!= null` で読み、`EntityId`・tag・値・runtime、(b) の driver と `SceneU1` の probe の `EntityId` と参照の同一性を書く。DR-1 が求める観測（保持した物が `== null` でない、`EntityId` と値が変わらない、(b) の driver と `SceneU1` の probe と等しい）は全て record の欄になった。§6 の `b-opcheck-2` の観測: R1 は前後とも `EntityId` 1099511667618・値 11（runtime は (b) で書いた 7001）、`sameAsDriver`・`sameAsProbe` は真。R2 も同じ形。偽 null の規則: 生存は `state != null`（`UnityEngine.Object` の比較）で読み、`ReferenceEquals` は非 null を確かめた後の参照の同一性だけに使う（直す前からある `sameInstance` と同じ使い方）。保持の要求は `common` の登録済みの単位の key なので、Play の中の照会と open（導出 (2)）・組の記録・native の一覧の件数を変えない。導出 (4) の「(a)〜(c) の 6 つの要求」はこの entry（label `held.ProbeState`）を含まない（§6 の期待との差 2 の読み方のとおり）。導出 (6) の R1 と R2 の比較には、両方の round にある同じ label の entry として入ってよい。
- **C-F4（直った）:** R3 は `AssetAsync`（`:426-446`）が始めに足した entry だけを持ち、終わりの値もその entry に入る。終わっていない時は `problems` に書く（`:221`）。§6 の観測でも entry は 1 つ。

#### テスト

- `pwsh tools/run-tests.ps1 -Filter 'OneStarMaker.Tests.Editor.Build.Units'`（HEAD `27276ac8` の作業ツリー。実装は `383b34e3` と同じ。sandbox の外）: 起点 filter（§5）のうち、修正した test（C-F1 の 4 case と C-F2 の 1 件）を含む namespace だけを流した。根拠: 修正の確かめに要る範囲で、B が修正の前に起点 filter の全体を流している（§6）。結果は XML の root result `Passed`・87 件（passed 87、failed 0、inconclusive 0、skipped 0）、step は `passed`・exit 0。Unity は自然終了した（終了の stall は無かった）。修正した 5 つ（`StopDuringTheAppendWait_…` の `BeginStop`・`CompletePlayStop`・`BeginSynchronousShutdown`・`StopAndDrainAsync` の 4 case と `ARequestRightAfterTheBatchFailed_…`）は全て XML で `Passed`。XML と log は main checkout の `TestResults/<invocation id>/` にあり、上げていない（判定 C の証拠ではない）。
- 流していない物: 起点 filter の残り、全 EditMode 回帰と Play の検証の `[Explicit]` の case（判定必須。判定 C の担当）。

#### 現在の問いを阻害する指摘

- なし。

#### 判定 C への申し送り（指摘ではない。凍結した条件の読み方の確認）

- §6 の差し戻しの動作確認の Build の case は終了の stall で強制終了した取得（§6）。Harness README の停止規則のとおり、強制終了した取得は成功証拠にしない。判定 C は自分の run で取り直し、Build の record と XML の完成で読む。
- 導出 (4)・(6) の `held.ProbeState` の entry の扱いは上の C-F3 のとおり（決定記録 DR-1 の適用の範囲。合否の意味は変えない）。

#### 後続スライスの入力

- なし。

### 判定 C の実行（実行担当、2026-12-05）

- 種別: 判定 C の実行担当。凍結した §5 の判定必須テストと機械検査だけを実行し、生の結果を書く。合否・GO/NO-GO は書かない（判断担当が書く）。照合 script は書いていない。evidence bundle は作っていない（判断担当が照合 script と一緒に作る）。
- 担当: Anthropic の、Phase B と同じ model の新しい session。独立性制約あり（owner 受容）。
- 開始の照合: HEAD は起動指示の `ec144388c9e3bb7706cea6a6b29c5d33babb967a` と一致し、作業ツリーは clean。implementation head `383b34e3` は HEAD の祖先で、`383b34e3..HEAD` の差分は本書だけ。PR #240 の状態ブロックの `引き継ぐ commit`（`ec144388`）と implementation base / head（`22ea0570` / `383b34e3`）は §0 と一致した。
- 実行の形: (1) と (2) を同じ時刻（16:35:21Z）に `Start-Process` で切り離して並行に起動した（project は別。(1) は main checkout の `unity/`、(2) は検証用の checkout X の `unity/`）。どちらも sandbox の外。起動の前に Unity の process は無かった。Unity は 6000.6.9f1。並行は凍結した手順が定めていない実行の選択で、下の失敗の時刻との重なりを書いておく。
- **(1) 全 EditMode 回帰**（`pwsh tools/run-tests.ps1`、空 filter、main checkout、HEAD `ec144388`。実装は `383b34e3` と同じ）: invocation `b3f00519-9d0b-45ef-9cf5-400bbfd68994`。
  - XML: root result `Failed(Child)`、total 3256、passed 3185、**failed 2**、inconclusive 25（全て `SampleGame.Tests.Rendering.Vfx` の PlayTests。`-nographics` の既知の物）、skipped 44（`[Explicit]` 等）。start 16:35:49Z、end 17:09:51Z。step は `status=failed`・exit 1（`failure`: 失敗したテストがあります／Inconclusive のテストがあります／XML root result が Passed ではありません）。
  - 失敗 1: `OneStarMaker.Tests.Editor.Build.ContentOverlaySessionTests.SessionAndLayers_HaveNoMemberToAddOrRemoveALayer`（16:49:52Z）。message: `ContentDirectorySession has a member that changes the layers: Attach  Expected: <empty>  But was: < "AttachUnitSupply" >`（`ContentOverlaySessionTests.cs:238`）。この test は `ContentDirectorySession` と `ContentDirectoryLayers` の DeclaredOnly の method 名に `Add`・`Remove`・`Attach`・`Detach`・`Push`・`Pop`・`Insert`・`Append` で始まる物が無いことを見る（最初に外れた verb で止まるので、`ContentDirectoryLayers` 側は評価されていない）。file は `22ea0570..383b34e3` の差分に無い（最後の変更は `266e36bb`、S3-2）。§5 の起点 filter の 7 つの名前のどれにも当たらない namespace・class である。
  - 失敗 2: `OneStarMaker.Tests.Editor.Build.SourceClosurePublishTests.RecordThatExceedsTheManifestLimit_IsDroppedToVersionZero_WithOneWarning`（16:50:01Z〜16:50:03Z）。message: `Unhandled log message: '[Log] [ContentStagingMove] moved after 2 attempts: …TestResults\bs3-fixture\s34a-pub-…\content\…'`（staging の move が 2 回目で通り、その log を test が予期していない）。この時刻には (2) の driver は終わっていた（R3 の case-end 16:49:41Z）。file は `22ea0570..383b34e3` の差分に無い。再実行はしていない。
  - 終了の stall: XML は 17:09:55Z に完成し、log に `Test run completed. Exiting with code 2 (Failed). One or more tests failed.` がある。その後 Unity（PID 39692）が 1 thread で残り、20 秒で約 20.3 秒分の CPU が増えた。command line（main checkout の project、空 filter、この invocation の XML と log）・作成時刻（16:35:22Z、起動の後）・親（この実行担当が起動した `run-tests.ps1` の pwsh）を CIM で確かめ、Harness README の停止規則のとおり調査せずに `Terminate` で止めた（17:18:44Z）。停止の note は invocation の directory の `forced-stop-note.txt`。強制終了した取得なので step の終了は自然終了を示さない。
- **(2) Play の検証**（driver `pwsh tools/s44b2-content-unit-demand.ps1 -RunId c-judge-1 -Head 383b34e3a52bfa0653f222343fcd6a0c0cad423e`、checkout X は `383b34e3` の detached で clean）: driver は `done` まで走った（標準エラーは空）。5 case とも `case-end` の `base` は `ok`、`failure` は空、restore は status・HEAD・index とも同じ。
  - XML: Build・Acquire・R1・R2・R3 とも root result `Passed`、total 1・passed 1・failed 0。各 case の XML の時刻は Build 16:35:55Z〜16:37:29Z、Acquire 16:46:44Z〜16:47:04Z、R1 16:47:45Z〜16:47:53Z、R2 16:48:34Z〜16:48:42Z、R3 16:49:22Z〜16:49:33Z。
  - Build: 終了の stall（§6 の 2 回と同じ症状）。XML は完成（Passed 1/1）し、log に `Test run completed. Exiting with code 0 (Ok).` がある。その後 Unity（PID 43012）が 1 thread で残り、20 秒で約 20.5 秒分の CPU が増えた。command line（checkout X の project、Build の filter）・作成時刻（16:35:24Z、case の開始の 1 秒後）・親（この case の `run-tests.ps1` の pwsh）を CIM で確かめて、調査せずに `Terminate` で止めた（16:46:08Z）。停止の note は run の `base/Build/1/runner-1/forced-stop-note.txt`。強制終了した取得なので、この case の step の `passed`・`terminationConfirmed` は自然終了を示さない。
  - Acquire・R1・R2・R3: 自然終了（step の `status=passed`・exit 0、Unity の終了コード 0、`terminationConfirmed`）。
  - record: run の外部 root の `units/rec/`（build・acquire・r1・r2・r3 の JSON）と、その写しの run の `evidence/<case>/1/<record>.json`（build 11589 bytes、acquire 13334、r1 27865、r2 23094、r3 13953）。中身は読んでいない（照合は判断担当）。
- 機械検査（main checkout、HEAD `ec144388`、(1)(2) の実行中）: `pwsh tools/contract-audit.ps1` は errors 0・warnings 0（検査 1〜9）。`pwsh tools/docs-audit.ps1` は errors 0・warnings 2（別の HANDOFF の既存の物）。
- 生の証拠の場所（main checkout の git 管理外。Artifact Storage へは上げていない）: (1) は `TestResults/b3f00519-9d0b-45ef-9cf5-400bbfd68994/`（`results.xml`・`unity.log`・`step.json`・`forced-stop-note.txt`）。(2) は `TestResults/scenario/s44b2/c-judge-1/`（`driver.jsonl`、`base/<case>/1/`（XML・Unity の log・step・Build の停止の note）、`evidence/<case>/1/`）。起動の標準出力は `TestResults/judge-c-1/`。
- 実行していない物: 照合 script（判断担当）、evidence bundle の作成と保存（判断担当）、失敗した 2 件の再実行。

### 判定 C（判断担当、2026-12-05）

- 種別: 判定 C の判断担当。Unity のテストは実行していない（実行担当の生の結果を読んだ）。
- 担当: Anthropic の、Phase B と同じ model の新しい session。独立性制約あり（owner 受容）。
- 開始の照合: HEAD は起動指示の `a8c6f737269376bf1fc7e377caebecd8ed2636fe` と一致し、作業ツリーは clean。implementation head `383b34e3` は HEAD の祖先で、`383b34e3..HEAD` の差分は本書だけ。PR #240 の状態ブロックの `引き継ぐ commit`（`a8c6f737`）と implementation base / head（`22ea0570` / `383b34e3`）は §0 と一致した。
- 対象: implementation base `22ea0570`・head `383b34e3`。判定の入力は上の「判定 C の実行」の生の証拠（全 EditMode 回帰の XML と log、Play の検証の run `c-judge-1` の XML・record）。XML は自分で読み直した（全 EditMode は total 3256・passed 3185・failed 2・inconclusive 25・skipped 44、root result `Failed(Child)`。Play の検証は 5 case とも `ContentUnitDemandCases.<case>` の 1 件が `Passed`）。
- **判定: NO-GO（この head）。** 根拠: §5 の判定必須テスト (1) の合格は「XML の failed 0 と root result `Passed`」で、この head の XML は failed 2・`Failed(Child)`（§2.7 の NO-GO「判定必須の証拠が欠ける」）。失敗 1（J-F1）はこの slice の変更が既存の test の主張と食い違った欠陥で、B へ差し戻す。失敗 2 はこの slice の差分の外（下）。(2) の Play の検証は下の照合で全て期待どおりで、(1) の他の失敗は無い。
- **照合 script（判定 C の offline 実行。§5 の方式）:** 判断担当が Python で書き、record の複製（session の一時の領域へ写した物）に対して実行した。読むのは JSON の file だけで、通信・資格情報・本番設定に触れない。導出の規則 (0)〜(9) を実装し、C-F3 の欄は DR-1 の読み方（`heldState`）、導出 (4) の要求は `held.ProbeState` と `b.ProbeState` を含む全ての entry に同じ検査をかけた（6 つより厳しい側で、答えは変わらない）。
  - 合成の場合: 凍結した C-1〜C-26 を、原記録の写しを場合ごとに変えて作って通した。26 件中、一致 26、不一致 0（C-1 と C-23 は GO、他は NO-GO）。凍結の外の確かめとして、C-23 の transport.json の回数を R1 だけ 1 回増やした場合（回数の不一致）が NO-GO になることも見た。
  - 原記録（`c-judge-1` の Build・Acquire・R1・R2・R3）: 164 検査、失敗 0（規則の上の答えは GO）。索引の digest は 5 つの record で同じ（`10f57aa1…`）。R1 の組の記録は [{Group, U1} 成功・区間 1・登録 2]、[{U2} 成功・区間 1・登録 1]、途中の観測（seq 53、121 frame）は包みが止まっていて 3 つの要求が未完で `u2` は未登録、`u2` の content の file 9 つは 1 回ずつ開かれ、`transport.json` は R1・Acquire の root B とも 2 回。`heldState` は R1 で前後とも `EntityId` 1099511667618・値 11（後の runtime 7001）、`sameAsDriver`・`sameAsProbe` は真。R1 の解除の順は U2・U1・Group・Boot・common、R2 は登録の順（common・Boot・Group・U2・U1）の逆。R3 は保留点に 554 frame で達し、保留中の一覧 2・`u2` の削除は拒否、worker は 255 frame で終わり、組は [{U2} 停止・区間 0・登録 0]、停止の後の一覧 0・gate の登録と保留は無し、`TexU2` は `ContentResolutionException`・`CandidatePreparationFailed`・内の例外 `OperationCanceledException`、2 回目の Play の `SceneU2` は成功し close の後の一覧は 0。全ての窓で Error・Exception 0、印の行は始め・終わりとも 1。
  - 置き場: script（照合と合成の場合）と 2 つの出力は、生の証拠と同じ git 管理外の run の directory（`TestResults/scenario/s44b2/c-judge-1/judge-c/`）に置いた。Artifact Storage へは上げていない（下の evidence bundle）。次の判定 C の担当はこれを自分で読んで使ってよい（使う時も合成の場合を先に通す）。
- **Build の case の終了 stall:** 実行担当の記録のとおり XML の完成（Passed 1/1、`Test run completed. Exiting with code 0`）の後に stall し、停止規則で止めた取得である。§5「判定できない形を残さない」の「record と XML が揃っていれば判定に使う」に従い、Build の XML と record（`succeeded` 真、problems 0）を判定に使った（発見 C 2 巡目の申し送りの「自分の run で取り直し」は `c-judge-1` で行った。同じ症状で、取り直しは重ねない）。全 EditMode 回帰の stall も同じで、判定には XML を使った。
- **evidence bundle: 作らない。** この head は NO-GO で、差し戻しで implementation head が変わるので、この head の bundle は次の head の GO と C' の入力にならない（review-evidence.md「判定後の head 変更」）。C' もこの head では起動しない。NO-GO の根拠の生の証拠は上の「判定 C の実行」の場所に残す。
- 構造適合: 発見 C 1 巡目・2 巡目の構造レビューから実装は変わっていない（`383b34e3` のまま）。機械検査は実行担当の結果（contract-audit errors 0・warnings 0、docs-audit errors 0・warnings 2（別の HANDOFF の既存の物））を使った。J-F1 は構造の新しい問題ではなく、既存の test の更新漏れ。

#### 現在の問いを阻害する指摘

| # | severity・category | 指摘 | 違反する条件 | 一次証拠 | 修正先 |
|---|---|---|---|---|---|
| J-F1 | major・obvious（unique。発見 C の起点 filter の外） | S3-2 の test `ContentOverlaySessionTests.SessionAndLayers_HaveNoMemberToAddOrRemoveALayer` が「session と層に層を足す・外す member が無く、層の列の instance の field は readonly」を見ており、D-1 が足した `AttachUnitSupply`・`AppendUnitsInSection`（session）・`AppendUnits`（層）と、D-5 の copy-on-write の `ContentDirectoryLayers._published`（`volatile`、readonly でない）で落ちる。全 EditMode 回帰の失敗 1 | §5 の判定必須テスト (1)（failed 0・root `Passed`） | XML の message `ContentDirectorySession has a member that changes the layers: Attach … But was: < "AttachUnitSupply" >`（`ContentOverlaySessionTests.cs:238`）。test は最初に外れた verb で止まるので、session の `Append…` と層の `AppendUnits`・`_published`（`ContentDirectoryLayers.cs:41`）の検査はまだ評価されていない | B 適応（§6 の B 適応 6 と同じ種類） |

- **J-F1 の修正の方向:** test を D-1・D-5 の契約に合わせる。D-1 が変えなかった主張（層を外す member は無い。足す member は単位の追加の口だけ。base・上書き・directory の path の session は足せない）は残す。後者は AC-8 の test と `LayersAndSession_AddUnitsOnlyThroughTheAppendMembers_AndRemoveNone`（`Tests/Editor/Build/Units/ContentUnitSessionTests.cs:246`）が既に見ているので、重複を消すか、S3-2 の test を同じ契約に直すかは B が決める。field の検査は、copy-on-write の公開の列（`_published`）を除き、解除の台帳（`_ledger`）が readonly であることを見る形などにする。確かめ: `-Filter` に `OneStarMaker.Tests.Editor.Build.ContentOverlaySessionTests` と `OneStarMaker.Tests.Editor.Build.Units` を入れて流す。B はあわせて、同じ「member が無い」形の test が他に無いかを `GetMethods(` と `DeclaredOnly` の grep で確かめる（全 EditMode 回帰で落ちたのはこの 1 件だけ）。

#### 失敗 2 の扱い（阻害の指摘ではない。この head の XML の不合格の材料の 1 つ）

- `SourceClosurePublishTests.RecordThatExceedsTheManifestLimit_IsDroppedToVersionZero_WithOneWarning` は `LogAssert.NoUnexpectedReceived()`（`SourceClosurePublishTests.cs:192`）を持ち、`ContentStagingMove` の移し直しの成功の log（`moved after 2 attempts`。18 章 §4 の契約どおりの振る舞い）を予期していないので落ちた。同じ run の log では、移し直しは 16:50:01〜16:50:04Z の間の 2 回だけで（もう 1 回は S4-4b-1 の test で、そちらは落ちていない）、他の時刻には無い。test の file と `ContentStagingMove` はこの slice の差分に無い（最後の変更は `55db14f7`、2026-11-29）。一時的な lock の原因は調べていない。
- この slice では直さない（責務マップの外の file で、変わる理由が別）。次の head の全 EditMode 回帰で再び落ちれば、その時の判定 C が §5 の (1) の不成立として扱う。
- 次の判定 C の実行担当は (1) と (2) を並行にせず順に流す（並行は凍結した手順に無い実行の選択だったので、変数を 1 つ減らす。所要は約 15 分延びる）。

#### 後続スライスの入力

- `SourceClosurePublishTests` の `LogAssert.NoUnexpectedReceived()` が、`ContentStagingMove` の契約どおりの移し直しの log で落ちる（上の失敗 2）。所有: program の入力（Phase D で program へ移す。test を移し直しの log に耐える形にするか、一時的な lock を測るかは所有する担当が決める）。

#### 判定 C の後の進め方

- 差し戻しの B 2 巡目（巡の数え方は phase-c.md の定義。1 巡目は発見 C 1 巡目 → B 1 巡目 → 発見 C 2 巡目。上限 4 巡）で J-F1 を直す。修正は test だけになる見込みなので、修正の head は発見 C を挟まず判定 C の実行担当へ渡し、次の判定 C の判断担当が修正の差分の確認と判定を行う。

### 判定 C の実行（2 回目。実行担当、2026-12-05）

- 種別: 判定 C の実行担当。凍結した §5 の判定必須テストと機械検査だけを実行し、生の結果を書く。合否・GO/NO-GO は書かない（判断担当が書く）。照合 script は書いていない。evidence bundle は作っていない。
- 担当: Anthropic の、Phase B と同じ model の新しい session。独立性制約あり（owner 受容）。
- 開始の照合: HEAD は起動指示の `5e5dee5a0b815fc94f8cdbb9dba2f6d48a08bef8` と一致し、作業ツリーは clean。implementation head `139d3cfe` は HEAD の祖先で、`139d3cfe..HEAD` の差分は本書だけ。PR #240 の状態ブロックの `引き継ぐ commit`（`5e5dee5a`）と implementation base / head（`22ea0570` / `139d3cfe`）は §0 と一致した。起動の前に Unity の process は無かった。
- 実行の形: 前回の判断担当の申し送りのとおり、(1) と (2) を並行にせず順に流した。(1) を 17:37:11Z に `Start-Process` で切り離して起動し、Unity の process が終わったのを確かめてから、(2) を 18:10:23Z に同じく起動した（どちらも sandbox の外、Unity 6000.6.9f1）。
- **(1) 全 EditMode 回帰**（`pwsh tools/run-tests.ps1`、空 filter、main checkout、HEAD `5e5dee5a`。実装は `139d3cfe` と同じ）: invocation `e0b25533-9146-4075-899c-2a7274d17e25`。
  - XML: root result `Failed(Child)`、total 3256、passed 3186、**failed 1**、inconclusive 25（全て `SampleGame.Tests.Rendering.Vfx` の PlayTests）、skipped 44。start 17:37:39Z、end 18:09:10Z。step は `status=failed`・exit 1（`failure`: 失敗したテストがあります／Inconclusive のテストがあります／XML root result が Passed ではありません／Unity process が正常終了しませんでした: 2）。
  - 終了: log に `Test run completed. Exiting with code 2 (Failed). One or more tests failed.` があり、Unity は自分で終わった（step の process の終了コード 2、18:09:18Z。その後に Unity の process は残っていない。終了の stall は無かった）。
  - 失敗: `OneStarMaker.Tests.SceneSystem.SceneDirectorTelemetryTests.BodyFailure_IsReplacedByExistingSpanAlertFailure`（17:51:31Z）。message: `System.InvalidOperationException : body failure`。stack の頭は test の `LoadedAction` の throw（`SceneDirectorTelemetryTests.cs:285`）で、`TestSceneBase.OnLoadedImpl`（`TestSceneBase.cs:58`）→ `SceneBase.ExecuteLoaded`（`SceneBase.cs:284`）を通る。この test は `director.AddScene` が span の alert の `ArgumentException`（同じ instance）を投げることを見る（`catch (ArgumentException)` と `Assert.AreSame`）。file は `22ea0570..139d3cfe` の差分に無い（最後の変更は `f9c19471`、2026-12-04。`22ea0570` の祖先）。namespace は §5 の起点 filter の `OneStarMaker.Tests.SceneSystem` に入る。前回の全 EditMode 回帰（invocation `b3f00519…`、`383b34e3`）では同じ test は `Passed`。再実行はしていない。原因は調べていない。
  - 前回の失敗 2 件: J-F1 で直した `ContentOverlaySessionTests.SessionAndLayers_HaveNoMemberToRemoveALayer_AndAddOnlyThroughTheUnitAppendMembers` は `Passed`。`SourceClosurePublishTests.RecordThatExceedsTheManifestLimit_IsDroppedToVersionZero_WithOneWarning` は `Passed`。log の `[ContentStagingMove] moved after 2 attempts` の行は 1 つ（log の 32447 行、path は `TestResults/bs3-fixture/s34a-…/content/20261204T180119215Z-…`）。
- **(2) Play の検証**（driver `pwsh tools/s44b2-content-unit-demand.ps1 -RunId c-judge-2 -Head 139d3cfed7cb66bcbe6c36e65c6b79f5d2bd3af1`、checkout X は基盤が `383b34e3` から `139d3cfe` へ置き直した（`run-start` の head）: driver は `done` まで走った（標準エラーは空）。5 case とも `case-end` の `base` は `ok`、`failure` は空、restore は status・HEAD・index とも同じ。終わりの checkout X は `139d3cfe` で clean。
  - XML: Build・Acquire・R1・R2・R3 とも root result `Passed`、total 1・passed 1・failed 0（test は `ContentUnitDemandCases.<case>`）。時刻は Build 18:11:00Z〜18:12:36Z、Acquire 18:21:55Z〜18:22:15Z、R1 18:22:53Z〜18:23:00Z、R2 18:23:38Z〜18:23:45Z、R3 18:24:23Z〜18:24:33Z。5 case の log に `Test run completed. Exiting with code 0 (Ok).` がある。
  - Build: 終了の stall（前回と同じ症状）。XML は 18:12:36Z に完成（Passed 1/1）。その後 Unity（PID 18336）が 1 thread で残り、20.2 秒で約 20.2 秒分の CPU が増えた（627.19 s → 647.41 s）。command line（checkout X の project、Build の filter、この case の XML と log）・作成時刻（18:10:27Z、case の開始 18:10:26Z の後）・親（PID 8908、この case の `run-tests.ps1` の pwsh）を CIM で確かめ、Harness README の停止規則のとおり調査せずに `Terminate` で止めた（18:21:21Z、ReturnValue 0）。停止の note は run の `base/Build/1/runner-1/forced-stop-note.txt`。強制終了した取得なので、この case の step の `passed`・exit 0・`terminationConfirmed` は自然終了を示さない。
  - Acquire・R1・R2・R3: 自然終了（step の `status=passed`・exit 0、Unity の終了コード 0、`terminationConfirmed`）。
  - record: run の外部 root の `units/rec/`（build・acquire・r1・r2・r3 の JSON）と、その写しの run の `evidence/<case>/1/<record>.json`（build 11589 bytes、acquire 13334、r1 27865、r2 23094、r3 13953）。中身は読んでいない（照合は判断担当）。
- 機械検査（main checkout、HEAD `5e5dee5a`、(1) の実行中）: `pwsh tools/contract-audit.ps1` は errors 0・warnings 0（検査 1〜9）。`pwsh tools/docs-audit.ps1` は errors 0・warnings 2（別の HANDOFF の既存の物）。
- 生の証拠の場所（main checkout の git 管理外。Artifact Storage へは上げていない）: (1) は `TestResults/e0b25533-9146-4075-899c-2a7274d17e25/`（`results.xml`・`unity.log`・`step.json`）。(2) は `TestResults/scenario/s44b2/c-judge-2/`（`driver.jsonl`、`base/<case>/1/`（XML・Unity の log・step・Build の停止の note）、`evidence/<case>/1/`）。起動の標準出力と標準エラーは `TestResults/judge-c-2/`。
- 実行していない物: 照合 script（判断担当）、evidence bundle の作成と保存（判断担当）、失敗した 1 件の再実行と原因の調査。

### 判定 C（2 回目。判断担当、2026-12-05）

- 種別: 判定 C の判断担当。Unity のテストは実行していない（実行担当の生の結果を読み、照合 script を offline で実行した）。
- 担当: Anthropic の、Phase B と同じ model の新しい session。独立性制約あり（owner 受容）。
- 開始の照合: HEAD は起動指示の `4033457410ecab8f7ffcd7ac3276733bee34241d` と一致し、作業ツリーは clean。implementation head `139d3cfe` は HEAD の祖先で、`139d3cfe..HEAD` の差分は本書だけ。PR #240 の状態ブロックの `引き継ぐ commit`（`40334574`）と implementation base / head（`22ea0570` / `139d3cfe`）は §0 と一致した。
- 対象: implementation base `22ea0570`・head `139d3cfe`。入力は上の「判定 C の実行（2 回目）」の生の証拠。XML は自分で読み直した（全 EditMode は total 3256・passed 3186・failed 1・inconclusive 25（全て `SampleGame.Tests.Rendering.Vfx`）・skipped 44、root result `Failed(Child)`。Play の検証は 5 case とも `ContentUnitDemandCases.<case>` の 1 件が `Passed`）。
- **判定: 判定 C 未完了（NO-GO の判定ではない。B への差し戻しも無い）。** §5 の判定必須テスト (1) の合格（XML の failed 0・root `Passed`）がこの run で成り立たず、判定必須の証拠が欠ける（§2.7）。落ちた 1 件はこの slice の欠陥を示さない（下）ので、実装を直す相手が無い。同じ head で (1) だけを取り直す（下の「再実行の範囲」）。(2) の Play の検証と J-F1 の修正は下のとおり全て期待どおりで、取り直さない。
- **修正の差分（`git diff 383b34e3 139d3cfe`）:** test 1 file（`ContentOverlaySessionTests.cs`。先頭は `#nullable enable`）と本書だけで、Runtime は変わっていない。直した test は (i) 層を外す verb の member が 0、(ii) 層を足す verb の member が session は `AppendUnitsInSection`・`AttachUnitSupply`、層は `AppendUnits` と完全に一致、(iii) 層の field が在り、`ContentDirectoryLayers._published` を除いて readonly、を private を含めて見る。D-1 が変えなかった主張（外す口は無い、足す口は単位の追加の口だけ）を残し、D-5 の copy-on-write の列だけを例外にしていて、判定 C 1 回目の J-F1 の修正の方向どおり。全 EditMode の XML で `SessionAndLayers_HaveNoMemberToRemoveALayer_AndAddOnlyThroughTheUnitAppendMembers` は `Passed`。**J-F1 は直った。** 前回の失敗 2（`SourceClosurePublishTests.RecordThatExceedsTheManifestLimit_…`）もこの run では `Passed`。C-F1 の 4 case も `Passed`。
- **(1) の失敗 1 件（`OneStarMaker.Tests.SceneSystem.SceneDirectorTelemetryTests.BodyFailure_IsReplacedByExistingSpanAlertFailure`）の読み:**
  - この test は、span の閾値を 0 ms にして（`ZeroThresholdProvider`、`SceneDirectorTelemetryTests.cs:63-66`）Scene の load の span が alert を出し、alert の handler が投げる `ArgumentException` が本体の `InvalidOperationException` に替わることを見る（`:270-297`）。alert の条件は `elapsedMs > threshold`（`AppTelemetry.cs:560`、閾値 0 なら経過が 0 より大きい時だけ）で、経過は `DateTime.UtcNow.Ticks` の差（`AppTelemetry.cs:106`・`:257`）。fake の Scene の load は 1 ms に満たない（この test 全体の duration は 0.0074 s）ので、`DateTime.UtcNow` の刻みの中で始まって終わると経過は 0 になり、alert は出ず、本体の例外がそのまま出る。XML の失敗はその形（message `System.InvalidOperationException : body failure`、stack の頭は test の `LoadedAction` の throw）である。時計の刻みに依る非決定の test と読む（Unity の Mono の `DateTime.UtcNow` の刻みは測っていない。code と失敗の形からの読み）。
  - この slice と独立である: test と `AppTelemetry` は `f9c19471` の物で base `22ea0570` の祖先にあり、`22ea0570..139d3cfe` の差分（40 file）は Telemetry・SceneSystem・`Tests/Scene/` の file を含まない。同じ test は `e2fa2749` の起点 filter で落ち（単独では成功）、`383b34e3` の起点 filter と `383b34e3` の全 EditMode（`b3f00519…`）では成功し、この run で落ちた。
  - したがって B への差し戻しの指摘にしない（凍結済み条件・常時契約への違反をこの slice の差分に示せない）。test の直しはこの slice の責務マップの外で、変わる理由が別なので、ここでは直さない（下の後続の入力）。条件 (1) を「この 1 件を除けば合格」と読み替えることもしない（合否の意味を変える読みになる）。
- **再実行の範囲（実行担当へ返す）:** (1) 全 EditMode 回帰だけを、implementation head `139d3cfe` と同じ実装の HEAD で、凍結したコマンド（`pwsh tools/run-tests.ps1`、空 filter）のまま 1 回取り直す。(2) の Play の検証は取り直さない（implementation head が同じで、`c-judge-2` の record と XML は下の照合で全て期待どおり）。evidence bundle は (1) の取り直しの後に次の判断担当が作り、今回の失敗した run（`e0b25533…`）の XML と log も同じ bundle に入れる（落ちた run を隠さない）。取り直しで同じ test が同じ形で再び落ちた時は、(1) は成り立たないままで、この test を決定的にする修正を `develop` に入れ（この slice の外の小さな変更）、この branch を取り込み直して新しい implementation head で判定 C をやり直す（その時は (1)(2) とも取り直す）。別の test が落ちた時は、その時の判断担当がこの slice との関係を読み直す。
- **照合 script（判定 C の offline 実行。§5 の方式）:** 判定 C 1 回目の判断担当の script（`collate.py`・`synth.py`。自分で全文を読み、導出の規則 (0)〜(9) と DR-1 の読み方の実装であることを確かめた）を変えずに使った。`c-judge-2` の record の複製（session の一時の領域へ写した物）に対して実行し、読むのは JSON の file だけで、通信・資格情報・本番設定に触れない。
  - 合成の場合（先に通した）: 凍結した C-1〜C-26 を `c-judge-2` の record の写しを場合ごとに変えて作り、27 件（凍結の外の C-23x を含む）中、一致 27、不一致 0（C-1 と C-23 は GO、他は NO-GO）。
  - 原記録（`c-judge-2` の Build・Acquire・R1・R2・R3）: 164 検査、失敗 0（規則の上の答えは GO）。索引の digest は 5 つの record で同じ（`1eda06cd…`）。R1 の組の記録は [{Group, U1} 成功・区間 1・登録 2]、[{U2} 成功・区間 1・登録 1]。途中の観測（seq 53、124 frame）は包みが止まっていて、3 つの要求が未完、`u2` は未登録で cache にも無かった。`heldState`（DR-1）は R1 で前後とも `EntityId` 1099511667618・値 11（後の runtime 7001）、`sameAsDriver`・`sameAsProbe` は真。R2 も前後で同じ `EntityId`。R1 の解除の順は U2・U1・Group・Boot・common、R2 は登録の順の逆。R3 は保留点に 481 frame で達し、worker は 276 frame で上限の前に終わり、組は [{U2} 停止・区間 0・登録 0]、停止の後に gate の登録と保留は無し、`TexU2` は `ContentResolutionException`・`CandidatePreparationFailed`・内の例外 `OperationCanceledException`、2 回目の Play の `SceneU2` は成功し close の後の一覧は 0。全ての窓（R1・R2 は 1 つ、R3 は 2 つ）で Error・Exception 0、印の行は始め・終わりとも 1。
  - 置き場: script の写しと 2 つの出力（`synthetic.txt`・`collation.txt`）は、生の証拠と同じ git 管理外の run の directory（`TestResults/scenario/s44b2/c-judge-2/judge-c/`）に置いた。Artifact Storage へは上げていない（evidence bundle は次の判断担当）。
- **Build の case の終了 stall:** 前回と同じく、XML の完成（Passed 1/1、`Test run completed. Exiting with code 0`）の後に stall し、停止規則で止めた取得である。§5「判定できない形を残さない」の「record と XML が揃っていれば判定に使う」に従い、Build の XML と record（`succeeded` 真）を判定に使った。
- 構造適合: 実装（Runtime）は発見 C 1 巡目・2 巡目で構造レビューした `383b34e3` から変わっていない。修正は既存の test の主張を D-1・D-5 に合わせた物で、責務マップ・asmdef・公開の面を変えない。機械検査は実行担当の結果（contract-audit errors 0・warnings 0、docs-audit errors 0・warnings 2（別の HANDOFF の既存の物））を使った。
- evidence bundle: 作らない（判定 C 未完了。(1) の取り直しの後に次の判断担当が、`c-judge-2` の (2) の証拠と照合の出力、(1) の 2 つの run を同じ head の bundle にする）。C' もまだ起動しない。

#### 現在の問いを阻害する指摘

- なし（J-F1 は直った。(1) の不成立は欠陥ではなく証拠の欠け）。

#### 後続スライスの入力

- `SceneDirectorTelemetryTests.BodyFailure_IsReplacedByExistingSpanAlertFailure` は、閾値 0 と `elapsedMs > threshold` と `DateTime.UtcNow` の刻みの組み合わせで、1 ms に満たない fake の load では alert が出ず落ちる（上の読み）。同じ `ZeroThresholdProvider` で alert を前提にする他の test も同じ形かを、所有する担当が確かめる。所有: program の入力（Phase D で program へ移す。上の再実行で再び落ちた時は、この slice の判定の前に `develop` で直す）。

#### 判定 C の後の進め方

- 判定 C の実行担当（新しい session）が上の「再実行の範囲」の (1) だけを流し、生の結果を §7「判定 C の実行（3 回目）」に書く。その後に判定 C の判断担当（新しい session）が判定し、GO なら evidence bundle を作る。implementation head は変わらないので、B と C の差し戻しの巡は増えない（2 巡目のまま）。

### 判定 C の実行（3 回目。実行担当、2026-12-05）

- 種別: 判定 C の実行担当。§7「判定 C（2 回目）」の「再実行の範囲」のとおり、§5 の判定必須テストの (1) 全 EditMode 回帰だけを 1 回流し、機械検査と一緒に生の結果を書く。合否・GO/NO-GO は書かない（判断担当が書く）。(2) の Play の検証は流していない（`c-judge-2` を使う）。照合 script と evidence bundle は作っていない。
- 担当: Anthropic の、Phase B と同じ model の新しい session。独立性制約あり（owner 受容）。
- 開始の照合: HEAD は起動指示の `a13293b96e2bf99c5f3347be0ebfb67aea1f12c5` と一致し、作業ツリーは clean。implementation head `139d3cfe` は HEAD の祖先で、`139d3cfe..HEAD` の差分は本書だけ。PR #240 の状態ブロックの `引き継ぐ commit`（`a13293b9`）と implementation base / head（`22ea0570` / `139d3cfe`）は §0 と一致した。起動の前に Unity の process は無かった。
- **(1) 全 EditMode 回帰**（`pwsh tools/run-tests.ps1`、空 filter、main checkout、HEAD `a13293b9`。実装は `139d3cfe` と同じ）: 18:34:04Z に `Start-Process` で切り離して起動した（sandbox の外、Unity 6000.6.9f1）。invocation `6ad748b9-2fdd-479d-9710-459cd68798d8`。
  - XML: root result `Passed`、total 3256、passed 3187、**failed 0**、inconclusive 25（全て `SampleGame.Tests.Rendering.Vfx`）、skipped 44。start 18:34:36Z、end 19:06:21Z。`results.xml` の SHA-256 は `60e326ea…6259228`。
  - step: `status=failed`・exit 1（`failure`: Inconclusive のテストがあります／Unity process が正常終了しませんでした: 2）。
  - 終了: log に `Test run completed. Exiting with code 2 (Failed). One or more tests failed.` があり（XML の failed は 0。Harness README「読み違えやすい結果」の、Failed 0・Inconclusive ありで終了コード 2 の観測と同じ形）、Unity は自分で終わった（step の process の終了コード 2、19:06:28Z。19:06:38Z の確かめで Unity と runner の process は残っていない。終了の stall は無く、強制終了はしていない）。
  - 前回までに落ちた 3 件: `SceneDirectorTelemetryTests.BodyFailure_IsReplacedByExistingSpanAlertFailure` は `Passed`（18:48:28Z、0.006977 s）。`ContentOverlaySessionTests.SessionAndLayers_HaveNoMemberToRemoveALayer_AndAddOnlyThroughTheUnitAppendMembers` は `Passed`。`SourceClosurePublishTests.RecordThatExceedsTheManifestLimit_IsDroppedToVersionZero_WithOneWarning` は `Passed`。
- 機械検査（main checkout、HEAD `a13293b9`、(1) の実行中）: `pwsh tools/contract-audit.ps1` は errors 0・warnings 0（検査 1〜9）。`pwsh tools/docs-audit.ps1` は errors 0・warnings 2（`DEBUG_COMMAND_VISION.md`・`PLAY_CONTENT_RESOLUTION_PROGRAM.md` の検査 3。別の HANDOFF の既存の物）。
- 生の証拠の場所（main checkout の git 管理外。Artifact Storage へは上げていない）: `TestResults/6ad748b9-2fdd-479d-9710-459cd68798d8/`（`results.xml`・`unity.log`・`step.json`）。起動の標準出力と標準エラー（空）は `TestResults/judge-c-3/`。(2) は「判定 C の実行（2 回目）」の `TestResults/scenario/s44b2/c-judge-2/` のまま。
- 実行していない物: (2) の Play の検証（範囲外）、照合 script（判断担当）、evidence bundle の作成と保存（判断担当）。

### 判定 C（3 回目。判断担当、2026-12-05）

- 種別: 判定 C の判断担当。Unity のテストは実行していない（実行担当の生の結果を読み、照合 script を offline で再実行し、機械検査を 1 回流した）。
- 担当: Anthropic の、Phase B と同じ model の新しい session。独立性制約あり（owner 受容）。
- 開始の照合: HEAD は起動指示の `cb1122a219b32ba99e2a932b21a5ca6e873ec083` と一致し、作業ツリーは clean。implementation head `139d3cfe` は HEAD の祖先で、`139d3cfe..HEAD` の差分は本書だけ（全 EditMode を流した `a13293b9` も、`139d3cfe..a13293b9` の差分は本書だけ）。
- 対象: implementation base `22ea0570`・head `139d3cfe`。
- **判定: GO（この head）。** §2.3 の不変条件 N1〜N7 と成立条件 P1〜P5 が、§2.4 の受け入れ条件と §5 の判定必須テストの (1)(2) で示された（§2.7）。阻害する指摘は無い。
- **(1) 全 EditMode 回帰（invocation `6ad748b9…`）:** XML を自分で読み直した。root result `Passed`、total 3256・passed 3187・failed 0・inconclusive 25（全て `SampleGame.Tests.Rendering.Vfx`）・skipped 44。§5 の (1) の合格（XML の failed 0 と root result `Passed`。VFX の Inconclusive は既知で root result で読む）を満たす。offline の受け入れ条件の test（`OneStarMaker.Tests.Editor.Build.Units` の 87 件、`ContentResolution` を名に含む 32 件を含む）は全て収録され、失敗は無い。
  - step の `status=failed`・exit 1（`Inconclusive のテストがあります`、`Unity process が正常終了しませんでした: 2`）の読み: §5 の (1) は合格を XML の failed 0 と root result で定め、Inconclusive を既知として XML で読むことを凍結の時に明示している（Harness README「読み違えやすい結果」の、限定した観測として凍結の条件が許す場合）。終了コード 2 は、同じ README が Failed 0・Inconclusive ありの run で 0 と 2 の両方を観測したと書く物と同じ形で（log の `Exiting with code 2`、XML の failed は 0）、Unity は自分で終わり、強制終了は無い。したがって (1) の合否を変えない。
  - 2 回目の run（`e0b25533…`）の失敗 1 件（`SceneDirectorTelemetryTests.BodyFailure_IsReplacedByExistingSpanAlertFailure`）は、判定 C 2 回目の読みのとおりこの slice と独立の時計の刻みに依る非決定の test で、`6ad748b9…` では `Passed`。2 回目の判断担当の「再実行の範囲」の規則（同じ test が同じ形で再び落ちた時だけ `develop` で直してやり直す）どおり、取り直しの成功で (1) を満たしたと扱う。落ちた run は evidence bundle に入れた（隠さない）。
- **(2) Play の検証（run `c-judge-2`、head `139d3cfe`）:** 判定 C 2 回目の判断担当の照合 script（`collate.py`・`synth.py`）を自分で全文読み、導出の規則 (0)〜(9) と DR-1 の読み方の実装であることを確かめてから、`c-judge-2` の record（`evidence/<case>/1/` の 5 つの JSON）の複製に対して再実行した（通信・資格情報に触れない。Python は `-I -X utf8`）。合成の場合は 27 件（凍結の C-1〜C-26 と凍結の外の C-23x）中一致 27・不一致 0、原記録は 164 検査・失敗 0（規則の上の答えは GO）で、2 回目の出力と byte 一致した。record の複製は原 file と同じ内容（`diff -r` で差なし）。値の読みは判定 C（2 回目）の照合の段落のとおり（組の記録・途中の観測・`heldState`・解除の順・R3 の停止と 2 回目の Play・窓の Error・Exception 0 と印の行）。Build の case の終了 stall は §5「判定できない形を残さない」により XML と record で判定に使う（2 回目の判断と同じ）。
- **受け入れ条件との対応:** AC-1〜AC-10（offline）は (1) の XML の `Tests/BuildContent/Distribution/`・`Tests/Editor/Build/Units/`・`Tests/ContentResolution/` の test の合格で、AC-8 の「今の test を変えずに通る」は同じ XML で示される（発見 C 1・2 巡目の照合で各 AC と test の対応を確かめ、その後に Runtime と AC の test は変わっていない。`383b34e3..139d3cfe` は `ContentOverlaySessionTests.cs` と本書だけ）。AC-P1〜AC-P6 は (2) の照合の規則 (0)〜(9) で全て ok。
- 構造適合: Runtime は発見 C 1・2 巡目で構造レビューした `383b34e3` から変わっていない。J-F1 の修正（test 1 file）は判定 C 2 回目で確かめた。機械検査は引継ぎ commit `cb1122a2`（実装は `139d3cfe` と同じ）で 1 回流し、`pwsh tools/contract-audit.ps1` は違反なし（exit 0）、`pwsh tools/docs-audit.ps1` は errors 0・warnings 2（`DEBUG_COMMAND_VISION.md`・`PLAY_CONTENT_RESOLUTION_PROGRAM.md` の検査 3。別の HANDOFF の既存の物）（出力は bundle に収録）。
- **evidence bundle:** 作って `evidence stage` で固定した（task `s4-4b-2-content-unit-on-demand`、base `22ea0570` / head `139d3cfe`、115 file）。中身は、全 EditMode 回帰の 2 run（`e0b25533…` と `6ad748b9…` の XML・Unity の log・step と起動の標準出力）、`c-judge-2` の driver・step・XML・Unity の log・record・Build の停止の note、照合 script と出力（2 回目の原出力と今回の再実行）、固定 diff（base..head の完全 diff・stat・name-status と `383b34e3..139d3cfe`）、機械検査の出力。状態: ローカル固定済み（未昇格）。判断担当が別 process の `fetch` で取得し、115 file と `6ad748b9…` の XML・`r1.json`・照合の出力を読めた。取得案内は main checkout の git 管理外の取得案内の置き場にある（§0）。C' には渡さない（判定 C の所見と照合 script を含む）。
- C' blind bundle: 作っていない（この担当の票の範囲外）。C' の起動の前に、判定と同じ入力（凍結版の本書（A3 の commit）、本書を除く `22ea0570..139d3cfe` の完全 diff、所見を含まない Phase B の結果、機械検査、(1) の 2 run と `c-judge-2` の生の証拠）から作る。§6 の差し戻しの B の節は発見 C・判定 C の所見を引くので、そのまま入れない。

#### 現在の問いを阻害する指摘

- なし。

#### 後続スライスの入力

- 判定 C 1 回目・2 回目の「後続スライスの入力」（`SourceClosurePublishTests` の移し直しの log、`SceneDirectorTelemetryTests` の時計の刻み）のまま。足す物は無い。

#### 判定 C の後の進め方

- 次は Phase C'（進行役が起こす。§5 の C' 用に予約した担当）。高コスト証拠は無いので（§5）、この head の C' が最終 C'。B と C の差し戻しの巡は 2 巡目のまま。

### 判定 C の実行（4 回目。実行担当、2026-12-05）

- 種別: 判定 C の実行担当（C' 1 巡目の差し戻しの後の head）。§0 の票のとおり、§5 の判定必須テストの (1)(2) を並行にせず順に流し、機械検査と一緒に生の結果を書く。合否・GO/NO-GO は書かない（判断担当が書く）。照合 script と evidence bundle は作っていない。
- 担当: Anthropic の、Phase B と同じ model の新しい session。独立性制約あり（owner 受容）。
- 開始の照合: HEAD は起動指示の `992f1225bf45ea67f715909bce7d6b2b511ab5f6` と一致し、作業ツリーは clean。implementation head `a280ffaf` は HEAD の祖先で、`a280ffaf..HEAD` の差分は本書だけ。PR #240 の状態ブロックの `引き継ぐ commit`（`992f1225`）と implementation base / head（`22ea0570` / `a280ffaf`）は §0 と一致した。起動の前に Unity の process は無かった。
- 実行の形: (1) を 21:11:46Z に `Start-Process` で切り離して起動し、Unity の process が無くなったのを確かめてから、(2) を 21:52:00Z に同じく起動した（どちらも sandbox の外、Unity 6000.6.9f1）。(2) は最初 21:51:39Z に `-Head` へ誤った完全な SHA（打ち間違い）を渡して起動し、driver は `git rev-parse --verify` の失敗で run の directory を作らずに終わった（checkout X にも Unity にも触れていない。出力は `TestResults/judge-c-4/play-badsha-*.txt`）。正しい SHA（`git rev-parse a280ffaf` の値）で同じ RunId を起動し直した。
- **(1) 全 EditMode 回帰**（`pwsh tools/run-tests.ps1`、空 filter、main checkout、HEAD `992f1225`。実装は `a280ffaf` と同じ）: invocation `056cf89e-56dd-4828-85a1-c5aaf2551c6b`。
  - XML: root result `Failed(Child)`、total 3256、passed 3186、**failed 1**、inconclusive 25（全て `SampleGame.Tests.Rendering.Vfx`）、skipped 44。start 21:12:15Z、end 21:43:22Z。`results.xml` の SHA-256 は `ec1f9fbc…c8986bd`。log に `error CS` は無い。
  - step: `status=failed`・exit 1（`failure`: 失敗したテストがあります／Inconclusive のテストがあります／XML root result が Passed ではありません）。step の process の終了コード 0 は下の強制終了による物。
  - 失敗: `OneStarMaker.Tests.Editor.Build.SourceClosurePublishTests.RecordThatExceedsTheManifestLimit_IsDroppedToVersionZero_WithOneWarning`（21:26:23Z）。message: `Unhandled log message: '[Log] [ContentStagingMove] moved after 2 attempts: …TestResults\bs3-fixture\s34a-pub-b2018fb4\content\20261204T212623758Z-…'`。判定 C 1 回目の失敗 2（§7「判定 C（判断担当）」の「失敗 2 の扱い」）と同じ test・同じ message の形。log の `[ContentStagingMove] moved after 2 attempts` の行は 2 つ（log の 1626 行の `s34a-10ce5f49`（21:26:13Z の path）と、2184 行のこの test の `s34a-pub-b2018fb4`）。file は `22ea0570..a280ffaf` の差分に無い。再実行はしていない。原因は調べていない。
  - 前回までに落ちた他の test: `SceneDirectorTelemetryTests.BodyFailure_IsReplacedByExistingSpanAlertFailure` は `Passed`。`ContentOverlaySessionTests.SessionAndLayers_HaveNoMemberToRemoveALayer_AndAddOnlyThroughTheUnitAppendMembers` は `Passed`。
  - 終了の stall: log に `Test run completed. Exiting with code 2 (Failed). One or more tests failed.` があり、XML は 21:43:26Z に完成した。その後 Unity（PID 12472）が 1 thread で残り、20.14 秒で約 20.08 秒分の CPU が増えた（2306.6 s → 2326.7 s）。command line（main checkout の project、空 filter、この invocation の XML と log）・作成時刻（21:11:47Z、起動の後）・親（PID 27228、この実行担当が起動した `run-tests.ps1` の pwsh）を CIM で確かめ、Harness README の停止規則のとおり調査せずに `Terminate` で止めた（21:51:11Z、ReturnValue 0）。停止の note は invocation の directory の `forced-stop-note.txt`。強制終了した取得なので step の終了は自然終了を示さない。
- **(2) Play の検証**（driver `pwsh tools/s44b2-content-unit-demand.ps1 -RunId c-judge-4 -Head a280ffaf1a822dd3b938954abdba3743f95c5751`、checkout X は `a280ffaf` の detached で clean）: driver は `done` まで走った（標準エラーは空）。5 case とも `case-end` の `base` は `ok`、`failure` は空、restore は status・HEAD・index とも同じ。終わりの checkout X は `a280ffaf` で clean。
  - XML: Build・Acquire・R1・R2・R3 とも root result `Passed`、total 1・passed 1・failed 0（test は `ContentUnitDemandCases.<case>`）。時刻は Build 21:52:33Z〜21:54:04Z、Acquire 21:55:24Z〜21:55:44Z、R1 21:56:21Z〜21:56:28Z、R2 21:57:07Z〜21:57:13Z、R3 21:57:50Z〜21:57:59Z。5 case の log に `Test run completed. Exiting with code 0 (Ok).` があり、`error CS` は無い。
  - Build: 終了の stall（§6・§7 の前 4 回と同じ症状）。XML は 21:54Z に完成（Passed 1/1）。その後 Unity（PID 44824）が 1 thread で残り、20.14 秒で約 20.06 秒分の CPU が増えた（147.6 s → 167.7 s）。command line（checkout X の project、Build の filter、この case の XML と log）・作成時刻（21:52:03Z、case の開始 21:52:02Z の後）・親（PID 44060、この case の `run-tests.ps1` の pwsh。その親は driver の PID 38576）を CIM で確かめ、調査せずに `Terminate` で止めた（21:54:52Z、ReturnValue 0）。停止の note は run の `base/Build/1/runner-1/forced-stop-note.txt`。強制終了した取得なので、この case の step の `passed`・exit 0 は自然終了を示さない。
  - Acquire・R1・R2・R3: 自然終了（step の `status=passed`・exit 0、Unity の終了コード 0）。
  - record: run の外部 root の `units/rec/` と、その写しの run の `evidence/<case>/1/<record>.json`（build 11589 bytes、acquire 13334、r1 27865、r2 23094、r3 13953）。中身は読んでいない（照合は判断担当）。
- 機械検査（main checkout、HEAD `992f1225`、(1) の実行中）: `pwsh tools/contract-audit.ps1` は errors 0・warnings 0（検査 1〜9）。`pwsh tools/docs-audit.ps1` は errors 0・warnings 3（検査 3。本書・`DEBUG_COMMAND_VISION.md`・`PLAY_CONTENT_RESOLUTION_PROGRAM.md`。本書の分は §8 の記録で出た物）。
- 生の証拠の場所（main checkout の git 管理外。Artifact Storage へは上げていない）: (1) は `TestResults/056cf89e-56dd-4828-85a1-c5aaf2551c6b/`（`results.xml`・`unity.log`・`step.json`・`forced-stop-note.txt`）。(2) は `TestResults/scenario/s44b2/c-judge-4/`（`driver.jsonl`、`base/<case>/1/`（XML・Unity の log・step・Build の停止の note）、`evidence/<case>/1/`）。起動の標準出力と標準エラーは `TestResults/judge-c-4/`。
- 実行していない物: 照合 script（判断担当）、evidence bundle の作成と保存（判断担当）、失敗した 1 件の再実行と原因の調査。

### 判定 C（4 回目。判断担当、2026-12-05）

- 種別: 判定 C の判断担当（C' 1 巡目の差し戻しの後の head）。Unity のテストは実行していない（実行担当の生の結果を読み、照合 script を offline で再実行した）。
- 担当: Anthropic の、Phase B と同じ model の新しい session。独立性制約あり（owner 受容）。
- 開始の照合: HEAD は起動指示の `f318089924c630f4f244a3da2f833221ab0a71e1` と一致し、作業ツリーは clean。implementation head `a280ffaf` は HEAD の祖先で、`a280ffaf..HEAD` の差分は本書だけ。PR #240 の状態ブロックの `引き継ぐ commit`（`f3180899`）と implementation base / head（`22ea0570` / `a280ffaf`）は §0 と一致した。
- 対象: implementation base `22ea0570`・head `a280ffaf`。入力は上の「判定 C の実行（4 回目）」の生の証拠。XML は自分で読み直した（全 EditMode は total 3256・passed 3186・failed 1・inconclusive 25・skipped 44、root result `Failed(Child)`、`results.xml` の SHA-256 の頭は `ec1f9fbc05f7`。落ちたのは `SourceClosurePublishTests.RecordThatExceedsTheManifestLimit_IsDroppedToVersionZero_WithOneWarning` の 1 件だけ。Play の検証は 5 case とも root result `Passed`・1/1）。
- **判定: 判定 C 未完了（NO-GO の判定ではない。B への差し戻しも無い）。** §5 の判定必須テスト (1) の合格（XML の failed 0・root `Passed`）がこの run で成り立たず、判定必須の証拠が欠ける（§2.7）。落ちた 1 件はこの slice の欠陥を示さない（下）。(2) と CP-1 の修正は下のとおり期待どおり。
- **修正の差分（`git diff 139d3cfe a280ffaf -- unity/`）:** `ContentUnitDemandCases.cs` の 3 か所だけ（`HeldAfter` の `sameAsDriver`・`sameAsProbe`、`SameStateAsync` の `sameInstance`）で、`ReferenceEquals` を Unity の `==` にし、先に `state != null`／囲む if の `driver != null && throughProbe != null` を確かめる形は元のまま。生きている 2 つの物では答えは参照の同一性と同じで、破棄済みの相手は偽になる。record の欄と導出の規則の読み方は変わらない。Runtime は変わっていない。**CP-1 は直った**（C' 2 巡目が確かめる）。`c-judge-4` の R1 の record で `heldState` は前後とも `EntityId` 1099511667618・値 11、`sameAsDriver`・`sameAsProbe` は真、`sameState` の `Boot:ProbeState`・`Group:GroupData` の `sameInstance` は真。
- **照合 script（判定 C の offline 実行。§5 の方式）:** 判定 C 1 回目・2 回目の判断担当の script（`collate.py`・`synth.py`）を自分で全文読み、導出の規則 (0)〜(9) と DR-1 の読み方の実装であることを確かめてから、変えずに `c-judge-4` の record（`evidence/<case>/1/` の 5 つの JSON）の複製（session の一時の領域。原 file と `diff -r` で差なし）に対して実行した（Python は `-I -X utf8`。読むのは JSON の file だけ）。合成の場合は 27 件（凍結の C-1〜C-26 と凍結の外の C-23x）中一致 27・不一致 0、原記録は 164 検査・失敗 0（規則の上の答えは GO）。script の写しと出力（`synthetic.txt`・`collation.txt`）は `TestResults/scenario/s44b2/c-judge-4/judge-c/` に置いた。Build の case の終了 stall は §5「判定できない形を残さない」により XML と record で判定に使う（前回までと同じ）。
- **(1) の失敗の読みと、規則の当てはめ:**
  - この test は publish の間の log を `LogAssert.NoUnexpectedReceived()`（`SourceClosurePublishTests.cs:192`。OSM の test でこの呼び出しはここ 1 か所）で縛るので、`ContentStagingMove` が一時的な lock で移し直して成功した時の `Debug.Log`（`ContentStagingMove.cs:69`、`moved after <n> attempts`。S5-0 で入れた契約どおりの振る舞いで、移し直しは program §8 の S5-0 の J1 の調査が示した開発者の PC の監視の open と偶然重なった時に起きる）を予期せず落ちる。この run の log では移し直しは 2 回（1626 行と 2184 行。後者がこの test）。test・`ContentStagingMove` とも `22ea0570..a280ffaf` の差分に無い。
  - 同じ test・同じ message の形で落ちたのは 2 回目である（判定 C 1 回目の `b3f00519…`（`383b34e3`）と、この `056cf89e…`（`a280ffaf`））。間の 2 run（`e0b25533…`・`6ad748b9…`）では `Passed`。全 EditMode 4 run のうち 2 run で落ちたことになる。
  - 判定 C 1 回目の規則（「次の head の全 EditMode 回帰で再び落ちれば、その時の判定 C が §5 の (1) の不成立として扱う」）をそのまま当てはめ、(1) は成り立たない。条件 (1) を「この 1 件を除けば合格」と読み替えない（合否の意味を変える読みになる。判定 C 2 回目と同じ）。
  - 次の手は、判定 C 2 回目の規則（非決定の test が同じ形で再び落ちた時は、その test を決定的にする修正を `develop` に入れ、この branch へ取り込み直して新しい implementation head で判定 C をやり直す）を当てはめる。同じ head での取り直しは選ばない。理由: この test は監視の open との偶然の重なりで落ち、観測した落ちる率（4 run 中 2）では取り直しは通るまで引き直すことになり、(1) の「1 回の run で failed 0」の意味を弱める。根は test が契約どおりの log を拒むことで、直すのは小さい test の変更である。
  - この slice の branch では直さない（判定 C 1 回目の判断のとおり、責務マップの外の file で変わる理由が別。混ぜると C' の対象の差分に別の理由の変更が入る）。
- **`develop` の修正の範囲（担当が決めた物）:** (a) 必須: `SourceClosurePublishTests.RecordThatExceedsTheManifestLimit_IsDroppedToVersionZero_WithOneWarning` を、`ContentStagingMove` の移し直しの log が出ても出なくても同じ答えになる形にする（test の主張「上限を超える記録は version 0 に落ち、警告はちょうど 1 つ」は残す。例: 警告だけを数える、または移し直しの log の行を許す。形は修正の担当が決める）。(b) 同じ修正に入れる: `SceneDirectorTelemetryTests.BodyFailure_IsReplacedByExistingSpanAlertFailure`（判定 C 2 回目の読みの、閾値 0 と `DateTime.UtcNow` の刻みに依る非決定）を、経過 0 でも alert が出る形にする。(b) は判定 C 2 回目の規則では「再び落ちた時」の物だが、同じ全 EditMode 回帰の (1) を 1 回で落としたことがあり（`e0b25533…`）、次の run の前に直す方が 1 run（約 35 分）と判定のやり直しより安い。修正は test だけで、Runtime・Editor の製品の code は変えない。
- evidence bundle: 作らない（判定 C 未完了で、`develop` の取り込みで implementation head が変わる。review-evidence.md「判定後の head 変更」）。C' 2 巡目もこの head では起こさない。
- 構造適合: Runtime は発見 C 1・2 巡目で構造レビューした `383b34e3` から変わっていない（`383b34e3..a280ffaf` の `unity/` の差分は `ContentOverlaySessionTests.cs` と `ContentUnitDemandCases.cs` の test 2 file だけ）。CP-1 の修正は test の同一性の読みだけで、責務マップ・asmdef・公開の面を変えない。機械検査は実行担当の結果（contract-audit errors 0・warnings 0、docs-audit errors 0・warnings 3（検査 3。本書・`DEBUG_COMMAND_VISION.md`・`PLAY_CONTENT_RESOLUTION_PROGRAM.md`））を使った。

#### 現在の問いを阻害する指摘

- なし（CP-1 は直った。(1) の不成立はこの slice の欠陥ではなく、slice の外の非決定の test による証拠の欠け）。

#### 後続スライスの入力

- 判定 C 1 回目・2 回目の「後続スライスの入力」の 2 つの test は、上の `develop` の修正で直す（program の入力から外す）。修正の後も、`ContentStagingMove` の移し直しが開発者の PC の監視で起きること自体は S5-0 の記録のまま（足す物は無い）。

#### 判定 C の後の進め方

1. 進行役が `develop` の修正（上の (a)(b)。test だけ）を、`develop` から切った別の branch と PR（base `develop`）で用意する。この slice の Phase ではなく、owner の merge で `develop` に入る。
2. merge の後、この branch に `develop` を取り込む。取り込んだ commit が新しい implementation head、取り込んだ `develop` の commit が新しい implementation base になる。新しい base..head の差分は今の `22ea0570..a280ffaf` の差分と同じであるはずで、次の判断担当が確かめる。
3. 判定 C の実行担当（新しい session）が新しい head で (1)(2) を順に流す（2 回目・4 回目と同じ凍結のコマンド）。判定 C の判断担当（新しい session）が判定し、GO なら evidence bundle を作る。その後に C' 2 巡目（進行役が blind bundle を作る）。
- 巡の数え方: B への差し戻しは無いので、B と C の差し戻しは 2 巡目、C' の指摘による差し戻しは 1 巡目のまま。

### owner の裁定（判定 C 4 回目）

- 2026-12-05、owner（root）。根拠: owner の会話「このスライスでのFailurでないなら受容で ただ外部レビューさせたいのでPushして」。
- 判定 C 4 回目の全 EditMode 回帰（`056cf89e…`）の failed 1（`SourceClosurePublishTests.RecordThatExceedsTheManifestLimit_IsDroppedToVersionZero_WithOneWarning`。slice の差分の外。判定 C 1 回目と同じ形）を、残存リスクとして受容する。これで `a280ffaf` の判定 C は、Play の検証（`c-judge-4`、164 検査で失敗 0）・CP-1 の修正の確認・機械検査とあわせて **GO（owner 受容つき）** とする。受け入れ境界の判断なので担当ではなく owner が決めた（SKILL「人間に返す判断」）。
- 非決定の test 2 件（上と `SceneDirectorTelemetryTests.BodyFailure_IsReplacedByExistingSpanAlertFailure`）を決定的にすることは、後続の入力（Phase D で program へ移す）。

### 外部実装レビュー 1 巡目（PR #240 のコメント、2026-12-04T22:16Z、head `9fae2a15` / implementation `a280ffaf`）

進行役が分類した（2026-12-05）。レビューは C' 2 巡目の代わりにしないと自分で書いている。

- **指摘 1（Medium、D-4 の例外経路）: 現在の問いを阻害する欠陥として採用。** `ContentUnitSupply.RunBatchAsync` は受け渡しの物を `HandedToMain` にしてから `_postToMain` を呼ぶ。dispatch が例外で終わると `RunAsync` の catch は組を `Failed` で終えるだけで取得の lease を返さず、`_running` が null になるので後の停止も放棄・返却の相手を見つけられない。違反する条件: 不変条件 N5「lease を漏らさない」と D-4（取得の lease の持ち主は受け渡しの物の状態で決まり、誰かが必ず返す）。順序: 組の取得と lease の中の検証が成功 → 受け渡しの物を `HandedToMain` へ → `_postToMain` が例外 → catch で `Finish(Failed)` → `_running = null` → 停止でも返らない → native に登録していない単位の削除が拒まれ続ける。差し戻しの B へ返す。
- **指摘 2（Low、非阻害）: 不採用・後続の入力（決定記録 DR-2）。** 公開の `AcquireAsync` が、写しの後の読み直しで選んだ単位の一部が欠けていても `Acquired` を返しうる。D-4 は「public の `AcquireAsync` の型と意味は変えない」と凍結しており、レビューも元の実装からの競合の延長で blocker にしないとしている。`Acquired` を `Incomplete` に変えるのは公開 enum の意味の変更になるので、このスライスでは行わず、取得の契約の後続（program の S4-4b-1 から移送した入力の系列）へ送る。

### owner の裁定（外部実装レビューの後の判定 C の範囲、OD-2）

- 2026-12-05、owner（root）。根拠: owner の会話「ただもう全件EditModeテスト必要ないだろ」。
- 外部実装レビュー 1 巡目の修正の後の新しい head の判定 C では、§5 の判定必須テスト (1) 全 EditMode 回帰を、§5 の起点 filter（`OneStarMaker.Tests.BuildContent`、`OneStarMaker.Tests.Editor.Build.Units`、`OneStarMaker.Tests.ContentResolution`、`OneStarMaker.Tests.Editor.Build.ContentDirectorySessionTests`、`OneStarMaker.Tests.Editor.Build.RegisteredDirectoryProviderTests`、`OneStarMaker.Tests.Editor.Build.OverlayDirectoryProviderTests`、`OneStarMaker.Tests.SceneSystem`）の回帰に替える。全 EditMode 回帰は `a280ffaf` で取得済み（`056cf89e…`、owner 受容つき）で、修正は `ContentUnitSupply` の例外経路と test に限られる見込みである。(2) Play の検証は変えない（修正する供給の経路を通る）。判定必須の条件を変える判断なので owner が決めた（SKILL「人間に返す判断」）。修正が起点 filter の外の code に及んだ時は、判定 C の判断担当が全 EditMode 回帰の要否を記録して決める。

- **slice の外の失敗の扱い（OD-1 の読み、進行役が記録、2026-12-05）:** owner の裁定「このスライスでのFailurでないなら受容」（§7「owner の裁定（判定 C 4 回目）」）は、test の名前ではなく条件で書かれている。進行役はこれを、判定必須テストの失敗のうち、test の file が slice の差分（`22ea0570..` の implementation head、`docs/handoff/` を除く）の外にあり、失敗の形が slice の変更に結び付かない物は、残存リスクとして受容し合否を変えない、という裁定として扱う。判定 C の判断担当はこの条件の当てはまりを根拠とともに記録して判定する。当てはまらない（slice の差分の file の test、または slice の変更に結び付く形の）失敗は従来どおり NO-GO の材料である。

### 発見 C 3 巡目（2026-12-05）

- 種別: 発見 C（外部実装レビュー 1 巡目の指摘 1 の差し戻しの後の head の再レビュー。B と C の差し戻しの 3 巡目）。GO 判定はしない。
- 対象: implementation head `336f2005` の修正の差分 `git diff a280ffaf 336f2005 -- unity/`（Runtime `ContentUnitSupply.cs` 1 file、test `ContentUnitDemandTests.cs` 1 file）と、修正の後の `ContentUnitSupply.cs` の全文。§6「差し戻しの B（外部実装レビュー 1 巡目）」の起点 filter の結果は本書の記述で読んだ（XML は読んでいない）。evidence bundle は使っていない（未生成）。
- 担当: Anthropic の、Phase B と同じ model の新しい session。独立性制約あり（owner 受容）。
- 開始の照合: HEAD は起動指示の `ed488bd690e8af8894cca0f875c11f26403a0526` と一致し、作業ツリーは clean。implementation head `336f2005` は HEAD の祖先で、`336f2005..HEAD` の差分は本書だけ。PR #240 の状態ブロックの `引き継ぐ commit`（`ed488bd6`）と implementation base / head（`22ea0570` / `336f2005`）は §0 と一致した。
- 実行した検査: `pwsh tools/contract-audit.ps1` は違反なし。`pwsh tools/docs-audit.ps1` は errors 0・warnings 3（検査 3。本書・`DEBUG_COMMAND_VISION.md`・`PLAY_CONTENT_RESOLUTION_PROGRAM.md`。前回と同じ）。修正の差分の 2 つの `.cs` の先頭は `#nullable enable`。追加行に `record` の型・`Task.Delay`・`Thread.Sleep`・`ZLogger`・`?.`・`??`・`ReferenceEquals` は無い（`record` に当たる 3 行は test の局所変数の名前）。
- 流したテスト: なし。B が修正の後に起点 filter の全体（855 件、failed 0。§6）を流していて、下の確認は code の行と lock の順で示せるので、発見 C で Unity は流していない。
- 構造適合: 修正は §3 の `ContentUnitSupply` の責務（lease の持ち主の受け渡し）の中で、新しい型・状態・member・asmdef の参照・公開の面は無い。行数は 477 → 499（+22）。

#### 指摘 1 が D-4・N5 のとおり閉じたか

- **閉じた。** `RunBatchAsync`（`ContentUnitSupply.cs:306-329`）は `_postToMain` の例外を捕まえ、`_sync` の中で受け渡しの物が `HandedToMain` の時だけ `Abandoned` に替え、替えた時だけ worker が取得の lease を返し（`:324`）、組を `Failed`（渡す口の例外）で終える（`:325`）。外部レビューの順序（`HandedToMain` → 渡す口の例外 → `RunAsync` の catch の `Finish(Failed)` → `_running = null` → 停止でも返らない）は、`RunAsync` の catch（`:226`）に届く前に lease を返すので開かない。
- 他に lease を持ったまま `RunAsync` の catch へ抜ける行が残っていないかも見た: 取得の lease は `:262` で得て、`:273`〜`:306` の間で例外になりうるのは lease の中の検証（`:275-285` の catch が返す）と test の保留点（`TaskCompletionSource` の結果だけで例外にならない）だけ。`:329` の `batch.Done` は `TrySetResult` だけで例外にならない。渡す口の例外が最後の漏れの経路で、今回それが閉じた。
- D-4 との関係: 新しい状態は無く、凍結した 3 状態と「放棄」の移り変わりを `_sync` の中で行う既存の形のまま。D-4 は「放棄」に替える者を停止の経路として書くが、(b) の状態で lease を返す相手が誰でも 1 人に決まることが N5 の主張で、worker の替えも同じ lock の比較と交換なので、§6 の B 適応の分類（Phase A へ返さない）を受け入れる。

#### 受け渡しの物の状態の移り変わり（停止・区間との競り）を壊していないか

全ての移り変わりは `_sync` の中で、`HandedToMain` から出る遷移は 3 者（停止 `:153-157`、区間 `:341-346`、渡す口の例外 `:314-321`）のどれか 1 者だけが取る。各順序を見た（どれも壊れていない）:

1. **渡す口が継続を受け取らずに投げる:** worker が `Abandoned` に替え、lease を返し、`Failed` で終える。続く停止は状態が `Abandoned` なので放棄も lease の返却もせず（`:153`）、`FailWaiters` は既に結果を持つ待ち手に作用しない（`TrySetException`）。二重の返却は無い。
2. **継続を保存してから投げ、後で継続が走る:** 継続は最初の確認（`:335-336`）で `Abandoned` を見て返り、`BeginAppendWait` に入らない。
3. **停止が先に `Abandoned` にした後で渡す口が投げる:** worker は替えず（`:316` が偽）、`batch.Done` を待つ。lease と組の終わりは停止の側（`:167-171`）が持つ。
4. **渡す口が継続を同期に走らせ、区間が `SectionOwned` にした後で投げる:** worker は替えず、区間が lease を返して組を終える（`:355-361`）。待ち手の結果は区間の結果。
5. **渡す口が継続を同期に走らせ、継続が追加の待ち（`:340`）にいる間に投げる:** 状態は `HandedToMain` なので worker が `Abandoned` に替えて lease を返す。後で待ちが終わった継続は `:343` で `Abandoned` を見て返り、`finally` の `EndAppendWait`（`:364`）で `BeginAppendWait` と対になる。停止の (b) の放棄の後の継続と同じ形で、追加の区間にも `Extend` にも入らない。
6. **合流（C-F2 の規則）:** worker の `Finish` は状態の変更を `_sync` の中で先に行うので、渡す口の例外の後の要求は終わった組に合流せず、待ちの列から次の組で取り直す（test の最後の要求が次の組で成功し、`u2` の native の登録はちょうど 1 回）。

- test（`ContentUnitDemandTests.cs` の `DispatchToTheMainThreadThrows_…` の 2 case）は順序 1 と 2 を決定的に作り、要求の失敗の例外の同一性、worker の終わり、組の記録（`Failed`・区間 0・登録 0）、native の登録 0、`TryAcquireDelete` の成功（lease の返却）、遅れた継続の無作用、供給が塞がらないことを見る。順序 3〜5 の test は無いが、製品の渡す口（`SynchronizationContext.Post`、`:79`）は継続を同期に走らせないので 4・5 は製品の配線で起きず、上の lock の順で正しさを示せる。凍結済みの条件が順序ごとの test を求めていないので、阻害しない。

#### 現在の問いを阻害する指摘

- なし。

#### 後続スライスの入力

- なし。

#### 判定 C への申し送り（指摘ではない）

- 修正は `ContentUnitSupply`（`OneStarMaker.Tests.Editor.Build.Units` が覆う供給）と同じ namespace の test に限られ、owner の裁定 OD-2 の「修正は起点 filter の内の code」に当たる。判定 C の (1) は OD-2 の起点 filter の回帰で、XML に `DispatchToTheMainThreadThrows_ReturnsTheLease_FailsTheRequest_AndALateContinuationDoesNothing` の 2 case（`False`・`True`）が収録され `Passed` であることを判断担当が確かめる。(2) の Play の検証の照合は前回までの script と DR-1 の読み方のまま（record の欄は変わっていない）。

### 判定 C の実行（5 回目。実行担当、2026-12-05）

- 種別: 判定 C の実行担当（外部実装レビュー 1 巡目の指摘 1 の差し戻しの後の head）。§0 の票のとおり、owner の裁定 OD-2 の判定必須 (1)(2) を並行にせず順に流し、機械検査と一緒に生の結果を書く。合否・GO/NO-GO は書かない（判断担当が書く）。照合 script と evidence bundle は作っていない。
- 担当: Anthropic の、Phase B と同じ model の新しい session。独立性制約あり（owner 受容）。
- 開始の照合: HEAD は起動指示の `edf0ab92ffd10296be9fa499250e195aeb1d0015` と一致し、作業ツリーは clean。implementation head `336f2005` は HEAD の祖先で、`336f2005..HEAD` の差分は本書だけ。PR #240 の状態ブロックの `引き継ぐ commit`（`edf0ab92`）と implementation base / head（`22ea0570` / `336f2005`）は §0 と一致した（PR の timeline の最新は 2026-12-04T22:16Z の外部実装レビューで、新着は無かった）。起動の前に Unity の process は無かった。
- 実行の形: (1) を 22:44:25Z に `Start-Process` で切り離して起動し、Unity の process が無くなったのを確かめてから、(2) を 23:02:00Z に同じく起動した（どちらも sandbox の外、Unity 6000.6.9f1）。起動の標準出力と標準エラーは `TestResults/judge-c-5/`。
- **(1) 起点 filter の回帰**（`pwsh tools/run-tests.ps1 -Filter 'OneStarMaker.Tests.BuildContent|OneStarMaker.Tests.Editor.Build.Units|OneStarMaker.Tests.ContentResolution|OneStarMaker.Tests.Editor.Build.ContentDirectorySessionTests|OneStarMaker.Tests.Editor.Build.RegisteredDirectoryProviderTests|OneStarMaker.Tests.Editor.Build.OverlayDirectoryProviderTests|OneStarMaker.Tests.SceneSystem'`、main checkout、HEAD `edf0ab92`。実装は `336f2005` と同じ）: invocation `32fe5fd4-c60c-4493-ad4f-6e7ac2160bdb`。
  - XML: root result `Failed(Child)`、total 855、passed 854、**failed 1**、inconclusive 0、skipped 0。start 22:45:08Z、end 23:01:24Z。`results.xml` の SHA-256 は `8c82279c…70cb731`。log に `error CS` は無い。
  - `ContentUnitDemandTests.DispatchToTheMainThreadThrows_ReturnsTheLease_FailsTheRequest_AndALateContinuationDoesNothing` は XML に `(False)`・`(True)` の 2 case が収録され、どちらも `Passed`。
  - 失敗: `OneStarMaker.Tests.SceneSystem.SceneDirectorTelemetryTests.BodyFailure_IsReplacedByExistingSpanAlertFailure`（22:58:57Z、0.0068 s）。message: `System.InvalidOperationException : body failure`。stack の頭は test の throw（`SceneDirectorTelemetryTests.cs:285`）→ `TestSceneBase.OnLoadedImpl`（`TestSceneBase.cs:58`）→ `SceneBase.ExecuteLoaded`（`SceneBase.cs:284`）。判定 C 2 回目の失敗（§7「判定 C の実行（2 回目）」）・§6 の B の起点 filter の 1 件と同じ test・同じ message の形。file は `22ea0570..336f2005` の差分に無い（`git diff --stat` が空）。再実行はしていない。原因は調べていない。
  - step: `status=failed`・exit 1（`failure`: 失敗したテストがあります／XML root result が Passed ではありません／Unity process が正常終了しませんでした: 2）。log に `Test run completed. Exiting with code 2 (Failed). One or more tests failed.` があり、Unity は自分で終わった（`run-tests.ps1` の pwsh が自分で返った。終了の stall は無く、止めていない）。
- **(2) Play の検証**（driver `pwsh tools/s44b2-content-unit-demand.ps1 -RunId c-judge-5 -Head 336f2005a6445514646f3034ce7c3c6bcf554237`、checkout X は `336f2005` の detached で clean）: driver は `done` まで走った（標準エラーは空）。5 case とも `case-end` の `base` は `ok`、`failure` は空、restore は status・HEAD・index とも同じ。終わりの checkout X は `336f2005` で clean。
  - XML: Build・Acquire・R1・R2・R3 とも root result `Passed`、total 1・passed 1・failed 0（test は `ContentUnitDemandCases.<case>`）。時刻は Build 23:03:35Z〜23:05:22Z、Acquire 23:06:47Z〜23:07:07Z、R1 23:07:46Z〜23:07:55Z、R2 23:08:35Z〜23:08:41Z、R3 23:09:20Z〜23:09:30Z。5 case の log に `Test run completed. Exiting with code 0 (Ok).` があり、`error CS` は無い。
  - Build: 終了の stall（§6・§7 の前回までと同じ症状）。XML は 23:05:22Z に完成（Passed 1/1）。その後 Unity（PID 12412）が 1 thread で残り、20.17 秒で約 20.13 秒分の CPU が増えた（195.6 s → 215.7 s）。command line（checkout X の project、Build の filter、この case の XML と log）・作成時刻（23:02:06Z、case の開始 23:02:05Z の後）・親（PID 38824、この case の `run-tests.ps1` の pwsh。その親は driver の PID 25904）を CIM で確かめ、調査せずに `Terminate` で止めた（23:06:14Z、ReturnValue 0）。停止の note は run の `base/Build/1/runner-1/forced-stop-note.txt`。強制終了した取得なので、この case の step の `passed`・`terminationConfirmed` は自然終了を示さない（driver の record は外から止めた終了を区別しない。Harness README）。
  - Acquire・R1・R2・R3: 自然終了（step の `status=passed`、Unity の終了コード 0）。
  - record: run の外部 root の `units/rec/` と、その写しの run の `evidence/<case>/1/<record>.json`（build 11590 bytes、acquire 13334、r1 27865、r2 23094、r3 13953）。中身は読んでいない（照合は判断担当）。
- 機械検査（main checkout、HEAD `edf0ab92`、(1) の実行中）: `pwsh tools/contract-audit.ps1` は errors 0・warnings 0（検査 1〜9）。`pwsh tools/docs-audit.ps1` は errors 0・warnings 3（検査 3。本書・`DEBUG_COMMAND_VISION.md`・`PLAY_CONTENT_RESOLUTION_PROGRAM.md`。前回と同じ）。
- 生の証拠の場所（main checkout の git 管理外。Artifact Storage へは上げていない）: (1) は `TestResults/32fe5fd4-c60c-4493-ad4f-6e7ac2160bdb/`（`results.xml`・`unity.log`・`step.json`）。(2) は `TestResults/scenario/s44b2/c-judge-5/`（`driver.jsonl`、`base/<case>/1/`（XML・Unity の log・step・Build の停止の note）、`evidence/<case>/1/`）。起動の標準出力と標準エラーは `TestResults/judge-c-5/`。
- 実行していない物: 照合 script（判断担当）、evidence bundle の作成と保存（判断担当）、失敗した 1 件の再実行と原因の調査、全 EditMode 回帰（OD-2 で流さない）。

### 判定 C（5 回目。判断担当、2026-12-05）

- 種別: 判定 C の判断担当（外部実装レビュー 1 巡目の指摘 1 の差し戻しの後の head）。Unity は実行していない（実行担当の生の結果を読み、照合 script を offline で実行し、機械検査を 1 回流した）。
- 担当: Anthropic の、Phase B と同じ model の新しい session。独立性制約あり（owner 受容）。
- 開始の照合: HEAD は起動指示の `fbf9892e638f42aec036fb14ec746fe8930abca9` と一致し、作業ツリーは clean。implementation head `336f2005` は HEAD の祖先で、`336f2005..HEAD` の差分は本書だけ。PR #240 の状態ブロックの `引き継ぐ commit`（`fbf9892e`）と implementation base / head（`22ea0570` / `336f2005`）は §0 と一致した（PR のコメントの最新は 2026-12-04T22:16Z の外部実装レビューで、新着は無かった）。
- 対象: implementation base `22ea0570`・head `336f2005`。判定必須は owner の裁定 OD-2 の (1) 起点 filter の回帰と (2) Play の検証。
- **判定: GO（この head。(1) の slice の外の failed 1 は owner の裁定 OD-1 の条件に当てはめて受容）。** §2.3 の N1〜N7・P1〜P5 が、§2.4 の受け入れ条件と OD-2 の (1)(2) で示された（§2.7）。阻害する指摘は無い。
- **(1) 起点 filter の回帰（invocation `32fe5fd4…`）:** XML を自分で読み直した。root result `Failed(Child)`、total 855・passed 854・failed 1・inconclusive 0・skipped 0、`results.xml` の SHA-256 の頭は `8c82279c6295`。収録の集合は namespace 別に `OneStarMaker.Tests.BuildContent` 502、`OneStarMaker.Tests.ContentResolution` 32、`OneStarMaker.Tests.Editor.Build`（`Units` と名指しの 3 class）146、`OneStarMaker.Tests.SceneSystem` 175 で、起点 filter の 7 つの名前がどれも入っている。発見 C 3 巡目の申し送りの `ContentUnitDemandTests.DispatchToTheMainThreadThrows_ReturnsTheLease_FailsTheRequest_AndALateContinuationDoesNothing` は `(False)`・`(True)` の 2 case が収録され、どちらも `Passed`。
- **(1) の失敗 1 件の読みと、OD-1 の当てはめ:** 落ちたのは `OneStarMaker.Tests.SceneSystem.SceneDirectorTelemetryTests.BodyFailure_IsReplacedByExistingSpanAlertFailure`（0.0068 s）。message は `System.InvalidOperationException : body failure`、stack は test の throw（`SceneDirectorTelemetryTests.cs:285`）→ `TestSceneBase.OnLoadedImpl`（`TestSceneBase.cs:58`）→ `SceneBase.ExecuteLoaded`（`SceneBase.cs:284`）だけで、この slice の code を通らない。
  - test の file は slice の差分の外: `22ea0570..336f2005` の `docs/handoff/` を除く 37 file に、Telemetry・SceneSystem・`Tests/Scene/` の file は無い（test・`AppTelemetry`・`TestSceneBase`・`SceneBase` とも差分が空）。
  - 失敗の形は slice の変更に結び付かない: 判定 C 2 回目（`e0b25533…`、`139d3cfe`）と §6 の B の起点 filter で落ちた物と同じ test・同じ message・同じ stack の形で、判定 C 2 回目の読み（閾値 0 と `elapsedMs > threshold` と `DateTime.UtcNow` の刻みに依る非決定。1 ms に満たない fake の load で経過が 0 になると alert が出ず、本体の例外がそのまま出る）に合う。同じ test は `6ad748b9…`・`056cf89e…` では `Passed` で、通る run と落ちる run がどちらの head にもある。修正の差分 `a280ffaf..336f2005` は `ContentUnitSupply.cs` と `ContentUnitDemandTests.cs` だけで、`ContentUnitSupply` を参照するのは `ContentDirectorySession`・Units の test・Play の case だけ（`git grep`）。Scene の load と Telemetry に届く経路は無い。
  - したがって OD-1 の読み（§7「owner の裁定（外部実装レビューの後の判定 C の範囲、OD-2）」の段落）の 2 つの条件（test の file が slice の差分の外、失敗の形が slice の変更に結び付かない）に当てはまり、残存リスクとして受容し合否を変えない。条件 (1) を「この 1 件を除けば合格」と読み替えたのではなく、owner の受容の条件を当てはめた（判定 C 4 回目の owner 受容と同じ扱い）。この test を決定的にすることは owner の裁定（判定 C 4 回目）のとおり後続の入力。
- **全 EditMode 回帰の要否（OD-2 の「修正が起点 filter の外の code に及んだ時」）:** 要らないと決めた。修正の Runtime は `ContentUnitSupply.cs` 1 file で、それを参照する製品の code は `ContentDirectorySession` だけ。どちらも起点 filter（`Editor.Build.Units`・`ContentDirectorySessionTests`）と (2) の Play の case が覆う。全 EditMode 回帰は `a280ffaf` で取得済み（`056cf89e…`、owner 受容つき）。
- **(2) Play の検証（run `c-judge-5`、head `336f2005`）:** 5 case の XML とも root result `Passed`・1/1。判定 C 1・2 回目の判断担当の照合 script（`collate.py`・`synth.py`。`c-judge-2/judge-c/` と `c-judge-4/judge-c/` の写しは同じ内容）を自分で全文読み、導出の規則 (0)〜(9) と DR-1 の読み方の実装であることを確かめてから、変えずに `c-judge-5` の record（`evidence/<case>/1/` の 5 つの JSON）の複製（session の一時の領域。原 file と `diff -r` で差なし）に対して実行した（Python は `-I -X utf8`。読むのは JSON の file だけで、通信・資格情報に触れない）。
  - 合成の場合（先に通した）: 27 件（凍結の C-1〜C-26 と凍結の外の C-23x）中、一致 27・不一致 0（C-1 と C-23 は GO、他は NO-GO）。
  - 原記録: 164 検査、失敗 0（規則の上の答えは GO）。索引の digest は 5 つの record で同じ（`b4653adf…`）。R1 の組の記録は [{Group, U1} 成功・区間 1・登録 2]、[{U2} 成功・区間 1・登録 1]。途中の観測（seq 53、124 frame）は包みが止まっていて、3 つの要求が未完、`u2` は未登録で cache にも無かった。`heldState`（DR-1）は R1 で前後とも `EntityId` 1099511667618・値 11（後の runtime 7001）、`sameAsDriver`・`sameAsProbe` は真。R1 の解除の順は U2・U1・Group・Boot・common、R2 は登録の順の逆で組の記録は 0。R3 は保留点に 489 frame で達し、worker は 275 frame で上限の前に終わり、組は [{U2} 停止・区間 0・登録 0]、停止の後の一覧 0・gate の登録と保留は無し、`TexU2` は `ContentResolutionException`・`CandidatePreparationFailed`・内の例外 `OperationCanceledException`、2 回目の Play の `SceneU2` は成功し close の後の一覧は 0。全ての窓で Error・Exception 0、印の行は始め・終わりとも 1。
  - Build の record は前回（`c-judge-4`）より 1 byte 大きい（11590）。差は revision・digest・build の所要・content の bytes など build ごとに変わる値だけで、欄の形は同じ。
  - Build の case の終了 stall は前回までと同じく XML の完成の後で、§5「判定できない形を残さない」により XML と record で判定に使った。
- **受け入れ条件との対応:** AC-1〜AC-10（offline）は (1) の XML の `Tests/BuildContent/Distribution/`・`Tests/Editor/Build/Units/`・`Tests/ContentResolution/` の test の合格（失敗は上の 1 件だけで、どれも AC の test ではない）。N5（lease を漏らさない）の外部レビューの経路は `DispatchToTheMainThreadThrows_…` の 2 case の合格で示された。AC-P1〜AC-P6 は (2) の照合の規則 (0)〜(9) で全て ok。
- 構造適合: 修正の差分は発見 C 3 巡目で構造レビューした物から変わっていない（implementation head `336f2005` のまま）。機械検査は引継ぎ commit `fbf9892e`（実装は `336f2005` と同じ）で 1 回流し、`pwsh tools/contract-audit.ps1` は違反なし（exit 0）、`pwsh tools/docs-audit.ps1` は errors 0・warnings 3（検査 3。本書・`DEBUG_COMMAND_VISION.md`・`PLAY_CONTENT_RESOLUTION_PROGRAM.md`）（出力は bundle に収録）。
- **evidence bundle:** 作って `evidence stage` で固定した（task `s4-4b-2-content-unit-on-demand`、base `22ea0570` / head `336f2005`、106 file）。中身は、起点 filter の回帰 `32fe5fd4…` の XML・Unity の log・step と起動の標準出力、`c-judge-5` の driver・scenario の記録・各 case の XML・Unity の log・step・checkout の前後の確認・Build の停止の note・record（lease の file は除いた）、照合 script と出力、固定 diff（`docs/handoff/` を除く base..head の完全 diff・stat・name-status と `a280ffaf..336f2005`）、機械検査の出力。状態: ローカル固定済み（未昇格）。判断担当が別 process の `fetch` で取得し、106 file と起点 filter の XML（855・failed 1）・照合の出力・`r1.json` を読めた。取得案内は main checkout の git 管理外の取得案内の置き場にある（§0）。C' には渡さない（判定 C の照合 script と出力を含む）。

#### 現在の問いを阻害する指摘

- なし。

#### 後続スライスの入力

- 足す物は無い（非決定の test 2 件は owner の裁定（判定 C 4 回目）のとおり後続の入力のまま）。

#### 判定 C の後の進め方

- 次は C' 2 巡目（進行役が blind bundle を作り、§5 の C' 用に予約した担当を起こす。§0 の票）。高コスト証拠は無いので（§5）、この head の C' が最終 C'。B と C の差し戻しは 3 巡目、C' の指摘による差し戻しは 1 巡目のまま。

## 8. Phase C'

（進行役の記録、2026-12-05。以下の「C' 1 巡目」の本文は、C' の担当の最終メッセージをそのまま写した。直したのはモデルの行だけ。）

- 実施: 2026-12-05 05:46〜05:50（JST）。packet は main checkout の外（進行役の scratchpad）に置いた。`bundle/` は C' blind bundle を `fetch` した写しで、加工していない（`diff -r` で取得物と一致）。他は head `139d3cfe` の `git archive`（`docs/handoff/` は program だけ）、規則の写し、指示書。C' に PR・可変な HANDOFF・§7 は渡していない。
- 起動の前のプローブ: 2026-12-05 の 02 時台（判定 C の 2 回目の実行の間）のプローブは利用上限（05:42 に回復と表示）。05:45 のプローブは通り、本番の log の冒頭にも上限の行は無かった。
- 進行役の確認: CP-1 の 3 か所（`ContentUnitDemandCases.cs:483`・`:484`・`:504`）を head で読み、`ProbeState` が `ScriptableObject` であることを確かめた。

### C' 1 巡目（最終 C'）

- 種別: 最終 C'（高コスト証拠なし）。対象 base `22ea05702295fbba652ea841e750eb22de274f2c` / head `139d3cfed7cb66bcbe6c36e65c6b79f5d2bd3af1`
- 使用した入力: C' blind audit bundle（所見を含まない）と head の source。規則全文、凍結 HANDOFF §1〜§5、完全 diff、contract/docs audit、全 EditMode 回帰 2 run、Play の Build・Acquire・R1・R2・R3 の XML・log・record、変更された Runtime・test・driver を読んだ。
- 監査結果: 阻害する指摘あり

#### 現在の問いを阻害する指摘

- **CP-1**
  - 違反する条件・契約: `source/AGENTS.md` の Unity 側 C# における、破棄されうる `UnityEngine.Object` への `ReferenceEquals` 使用禁止。
  - 一次証拠: `source/unity/Assets/OneStarMaker/Tests/Editor/ContentUnits/ContentUnitDemandCases.cs:483-484,504`。`ProbeState` は `ScriptableObject`（`source/unity/Assets/OneStarMaker/Tests/ContentUnitProbes/ProbeState.cs:14`）。
  - 順序: R1/R3 の Play 中に `ProbeState` を取得し、`state`・`driver`・`throughProbe`・`throughBoot` を同一性判定する際、Unity オブジェクトに対して `ReferenceEquals` を実行する。オブジェクトが native 破棄済みでも C# 参照だけが残る場合、Unity の偽 null 契約を迂回する。
  - 修正の方向: 3 箇所の同一性判定を Unity の `==` に置き換え、必要な値については先に `!= null` で確認する。監査証拠の意味を保つため、破棄済みオブジェクトを同一実体として記録しない形にする。

#### 後続スライスの入力

- 実データでの root でない依存 asset の native identity 衝突。
- 別 process が同一 cache root を操作する場合の競合。
- 取得・追加区間の待ち時間最適化。
- Play 入口からの bootstrap 供給と先読み policy（S4-4b-3）。
- 単位分割 revision への上書き対応（S4-4b-4）。

#### 残存リスク

- 最終回帰の 1 回目には既存の `SceneDirectorTelemetryTests.BodyFailure_IsReplacedByExistingSpanAlertFailure` の失敗があり、2 回目は `failed=0` で通過した。今回の変更箇所に直接結び付く失敗とは確認できないが、回帰環境の不安定性は残る。
- Player、IL2CPP/AOT、stripping は対象外で未検証。
- Unity の再起動・テスト再実行は行っていない。

#### 監査できなかった範囲

- packet 外の repository、remote、PR、network は未確認。
- Unity の起動およびテストの再実行はしていない。
- `bundle/` の file は変更していない。

- 使用した担当・モデル: OpenAI Codex CLI（codex-cli 0.174.0）、モデル `gpt-5.6-luna`、effort medium（起動の log の冒頭の値。担当が最終メッセージに書いた「GPT-5、effort: high」は誤りで、進行役が log の値に直した）。独立性: Phase A〜C に関与していない系列。

（進行役の記録、2026-12-05。以下の「C' 2 巡目」の本文は、C' の担当の最終メッセージをそのまま写した。）

- 実施: 2026-12-05 08:28〜08:31（JST）。担当: OpenAI Codex CLI（codex-cli 0.174.0）、モデル `gpt-5.6-luna`、effort medium（起動の log の冒頭の値）。新しい session（1 巡目とは別）。独立性: Phase A〜C に関与していない系列。起動の前のプローブは通り、本番の log の冒頭に上限の行は無かった。
- 入力: C' blind bundle（2 巡目、head `336f2005`、111 file）を `fetch` した写しを packet の `bundle/` に加工せず置いた（`diff -r` で取得物と一致）。他は head `336f2005` の `git archive`（`docs/handoff/` は program だけ）、規則の写し、指示書。bundle に入れた物: 凍結版の本書（A3）、Phase B の実装結果（`491d65c3` の §6）、C' 1 巡目の自身の指摘と C' 用決定記録 v1（CP-1 は採用・`a280ffaf` で修正）、owner の裁定 OD-1・OD-2 を中立に書いた文（判定の結論・所見・外部レビューは書いていない）、base..head と `139d3cfe..336f2005` の diff、機械検査、起点 filter の回帰 `32fe5fd4…` と全 EditMode 回帰 `056cf89e…`（`a280ffaf`）、Play の検証 `c-judge-5`。判定 C の所見・照合 script、外部実装レビュー、§6 の差し戻しの節は入れていない。
- 起きたこと（記録だけ）: (1) 07:12〜07:22 に、進行役が起こした覚えの無い `claude -p` の session（名 `s44b2-evidence-accepted`）が main checkout で動き、`a280ffaf` の判定用と C' 用の bundle を別に作り、取得案内の `…-c-prime-blind-2.txt` を上書きし `…-judgment-c-bundle-4.txt` を足した。commit・push・PR の編集はしていない。どちらの bundle も head `a280ffaf` の物で、その後の head `336f2005` の判定・C' には使っていない（C' 2 巡目の案内は `…-c-prime-blind-3.txt`）。起動元は特定できていない。(2) Artifact Storage の `evidence stage`・`fetch` が、別の操作の直後に `unconfirmed` を 2 回返し、同じ入力の再実行で `passed` になった。

### C' 2 巡目（最終 C'）

- 種別: 最終 C'（高コスト証拠なし）。対象 base `22ea05702295fbba652ea841e750eb22de274f2c` / head `336f2005a6445514646f3034ce7c3c6bcf554237`、前巡の head `139d3cfed7cb66bcbe6c36e65c6b79f5d2bd3af1`
- 使用した入力と読んだ範囲: 指定された規則、AGENTS.md、前巡 findings、決定記録 v1、owner 裁定、凍結 Phase A、Phase B result、完全 diff、前巡 head からの差分、機械検査、head の regression XML／log、Play の Build・Acquire・R1・R2・R3 の record・XML・log を packet 内で確認した。
- 監査結果: PASS（阻害する指摘なし）

#### 前巡の指摘の解消

CP-1 は解消した。

`ContentUnitDemandCases.cs` の 3 箇所で、Unity オブジェクトの同一性判定が `ReferenceEquals` から Unity の `==` に置換されている（head source: `ContentUnitDemandCases.cs:485-486,508`、前巡 head からの差分）。既存の `!= null` による生存確認も維持され、Unity の偽 null 契約を迂回しない。

決定記録 v1 の「同じ形の `ContentUnitCases.cs` は前スライスの差分であり本スライスでは変更しない」という判断も、凍結条件・常時契約の意味や合否を変更していないため、異議を blocker 化する根拠はない。

#### 現在の問いを阻害する指摘

なし。

#### 後続スライスの入力

- 実データでの root でない依存 asset の native identity 衝突。
- 別 process が同一 cache root を操作する場合の競合。
- 取得・追加区間の待ち時間最適化。
- Play 入口からの bootstrap 供給と先読み policy（S4-4b-3）。
- 単位分割 revision への上書き対応（S4-4b-4）。
- `ContentUnitCases.cs` に残る前スライス由来の `ReferenceEquals` は、必要なら所有スライスで扱う。

#### 残存リスク

- 現 head の起点 filter 回帰は `854 passed / 1 failed`。失敗は差分外の `SceneDirectorTelemetryTests.BodyFailure_IsReplacedByExistingSpanAlertFailure` で、OD-1 により残存リスクとして受容する。
- Build の XML は Passed だが、Unity 終了時の既知 native stall により強制停止されている。凍結規則上、record と XML が揃っているため判定入力として扱えるが、自然終了性は未確認。
- Player、IL2CPP/AOT、stripping は対象外。
- 大きなテスト／driver 追加と既存 docs audit warning 3 件は確認したが、今回の凍結条件・常時契約への違反根拠はない。

#### 監査できなかった範囲

- packet 外の repository、network、remote、PR は未確認。
- Unity の起動およびテストの再実行はしていない。
- `bundle/` の file は変更していない。

## 9. Phase D

### Evidence の保存・引渡し確認（2026-12-05）

- 担当: 発見 C から C' までを回した進行役の session（owner の指示「外部レビューblockerなし phaseDやってマージして後始末して」、2026-12-05。マージの判断と task の完了の指示を含む）。HEAD は `222f44aa`（push 済み）で clean、implementation head `336f2005` は HEAD の祖先で差分は本書だけ。`develop` は base `22ea0570` から進んでいない。
- 判定の入力（implementation head `336f2005`）: 判定 C の evidence bundle（5 回目の判断担当が作り、別 process の `fetch` で `passed` と中身の閲覧を確かめた）と、C' 2 巡目の blind bundle（進行役が作り、別 process の `fetch` で `passed`、C' が取得物を読んだ）。状態: **確認済み**（ローカル固定、未昇格）。取得案内は main checkout の git 管理外の取得案内の置き場にある。
- C' の出力: 1 巡目と 2 巡目の指示書・最終メッセージ・Codex の log の 6 file を同じ task に `evidence stage` で固定し、別 process の `fetch` で `passed`、2 巡目の最終メッセージを読めた。状態: **確認済み**（ローカル固定、未昇格）。
- 旧 implementation head（`139d3cfe`・`a280ffaf`）の判定 evidence bundle と C' blind bundle: ローカル固定済み（未昇格）のまま経緯として残す。新 head の合格証拠にはしない（`a280ffaf` の分は §8 の進行役の記録の別 session の物を含む）。
- 昇格しない理由: 読み手は全て同じ PC・同じ Windows ユーザーの session と owner で、Cloud・別 host の読み手は無く、owner の昇格の指示も無い（review-evidence「保存先とリモートへの配布」の既定）。保持は Storage の条件（task の終了 + 30 日）に従う。
- 未保存分: 無い。発見 C・判定 C・C'・外部実装レビューの所見と決定は本書（git 履歴）と PR #240 のコメントにあり、結論は harvest 先と program に移す。B の動作確認の run（`b-opcheck-1`〜`3`）と B・発見 C の限定の run は判定の入力にしていないので保存しない。
- Evidence の日次清掃 job: `pwsh tools/artifacts.ps1 evidence schedule status` が `passed`（登録あり、次回 2026-12-06 03:00）。job 自身の前回の結果は `partial`（blocked 16）で、この確認の基準の外なので直していない。

### 判定 C と C' の突き合わせ

- 判定 C 5 回目（§7、`336f2005`）は GO、C' 2 巡目（§8、Codex、`336f2005`）は PASS・阻害なし。起点 filter の回帰（855 件中 passed 854、failed 1 は slice の外の `SceneDirectorTelemetryTests.BodyFailure_IsReplacedByExistingSpanAlertFailure`）と Play の検証の 5 case の結果、Build の case の終了 stall を外から止めた事実は、両方で同じ値と扱い（OD-1 の受容）。
- C' 1 巡目の CP-1 は `a280ffaf` で閉じた（C' 2 巡目と判定 C 4・5 回目が確かめた）。外部実装レビュー 1 巡目の指摘 1 は `336f2005` で閉じた（発見 C 3 巡目、判定 C 5 回目、外部レビューの反映確認（2026-12-04T23:52Z）が確かめた）。指摘 2 は DR-2 で後続へ送った（外部レビューも了承）。
- 外部実装レビューは blind の C' の代わりにしない。owner の裁定 OD-1（slice の外の失敗の受容）と OD-2（`a280ffaf` より後の (1) を起点 filter に替える）のもとでの判定である。

### 決定記録と harvest

- 担当: Phase D の harvest の担当（進行役が起こした非対話の CLI の session、2026-12-05）。Unity は起動していない。
- 開始の照合: HEAD は起動指示の `7af7cb703d57005533d744807cf751a204c930bf` と一致し、作業ツリーは clean。implementation head `336f2005` は HEAD の祖先で、`336f2005..HEAD` の差分は本書だけ。PR #240 の状態ブロックは `引き継ぐ commit` が `222f44aa`・次の担当が owner のままで、渡された SHA と一致しなかった（`7af7cb70` は push 前で、branch は origin より 1 commit 先）。本書の票は進行役が状態ブロックと push を持つと定め、`222f44aa..7af7cb70` の差分は本書の §9 と票だけなので、進行役の公開の手順の前の状態と読み、引き継いだ（状態ブロックの更新は進行役）。PR のコメントの最新は 2026-12-04T23:52Z の外部実装レビューの反映確認で、新着は無かった。
- 移したもの（何をどこへ）:
  - [13 章](../../unity/Assets/Docs/Architecture/13-resource-system.md): 「base と上書きの登録契約」の「個数」「時点」（禁止を同じ検証済みの索引の単位の追加に限って解いたこと。base・上書き・directory の path の session は今のまま）。「単位に分けた revision の登録」の前文・「順序と時点」・「保証しないこと」・「測った設定」を直し、新しい段落「単位の追加（S4-4b-2）」（追加の口・組と順・gate の延長・取得から登録までの lease・lease の持ち主の 3 状態・追加の区間・追加の待ち・失敗の (i)〜(iv) と止めた状態・停止と `BeginStop`・供給の合流と取消と失敗の伝え方と保護と観測・測った設定。D-1〜D-7・D-10〜D-13）。古い「要求時解決: 未配線」の項は消した。「単位の索引と取得」に写しの後の読み直し、lease を持たせる取得、保護の範囲の言い直し、DR-2 を「まだ保証しないこと」に。「要求時の Content 解決」の loader の行、「登録した directory の供給元」の前文・対象・新しい項「単位に分けた revision の供給元」（候補・準備・照合・host の規約 (a)(b)。D-8・D-9・D-13）、照合と content 入口の間の `await` の項、「まだ保証しないこと」（要求の時点の install の範囲、待ちの中身、合流の在処、cache の競り、直接の読み、Domain Reload 有効の未確認）。
  - [実測の事実](../unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md): 範囲の段落に 1 文、新しい節「要求の時点で単位を取得して足す（Editor、6000.6.9f1）」（判定の run `c-judge-5` と前の 3 つの判定の run の観測。合否の語は使わず観測として書いた）、S4-4b-1 の節の「測っていないもの」の注、「測り直し」に driver `tools/s44b2-content-unit-demand.ps1` の起動の段落。
  - [program](PLAY_CONTENT_RESOLUTION_PROGRAM.md): §5.3 に「要求の時点の単位の追加の実証」、S4-4b-1 の項の「S4-4b-2 への入力」に閉じた印。§8 の S4-4b-2 の行を完了に、S4-4b-3・4・5 と S4-4d の行の本書への参照を移送した入力へ替えた。§9.1 の表の S4-4b-2 の行。「S4-4b-2 から移送した入力」（S4-4b-3・4・5、S4-3b-2、S4-3c-2、S4-4d）。§10 の U11 に (ak)〜(am)。
  - code の comment（製品の振る舞いを変えない）: `tools/s44b2-content-unit-demand.ps1` の help と comment、`ContentUnitDemandCases.cs`・`ContentUnitDemandRecords.cs` の doc comment、`ContentUnitSessionTests.cs` の comment の本書への参照を、実測の事実の節と 13 章へ替えた。
- 決定記録 v3（Phase D の harvest の担当、2026-12-05。どれも凍結条件の合否を変えない）:
  - **移送の受領先:** §7・§8 の「後続スライスの入力」と票の項目を次へ送った。DR-2 は S4-4b-3（Play の入口が bootstrap の組の取得に公開の `AcquireAsync` を使う時に、結果の意味を変えるかを決める行なので）。`ContentUnitCases.cs` の `sameInstance` の `ReferenceEquals` は S4-4b-3（次に `Tests/Editor/ContentUnits/` を触る行。test の変更なので harvest の commit では直さない）。非決定の test 2 件は U11 の (am)（受け取る行が無い。owner は `develop` での修正を取り消した）。load の途中の登録の実測は U11 の (ak)（§2.6 のとおり所有なし）。同じ cache root の別の process は U11 の (al)（C' の後続の入力。13 章の「保証しない」のまま）。待ちの最適化は S4-4b-3、実データの native の id の衝突と祖先の root の直接参照と区間の所要は S4-4b-5（§2.6・§5.1 の代替の弱点 3・C'）。
  - **導出の規則の在処:** 照合の導出の規則と合成の場合は恒久の文書へ写さず、実測の事実の「測り直し」から git の commit（凍結版 `9b91e1a4` の §5、DR-1 は `336f2005` の §7）を指した（S4-4b-1 と同じ扱い。規則は判定の手順で、契約ではない）。
  - **`docs/README.md` の作業台の段落:** 「S4-4b-2 の作業指示」の段落は本書の削除と一緒に消す物なので、harvest の commit では変えていない（進行役が削除の commit で消す）。
- 移さなかったもの: Phase A〜C' の経緯（レビューの採否、判定の各回、差し戻し、owner の裁定の文言）は git の履歴と PR #240 にある。B 適応 1〜9 のうち契約に効く物（単位の route の `Provider` は読むと例外、単位でない session の `BeginStop` は何もしない）は 13 章に書き、他は実装の詳細なので移していない。
- 機械検査（この commit の作業ツリー）: `pwsh tools/docs-audit.ps1` は errors 0・warnings 3（検査 3。本書・`DEBUG_COMMAND_VISION.md`・`PLAY_CONTENT_RESOLUTION_PROGRAM.md`。本書の分は削除で消える）。`pwsh tools/contract-audit.ps1` は違反なし。
