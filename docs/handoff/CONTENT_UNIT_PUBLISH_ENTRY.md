# 単位に分けた revision を取得元へ出す製品の入口 — S4-4b-7

## 0. メタデータ

このtracked文書の全Phase欄では、各成果物の取得案内を渡す既存の引渡し先・担当と状態（未生成／未保存／ローカル固定済み（未昇格）／引渡し未完了／確認済み）を、公開可能な範囲で記録する。取得に使うreference・期待packageSha256の実値、ローカルpath、内部catalog/receiptはこの文書へ転記しない。

- type: `slice`（[program](PLAY_CONTENT_RESOLUTION_PROGRAM.md) §8 の S4-4b-7。HANDOFF 名は着手の時に決めると program にあり、本書で `CONTENT_UNIT_PUBLISH_ENTRY` に決めた）
- status: `D`（判定 C GO・外部実装レビュー阻害なし。Phase D の保存・引渡し確認と harvest は §9 に済んだ。owner がマージを指示した）
- branch: `claude/content-unit-publish-entry`（`develop` の `2058ea2a` から切った。PR の base は `develop`）
- implementation base commit: `2058ea2a`（`develop`、2026-12-07。S4-4b-4 のマージの後）
- implementation head commit: `5efbe4b78dd47c7a586584b6ba9e8d431d05bc48`
- A3 凍結記録: 承認者 owner（root）、2026-12-07、対象 Phase A revision 1（A3 統合案の rev.3。外部計画レビューの 2 巡目の指摘 1・2 と非阻害を反映した本文。§5.1）。根拠: 外部計画レビューの 2 巡目が「設計は承認。判定 C の文言の修正を済ませて A3 凍結・Phase B へ」と推奨し、owner が会話で「コメント来たので確認して その後で凍結しよ」と指示した。凍結版の commit はこの記録を含む commit（SHA は票の外で渡す）
- risk: `normal`（program の行のまま。§2.3 の D-6 に理由）
- owner: root（依頼者）
- created: 2026-12-07
- expires: 2027-01-31、または Phase D で harvest・削除した時点
- harvest to: [18 章](../../unity/Assets/Docs/Architecture/18-asset-description.md)「配信用 transport の公開境界」（単位の revision を出す入口の契約）と §4「単位に分けた build」、[13 章](../../unity/Assets/Docs/Architecture/13-resource-system.md)「単位の索引と取得」の記録の写しの保存の契約と「まだ保証しないこと（単位の記録の写しの保存）」、program §8 の S4-4b-7 の行・§5.3 の結論・「S4-4b-4 から移送した入力」の S4-3c-2 の項（記録の写しの保存の失敗の契約）
- Phase A snapshot の取得案内・状態: 不要（A3 凍結 script・機械向けの期待値 file を置かない。判定 C の答えは test の結果と §5 の誤った実装の patch の検査で、patch は判定 C が凍結版の本文から書く）
- Phase B result snapshot の取得案内・状態: 不要（implementation head の commit で固定する。stage を使わない）
- evidence bundle の取得案内・状態: 確認済み（ローカル固定、未昇格。§9）。判定 C の bundle（1 つ。task `content-unit-publish-entry`）。取得案内は owner の手元の取得案内の置き場（git 管理外）にあり、判断担当の別 session が案内の reference と期待 hash で fetch し、228 file の hash の一致と中身の閲覧を確かめた
- C' blind bundle の取得案内・状態: 不要（`risk: normal` で独立レビューと証拠の監査を省く。§5）
- 引継ぎ票:
  - **Phase D（2026-12-07）:** 外部実装レビュー（PR #248 のコメント）は阻害なし。owner が会話で Phase D・マージ・後始末を指示した。保存・引渡し確認と harvest は §9 に済んだ。本書は harvest の後に削除する（同じ branch の次の commit）。
  - **Phase B の完了（2026-12-07）:** 実装・test・§6 を 1 つの commit で切った（引継ぎ票の (b)。implementation head は上の欄の commit）。進行役が push し、PR の状態ブロックを更新した。
  - **発見 C の完了（2026-12-07）:** 阻害の指摘なし（§7）。B への差し戻しは 0 巡。
  - **判定 C の完了（2026-12-07）:** 実行担当と判断担当を別 session で行い、判断担当の記録を §7 に写した。判定 evidence を取った implementation head はローカルの軽量 tag `evidence/content-unit-publish-entry/1`（push しない）で到達可能に保つ。
  - **次の Phase・役割:** Phase D（マージの判断、owner）。判定 C の結論と、Phase D で harvest する先は §7 と §0 の harvest to。独立レビューと証拠の監査は省略（risk: normal）。進行役は判定 C の記録と PR の状態ブロックの更新で止まった。
  - **引き継ぐ commit:** この票を含む commit（SHA は進行役の起動指示で渡す）。implementation base・head は上の欄。
  - **読む範囲:** 進行役は §0・§2・§5・§5.1 の末尾の 2 巡目の表と、[SKILL.md](../../.agents/skills/osm-workflow/SKILL.md)、[flow.md](../../.agents/skills/osm-workflow/references/flow.md)、[phases-and-handoff.md](../../.agents/skills/osm-workflow/references/phases-and-handoff.md) の「引継ぎ票」「PR 状態ブロック」「実行担当と判断担当」。各担当は SKILL.md の「作業ごとの読み先」の表のとおり。
  - **進行役の手順:**
    1. 開始の照合: 渡された SHA と HEAD が一致し、作業 tree が clean で、branch が `claude/content-unit-publish-entry`。PR #248 の状態ブロックの `引き継ぐ commit` が同じ SHA。他の `Unity.exe` が動いていないか CIM で確かめ、動いていれば記録して終わるまで待つ（人や他の session の Unity を止めない）。この project を開いている Editor があれば Unity の batch は失敗するので、その時は待つ。
    2. Phase B の担当を起こす（下の「担当の起こし方」）。B は main checkout の同じ branch で §4 の順に実装し、T0・T1（§5 の起点 filter）を流し、§6 に実装の結果と「AC の小項目 → test の完全名（TestCase ごと）→ assert の行の範囲」の対応表を書き、実装と票を commit する（票の書き方は phases-and-handoff.md「引継ぎ票」の (a) か (b)）。push はしない。
    3. B の process の終了を待ち、commit を確かめる（差分が §3 の file と HANDOFF だけ、implementation head の欄が規則どおり）。整理の要る中間 commit があれば publish-and-history.md に従って整理してから、branch を push し、PR の本文の要約と状態ブロックを B の完了に更新する（PR は Draft のままでよい）。
    4. 発見 C の担当を起こす（新しい session、B の会話を渡さない）。発見 C は §2.7 の構造の軸の項目を全て含む構造レビューの記録と、阻害・非阻害の指摘を最終メッセージで返す。進行役が §7 に写して commit する。阻害の指摘があれば B を起こし直して修正させ（修正 1 巡につき 1 commit）、発見 C には修正差分だけを読ませる。B と発見 C の往復は phase-c.md の上限（4 巡）まで。
    5. 判定 C: 実行担当と判断担当を別の session にする。実行担当は (a) implementation head で全 EditMode 回帰 1 回（`pwsh tools/run-tests.ps1`、空 filter）、(b) head から作った捨てる detached worktree で、共用の基準 run 1 回と M-1〜M-23（M-5 は欠番）の patch を 1 件ずつ当てた名指しの test の run。patch は凍結版 §5 の M の文から自分で書き、製品の code だけを変える。Unity の実行は直列にする（同時に 2 つの Unity を走らせない。program の U11 の (aq)）。証拠は §5 の evidence bundle の中身で、[review-evidence.md](../../.agents/skills/osm-workflow/references/review-evidence.md) に従って `evidence stage` で固定する（task `content-unit-publish-entry`）。判断担当は実行担当の process が終わった後に起こし、bundle を取得して §2.7 の順と表で軸ごとに成り立つ・成り立たない・分からないを出す。判定は実行しない。進行役が §7 に写して commit・push し、状態ブロックを「判定 C 完了」にする（結論は状態ブロックに書かない）。
    6. 判定 C が NO-GO なら、戻り先（§2.7）が B の時だけ B に修正させ、修正差分の発見 C と、[取り直し](../../.agents/skills/osm-workflow/references/flow.md#取り直しと既知の失敗の受容)で決めた範囲の判定 C をやり直す。戻り先が Phase A の時と、§4 の「Phase B から Phase A へ差し戻す条件」に当たった時は、事実と一次証拠を §7 に書いて止まる（設計を足さない）。
    7. 止まる時と終わる時: §0 の票を次の担当（Phase D の owner、または止まった理由）へ書き換えて commit・push し、PR の状態ブロックを更新し、最終メッセージに経過・各担当の結果・未完了の事を書く。
  - **担当の起こし方（owner の指定、2026-12-07）:** 担当は進行役が CLI で background に起こす（`claude -p --model opus --permission-mode auto --output-format stream-json --verbose -n <名前> "<指示>"`。start_session のカードは使わない）。Claude の担当は Opus（Fable・Sonnet は使わない）。**Codex は利用の制限中で使わない（owner、2026-12-07）。** cursor-agent・cursor[bot] も使わない。担当への指示は「`docs/handoff/CONTENT_UNIT_PUBLISH_ENTRY.md` の §0 の引継ぎ票に従って <Phase と役割> を行う。引き継ぐ commit は <SHA>。」と、役割に固有の入力（読む範囲・worktree・前の bundle の取得案内の所在）だけにする。担当の完了は result の行ではなく process の終了で待つ（result の後も process が生きている間は `--resume` しない）。発見 C・判定 C の担当は、B と同じ model である事を「独立性制約あり（同じ系列の別 session）」と記録する。
  - **担当に共通の非対話の前提:** owner は答えられない。担当は確認を求めず、停止規則で止まる。他の担当を起こさない。B 以外の担当は HANDOFF を編集せず、commit・push・PR へのコメントをしない（記録・push・状態ブロックの更新は進行役）。結果は最終メッセージに全部書く。Bash の 1 回の呼び出しは 10 分までなので、Unity を伴う run は `Start-Process` で切り離し、10 分以内の前景の確かめ（results.xml の完成、log の終了行、process の生存）を繰り返して待つ。turn を終えると担当の session は終わるので、run の終わりを待たずに turn を終えない。Unity の終了の stall は [Harness README](../../tools/Harness/README.md#unity終了時の既知native-stallと調査の停止規則) の停止規則で止め、止めた run も XML が揃っていれば証拠にする。既知の受容（`-nographics` の VFX の `Inconclusive`、content build の staging の `Directory.Move` の access denied、終了の stall）は差し戻しにしない。
  - **必要な権限:** main checkout の読み書きと branch への通常の push（進行役だけ。force push と develop・main への push はしない）、Unity 6000.6.9f1 の batch 実行、Artifact Storage の通常操作（fetch・stage・inspect。AGENTS.md の Artifact Storage の通常操作の必読文書を先に読む）。資格情報の操作が要る時は止まる。
  - **停止規則:** 凍結条件（§2）を変えない。設計判断が要る時・凍結済みの条件の意味が変わる読みが要る時は止まって §7 に書く。機械向けの期待値・生成した fixture の値を git に入れない。
  - **引き渡さないもの:** 前の担当の会話。発見 C に B の会話、判定 C の判断担当に発見 C の会話を渡さない（記録された §7 と bundle は読んでよい）。

### 実測の方法

- base `2058ea2a` の main checkout（clean）で code と文書を読んだ。行数は `wc -l`。Unity は起動していない。
- 計画の入力: program §8 の S4-4b-7・S4-4b-5・S4-4b-6・S4-3c-2 の行、「S4-4b-1 から移送した入力」の `BUILDSYSTEM_STANDALONE_ENTRY.md` の再開の項、「S4-4b-3 から移送した入力」の S4-4b-7 の項・「次に判定 C で誤った実装の patch の検査と Play の record を使う行」の項（CP-F1・CP-F4・CP-F5）、「S4-4b-4 から移送した入力」の S4-3c-2 の 2 項。S4-4b-3 の HANDOFF（削除済み。commit `dd6fc082` の親）の §2.5・§2.6 の「素の project の公開の経路」と外部計画レビューの追加 2。
- 読んだ code: `ContentOriginHeadWriter`（`WriteUnits` :54-69、`WriteDraft` の置き換えと失敗の規則）、`ContentTransportPublisher.PublishUnits` :21、`ContentUnitPublisher.Publish`（:50-90 の受け付けの検査。Full・上書きでない・subset でない・単位の report の成功を build の後の report の file から確かめる）、`BuildContentCoordinator.Build`（:41-85。出力の root を `artifacts/bs2b` か `TestResults/bs3-fixture` に限る。`request.Units` があれば `BuildContentUnits` へ）、`BuildContentRequest`（単位の constructor は public）、`SampleGameContentBatch`（版 1 の build → publish → head の host の batch。段の注入 `Stages` と終了コード）、`ContentUnitEntryCases.Build`（:44-80。test の case が `BuildCore` の後に `ContentUnitPublishResult` を組み立てて `WriteUnits` を呼ぶ。版 2 の head の唯一の呼び手）、`ContentCacheStore.WriteUnitRecords`（`ContentCacheStore.Units.cs` :96-127）、`ContentCacheStore.Execute`（:124-138。IO の例外を `IoFailure` に包む）、`ContentUnitAcquisition.StoreUnitRecordsAsync`（:478-545）と `ContentUnitRecordsState`（:148-158）。

## 1. 目的と対象外

- 目的: Framework の利用者が、単位に分けた revision を取得元へ出す作業（単位に分けた build、単位と索引の publish、版 2 の head の書き込み）を、test の code ではなく Framework の 1 つの公開の操作で行えるようにする。失敗した時は、取得元の head が欠けた revision を指さず、どの段で止まったかを呼び手が区別できるようにする。あわせて、単位の記録の写しを cache に置く操作の失敗の結果を、実際に cache に残る物と食い違わないようにする。
- 利用者: host application の Editor の code（menu、CI の batch、build の script）を書く開発者。SampleGame を持たない project の開発者を含む。
- 対象外:
  - SampleGame の単位の宣言（境界の node・bootstrap の node）と、SampleGame の menu・batch からこの入口を呼ぶこと（S4-4b-5。宣言が無いと SampleGame の request を作れない）。
  - build の入力の公開の入口（`BuildUnitLayout` を含む build の入力の型と、生成物の root の読み口）の作り直し（`BUILDSYSTEM_STANDALONE_ENTRY.md` の再開。§2.8）。
  - build の出力の root の制限（`artifacts/bs2b` か `TestResults/bs3-fixture`）を解くこと（X7。program [ASSET_BUILDSYSTEM_INDEPENDENCE.md](ASSET_BUILDSYSTEM_INDEPENDENCE.md)）。
  - 版 1（単位に分けない目的 build）の batch（`SampleGameContentBatch`）をこの入口の形へ寄せること。
  - 取得元の掃除（索引から指されない公開物の削除）、同じ root への書き手の排他（今の head の書き手と同じく後から書いた方が勝つ）。
  - 単位の記録の写しの掃除の失敗の経路（program の「S4-4b-4 から移送した入力」の S4-3c-2 の 2 つ目の項。§2.6）。
- 現況:
  - 単位に分けた build（`BuildContentCoordinator.Build` に `BuildUnitLayout` を持つ `BuildContentRequest`）、publish（`ContentTransportPublisher.PublishUnits`）、版 2 の head（`ContentOriginHeadWriter.WriteUnits`）は、どれも public で在る。3 つを順に呼ぶ製品の code は無く、呼ぶのは test の case（`ContentUnitEntryCases.Build`、`ContentUnitCases.BuildCore`）だけである。S4-4b-3 の Phase D は、SampleGame の無い project の公開の経路の欠けの (a) としてこれを program に残した。
  - publish の受け付けの検査（Full であること・上書きでないこと・subset でないこと）は、build の後に report の file を読んで行う。publish できない request でも Unity の build は最後まで走る。
  - 版 1 には host の batch（`SampleGameContentBatch.Run`）があり、build → publish → 結果 file → head の順と、head の失敗で公開物を消さない規則を持つ。版 2 にはその順と規則を持つ物が無い。
  - `StoreUnitRecordsAsync` の `Failed` は「どの写しも置いていない」と書くが、`WriteUnitRecords` は 1 回の予約の後に file ごとに置き換えるので、途中の IO の失敗では先に置いた写しが残る。取消の検査は各 source を読む前だけで、最後の source を読んだ後の取消は書き込みへ進む（S4-4b-4 の外部実装レビューの指摘 1、P2。owner が 2026-12-06 に後続と決め、2026-12-07 に本スライスへ混ぜるよう依頼した）。
- UC ごとの利用者の入力:

  | UC | 利用者が選ぶ・入れるもの（誰がいつ） | 機械が決めるもの | 目的からの正当化 |
  |---|---|---|---|
  | UC1 単位に分けた revision を出す | 単位に分けた build の request（plan・snapshot・contentSet・出力の root・宣言・単位の宣言。開発時の宣言と、host の code が build の時に組む。今の単位の build と同じ入力で、新しい入力は無い） | mode は Full（request の値が Full でなければ入口が拒む）。revision の identity、単位の identity、索引の digest、head の版（2）と path（取得元の root の下の今の規則） | build の request は build そのものの入力で、入口が減らせない |
  | | 取得元の root（host の code が build の時に渡す） | 単位と索引と head の置き場は、この root の下の今の規則（`<root>/<単位の identity>/`、`<root>/<revision>/revision.json`、head の相対 path） | 取得する側が読む場所は host が決める（取得元の設定は host の物）。1 つの root で 3 つの置き場が決まるので、置き場を別々に入れさせない |
  | UC2 記録の写しを置く | なし（利用者の操作は増えない。結果の文面と取消の点だけが変わる） | — | — |

## 2. 意思決定と受け入れ境界

### 2.1 用語

- **出す（release）:** 単位に分けた build、単位と索引の publish、版 2 の head の書き込みを、この順に 1 回の呼び出しで行うこと。
- **取得元の root:** publish の先で、head を置く directory。今の `PublishUnits` の `publishRoot` と、`WriteUnits` が head を書く「索引の directory の親」は同じ directory である。
- **段:** 受け付け（build の前の request の検査）、build、publish、head の 4 つ。

### 2.2 理想の形と根

- **理想:** host は「何を、どこへ出すか」（request と取得元の root）だけを渡し、段の順、段の失敗の時に何を残し何を変えないか、結果の分類は Framework が 1 か所で持つ。publish できない request は Unity の build を始める前に拒む。版 1 の host の batch と同じ規則（head は最後、head の失敗で公開物を消さない）を、host ごとに書き直さない。
- **根:** 3 つの段の部品は Framework にあるが、順と失敗の規則を持つ物が無い。版 1 では host（`SampleGameContentBatch`）がそれを持ち、版 2 では test の case が持つ。publish の受け付けの検査が publish の段にしか無いので、build の前に拒む口も無い。
- **記録の写しの根:** 契約の文面（どれも置かない）が、実装（予約は 1 回、置き換えは file ごと）と合っていない。理想は (a) 全部を置くか何も置かないか、(b) 部分を許して文面をそれに合わせるか、のどちらかである。(a) は複数 file の巻き戻しが要り、写しは読む時に索引の digest で照合し直すので、部分の写しが誤った記録になる経路が無い。(b) を採る（owner が 2026-12-06 に採った外部実装レビューの方針）。

### 2.3 設計の決定（担当が決めた物。理由つき）

- **D-1 置き場は Framework の Editor（`OneStarMaker.Build.Content`）の公開の static class `ContentUnitRelease` 1 つ。** program の行は「Framework の Editor か host か」を A1 に委ねた。host に置くと SampleGame の無い project の欠け（S4-4b-3 の (a)）が残るので Framework に置く。3 つの段の部品と同じ asmdef なので、asmdef の参照は増えない。menu にしない: Framework は host の宣言（plan・snapshot・単位の宣言を作る materialization と tag の policy）を持たないので、Framework の menu は request を作れない。menu と batch は host が入口を呼んで作る（SampleGame は S4-4b-5）。
- **D-2 入口は 1 つ:** `ContentUnitReleaseResult Run(BuildContentRequest request, string originRoot)`。build 済みの結果から publish と head だけを行う入口は作らない（今の使い手は無く、`PublishUnits` と `WriteUnits` を順に呼べば書ける）。
- **D-3 受け付けの検査（build の前）:** 次のどれかに当たる呼び出しは、Unity の build を呼ばず（注入した build の関数も coordinator も呼ばず）、取得元の root に何も作らずに `Rejected` を返す: (1) `Units` が null、(2) `Mode` が `Full` でない、(3) plan の除外に `BuildExclusionReasonCode.NotInSubset` がある（`BuildPlan.ExcludedContent` の `ReasonCode` で見る。publisher と同じ enum 名）、(4) 取得元の root が build の workspace の領域 `<request.ArtifactsRoot>/work` と同じか、その下にある（`Path.GetFullPath` で正規化した字面を、coordinator の `SamePath`・`Contained` と同じ比べ方で比べる）。これらは `ContentUnitPublisher.Publish` が build の後に report から拒む条件のうち、request から決まる物である。上書きは検査しない: 公開の型の上で、上書きの request（`BuildContentRequest` の上書きの constructor 2 つ）は `Units` を持てず（`Units` は単位の constructor だけが入れる get-only の欄）、`Units` が null の検査に必ず当たる（A2 の AG-1・CX-2。上書きの検査は届かない分岐になり、誤った実装の検査で区別できない）。publish の段の `outcome.overlay` の検査は残る。(4) の理由（外部計画レビュー 1 巡目の P1）: Full の build は adapter を呼ぶ前に workspace（単位の build は `work/<target>.units/<contentSet>/<unit>`、`BuildContentUnits.cs:120-128`。宣言の無い build は `work/<target>/<contentSet>`）の中身を消す。publisher の包含の検査は今回の単位の `content/<identity>` との関係しか見ないので、取得元の root を workspace の下に置くと、1 回目は公開と head まで通り、次の Full の build が publish の段に入る前に前の公開物と head を消す（`BuildFailed` でも head が無くなり、I2 に反する）。build が触る他の領域（`staging/`・`content/`・`reports/` の下）は、呼び出しごとに新しい identity の名前で作り、消すのは自分が作った物だけなので、既存の取得元を消さない（`BuildContentUnits.cs:122-123、158-167`、`BuildContentCoordinator.Build` :55-60）。保証の範囲: 比べるのは正規化した path の字面だけで、junction・symbolic link による別名（取得元の root の側の別名が workspace を指す）は見ない（`ClearWorkspace` は workspace の経路と子の reparse point を拒むが、取得元の側の別名は見ない）。取得元の root が `<ArtifactsRoot>` やその祖先である形は入口では拒まない（workspace の掃除は workspace の中だけで、取得元の root の直下の単位・索引・head の置き場の名前は `work` にならない）。その形は publish の段の今の検査（build の content の source を含む公開先を拒む。`ContentUnitPublisher.cs:84-86`）が `PublishFailed` で止める（build は走る。受け付けの検査を publisher の結果依存の検査の写しにしない）。publish できる条件は、版 1 の publisher、単位の publisher、入口の 3 か所に写る（入口は request から決まる分だけ）。条件を変える時に 3 か所を揃えるよう、入口と 2 つの publisher の受け付けの検査に互いを指す comment を置く（A2 の AG-5）。publish の段の検査は残す（report の file の照合は build の結果に対する検査で、request の検査で置き換えられない）。取得元の root の path の検査（build の content の source の外であること等）は publish の段の契約のまま入口に写さない。`originRoot` が null・空白なら `ArgumentException`（呼び手の誤り。coordinator の出力の root の誤りと同じ扱い）。
- **D-4 段の順と失敗の規則:**
  - build の結果が成功でなければ `BuildFailed`（`Build` に結果）。publish も head もしない。
  - publish が例外を投げれば `PublishFailed`（`Failure` に例外）。head は書かない。publish の途中の失敗で先に置いた単位が残るのは `PublishUnits` の今の契約のまま（索引を公開しないので、どの head からも指されない）。
  - head の書き込みが例外を投げれば `HeadFailed`（`Published` に publish の結果、`Failure` に例外）。公開物は消さない（版 1 の batch と同じ。消すと head の書き手が置き換えに成功した後の後片付けの失敗と区別できず、head が消えた revision を指しうる）。head は書き手の契約どおり前の bytes のまま（無かった時は無いまま）。
  - head の書き込みが成功すれば `Released`（`Build`・`Published`・`Head` が揃う。`Head.Diagnostics` は後片付けの失敗で、成否を変えない）。
  - 段の例外は result に入れて返し、入口の外へ投げない。外へ投げるのは呼び手の誤りの 2 つだけ: 入口の引数の検査（`request` が null、`originRoot` が null・空白。`ArgumentException`）と、build の段が投げる `ArgumentException`（coordinator の出力の root・contentSet の誤り。今の `Build` のまま）。build の段のそれ以外の例外（preflight・hash・report の IO 等）は `BuildFailed`（`Build` は null、`Failure` に例外）。publish の段と head の段は例外の型に依らず全てを結果に入れる（publish の `ArgumentException` も `PublishFailed`、head の段の `ContentOriginHeadWriteException` 以外の例外も `HeadFailed`。A2 の AG-2・CX-10）。
  - `HeadFailed` の時の head: 書き手の契約で、置き換えの失敗の時は前の bytes に戻る（無かった時は無いまま）。書き手が戻せなかった時だけ、head が無く backup が残り、その path が `ContentOriginHeadWriteException.Diagnostics`（結果の `Failure`）にある。入口はこの区別を消さず、`Failure` をそのまま渡す（目的レビューの「head が変わったかを呼び手が見分けられる」）。
- **D-5 結果の型:** `ContentUnitReleaseResult`（public sealed、`internal` の constructor）は `State`（`ContentUnitReleaseState`: `Released`・`Rejected`・`BuildFailed`・`PublishFailed`・`HeadFailed`）、`Reason`（人が読む文。契約ではない。ただし `Rejected` の `Reason` は当たった条件の語（`Units`・`Mode`・`Subset`・`OriginRoot`）を ordinal で含み、当たらなかった条件の語を含まない。AC-R2 の test 上の約束）、`Build`（`BuildContentResult?`）、`Published`（`ContentUnitPublishResult?`）、`Head`（`ContentOriginHeadWriteResult?`）、`Failure`（`Exception?`）、`IsSuccess`（`State == Released`）を持つ。欄は到達した段の成果物だけを持ち、到達しなかった段の欄は null（外部計画レビュー 1 巡目の P2）:

  | State | `Build` | `Published` | `Head` | `Failure` |
  |---|---|---|---|---|
  | `Rejected` | null | null | null | null |
  | `BuildFailed`（成功でない build の結果） | その結果 | null | null | null |
  | `BuildFailed`（build の段の例外。`ArgumentException` 以外） | null | null | null | その例外 |
  | `PublishFailed` | build の結果 | null | null | publish の段の例外（同じ instance） |
  | `HeadFailed` | build の結果 | publish の結果 | null | head の段の例外（同じ instance。包み直さない） |
  | `Released` | build の結果 | publish の結果 | head の結果 | null |
enum の値の順は契約にしない（整数で比べる使い手を作らない）。ログは出さない（呼び手が結果から出す。Framework の入口に log の口を足さない）。dialog・progress bar 等の Editor の UI を出さない（batch mode の CI から呼べるように。目的レビュー）。
- **D-6 risk は `normal`。** 公開の型を 3 つ（入口・結果・状態の enum）足すが、既存の public の 3 つの段を順に呼ぶ合成で、新しい状態・寿命・並行処理・依存を持たない。head の書き手の並行の契約（後から書いた方が勝つ）は今のまま。高リスクの例の「公開 API」に字面では当たるが、[Phase A の内部フロー](../../.agents/skills/osm-workflow/references/phases-and-handoff.md#phase-a-の内部フロー) の例は観点と独立性を割り当てるための物で、契約の面積が小さく既存の部品の契約を変えないので program の行の `normal` を変えない。
- **D-7 test のための段の注入:** `internal` の overload `Run(request, originRoot, Stages stages)` を置き、public の `Run(request, originRoot)` は `Run(request, originRoot, Stages.Default)` に委ねるだけにする（構造レビューで確かめる）。`Stages` は build・publish・head の 3 つの関数を持ち、既定（`Stages.Default`）は `new BuildContentCoordinator().Build`・`ContentTransportPublisher.PublishUnits`・`ContentOriginHeadWriter.WriteUnits`。`Stages.Default.WithBuild(...)` で build だけを差し替えられる。成功の経路の test（AC-R1）は既定の publish と head をそのまま使い、build だけを fake の adapter の coordinator（internal の constructor）に差し替える。こうしないと既定の publish・head の配線（版 1 の書き手の誤配線など）をどの test も通らない（A2 の CX-1）。失敗の注入は失敗の経路の test だけで使う。受け付けの検査は注入した build の関数を呼ぶ前に行う（呼ばれた回数で観測する）。
- **D-8 記録の写しの保存の契約（S4-4b-4 の外部実装レビューの指摘 1 の方針のまま）:**
  - `Failed` の意味を、cache が返した失敗の code で 2 つに分けて書く（A2 の AG-4・CX-5）: (i) 予算の不足（`ContentDeliveryFailureCode.BudgetUnsatisfied`。予約は書く前に行う）と、その revision の単位が 1 つも installed でない時（`WriteUnitRecords` が false）は、どの写しも置かない。`Reason` は `no record copy was saved` を含み、`may remain` を含まない。(ii) それ以外の code（`IoFailure` ほか）は、失敗の前に置いた検証済みの写しが残りうる。`Reason` は `may remain` を含み、`no record copy was saved` を含まない（書く前の失敗も含めて「残りうる」と言うのは偽にならない側に倒した）。`ContentUnitRecordsState.Failed` の XML 文書、`StoreUnitRecordsAsync` の remarks、`WriteUnitRecords` の summary（「どの写しも置かない」が予算の不足だけを指すこと）を同じ語で直す。
  - 取消の最後の点は、`verified.Count != 0` の分岐の中、`WriteUnitRecords` を呼ぶ直前とする（A2 の AG-3・CX-11）。そこで token が取り消されていれば `Canceled`（写しを置かない）を返す。検証できた単位が 0 件なら取消を見ず、今の結果（`Incomplete`）のまま。一部の単位だけ検証できた時にこの点で取り消されると、今の `Incomplete` でなく `Canceled` になる（I6 の例外。取消を尊重する側に倒す）。`WriteUnitRecords` を呼んだ後に token を見ない（cache の transaction の中で止めない。構造レビューで確かめる。A2 の CX-9）。
  - 複数 file の巻き戻しは作らない。記録の写しの失敗を取得の失敗に上げない今の形（13 章）は変えない。`WriteUnitRecords` の書き方（1 回の予約、file ごとの置き換え）は変えない。

### 2.4 このスライスの問いと、進める最低条件

- **このスライスが答える問い:** 単位に分けた revision を、test ではなく Framework の公開の入口 1 つで出せて、その結果を今の取得（版 2 の head の調停と索引の探索）がそのまま見つけ、失敗の時は取得元の head が欠けた revision を指さずに止まった段が分かるか。
- **不変条件:**
  - **I1 head は公開を終えた revision だけを指す。** 入口が書く head は、同じ呼び出しで索引の公開まで終えた revision と、その索引の digest を指す。崩しうる経路: publish の前か publish の失敗の後に head を書く、publish の結果でない revision（前回の結果、別の request の結果）を head の書き手へ渡す、版 1 の書き手（`Write`）で単位の revision を書く。探索した境界: `WriteUnits` は公開先の索引を読み直して publish の結果の digest・revision・directory 名と照合する（:56-68）ので、索引が publish の後に変わった時は書かない。入口が守るのは順と、渡す値が同じ呼び出しの publish の結果であることである。
  - **I2 失敗した呼び出しは今の head を変えない。** `Rejected`・`BuildFailed`・`PublishFailed`・`HeadFailed` のどれでも、取得元の head は呼び出しの前の bytes と最終書き込み時刻のまま（無かった時は無いまま）。**例外（書き手の今の契約）:** `HeadFailed` で書き手が backup を戻せなかった時だけ head が無く、その事実と backup の path が結果の `Failure` の診断にある（D-4）。取得元の root と workspace の重なりの保証は D-3 の (4) の範囲（正規化した path の字面。別名は見ない）に限る。崩しうる経路: publish の失敗を握って head へ進む、head の失敗を巻き戻すつもりで head を消す・前の bytes を読み直して書き戻す（bytes は同じでも、書き手の「head が無い瞬間を見せない」契約を破る）、`Failure` を包み直して診断を落とす、取得元の root を build の workspace の下に置いて build が head を消す（D-3 の (4)）。探索した境界: 書き手の置き換えの失敗の戻し（`RestoreIfHeadMissing`）は書き手の契約で、入口は触らない。並んだ書き手（同じ root への別の呼び出し）が書いた head は I2 の対象外（後から書いた方が勝つ今の契約）。
  - **I3 publish できない呼び出しで build も公開もしない。** D-3 の 4 つの条件のどれかに当たる呼び出しは、Unity の build（coordinator）を呼ばず、取得元の root に file も directory も作らず、取得元の root に在る物を消さない。崩しうる経路: 検査を build の後（publish の段）にだけ置く、`Units`・`Mode`・subset・取得元の root の位置の検査の 1 つを落とす、検査の前に取得元の root を作る、取得元の root を workspace の下に置いたまま Full の build へ進む（build が workspace を消す。D-3 の (4)）。
  - **I4 head の失敗で公開物を消さない。** `HeadFailed` の時、公開した単位と索引は残り、結果の `Published` がそれを指す。崩しうる経路: head の失敗を publish の失敗と同じに扱って公開物を消す。
  - **I5 記録の写しの結果は cache の中身と食い違わない。** `Failed` の文書と `Reason` が「どれも置かない」と言うのは、写しを 1 つも置かない経路（予算の不足、installed なし）だけである（D-8 の (i)）。`Canceled` を返した時は写しを 1 つも置いていない。崩しうる経路: IO の失敗の文を「置いていない」のままにする、最後の source を読んだ後の取消で書き込みへ進む、取消を `WriteUnitRecords` の後にも見て置いた写しを `Canceled` と報告する。
  - **I6 今の経路を変えない。** `BuildContentCoordinator.Build`・`PublishUnits`・`WriteUnits`・`Write`・版 1 の batch・`StoreUnitRecordsAsync` の成功・`Incomplete`・予算の不足の結果と置く写しは今と同じ。崩しうる経路: D-3 の検査を publisher か coordinator へ移して今の呼び手（Incremental の単位の build を作る test）を壊す、記録の写しの取消の点を足す時に `Incomplete` の判定の順を変える（D-8 の、一部だけ検証できた時の取消は例外として決めた）。
- **成立条件:**
  - **S1 出せる:** 単位に分けた request と取得元の root で入口を 1 回呼ぶと `Released` が返り、取得元の root に単位・索引・版 2 の head が在り、今の取得の調停（`ContentAcquisition.AcquireAsync`、pin なし、その root の directory の取得元）が `UnitRevision` を返し、その revision と索引の digest が結果の `Published` と等しく、索引の探索（`ContentUnitIndexSearch.FindIndexAsync`）がその revision と digest で索引を返す。取得元の root に別の revision が既に公開されていても同じ（2 回目の呼び出しの head は 2 回目の revision を指す）。
  - **S2 止まった段が分かる:** 段ごとの失敗が D-4 の状態と欄で返る。
  - **S3 記録の写しの取消の点:** 最後の source を読んだ後に取り消すと `Canceled` で、写しを置かない。

### 2.5 受け入れ条件

軸は 2 つ: **R**（出す入口）、**C**（記録の写し）。どれも offline の EditMode の test で、AC の小項目ごとに test の完全名を §5 の表で結ぶ。

- **AC-R1（S1、I1）** 合成の単位の topology（`UnitTopology`）と fake の adapter（`BuildContentUnitsTests.UnitAdapter` と同じ形）を持つ coordinator を段に渡して入口を呼ぶと `Released` で、(a) 取得元の root に索引の単位ごとの `<identity>/transport.json` と `<revision>/revision.json` と版 2 の head が在る、(b) head を `ContentOriginHead.Read` で読むと版 2 で、revision と `manifestSha256` が `Published.Revision`・`Published.IndexSha256` と等しい、(c) `ContentAcquisition.AcquireAsync`（pin なし、`ContentOrigins.Directory` でその root を `AcceptDeclared` で渡す）が `UnitRevision` を返し、`Revision`・`IndexSha256` が (b) と等しい、(d) `ContentUnitIndexSearch.FindIndexAsync` がその revision と digest で索引を見つける、(e) 同じ取得元の root で 2 回目を呼ぶ（1 回目の revision R0 の公開物が在る）と `Released` で、head と (c) の結果は 2 回目の `Published` の revision と digest を指し、R0 の公開物は残る。呼び出しは build だけを差し替えた `Stages.Default.WithBuild(...)`（D-7）で、publish と head は既定のまま。期待の revision と digest は入口の結果と、test が `<root>/<結果の revision>/revision.json` の bytes から求めた SHA-256 の両方で突き合わせる（入口の method で期待を算出しない）。失敗例: 版 1 の書き手で書く実装は (b)・(c) が落ちる。head を取得元の root でない所へ書く実装は (a)・(c) が落ちる。前の呼び出しの publish の結果を持ち越して head の段へ渡す実装は (e) が落ちる（2 回目の head が 1 回目の revision を指す。revision の名前の並びに依らず必ず起きる）。
- **AC-R2（I3）** 4 つの条件に 5 件の呼び出しを当てる。各件は 1 つの条件だけに当たり、他の条件は満たす（A2 の CX-3）: (1) `Units` なし（7 引数の constructor で `Mode` は `Full`、subset なし）、(2) `Mode` が `Incremental`（`Units` あり、subset なし）、(3) subset（`Full`、`Units` あり、plan は `WithSelectedSubset`）、(4) 取得元の root が `<ArtifactsRoot>/work/<target>.units/<contentSet>/<単位>/origin`（他の条件は満たす。呼び出しの前にその root に有効な版 2 の head と単位の公開物を置き、head の最終書き込み時刻を過去の固定値にする）と、`<ArtifactsRoot>/work` そのもの。それぞれ `Rejected` で、注入した build の関数の呼び出しは 0 回、取得元の root は呼び出しの前に無ければ無いまま（在れば、再帰の file の一覧と各 file の SHA-256 と最終書き込み時刻が同じ）。`Reason` は当たった条件の語（`Units`・`Mode`・`Subset`・`OriginRoot`）を ordinal で含み、他の 3 語を含まない。(4) は build の段に、fake の adapter を持つ実の coordinator（`Stages.Default.WithBuild(...)`）を渡す: 検査を外すと、その coordinator の Full の build が workspace を消して head と公開物が無くなるので、検査の欠けが head の bytes の比較で赤になる。対照として、4 つの条件のどれにも当たらない呼び出し（取得元の root は `<ArtifactsRoot>/transport` のような work の外）は build の関数を 1 回呼ぶ。もう 1 つの対照として、取得元の root を `<ArtifactsRoot>` そのものにした呼び出しは `Rejected` でなく、build の関数を 1 回呼び、publish の段の今の検査で `PublishFailed` になる（入口が拒みすぎないことの観測。D-3）。失敗例: 検査を publish の段にだけ持つ実装は build の関数を 1 回呼ぶ。1 つの検査を落とす実装はその request で `Rejected` でない。
- **AC-R3（I2、S2）** 取得元の root に前の head（版 1 か版 2 の有効な head。最終書き込み時刻を過去の固定値にしておく）を置いた状態で、(a)〜(c')・(e)・(f) の件で head の bytes と最終書き込み時刻が前と同じ（A2 の CX-7。(d) は head が書き換わる成功の件なので除く）。(a')・(b')・(c') では `Run` を `Assert.That(() => …, Throws.Nothing)` の中で呼び、その行を §6 の assert の範囲に入れる（例外が外へ出る誤りを assert の行で観測するため）: (a) build の関数が成功でない結果を返すと `BuildFailed`、publish と head の関数の呼び出しは 0 回。(a') build の関数が `ArgumentException` でない例外（`IOException`）を投げると `BuildFailed`、`Build` は null、`Failure` がその例外。(b) publish の関数が例外を投げると `PublishFailed`、`Failure` がその例外、head の関数の呼び出しは 0 回。(b') publish の関数が `ArgumentException` を投げても `PublishFailed`（外へ投げない）。(c) head の段で置き換えが失敗すると `HeadFailed`、`Failure` が書き手の `ContentOriginHeadWriteException`（既定の書き手を、置き換えが失敗する `Operations` で包んだ関数を注入する。test は internal の `WriteUnits(published, operations)` を使ってよい）。(c') head の関数が `IOException` を投げても `HeadFailed`。前の head が無い場合の (b) で head が作られない。(d) 対照: head の段が成功し `Head.Diagnostics` が空でない（後片付けの失敗を注入する）時は `Released`。(e) build の関数が `ArgumentException` を投げると、入口の外へ同じ例外が出て、publish と head の関数の呼び出しは 0 回。(f) head の関数が、書き手が backup を戻せなかった時の形の `ContentOriginHeadWriteException`（`Diagnostics` に backup の path の行を持つ物。test は internal の constructor で作ってよい）を投げると `HeadFailed` で、`Failure` はその同じ instance（参照が等しい）で、`Diagnostics` の backup の path の行が読める。(g) 全ての件で、結果の欄が D-5 の表のとおり（到達した段の欄だけが非 null、`IsSuccess` は `Released` の時だけ真）。失敗例: publish の失敗を握って head へ進む実装は (b) で head の関数を呼ぶ。`ContentOriginHeadWriteException` だけを捕まえる実装は (c') で入口の外へ例外が出る。
- **AC-R4（I4、S2）** AC-R3 の (c) で、公開した単位の directory と索引の file は残り、`Published` の `IndexPath` と各単位の `Path` が在る file・directory を指す。`Build` も結果に在る。失敗例: head の失敗で公開物を消す実装はここで落ちる。
- **AC-R5（I6）** 既存の `BuildContentUnitsTests`・`ContentOriginHeadWriterTests`・`ContentUnitRevisionArbitrationTests` と、`SampleGameContentBatch` の test が今の期待のまま通る（判定必須の全回帰の中で読む）。`BuildContentCoordinator` は変えない（Phase B の差分にその file が無い）。`ContentTransportPublisher`・`ContentUnitPublisher` の受け付けの検査の判定は変えず、差分は D-3 の互いを指す comment だけ（構造レビューで読む）。
- **AC-C1（I5）** fixture の索引で installed でない 2 つの単位（索引の順で前の物を A、後の物を B）を選び、B の写しの path に先に directory を作って置き換えを失敗させると、`StoreUnitRecordsAsync` は `Failed`・`FailureCode` が `IoFailure`、`Reason` は `may remain` を含み `no record copy was saved` を含まない。A の写しの file（fixture の `Copy(A)` の path）が在り、その bytes の SHA-256 は索引の A の `manifestSha256` と等しい。B の写しの file は無い（A2 の CX-8: installed の単位は写しが無くても `ReadUnitRecords` が installed の `transport.json` を返すので、写しの在りかは file で直接見る）。`ContentUnitRecordsState.Failed` の XML 文書が (i) と (ii) を分けて書く（構造レビューで読む）。
- **AC-C2（I5、I6）** 予算の不足の `Failed`（今の test）は、写しを 1 つも置かず、`Reason` が `no record copy was saved` を含み `may remain` を含まない。installed の単位が無い時の `Failed` も同じ。
- **AC-C3（S3、I5）** 最後の単位の stream が最後の `ReadAsync` で 0 を返した後（その stream の `Dispose` の中）に token を取り消す fake の source で、`StoreUnitRecordsAsync` は `Canceled`、写しの directory が無い（`WriteUnitRecords` を呼ばない）。前提: base の code ではこの fake で `Stored` になる（`ReadIndexAsync` は `ReadAsync` に token を渡すので、読みの最中に取り消す fake は base でも `Canceled` になり、取消の点を区別できない。A2 の CX-4）。最初の単位の読みの前の取消も今と同じ `Canceled`（今の test）。失敗例: 取消の検査を読みの前にだけ持つ実装は写しを置いて `Stored` を返す。
- **AC-X1（機械検査）** `contract-audit`・`docs-audit` が通り、新しい・編集した `.cs` の先頭に `#nullable enable`、`record` なし、Runtime の asmdef に `UnityEditor` なし、asmdef の参照の追加なし。Phase B の commit が変える file は §3 の責務マップの file だけ（program の §8 の教訓どおり、Phase A の commit が変えた文書は数えない）。

### 2.6 スライス分割の判断（A1 の終わり）

- 契機: 独立した変更理由が混在する（出す入口と、記録の写しの保存の契約）。
- 判断: 分けない。理由: (1) owner が 2026-12-07 に、S4-4b-4 で後続にした小さな修正を本スライスへ混ぜるよう依頼した。(2) 2 つは触る file・asmdef・test が重ならず（Editor の `Build.Content` と Runtime の `Distribution`）、AC と test を別に持つので、片方の失敗が他方の判定を曇らせない。(3) 記録の写しの修正は 2 か所の文面と 1 つの取消の点で、独立のスライスにすると Phase の固定費が中身を上回る。
- program の割り当ての変更: 「S4-4b-4 から移送した入力」の S4-3c-2 の 1 つ目の項（記録の写しの保存の失敗の契約）を S4-4b-7 へ移す。2 つ目の項（記録の写しの掃除の失敗の経路）は S4-3c-2 に残す: 索引の写しの既知の欠けと同じ形（最後の単位の追い出しの tombstone・削除の失敗で写しが残り使用量に数え続ける）で、直すなら cache の修理（S4-3c-2 の主題）と同じ仕組みで両方を直すのが筋で、写しだけを先に直すと修理の経路が 2 つになる。提供する機能・保証・優先順は変えない移し替えなので担当が決め、program を同じ変更で直す。
- 判定 C の運用の項（「S4-4b-3 から移送した入力」の CP-F1・CP-F4・CP-F5。「S4-4b-7 か S4-4b-5 の A1」と宛てられている）を本スライスの §5 の判定 C の手順に取り込む（(2) の enum の順を動かす M は本スライスに無いので、該当なしと記録する）。

### 2.7 判定定義と停止規則

判定 C の答えは軸ごとに 3 つ: **成り立つ**、**成り立たない**（NO-GO。戻り先は B）、**分からない**（証拠不足。NO-GO で、設計の答えにしない）。**分からないは「製品の振る舞いの観測まで届かなかった」時だけ**に限る。判定 C は小項目ごとに次の順で当てる（外部計画レビュー 2 巡目の指摘 1）: (1) patch を当てていない implementation head の全回帰の run で、製品の code（`unity/Assets/OneStarMaker/Scripts/` と `unity/Assets/SampleGame/` の test でない asmdef）の compile error が、その run の Unity の log（`error CS` の行と file の path）か `run-tests.ps1` の step の記録で確定したら、XML が無くても全ての小項目が成り立たない（戻り先は B）。test・fixture の asmdef の compile error と、環境の失敗（Unity が起動しない・project が別の Editor で開かれている・license 等）は製品の反証に入れない（分からない。流し直す）。(2) 完成した全回帰の XML で、小項目の test が受容外の `Failed` なら成り立たない（基準 run・M の条件は当てない）。(3) (1)・(2) のどちらも確かめられず観測が欠けた時（XML が完成していない、test が XML に無い等）と、分からないの条件に当たる時は分からない。(4) 残りは成り立つの条件を当てる。M の patch を当てた tree の compile error は今のとおり検出に数えず、その M は分からない。製品の code が compile できない（上の (1) で確定した時）・製品の code の例外で test が落ちたのは観測が届いた結果なので「成り立たない」に入れ、分からないへ逃がさない。

| 軸 | 成り立つ | 成り立たない | 分からない（証拠不足） | 分からない時の出口 |
|---|---|---|---|---|
| R・C（offline。AC-R5 は除く） | 小項目ごとに §6 の対応表（Phase B が TestCase ごとの完全名で書く）が test を結び、全 EditMode 回帰の XML でその test が `Passed`。TestCase を持つ test は、XML の case の数が §5 の件数（AC-R2 の `Run_RejectsBeforeBuild` 3、`Run_OriginRootUnderTheWorkspace_…` 2、AC-R3 の (a) 2・(b) 3・(c) 2）以上で、全て `Passed`。かつ、小項目に名指しした M の patch を当てると、名指しの test のどれかが「赤の条件」で `Failed` になる | 小項目の test が全回帰の XML で `Failed`（既知の受容の条件に当たらない失敗。製品の code の compile の失敗を含む） | 小項目に対応表の行が無い・XML に無い・`Passed` でない（`Inconclusive`・`Skipped`・`Ignored`）。名指しの M の patch で名指しの test が赤の条件で落ちない。patch が当たらない・compile できない（判定 C の patch の誤りで、製品の答えではない）。全回帰で `Passed` の test が、基準 run（patch なし）で `Passed` でない（環境の差。基準 run を取り直す）。全回帰の XML が完成していない | B に戻して test を足すか強める。patch の誤りは判定 C が凍結版の文から書き直して取り直す。XML の欠けは流し直す |
| 構造（AC-C1 の文書、AC-R5 の差分の範囲、D-1〜D-8 の形。public の `Run` が `Stages.Default` に委ねるだけであること、`WriteUnitRecords` の呼び出しの後に token を見ないこと、受け付けの検査の互いを指す comment） | 発見 C の構造レビューの記録が各項目を「一致」と書き、その根拠の file:行がある。publisher 2 つの差分は `git diff -U0` の追加・削除の行が全て comment の行 | 一致しない項目がある。publisher の差分に comment でない行がある | 構造レビューの記録が無い、項目が抜けている | 発見 C を取る |
| AC-R5（今の経路を変えない） | 全回帰の XML の failed 0（既知の受容を除く）で root result `Passed`。AC-X1 の差分の一覧に既存の test の file の変更が `ContentUnitRecordCopyTests.cs` の追加・`Reason` の検査の追加の外に無く、`BuildContentCoordinator.cs` が無い | 既存の test が受容外の `Failed`。差分の一覧に変えないと決めた file がある | 全回帰の XML が完成していない。差分の一覧が無い | 流し直す・一覧を取る |
| 機械検査（AC-X1） | 通る | 違反 | 走っていない・出力が無い | 走らせる |

- **赤の条件（M の検出の読み方）:** 名指しの test が `Failed` で、その失敗の位置（XML の stack trace の test の file の行）が、その小項目を観測する assert の行（§6 の対応表に Phase B が assert の行の範囲を書く。範囲は Arrange の行と `Run` の前の行を含まない。発見 C の構造レビューで範囲が観測の行だけであることを読む）にある時だけ「検出」とする。stack trace の test assembly の frame のどれかが範囲にあれば検出（helper の中の assert を含む）。SetUp・TearDown・fixture の失敗、compile の失敗、名指しの test でない test だけの失敗、assert の行の外の例外（観測の前に落ちた）は検出に数えない（その M は分からない）。M は 1 件ずつ元の tree に当てる。基準 run（patch なし）は、同じ head・同じ worktree・同じ環境で、名指しの test を全て含む filter で 1 回取れば全ての M に共用してよい（その run で対象の test が全て `Passed` であること。外部計画レビュー 2 巡目の非阻害）。
- **観測の前に落ちない書き方（Phase B への共通の指示。外部計画レビュー 2 巡目の指摘 2）:** どの test も、file を読む・欄を辿る前に、その前提を assert する。成功の経路はまず `State` が `Released`、要る結果の欄が非 null、読む file が在ることを assert してから中身を読む。失敗の経路はまず `State`、後段の関数の呼び出しの回数、保存すべき file の存在を assert してから bytes・時刻を読む。例外が出ない契約を持つ呼び出し（`Run`、取得の調停、索引の探索）は `Assert.That(() => …, Throws.Nothing)` で囲むか、結果を受けた直後に状態を assert する。例: M-19 では head が消えるので、head の bytes を `File.ReadAllBytes` で読む前に `File.Exists` を assert する（assert の外の `FileNotFoundException` で落ちると赤の条件に数えられない）。M-1・M-2 でも head の書き手の段で失敗しうるので、`State` の assert を先に置く。§6 の対応表の assert の範囲はこれらの前提の assert を含める。
- **判定 C の入力の固定:** 全回帰と M の検査は同じ implementation head（M は head に patch を当てた tree）で取る。M の検査を判定 C の実行担当の worktree（元の head と HANDOFF だけが違う commit）で流した時は、元の head との差が HANDOFF だけである `git diff --stat` の出力を evidence bundle に入れる。
- **GO:** 全ての軸が「成り立つ」。**NO-GO:** どれかの軸が「成り立たない」か「分からない」。判定 C の結論には、軸ごとの答えと、NO-GO なら理由の種類を書く。
- XML が完成していれば、その後の Unity の終了の stall は答えを変えない（[Harness README](../../tools/Harness/README.md#unity終了時の既知native-stallと調査の停止規則)。止めた run も証拠に入れる）。
- **停止規則:** 進める最低条件を満たし、現在の問いに致命的な反証がなければ GO で終了する。最低条件未達のまま終了しない。
- A3 後の例外承認: なし
- 決定記録: なし

### 2.8 ここでは答えない問いと所有する後続

- SampleGame の単位の宣言と、SampleGame の menu・batch からこの入口を呼んで実データの単位を出すこと、実際の Play ボタンで単位の revision を遊ぶこと: **S4-4b-5**（S4-4b-7 の Phase D の後）。本スライスの入口を使う。
- 先読みの policy と取得の並列: **S4-4b-6**。
- build の入力の公開の入口と生成物の読み口（`BuildUnitLayout` を同じ型のまま public の build の入力に載せる）: **`BUILDSYSTEM_STANDALONE_ENTRY.md` の再開**。本スライスは build の入力の型を変えないので、その再開の条件・計画を変えない。再開した A1 が public の build の入口から単位の revision を出す時は、本スライスの入口を呼ぶか同じ順と規則に従うかを決める（program の再開の項に 1 行足す）。
- 単位の記録の写しの掃除の失敗の経路: **S4-3c-2**（§2.6）。
- 版 1 の batch を Framework の入口へ寄せること: 所有の後続なし（program §10 の U11 に足す）。今の使い手（SampleGame）の動きは変わらず、寄せる理由が今は無い。

### 2.9 owner の裁定を待つ項目

なし（D-1〜D-8、risk、分割と program の移し替えは担当が決めた。owner には凍結の時に全体の承認だけを求める）。

### 2.10 本文へ転記した実装制約

- 新規・編集する Unity 側の `.cs` は先頭に `#nullable enable`。`record` を使わない。Editor の code（`UnityEditor`）を Runtime の asmdef に置かない。asmdef の参照を足さない（`ContentUnitRelease` は `OneStarMaker.Build.Content` の中で閉じ、test は今の `OneStarMaker.Tests.Editor`・`OneStarMaker.Tests` の参照で足りる）。
- 公開 API の log の抽象は `ILogger<T>`。本スライスの入口は log を出さない（D-5）。
- test で `Task.Delay`・`Thread.Sleep` を使わない。取消は token を fake の source の中で取り消して起こす。
- Unity の偽 null: 破棄されうる `UnityEngine.Object` に `?.`・`??`・`is null` を使わない（本スライスの code は `UnityEngine.Object` を扱わない見込み）。
- test の一時の directory の名前は短くする（AC-R2 の (4) は `TestResults/bs3-fixture` の下に `work/StandaloneWindows64-Player.units/<contentSet>/<単位>/origin/` と head の相対 path を重ねる。Unity の Mono が開ける path の長さに収める。contentSet と単位の名前は数字 1〜2 字でよい）。
- path の予算（`tools/path-budget.json`）: 新しい file の repo 相対 path が予算に収まること（`unity/Assets/OneStarMaker/Scripts/Editor/Build/Content/ContentUnitRelease.cs` は既存の隣の file と同じ深さ）。
- 参照 0 を削除理由にしない。`ContentUnitEntryCases`・`ContentUnitCases` の 3 段の合成は、実機の case の基盤として今のまま残す（入口へ寄せるのは S4-4b-5 が case を書く時の判断）。

## 3. 責務マップ

| file | 責務 | 変更理由 | 所有者・寿命 | 依存 | 公開面 | テスト境界 | 配置の理由 | 行数（今 → 予想） |
|---|---|---|---|---|---|---|---|---|
| `unity/Assets/OneStarMaker/Scripts/Editor/Build/Content/ContentUnitRelease.cs`（新規） | 単位に分けた revision を出す段の順と、段の失敗の時に残す物・変えない物と結果の分類（orchestration） | 出す手順の契約が変わる時 | 状態を持たない static。呼び出しの間だけ | 同じ asmdef の `BuildContentCoordinator`・`ContentTransportPublisher`・`ContentOriginHeadWriter`、`OneStarMaker.Build.Selection`（`BuildExclusionReasonCode`） | `ContentUnitRelease.Run`、`ContentUnitReleaseResult`、`ContentUnitReleaseState`（public）。`Stages` と注入の overload（internal） | 段を注入して Unity なしで全ての分岐を test できる。fake の adapter の coordinator で publish と head の実 file まで通せる | 3 つの段の部品と同じ asmdef・namespace（Framework の Editor の配信用 transport の公開境界）。host に置かない理由は D-1 | 0 → 約 160 |
| `unity/Assets/OneStarMaker/Scripts/Editor/Build/Content/ContentTransportPublisher.cs`・`ContentUnitPublisher.cs` | 今のまま（publish の受け付けの検査） | publish できる条件の写しが入口にもあること（D-3。A2 の AG-5） | 今のまま | 今のまま | なし | 今の test | 今の場所 | 266・226 → +2 程度（comment だけ） |
| `unity/Assets/OneStarMaker/Scripts/Runtime/BuildContent/Distribution/ContentUnitAcquisition.cs` | `StoreUnitRecordsAsync` の最後の取消の点と `Failed` の文、`ContentUnitRecordsState.Failed` の文書 | 記録の写しの保存の契約 | 今のまま | 今のまま | 文書だけ変わる（型・member は増えない） | `ContentUnitRecordCopyTests` | 今の場所 | 611 → 約 625（500 行の警報は既存。本スライスは契約の文面と 1 つの検査だけで責務を足さないので分けない） |
| `unity/Assets/OneStarMaker/Scripts/Runtime/BuildContent/Distribution/ContentCacheStore.Units.cs` | `WriteUnitRecords` の XML 文書（IO の失敗で先に置いた写しが残りうる） | 同上 | 今のまま | 今のまま | なし（internal） | 同上 | 今の場所 | 172 → 約 175 |
| `unity/Assets/OneStarMaker/Tests/Editor/Build/Units/ContentUnitReleaseTests.cs`（新規） | AC-R1〜R4 | 入口の契約の test | test | `UnitTopology`、`BuildContentUnitsTests.UnitAdapter`（internal の入れ子。必要なら同じ形の fake をこの file に持つ）、Runtime の取得の公開の口 | なし | offline、Unity の build なし | 単位の build の test の隣 | 0 → 約 300 |
| `unity/Assets/OneStarMaker/Tests/BuildContent/Distribution/ContentUnitRecordCopyTests.cs` | AC-C1〜C3 を足す | 記録の写しの契約の test | test | 今のまま | なし | offline | 今の場所 | 230 → 約 320 |

- 文書（Phase D の harvest）: 18 章・13 章・program（§0 の harvest to）。Phase B は code と test だけを変え、文書は変えない。
- 予想の増分で 500 行・50% の警報が出るのは新規 file だけ（新規は警報の対象外）と `ContentUnitAcquisition.cs`（既存の超過。判断は表のとおり）。

## 4. 実装計画

- 変更対象: §3 の 7 file（publisher 2 つは comment だけ）。
- 順序: (1) `ContentUnitRelease` と test（AC-R1〜R4）。(2) 記録の写しの文書・文・取消の点と test（AC-C1〜C3）。(3) T1（§5 の起点 filter）、T0（`contract-audit`・`docs-audit`）。(4) commit して PR へ push。
- Phase B から Phase A へ差し戻す条件: D-3 の 4 条件（`Units`・`Mode`・subset・取得元の root の位置）を呼び出しの入力から決められない（例: subset の印が plan に残らない経路がある、workspace の path が `<ArtifactsRoot>/work` の外に作られる経路がある）。入口のために `PublishUnits`・`WriteUnits`・coordinator の契約か公開面を変える必要がある。asmdef の参照が要る。記録の写しの取消の点を足すと `Incomplete` か予算の不足の結果が変わる。
- 対象外を維持する方法: SampleGame・`SampleGameContentBatch`・実機の case の code に触れない（差分の file の一覧で確かめる）。

## 5. テストとレビュー計画

- 単体テスト: §3 の 2 つの test の file。AC の小項目と test の対応（test の名前は Phase B が決め、§6 にこの表を完全名で写す。判定 C はその表で読む）:

  | AC の小項目 | test（予定の名前） | 名指しの M |
  |---|---|---|
  | AC-R1 (a)〜(e) | `ContentUnitReleaseTests.Run_PublishesUnitsIndexAndHead_AndAcquisitionFindsTheRevision`、(e) は `Run_Twice_TheHeadPointsAtTheSecondRevision` | M-1、M-2、M-14 |
  | AC-R2（5 件と対照 2 つ） | `ContentUnitReleaseTests.Run_RejectsBeforeBuild`（TestCase 3 つ）、`Run_OriginRootUnderTheWorkspace_IsRejectedAndKeepsTheHead`（2 件）、`Run_PublishableRequest_CallsTheBuildOnce`、`Run_OriginRootIsTheArtifactsRoot_IsNotRejected` | M-3、M-4、M-6、M-19 |
  | AC-R3 (a)・(a') | `ContentUnitReleaseTests.Run_BuildFailure_DoesNotPublishOrWriteTheHead`（失敗の結果と例外の 2 件） | M-7、M-16 |
  | AC-R3 (b)・(b')・前の head なし | `ContentUnitReleaseTests.Run_PublishFailure_LeavesTheHead`（前の head あり・なし、`ArgumentException` の 3 件） | M-8、M-17 |
  | AC-R3 (c)・(c')、AC-R4 | `ContentUnitReleaseTests.Run_HeadFailure_KeepsThePublishAndThePreviousHead`（書き手の失敗と `IOException` の 2 件） | M-9、M-10、M-15、M-18 |
  | AC-R3 (d) | `ContentUnitReleaseTests.Run_HeadCleanupDiagnostics_StillReleased` | M-23 |
  | AC-R3 (e) | `ContentUnitReleaseTests.Run_BuildArgumentException_PropagatesWithoutLaterStages` | M-20 |
  | AC-R3 (f) | `ContentUnitReleaseTests.Run_HeadRestoreFailure_ReturnsTheSameExceptionWithItsDiagnostics` | M-21 |
  | AC-R3 (g) | 上の AC-R3 の各 test と AC-R1・AC-R2 の test で欄を検査する（`Run_ResultFields_MatchTheReachedStage` に表の 6 行をまとめてもよい） | M-22 |
  | AC-C1 | `ContentUnitRecordCopyTests.IoFailureAfterTheFirstCopy_FailedSaysCopiesMayRemain` | M-11 |
  | AC-C2 | 今の `ContentUnitRecordCopyTests.BudgetWithoutRoom_SavesNoCopy_AndDoesNotEvictTheProtectedSet`・`NoInstalledUnit_SavesNoCopy` に `Reason` の検査を足す | M-12 |
  | AC-C3 | `ContentUnitRecordCopyTests.CancelAfterTheLastRead_SavesNothing`（読みの前の取消は今の `Canceled_SavesNoCopy`） | M-13 |

- 誤った実装の patch（判定 C が凍結版のこの文から書き、製品の code だけを変え、1 件ずつ元の tree から当てて名指しの test だけを `-Filter` で流す。成り立つの条件は名指しの test のどれかが赤になること）:
  - M-1 `Stages.Default` の head の関数を版 1 の `ContentOriginHeadWriter.Write`（索引の directory を渡す）にする。
  - M-2 `Stages.Default` の head の関数へ渡す publish の結果の `IndexPath` を 1 段深い path に作り直す（head が取得元の root に置かれない誤り）。
  - M-3 受け付けの検査から `Units` の null の検査を外す。
  - M-4 受け付けの検査から `Mode` の検査を外す。
  - M-5 欠番（A2 の AG-1・CX-2 で上書きの検査を D-3 から外した）。
  - M-6 受け付けの検査から subset の検査を外す。
  - M-7 build の結果が成功でなくても publish の段へ進む。
  - M-8 publish の例外を握って head の段へ進む。
  - M-9 head の失敗の時に公開物（索引の file）を消す。
  - M-10 head の段の結果に依らず `Released` を返す。
  - M-11 IO の失敗の `Reason` を base の文（`The record copies could not be saved (` + code + `): ` + message）のまま残す。
  - M-12 予算の不足の `Reason` を IO の失敗と同じ `may remain` の文にする（区別を消す）。
  - M-13 書き込みの直前の取消の検査を外す。
  - M-14 入口が直前の呼び出しの publish の結果を static の欄に持ち、2 回目以降の head の段へ前回の結果を渡す（外部計画レビュー 1 巡目の非阻害の指摘。revision の名前の並びに依らず AC-R1 (e) で必ず誤る形にした）。
  - M-15 head の段で `ContentOriginHeadWriteException` だけを捕まえ、他の例外は外へ投げる。
  - M-16 build の段の例外を全て外へ投げる（`ArgumentException` 以外も）。
  - M-17 publish の段の `ArgumentException` を外へ投げる。
  - M-18 head の失敗の時に、呼び出しの前に読んだ head の bytes を書き戻す。
  - M-19 受け付けの検査から取得元の root の位置の検査を外す。
  - M-20 build の段の `ArgumentException` も捕まえて `BuildFailed` にする。
  - M-21 head の段の例外を新しい例外で包み直して `Failure` に入れる（元の `Diagnostics` を落とす）。
  - M-22 `PublishFailed` の時に `Build` の欄を null にする。
  - M-23 head の結果の `Diagnostics` が空でない時に `HeadFailed` を返す。
  - enum の順を動かす M は無い（「S4-4b-3 から移送した入力」の CP-F4 の (2) は該当なし）。

- 差し戻し中の起点 `-Filter`（C が根拠付きで変更可）: `ContentUnitReleaseTests|ContentUnitRecordCopyTests|BuildContentUnitsTests|ContentOriginHeadWriterTests|ContentUnitRevisionArbitrationTests|ContentUnitIndexSearch|SampleGameContentBatch|ContentUnitAcquireStep`（変えた型と、その型が呼ぶ段・取得の口を参照する既存の test）。T1 は Phase B の担当が流してよい。
- 判定必須テスト（GO 候補 head）: 全 EditMode 回帰（`pwsh tools/run-tests.ps1`、空 filter）1 回。合格は XML の failed 0 と root result `Passed`（`-nographics` の VFX の `Inconclusive` は既知。[flow.md](../../.agents/skills/osm-workflow/references/flow.md#取り直しと既知の失敗の受容) の既知の失敗の受容に従う）。加えて M-1〜M-23（M-5 は欠番）の patch の検査。
- 全 EditMode 回帰の適用除外: なし。
- 統合・Unity テスト: 上の EditMode だけ。Unity の build（実の adapter）は通さない。理由: 入口は今の coordinator を呼ぶだけで、Unity の build の段の code は変えない（実の build は S4-4b-1〜S4-4b-4 の実機の case が同じ coordinator で通している）。実データで入口を通すのは S4-4b-5。
- 操作・実行時・目視条件の検証経路: 対象なし（offline の test だけで閉じる）。
- 未知の操作経路の疎通結果: なし。
- 人間の判断が必要な条件: なし。
- 高コスト証拠: なし。
- 判定 C の照合 script の方式: なし（合成の場合と期待値の表を持たない。答えは XML の test の結果と M の patch の検査）。
- 判定 C の手順に取り込む運用（「S4-4b-3 から移送した入力」の CP-F1・CP-F4・CP-F5）: (1) M の検査を判定 C の実行担当の worktree（元の head と HANDOFF だけが違う commit）で流した時は、元の head との差が HANDOFF だけである `git diff --stat` の出力を evidence bundle に入れる。(2) enum の順を動かす M は本スライスに無い（該当なし）。(3) 発見 C の構造レビューの記録と機械検査（AC-X1）の生の出力を evidence bundle に入れる。
- 判定 C の evidence bundle に入れる物: 全回帰の XML と log、基準 run（共用してよい）と M ごとの patch の run の XML と patch 自体、§2.7 の `git diff --stat`（該当する時）、発見 C の構造レビューの記録と機械検査（AC-X1）の生の出力（「S4-4b-3 から移送した入力」の CP-F5 の (3)）。
- 機械検査: `pwsh tools/contract-audit.ps1`、`pwsh tools/docs-audit.ps1`、`#nullable enable` と `record` の grep、差分の file の一覧と §3 の照合、publisher 2 つの差分が comment だけであること。
- A0/A1 主担当・モデル・ベンダー: Anthropic Claude（進行役の session）。
- 独立レビュー・証拠の監査の担当: 省略（`risk: normal`）。
- 独立性の推奨（別系列）を満たせない場合の記録: A2 は同じ系列の別 session（§5.1 に記録する）。

### 5.1 A2 の独立レビューと A3 の採否

- A2 独立レビュー（2026-12-07。3 件とも Anthropic Claude Opus の別 session（subagent）。起草と同じ系列で、共通の盲点がありうる。互いの指摘を渡していない）:
  - **目的レビュー:** 入力は §1 の目的と利用者の原文だけ（sha256 `a98aae4b1a4b88f14594aba8bf6a171fa2813a291947907c6f7e7dfaa5580781`）。問いは固定の 2 つ。
  - **アーキテクチャゲート:** 入力は固定 base `2058ea2a` の clean な detached checkout と、A1 の本書の固定 copy（sha256 `bbb2e29ae8a75fb20ce1510bb763df1080a6d1ffddfd553d56c6d201c836ad3f`）。architecture-gates.md の 7 項目。
  - **反例（誤った実装が GO になる経路と観測の口）:** 入力は同じ base と copy。計画の対象は実装済みと仮定する枠を prompt に書いた。
- A3 統合担当・モデル: 進行役（Anthropic Claude Opus、A1 と同じ session）。
- A3 の採否:

  | 指摘 | 内容 | 採否 | 反映 |
  |---|---|---|---|
  | 目的-1 | 1 つの公開の操作で 3 段を終える、head は最後、止まった段を型で返す | 採用（初稿のまま） | D-1・D-4・D-5 |
  | 目的-2 | head の段の失敗で head が変わったかを呼び手が見分けられる | 採用 | 初稿の I2 は書き手が backup を戻せなかった時を落としていた。I2 に例外を書き、D-4 に `Failure` の診断で見分けると書いた |
  | 目的-3 | 結果と cache の実物が食い違わない | 採用（初稿のまま） | D-8・I5 |
  | 目的-4 | batch mode で完走し UI に依存しない | 採用 | D-5 に「Editor の UI を出さない」 |
  | 目的-5 | 段ごとの公開 API・rollback・再開・retry・単位ごとの明細・progress callback・Framework の menu・head の版の指定・cache の修復の tool・process をまたぐ lock を作らない | 採用（初稿のどれも作らない） | D-1・D-2・D-4・§1 の対象外 |
  | 目的-6 | 段を「単位の publish」と「索引の publish」に分けて返す | 不採用 | `PublishUnits` は索引の公開が commit point で、どちらで止まっても head は書かず、呼び手の次の手（やり直し）も同じ。区別が呼び手の判断を変えない |
  | AG-1・CX-2（阻害） | 上書きの検査は公開の型の上で届かず、M-5 が何も検出しない | 採用 | D-3 から上書きを外し、理由を書いた。AC-R2・M-5（欠番）・I3 |
  | AG-2・CX-10 | 段の例外の扱いの境界が未定（build の `ArgumentException` 以外、publish の `ArgumentException`、head の書き手の例外以外、診断つきの成功） | 採用 | D-4、AC-R3 の (a')・(b')・(c')・(d)、M-15〜M-17 |
  | AG-3・CX-11 | 取消の点の位置で、検証 0 件の時の結果が変わる | 採用 | D-8（`verified.Count != 0` の分岐の中。一部だけ検証できた時の `Canceled` を I6 の例外として決めた） |
  | AG-4・CX-5（阻害） | `Reason` を code で分ける規則と、固定の文字列が無いので M-11・M-12 が検出できない | 採用 | D-8 の (i)・(ii) と固定の語（`no record copy was saved`・`may remain`）、AC-C1・AC-C2・M-11 |
  | AG-5 | publish できる条件が 3 か所に写る | 採用 | D-3 に互いを指す comment、§3 に publisher 2 つの行（comment だけ）、AC-R5 を合わせた |
  | CX-1（阻害） | 段を全部注入すると既定の publish・head の配線をどの test も通らない | 採用 | D-7（public は既定に委ねるだけ、`WithBuild` で build だけ差し替え）、AC-R1、M-1・M-2 を既定を変える patch に |
  | CX-3（阻害） | AC-R2 の request が複数の条件に当たり、M-3 が検出できない | 採用 | AC-R2 を 1 条件だけに当たる 3 件と対照に |
  | CX-4（阻害） | 読みの最中の取消は base でも `Canceled` になり、取消の点を区別できない | 採用 | AC-C3 の取消の時点を最後の stream の `Dispose` の中に、base で `Stored` になる前提を明記 |
  | CX-6（阻害） | 空の root で 1 回呼ぶだけでは、索引を列挙して選ぶ誤った実装が通る | 採用 | S1、AC-R1 (e)、M-14 |
  | CX-7（阻害） | 前の bytes を書き戻す誤った実装が bytes の比較を通る | 採用 | I2、AC-R2・AC-R3 で最終書き込み時刻も比べる、M-18 |
  | CX-8 | installed の単位では写しの在りかを `ReadUnitRecords` で観測できない | 採用 | AC-C1（installed でない単位、file で直接） |
  | CX-9 | `WriteUnitRecords` の後に token を見ないことは test で判定できない | 採用 | §2.7 の構造の軸 |
  | CX-12 | `FindIndexAsync` の型の名前の誤り | 採用 | S1・AC-R1 を `ContentUnitIndexSearch` に |

- 影響する A2 観点の再レビュー: 行わない。変更は各担当の修正案を採った物で、構成（入口の置き場・段の順・結果の型・記録の写しの方針）は A1 から変えていない。外部計画レビューの 1 巡目（全体を読む）が統合案を見る。目的・利用者の 2 欄の文言は変えていないので、目的レビューのやり直しは要らない。
- 照合の試行: 対象外（判定 C の照合 script を置かない。§5）。

#### 外部計画レビュー 1 巡目（PR #248 のコメント、2026-12-06T15:39Z、rev.1 `1fbf91e2`）と rev.2 の採否

判定は「修正後に A3 凍結を推奨（現状は凍結保留）」。D-1・D-2、head を最後にすること、記録の写しの同居、risk `normal`、実データの検証を S4-4b-5 に委ねることは支持された。

| 指摘 | 内容 | 採否 | 反映 |
|---|---|---|---|
| P1 | 取得元の root を build の workspace の下に置くと、次の Full の build が publish の前に前の公開物と head を消す（`BuildFailed` でも head が無くなる） | 採用 | code で確かめた（`BuildContentUnits.cs:120-128` の `ClearWorkspace`、publisher の包含の検査は `content/<identity>` だけ）。build が触る他の領域は新しい名前で作り自分の物だけを消すので、拒む領域は `<ArtifactsRoot>/work` に決めた。D-3 の (4)、保証の範囲（字面の比較、別名は見ない）、I2・I3、AC-R2 の (4)（fake の adapter の実の coordinator で、検査を外すと head が消えて赤）、M-19 |
| P2 | build の `ArgumentException` の伝播、backup を戻せない時の `Failure` の伝播、到達した段の欄の契約が AC で観測されない | 採用 | D-5 の欄の表、AC-R3 の (e)・(f)・(g)、M-20〜M-22 |
| 非阻害 1 | M-14（名前順の先頭）は revision の時刻と GUID で並びが決まり、2 回の呼び出しで必ず誤るとは限らない | 採用 | M-14 を「前回の publish の結果を持ち越す」に変え、AC-R1 (e) の失敗例を合わせた |
| 非阻害 2 | §4 の「D-3 の 4 条件」が 3 条件と食い違う | 採用 | P1 で 4 条件に戻り、§4 に 4 つを名指しした |
| 非阻害 3 | AC-C3 は良い。記録の写しの transaction 化・追加の取消点・掃除の修正は不要 | 採用（変えない） | — |

- 進行役の見直し（owner の依頼「判定 C で成功を成功、失敗を失敗、分からないを分からないと認識できるか」、2026-12-07）: §2.7 に、分からないを「製品の振る舞いの観測まで届かなかった時だけ」に限る規則、赤の条件（失敗の位置が小項目を観測する assert の行にある時だけ M の検出に数える）、patch なしの基準 run、patch が当たらない・compile できない・XML が完成していない時の分からない、製品の compile の失敗を成り立たないに入れること、構造の軸の観測（publisher の差分が comment の行だけ）を足した。§5 に evidence bundle の中身を足した。
- 影響する A2 観点の再レビュー: アーキテクチャゲートの観点は行わない（P1 は既存の検査の追加で、置き場・依存・公開面を変えない）。反例の観点は、判定 C の答え分けの見直しとして同じ系列の別 session 1 件（Anthropic Claude Opus の subagent。起草と同じ系列）で rev.2 の作業中の固定 copy（sha256 `71bfd0c742d15cee67c3c70f63420db6fad475ab87392a57ea1ff2761b516dcd`）と base `2058ea2a` を読ませた。外部計画レビューの 2 巡目が修正差分を読む。

  | 指摘 | 内容 | 採否 | 反映 |
  |---|---|---|---|
  | JC-1（阻害） | AC-R3 (d) に名指しした M-10 は (d) の正しい答えと同じ `Released` を返し、赤にならない（偽の NO-GO） | 採用 | (d) の M を M-23 に替えた |
  | JC-2（阻害） | 例外が入口の外へ出る M（M-15〜M-17）は assert の行の外で落ち、赤の条件で検出に数えられない | 採用 | AC-R3 の (a')・(b')・(c') で `Run` を `Throws.Nothing` の assert の中で呼ぶ |
  | JC-3（阻害） | 分からないの条件を先に当てると、製品の欠陥で落ちる test が基準 run の条件で分からないに入る | 採用 | §2.7 の当てる順を (1) XML の完成 → (2) 受容外の `Failed` は成り立たない → (3) 分からない → (4) 成り立つ に |
  | JC-4（阻害） | AC-R5 に対応表の行が無く、字面どおりなら分からない | 採用 | §2.7 に AC-R5 の行（全回帰の failed 0 と差分の一覧）を分けた |
  | JC-5 | AC-R3 の「全ての件で head が前と同じ」に成功の (d) が入る | 採用 | 対象の件を名指し |
  | JC-6 | AC-R2 の件数の食い違い | 採用 | 「4 つの条件に 5 件」 |
  | JC-7 | assert の行の範囲の決め方と、helper の frame の読み方 | 採用 | §2.7 の赤の条件 |
  | JC-8 | TestCase の欠けを §6 の書き漏れと区別できない | 採用 | §2.7 に case の数の下限 |
  | JC-9 | `Reason` の語の検査が「契約ではない」と矛盾、全語を並べる文が通る | 採用 | D-5・AC-R2（ordinal で含み、他の語を含まない） |
  | JC-10 | 入口が拒みすぎない約束の対照が無い | 採用 | AC-R2 の 2 つ目の対照（取得元の root が `<ArtifactsRoot>` なら build を呼び `PublishFailed`）、D-3 に publish の段が止めることを明記 |

#### 外部計画レビュー 2 巡目（PR #248 のコメント、2026-12-06T16:07Z、rev.2 `bc123109`）と rev.3 の採否

判定は「前回の P1・P2 は解消。設計は承認。判定 C の文言の修正を済ませて A3 凍結・Phase B へ進むことを推奨」。

| 指摘 | 内容 | 採否 | 反映 |
|---|---|---|---|
| 1 | §2.7 の順の (1) が XML の欠けを無条件に分からないにし、XML を作れない製品の compile error を成り立たないにできない | 採用 | §2.7 の当てる順の (1) に、patch なしの head の run の log か step で製品の compile error が確定したら成り立たないを置き、test・fixture の compile error と環境の失敗は分からないに分けた |
| 2 | 観測の前の予期しない例外（M-19 で head が消えて `ReadAllBytes` が投げる等）が assert の外で落ち、赤の条件に数えられない | 採用 | §2.7 に「観測の前に落ちない書き方」の共通の指示を足した（M・test の追加はしない） |
| 非阻害 | 基準 run は同じ head・環境・対象の test の全件 `Passed` なら複数の M に共用してよい | 採用 | §2.7 の赤の条件と §5 の evidence bundle の読みを揃えた |
| 補足 | I2 の保証に D-3 の保証の範囲を参照させる | 採用 | I2 |

- 影響する A2 観点の再レビュー: 行わない。判定 C の読み方の文言の修正で、設計・AC の観測の対象は変えていない。3 巡目は求められていない（flow.md の計画の外部レビュー: 前巡の阻害の指摘が閉じ、修正差分に新しい阻害の指摘が無い）。

## 6. Phase B 実装結果

- 担当: Phase B の担当（Anthropic Claude Opus、進行役とは別の session）。base `2058ea2a`、凍結版 `ba21dc62` から実装した。
- 変更した file（§3 の 7 file と meta だけ。SampleGame・`SampleGameContentBatch`・実機の case・`BuildContentCoordinator.cs` は変えていない）:

  | file | 内容 | 行数（今 → 後） |
  |---|---|---|
  | `Scripts/Editor/Build/Content/ContentUnitRelease.cs`（新規、`.meta` も） | `ContentUnitRelease.Run`（public は `Stages.Default` に委ねるだけ）、internal の `Run(request, originRoot, Stages)` と `Stages`（`Default`・`WithBuild`・`WithPublish`・`WithHead`）、`ContentUnitReleaseResult`、`ContentUnitReleaseState`。受け付けの検査（D-3 の 4 条件。当たった全ての条件の文を `Units:`・`Mode:`・`Subset:`・`OriginRoot:` で始め、他の条件の語を含めない）、段の順と例外の扱い（D-4）、欄（D-5） | 0 → 162 |
  | `ContentTransportPublisher.cs`・`ContentUnitPublisher.cs` | D-3 の互いを指す comment（追加 1 行・2 行、判定の行は変えていない） | 266・226 → 267・228 |
  | `Scripts/Runtime/BuildContent/Distribution/ContentUnitAcquisition.cs` | `ContentUnitRecordsState.Failed`・`Canceled` の XML 文書、`StoreUnitRecordsAsync` の remarks、`verified.Count != 0` の分岐の中で `WriteUnitRecords` の直前の取消の点、`Reason` を code で分けた（`BudgetUnsatisfied` は `no record copy was saved`、他は `copies saved before the failure may remain`） | 611 → 628 |
  | `ContentCacheStore.Units.cs` | `WriteUnitRecords` の summary（予算の不足は書く前、IO の失敗は先に置いた写しが残る） | 172 → 173 |
  | `Tests/Editor/Build/Units/ContentUnitReleaseTests.cs`（新規、`.meta` も） | AC-R1〜R4 の 13 method・19 case | 0 → 499（予想 300 を超えたのは、前提の assert と D-5 の欄の helper を test ごとに置いたため。新規 file で警報の対象外） |
  | `Tests/BuildContent/Distribution/ContentUnitRecordCopyTests.cs` | AC-C1・AC-C3 の 2 method と fake の source、AC-C2 の `Reason` の検査 4 行 | 230 → 340 |

- B 適応（設計を変えない実装詳細）: test の artifacts root は `UnitTopology.NewArtifactsRoot` でなく同じ `TestResults/bs3-fixture` の下の短い名前（`r` + 6 字）にした（§2.10 の path の長さ。AC-R2 (4) の取得元の root の下の最長の path は約 220 字）。contentSet は `7`、workspace の単位は `U1`。AC-R2 (4) の前の head と公開物は、同じ test が `<root>/o` へ入口で出した物を workspace の下へ写して置いた。AC-R3 の前の head は、同じ取得元の root へ入口で出した版 2 の head（最終書き込み時刻を 2001-01-01 UTC に固定）。
- 新しい事実: なし（Phase A へ差し戻す条件に当たる事実は無かった。D-3 の subset は `BuildPlan.ExcludedContent` の `NotInSubset` で、preflight の `excluded` も同じ欄から書く。workspace は単位も宣言なしも `<ArtifactsRoot>/work` の下）。
- 実行した検査:
  - T1: `pwsh tools/run-tests.ps1 -Filter '<§5 の起点 filter のまま>'`、2026-12-07。step `status=passed`・`exitCode=0`、XML total 111・passed 111・failed 0・inconclusive 0、root `Passed`。Unity は自然終了（終了後に `Unity.exe` 0 件）。TestResults の GUID 子 directory の証拠は B の作業 tree の外へ固定していない（判定 C が head で取り直す）。
  - T0: `pwsh tools/contract-audit.ps1` errors 0・warnings 0（検査 1〜9）。`pwsh tools/docs-audit.ps1` errors 0（warnings 3 は既存の検査 3 の harvest の頃合い）。
  - 新規・編集の `.cs` は全て先頭が `#nullable enable`、`record` なし、Runtime の asmdef に `UnityEditor` なし、asmdef の変更なし。publisher 2 つの `git diff -U0` の追加・削除の行は全て `//` の comment の行。
- 未実行: 全 EditMode 回帰（T2。判定 C）、M の patch の検査（判定 C）。Editor の対話の compile 確認は行っていない（T1 の batch の compile で代えた。`error CS` なし）。
- AC の小項目 → test の完全名（TestCase ごと）→ assert の行の範囲（file は上の 2 つ。範囲は `Run`・`StoreUnitRecordsAsync` の後の観測の行で、`Run` を `Throws.Nothing`・`Assert.Throws` で囲む test はその行を含む。Arrange の helper `PriorHead`（:79-86）の assert は範囲に入れない。共通の helper は `AssertHeadUnchanged` :89-94、`AssertFields` :97-136、`AssertReasonNames` :276-281 で、呼んだ test の範囲に含める）:

  前置: `R.` = `OneStarMaker.Tests.Editor.Build.Units.ContentUnitReleaseTests.`、`C.` = `OneStarMaker.Tests.BuildContent.Distribution.ContentUnitRecordCopyTests.`

  | AC の小項目 | test の完全名 | assert の行の範囲 | 名指しの M |
  |---|---|---|---|
  | AC-R1 (a)〜(d) | `R.Run_PublishesUnitsIndexAndHead_AndAcquisitionFindsTheRevision` | ReleaseTests :178-211、`AssertFields` | M-1、M-2 |
  | AC-R1 (e) | `R.Run_Twice_TheHeadPointsAtTheSecondRevision` | ReleaseTests :225-244、`AssertFields` | M-14（M-1・M-2 も赤になりうる） |
  | AC-R2 (1)〜(3) | `R.Run_RejectsBeforeBuild("Units")`・`("Mode")`・`("Subset")` | ReleaseTests :268-273、`AssertReasonNames`、`AssertFields` | M-3（"Units"）、M-4（"Mode"）、M-6（"Subset"） |
  | AC-R2 (4) | `R.Run_OriginRootUnderTheWorkspace_IsRejectedAndKeepsTheHead("unit")`・`("work")` | ReleaseTests :303-309、`AssertHeadUnchanged`、`AssertReasonNames`、`AssertFields` | M-19 |
  | AC-R2 対照 1 | `R.Run_PublishableRequest_CallsTheBuildOnce` | ReleaseTests :320-322 | — |
  | AC-R2 対照 2 | `R.Run_OriginRootIsTheArtifactsRoot_IsNotRejected` | ReleaseTests :333-337、`AssertFields` | — |
  | AC-R3 (a)・(a') | `R.Run_BuildFailure_DoesNotPublishOrWriteTheHead("result")`・`("exception")` | ReleaseTests :356-371、`AssertHeadUnchanged`、`AssertFields` | M-7（"result"）、M-16（"exception"） |
  | AC-R3 (b)・(b')・前の head なし | `R.Run_PublishFailure_LeavesTheHead("withHead")`・`("withoutHead")`・`("argument")` | ReleaseTests :387-395、`AssertHeadUnchanged`、`AssertFields` | M-8、M-17（"argument"）、M-22 |
  | AC-R3 (c)・(c')、AC-R4 | `R.Run_HeadFailure_KeepsThePublishAndThePreviousHead("writer")`・`("io")` | ReleaseTests :414-430、`AssertHeadUnchanged`、`AssertFields` | M-9、M-10、M-15（"io"）、M-18、M-21（"io"） |
  | AC-R3 (d) | `R.Run_HeadCleanupDiagnostics_StillReleased` | ReleaseTests :452-455、`AssertFields` | M-23 |
  | AC-R3 (e) | `R.Run_BuildArgumentException_PropagatesWithoutLaterStages` | ReleaseTests :472-477、`AssertHeadUnchanged` | M-20 |
  | AC-R3 (f) | `R.Run_HeadRestoreFailure_ReturnsTheSameExceptionWithItsDiagnostics` | ReleaseTests :491-496、`AssertHeadUnchanged`、`AssertFields` | M-21 |
  | AC-R3 (g) | 上の AC-R1〜R3 の各 test の `AssertFields`（D-5 の表の 6 行。`BuildFailed` の 2 行は "result"・"exception" で分かれる） | `AssertFields` :97-136 | M-22 |
  | AC-C1 | `C.IoFailureAfterTheFirstCopy_FailedSaysCopiesMayRemain` | RecordCopyTests :191-197 | M-11 |
  | AC-C2 | `C.BudgetWithoutRoom_SavesNoCopy_AndDoesNotEvictTheProtectedSet`、`C.NoInstalledUnit_SavesNoCopy` | RecordCopyTests :142-148、:170-173 | M-12（予算の不足の test） |
  | AC-C3 | `C.CancelAfterTheLastRead_SavesNothing`（読みの前の取消は今の `C.Canceled_SavesNoCopy`） | RecordCopyTests :211-213（:292-293） | M-13 |
  | AC-C1 の文書、AC-R5、AC-X1、構造の軸 | 発見 C の構造レビューと判定 C の全回帰・差分の一覧（§2.7） | — | — |

### 動作確認

対象なし（§5）。

## 7. Phase C

### 発見 C（1 回目、2026-12-07、implementation head `5efbe4b7`）

- 担当: Anthropic Claude Opus の新しい session（B の会話を渡していない）。独立性制約あり（同じ系列の別 session。B と同じ model で、共通の盲点がありうる）。入力は implementation head の detached worktree。記録の全文は PR #248 のコメントと判定 C の evidence bundle にある。
- 結論: 阻害の指摘なし。§2.7 の構造の軸の項目は全て「一致」（AC-C1 の文書 `ContentUnitAcquisition.cs:154-161`、AC-R5 の差分の範囲、publisher 2 つの `git diff -U0` は comment の 3 行だけ（`ContentTransportPublisher.cs:50`、`ContentUnitPublisher.cs:66-67`）、互いを指す comment の 3 か所（他に `ContentUnitRelease.cs:117-119`）、public の `Run` が `Stages.Default` に委ねるだけ（`ContentUnitRelease.cs:73`）、`WriteUnitRecords` の後に token を見ない（`ContentUnitAcquisition.cs:533-538`、最後の参照は :537）、D-1〜D-8、§6 の assert の範囲が観測の行だけ、観測の前に落ちない書き方）。
- 機械検査（AC-X1）: `contract-audit` errors 0・warnings 0、`docs-audit` errors 0（warnings 3 は既存の harvest の頃合い）、`#nullable enable`・`record`・`UnityEditor`・asmdef の差分は違反なし。
- 非阻害の指摘（凍結条件・常時契約の違反ではない）:
  - N1（判定 C への申し送り）: M-14 の run は `Run_Twice_TheHeadPointsAtTheSecondRevision` だけの filter で流す。M-14 の patch は前回の publish の結果を process 全体の static に持つので、同じ process で先に `Run_PublishesUnits…` が走ると、`Run_Twice` の 1 回目の呼び出しに TearDown で消えた root の結果が渡り、§6 の範囲の外の前提の assert（ReleaseTests :220）で落ちて偽の「分からない」になる。§6 の対応表は M-14 を (e) の行だけに名指ししているので、§6 で読めば単独の filter になる（§5 の「名指しの test だけを `-Filter` で流す」）。進行役の読み: 名指しの test の選び方は §6 の対応表の行に従い、凍結条件を変えない。
  - N2: `Stages` の `WithPublish`・`WithHead`（`ContentUnitRelease.cs:158-159`）は D-7 の文に無いが、internal で失敗の経路の test だけが使う。D-7 の範囲内。
  - N3: 注入した build の関数が null を返すと `NullReferenceException` が入口の外へ出る（:94）。internal の注入だけで届き、既定の coordinator は null を返さない。後続の入力にしない。
  - N4: `StoreUnitRecordsAsync` の remarks（:479）は読みの最中の取消（`ReadAsync` の token）を書いていない。どちらも `Canceled`（写しなし）で I5 は変わらない。文面の精度だけ。
- 差し戻し: なし（0 巡）。

### 判定 C（1 回目、2026-12-07、implementation head `5efbe4b7`）

- 担当: 実行担当と判断担当を別の新しい session にした（どちらも Anthropic Claude Opus。B・発見 C と同じ系列で、独立性制約あり（同じ系列の別 session）。判断担当に B・発見 C・実行担当の会話を渡していない）。
- 入力: 全 EditMode 回帰は main checkout の `1ba99fd3`（implementation head との差は HANDOFF だけ）、基準 run と M の run は implementation head そのものの捨てる detached worktree。evidence bundle は §0 の欄の 1 つ（全回帰の XML・log・step、基準 run と M ごとの patch・filter・tree の diff stat・XML・log、発見 C の記録の全文、AC-X1 の生の出力、入力の `git diff --stat`、実行担当の script）。
- §2.7 の順の適用: (1) 全回帰と M・基準の 24 本の unity.log に `error CS` なし。(2) 全回帰の XML は total 3529・passed 3453・failed 0・inconclusive 25・skipped 51、root `Passed`。受容外の `Failed` なし。(3) XML は完成し、名指しの test は全て XML にあり `Passed`。基準 run（filter `ContentUnitReleaseTests|ContentUnitRecordCopyTests`）は 32/32 `Passed`。(4) 成り立つの条件を当てた。
- 軸ごとの答え:

  | 軸 | 答え | 根拠の要約 |
  |---|---|---|
  | R・C（offline） | 成り立つ | §6 の全ての小項目の test が全回帰で `Passed`、TestCase の数は下限以上。M-1〜M-23（M-5 は欠番）の 22 件は、名指しの test のどれかが §6 の assert の範囲の中で `Failed`（例: M-14 は `Run_Twice…` だけの filter で ReleaseTests :237、M-19 は :304、M-13 は RecordCopyTests :212 で `Stored`。AC-C3 の前提「base の code では `Stored`」も確かめられた）。patch は凍結版 §5 の文どおりで製品の 1 file だけを変え、compile error・SetUp/TearDown の失敗・範囲の外の例外なし |
  | 構造 | 成り立つ | 発見 C の記録が全項目を file:行つきで「一致」。publisher 2 つの `git diff -U0` は comment でない行 0 |
  | AC-R5 | 成り立つ | 全回帰 failed 0・root `Passed`（既存の `BuildContentUnitsTests`・`ContentOriginHeadWriterTests`・`ContentUnitRevisionArbitrationTests`・`SampleGameContentBatch`・`ContentUnitIndexSearch`・`ContentUnitAcquireStep` を含む）。差分に `BuildContentCoordinator.cs`・SampleGame・asmdef なし。既存の test の file の変更は `ContentUnitRecordCopyTests.cs` の追加だけ |
  | 機械検査（AC-X1） | 成り立つ | `contract-audit` errors 0・warnings 0、`docs-audit` errors 0、`#nullable enable`・`record`・`UnityEditor`・asmdef・`Task.Delay`/`Thread.Sleep` の違反なし |

- 結論: **GO**（全ての軸が成り立つ）。
- 既知の失敗の受容（判断担当）: 全回帰の step は `failed`・exit 1（理由は Inconclusive と Unity の終了コード 2）。Inconclusive 25 件は全て `SampleGame.Tests.Rendering.Vfx` の `-nographics`（No graphics device）で、直前の S4-4b-4 の判定 C の全回帰（3508 件、Inconclusive 25、Skipped 51）と signature が同じ。増えた 21 件は本スライスの新しい case の数と同じ。終了コード 2 は既知の観測で、process は自然に終了した。結ぶ先は `tools/Harness/README.md` の既知の観測と §5 の合格の条件（`-nographics` の VFX の `Inconclusive` は既知）。
- 実行の経過で答えを変えない事: 実行担当の driver が結果の directory を作成時刻で選び fixture の directory を拾ったので、M-01 の途中で driver だけを止めて直し、runner が出す結果の marker で選び直した。基準 run と M-01 は流し直さず、どちらも正常に終わった run の XML から集め直した。M-01 の runner の exit code だけが取れていない（XML は完成）。経緯は bundle の README と driver の log にある。
- 未解決の指摘: なし（発見 C の非阻害 N2〜N4 は答えを変えない）。

## 8. Phase C'

- 状態（工程ごと）: 独立レビュー 省略（risk: normal）、証拠の監査 省略（risk: normal）。

## 9. Phase D

### 外部実装レビュー（2026-12-07、PR head `b498a048`）

- 結論: 阻害の指摘なし。判定 C の GO を支持し、Phase D へ進むことを推奨（全文は PR #248 のコメント）。外部のレビューは bundle を直接閲覧・再実行しておらず、証拠の監査の代わりではない（レビュー自身がそう書いた）。
- 非阻害 1 件: `ContentUnitRelease` の comment の「後から書いた方が勝つ」が、入口全体の並行を安全と誤読させうる。build の workspace を共有し Full の build が中身を消すので、host が直列にする前提と、取得元の root の包含の検査が正規化した字面だけで別名を解決しないことを公開の契約に残す。採った: comment を head の書き手の競合に限る文に直し（製品の振る舞いは変えない comment だけの変更で、[取り直し](../../.agents/skills/osm-workflow/references/flow.md#取り直しと既知の失敗の受容)の範囲は無い）、18 章「単位に分けた revision を出す入口」の「並んだ呼び出し」と program の「S4-4b-7 から移送した入力」の S4-4b-5 の (2) に書いた。

### Evidence の保存・引渡し確認（2026-12-07）

- 判定 C の bundle: 取得案内（main checkout の git 管理外の `docs/agents/evidence-guides/`）の reference と期待 packageSha256 で、非仮想化の pwsh から別 process の `fetch` を実行し `passed`。MANIFEST の 228 file の SHA-256 を全て照合して一致し、`run-summary.md` を読めた。状態: **確認済み**（ローカル固定、未昇格）。
- 未保存分: 無い。発見 C の記録の全文は bundle と PR のコメント、判断担当の答えと受容の判断は §7（git 履歴）、結論と後続は harvest 先と program に移した。B の T1 の run（B の作業 tree の `TestResults`）は判定の入力にしていないので保存しない。
- 昇格しない理由: 読み手は同じ PC・同じ Windows ユーザーの session と owner で、Cloud・別 host の読み手も owner の昇格の指示も無い。保持は Storage の条件（task の終了 + 30 日）。
- Evidence の日次清掃 job: `evidence schedule status` が `passed`（登録あり、次回 2026-12-08 03:00）。job 自身の前回の結果は `partial`（blocked 14、OS の lastResult 2）で、この確認の基準の外なので直していない。

### harvest（2026-12-07）

- 18 章: §4「単位に分けた build」に出す入口への参照、「配信用 transport の公開境界」に「単位に分けた revision を出す入口」（受け付け・段の順と結果・head・並んだ呼び出し・確かめた範囲）。head の段落の「今の呼び手は test だけ」を直した。
- 13 章: 「単位の索引と取得」に「記録の写しの失敗と取消」を足し、「まだ保証しないこと（単位の記録の写しの保存）」を消した（掃除の失敗の経路の「まだ保証しないこと」は S4-3c-2 のまま残す）。
- program: §8 の S4-4b-7 の行を完了に、§5.3 に結論、「S4-4b-3 から移送した入力」の S4-4b-7 の項と CP-F1・CP-F5 の (1)(3)、「S4-4b-4 から移送した入力」の S4-4b-7 の項を閉じ、「S4-4b-7 から移送した入力」と U11 の (aw)（発見 C の N3・N4）を足した。`docs/README.md` に段落を足した。
- 発見 C の N1（M-14 の filter）は判定 C が従ったので後続にしない。N2 は D-7 の範囲内。

### マージの判断

- owner（2026-12-07、会話）:「外部レビューしてblockerなし phaseDやってマージして後始末して」。
