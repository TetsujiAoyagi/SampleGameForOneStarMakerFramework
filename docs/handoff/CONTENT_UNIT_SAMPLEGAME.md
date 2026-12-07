# SampleGame を単位に分けた revision で出して遊ぶ — S4-4b-5

## 0. メタデータ

このtracked文書の全Phase欄では、各成果物の取得案内を渡す既存の引渡し先・担当と状態（未生成／未保存／ローカル固定済み（未昇格）／引渡し未完了／確認済み）を、公開可能な範囲で記録する。取得に使うreference・期待packageSha256の実値、ローカルpath、内部catalog/receiptはこの文書へ転記しない。

- type: `slice`（[program](PLAY_CONTENT_RESOLUTION_PROGRAM.md) §8 の S4-4b-5。HANDOFF 名は着手の時に決めると program にあり、本書で `CONTENT_UNIT_SAMPLEGAME` に決めた）
- status: `D`（判定 C の取り直し 2 回目 GO・最終版の外部実装レビュー阻害なし。Phase D の保存・引渡し確認と harvest は §9 に済んだ。owner がマージを指示した）
- branch: `claude/content-unit-samplegame`（`develop` の `9ed15527` から切った。PR の base は `develop`）
- implementation base commit: `9ed15527`（`develop`、2026-12-07。S4-4b-7 のマージの後）
- implementation head commit: `888e920d087bcaf476ebf99afefa69b9a7affa8c`（差し戻しの修正 4 巡目。前の head は `95c5578e`、`21d2f12e`、`f970eb17`、`50abf0eb`）
- A3 凍結記録: 承認者 owner（root）、2026-12-07、対象 Phase A revision 1（A3 統合案に外部計画レビュー 1 巡目・2 巡目の指摘と 3 巡目の非阻害のメモを反映した本文。§5.1）。根拠: 外部計画レビューの 3 巡目（`4e9ae15f` の確認）が「追加の阻害事項なし。owner の凍結判断に進んでよい」とし、owner が会話で「コメント来たので確認して それ終わったら凍結しよ」と指示した。凍結版の commit はこの記録を含む commit（SHA は票の外で渡す）
- risk: `normal`（program の行のまま。§2.3 の D-8 に理由）
- owner: root（依頼者）
- created: 2026-12-07
- expires: 2027-01-31、または Phase D で harvest・削除した時点
- harvest to: [18 章](../../unity/Assets/Docs/Architecture/18-asset-description.md) §4「単位に分けた build」（SampleGame の宣言、SceneResource の定義の asset の持ち主）と「単位に分けた revision を出す入口」、[27 章](../../unity/Assets/Docs/Architecture/27-folder-structure.md) §3（軸 B と配布の単位の関係）、[13 章](../../unity/Assets/Docs/Architecture/13-resource-system.md)「単位に分けた revision の供給元」（host の規約を SampleGame で満たした事実）、[04 章](../../unity/Assets/Docs/Architecture/04-app-startup.md) §4.7（起動の失敗の後始末）、[実測の事実](../unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md)（SampleGame の単位の build と Play）、program §8 の S4-4b-5・S4-4b-8・S4-4b-9 の行・§5.3 の結論・§9.1 の利用者表
- Phase A snapshot の取得案内・状態: 不要（A3 凍結 script・機械向けの期待値 file を置かない。offline の軸の答えは test の結果と §5 の誤った実装の patch の検査、実機の軸の答えは §5 の case の record で、期待は本文の規則から判定 C が導く）
- Phase B result snapshot の取得案内・状態: 未生成（B は stage しない。T1 の生の出力は §6 に要約し、原本は main checkout の ignore される `TestResults/` にある）
- evidence bundle の取得案内・状態: 確認済み（ローカル固定、未昇格。§9）。判定 C の実行担当の bundle 1（`21d2f12e`）・bundle 2（`95c5578e`）・bundle 3（`888e920d`）と、判断担当の照合 1・2・3 の 6 つ。取得案内は owner の手元の取得案内の置き場（git 管理外）。6 つとも別 session の取得を確かめた（照合 3 は Phase D で進行役が確かめた）。
- C' blind bundle の取得案内・状態: 不要（`risk: normal` で独立レビューと証拠の監査を省く。§5）
- 引継ぎ票:
  - **Phase D（2026-12-07）:** 最終版の外部実装レビュー（PR #249 のコメント）は阻害なし・マージ推奨。owner が会話で Phase D・マージ・後始末を指示した。保存・引渡し確認と harvest は §9 に済んだ。本書の削除・push・PR の操作・マージ・task の終了は進行役が行う。
  - **次の Phase・役割:** Phase D（owner のマージの判断と、保存・引渡しの確認、harvest）。進行役は判定 C の取り直し 2 回目の記録と PR の状態ブロックの更新で止まった。独立レビューと証拠の監査は省略（risk: normal）。B と発見 C の巡は上限の 4 巡を使った。進行役の手順と担当の起こし方の下の項は、ここまでの経過の記録として残す。
  - **引き継ぐ commit:** この票を含む commit（判定 C の取り直し 2 回目の記録 commit。SHA は PR #249 の状態ブロックの `引き継ぐ commit` 行にある）。implementation base `9ed15527`。implementation head は §0 の欄。
  - **読む範囲:** 進行役は §0・§2・§4・§5 と、[SKILL.md](../../.agents/skills/osm-workflow/SKILL.md)、[flow.md](../../.agents/skills/osm-workflow/references/flow.md)、[phases-and-handoff.md](../../.agents/skills/osm-workflow/references/phases-and-handoff.md) の「引継ぎ票」「動作確認（Phase B の後）」「PR 状態ブロック」「実行担当と判断担当」、[Harness README](../../tools/Harness/README.md) の「実機の検証の scenario」と停止規則。各担当は SKILL.md の「作業ごとの読み先」の表のとおり。
  - **進行役の手順:**
    1. 開始の照合: 渡された SHA と HEAD が一致し、作業 tree が clean で、branch が `claude/content-unit-samplegame`。PR #249 の状態ブロックの `引き継ぐ commit` が同じ SHA。他の `Unity.exe` が動いていないか CIM で確かめ、動いていれば記録して終わるまで待つ（人や他の session の Unity を止めない）。この project を開いている Editor があれば Unity の batch は失敗するので、その時は待つ。
    2. Phase B の担当を起こす（下の「担当の起こし方」）。B は main checkout の同じ branch で §4 の順に実装し、T0・T1（§5 の起点 filter）を流し、§6 に実装の結果と「AC の小項目 → test の完全名（TestCase ごと）→ 名指しの M を殺す assert の行」の対応表、AC-L3 (i) の所要、probe の疎通の結果を書き、実装と票を commit する（票の書き方は phases-and-handoff.md「引継ぎ票」の (a) か (b)）。push はしない。probe の疎通（窓のある Editor で probe の 1 method を eval から呼ぶ、開始の操作を送る）は §4 の (5) の後すぐに行う。
    3. 動作確認: B の commit の後、同じ B の session か新しい担当に、§5 の検証経路の E1〜E4 を driver で 1 回流させ、§6 の「動作確認」に対象 head・コマンド・生の観測・期待との差を書かせて commit させる（合否は書かない。観測は判定の入力にしない）。初期の Cell の名前と record の `acquisition.state` の成功の字面は §6 に写す。期待と違う観測があれば B に戻して直させる（この往復は B と発見 C の巡に数える。最初の動作確認は数えない）。
    4. commit を確かめる（差分が §3 の file と HANDOFF だけ、implementation head の欄が規則どおり）。整理の要る中間 commit があれば publish-and-history.md に従って整理してから、branch を push し、PR の本文の要約と状態ブロックを B と動作確認の完了に更新する（PR は Draft のままでよい）。
    5. 発見 C の担当を起こす（新しい session、B の会話を渡さない）。発見 C は §2.7 の構造の軸の項目と §5 の誤った実装の一覧（チェックリスト。各 M を殺す assert が名指しの test にあるか）を全て含む構造レビューの記録と、阻害・非阻害の指摘を最終メッセージで返す。進行役が §7 に写して commit する。阻害の指摘があれば B を起こし直して修正させ（修正 1 巡につき 1 commit）、発見 C には修正差分だけを読ませる。B と発見 C の往復は phase-c.md の上限（4 巡）まで。
    6. 判定 C: 実行担当と判断担当を別の session にする。実行担当は implementation head で (a) 全 EditMode 回帰 1 回（`pwsh tools/run-tests.ps1`、空 filter）、(b) head から作った捨てる detached worktree で、共用の基準 run 1 回と M-1・M-13・M-14・M-21・M-22・M-23 の patch を 1 件ずつ当てた名指しの test の run（patch は凍結版 §5 の M の文から自分で書き、製品の code だけを変える）、(c) 実機の case E1〜E4 を 1 回（§5 の検証経路。driver `tools/s44b5-samplegame-units.ps1`）。Unity の実行は直列にする（同時に 2 つの Unity を走らせない。program の U11 の (aq)）。証拠は §5 の保存する証拠と §5 の判定 C の手順に取り込む運用 (1)〜(6) の物で、[review-evidence.md](../../.agents/skills/osm-workflow/references/review-evidence.md) に従って `evidence stage` で固定する（task `content-unit-samplegame`）。判断担当は実行担当の process が終わった後に起こし、bundle を取得して §2.7 の表で軸ごとに成り立つ・成り立たない・分からないを出し、照合 script（§5 の判定 C の offline 実行）で AC-P1〜P3・AC-M1 を読む。判断担当は Unity を実行しない。進行役が §7 に写して commit・push し、状態ブロックを「判定 C 完了」にする（結論は状態ブロックに書かない）。
    7. 判定 C が NO-GO なら、戻り先（§2.7）が B の時だけ B に修正させ、修正差分の発見 C と、[取り直し](../../.agents/skills/osm-workflow/references/flow.md#取り直しと既知の失敗の受容)で決めた範囲の判定 C をやり直す。「分からない」で実行担当の取り直しと決まっている物は取り直す。戻り先が Phase A の時と、§4 の「Phase B から Phase A へ差し戻す条件」に当たった時は、事実と一次証拠を §7 に書いて止まる（設計を足さない）。
    8. 止まる時と終わる時: §0 の票を次の担当（Phase D の owner、または止まった理由）へ書き換えて commit・push し、PR の状態ブロックを更新し、最終メッセージに経過・各担当の結果・未完了の事・flow.md の「効果の測定」の値を書く。
  - **担当の起こし方（owner の指定、2026-12-07）:** 担当は進行役が CLI で background に起こす（`claude -p --model opus --permission-mode auto --output-format stream-json --verbose -n <名前> "<指示>"`。start_session のカードは使わない。launcher で `[Console]::OutputEncoding` と `$OutputEncoding` を UTF-8 にしてから呼ぶ）。Claude の担当は Opus（Fable・Sonnet は使わない）。**Codex は利用の上限で使わない（owner、2026-12-07）。** cursor-agent・cursor[bot] も使わない。担当への指示は「`docs/handoff/CONTENT_UNIT_SAMPLEGAME.md` の §0 の引継ぎ票に従って <Phase と役割> を行う。引き継ぐ commit は <SHA>。」と、役割に固有の入力（worktree・前の bundle の取得案内の所在）だけにする。担当の完了は result の行ではなく process の終了で待つ（result の後も process が生きている間は `--resume` しない）。発見 C・判定 C の担当は、B と同じ model である事を「独立性制約あり（同じ系列の別 session）」と記録する。
  - **担当に共通の非対話の前提:** owner は答えられない。担当は確認を求めず、停止規則で止まる。他の担当を起こさない。B（と動作確認の担当）以外の担当は HANDOFF を編集せず、commit・push・PR へのコメントをしない（記録・push・状態ブロックの更新は進行役）。結果は最終メッセージに全部書く。Bash の 1 回の呼び出しは 10 分までなので、Unity を伴う run（全回帰、E1 の実 build、窓のある Editor の case）は `Start-Process` で切り離し、10 分以内の前景の確かめ（results.xml・結果 file の完成、log の終了行、process の生存）を繰り返して待つ。turn を終えると担当の session は終わるので、run の終わりを待たずに turn を終えない。Unity の終了の stall は [Harness README](../../tools/Harness/README.md#unity終了時の既知native-stallと調査の停止規則) の停止規則で止め、止めた run も XML・結果 file が揃っていれば証拠にする。既知の受容（`-nographics` の VFX の `Inconclusive`、content build の staging の `Directory.Move` の access denied、終了の stall）は差し戻しにしない。担当が自分で開いた Editor は、未保存の変更を確かめてから閉じる。Editor が working tree に残す差分は [実測の事実](../../.agents/skills/osm-unity-editor/references/editor-eval-facts.md) の「working tree に残る差分」に従って扱い、commit に混ぜない。
  - **必要な権限:** main checkout の読み書きと branch への通常の push（進行役だけ。force push と develop・main への push はしない）、Unity 6000.6.9f1 の batch 実行と窓のある Editor の起動（`tools/unity-editor.cmd`、§9.1 の基盤）、Artifact Storage の通常操作（fetch・stage・inspect。AGENTS.md の Artifact Storage の通常操作の必読文書を先に読む）。資格情報の操作が要る時は止まる。
  - **停止規則:** 凍結条件（§2）を変えない。設計判断が要る時・凍結済みの条件の意味が変わる読みが要る時は止まって §7 に書く。Scene・Prefab・SceneResource・map の asset を変えない。機械向けの期待値・生成した fixture の値・照合 script の本体を git に入れない。
  - **引き渡さないもの:** 前の担当の会話。発見 C に B の会話、判定 C の判断担当に発見 C の会話を渡さない（記録された §6・§7 と bundle は読んでよい）。

### 実測の方法

- base `9ed15527` の main checkout（clean）で code と文書を読んだ。行数は `wc -l`。
- **実データの境界の検査（2026-12-07、Unity 6000.6.9f1、窓のある Editor の `eval`）:** Unity の build と test は使わず、製品の `SampleGameContentBuild` の materialize → 宣言の解決 → bootstrap の合成（reflection で private の 3 つを呼んだ）の後に、製品の `SceneResourceUnitLayout.Create` を 2 つの宣言（`spring-full`・`all-full`）と 2 つの境界の組で呼んだ。adapter の結果に加えて、planner の兄弟の検査（`SiblingAssetInClosure`）を、adapter と同じ folder の規則で持ち主を写した近似で数えた（`BuildUnitPlanner` の入力は Framework の internal の projection を通るので、近似は選んだ root の閉包と持ち主の単位の祖先関係だけを見た）。結果は §1 の現況と §2.2。asset は変えておらず、終了の後の `git status` は clean。
- 計画の入力: program §8 の S4-4b-5・S4-4b-6・S4-4b-7 の行、§5.3 の S4-4b-1〜S4-4b-7 の結論、「S4-4b-1 から移送した入力」の S4-4b-2 の (6)、「S4-4b-2 から移送した入力」の S4-4b-5 の (1)〜(4)、「S4-4b-3 から移送した入力」の S4-4b-5 の (1)〜(3) と CP-F4 の (2)、「S4-4b-4 から移送した入力」の S4-4b-5 の (1)〜(3)、「S4-4b-7 から移送した入力」の S4-4b-5 の (1)(2) と「次に判定 C で実機の case と誤った実装の patch の検査を使う行」の (1)〜(4)、§9.1 の基盤の表。
- 読んだ code（主な物）: `SceneResourceUnitLayout`（:106-230）、`BuildUnitPlanner.Plan`（:108-165）、`BuildUnitLayout`、`BuildGraphNode`（:58-116）、`SceneResourceContentMaterializer`（:183-184）、`SampleGameContentBuild.BuildUnchecked`・`Materialize`・`ComposeBootstrap`（:71-108、:224-247）、`SampleGameBootstrapContentComposer`（:28-29、:67）、`SampleGameBuildPurposes`、`SampleGameContentBatch`（終了コード :33-40、結果 file :71-75）、`ContentOriginSettings`（:28、:55-84）、`ContentUnitRelease`（:75-142）、`BuildContentCoordinator.Build`（:41-85）、`BuildContentUnits`（:115-150、:204-208）、`ContentUnitStartup.Install`（:300-366）・`FormatRegistered`（:368-374）、`AbstractApplicationInitializer`（:844-888、:1276-1291）、`PlayEntryInterceptor`（:172-193、:270）、`PlayEntryRecord.ObserveLog`（:288-320）、`TitleScene`（:69-93）、`SceneFlow.EnterInGame`、`tools/s43d-base-selection.ps1`（:94-130 の Play 中の `SceneDirector` への reflection）。

## 1. 目的と対象外

- 目的: Framework を使う実際の game の見本である SampleGame を、単位に分けた revision として取得元へ出せるようにし、開発者が Editor の Play ボタンを押すと、起動に要る単位だけを取って始まり、季節の世界へ入る時にその単位を取り足して遊べるようにする。単位の分け方は SampleGame の置き場（27 章の軸 B）と scene graph から機械で決め、開発者は asset ごとに単位を宣言しない。
- 利用者: SampleGame を Editor で遊ぶ・作る開発者（Play ボタンを押す）と、SampleGame の単位に分けた revision を出す開発者・CI（batch を呼ぶ）。
- 対象外:
  - 単位の base に手元の上書きを重ねる 2 つの経路（Built + local edits、Built + open scenes）を実データで通すこと、起動の組の大きさ、上書きだけが使う script の型（「S4-4b-4 から移送した入力」の S4-4b-5 の (1)〜(3)）: **S4-4b-8** へ分ける（§2.6）。
  - 単位の間で id が同じで bytes の違う shader の file を並べた時の描画（行の問いの後半）: **S4-4b-9** へ分ける（§2.6）。本スライスは実データの単位の間で同じ path・違う bytes の file の一覧を証拠に残し、S4-4b-9 の入力にする。
  - 追加の区間（native の登録と `GetRoots`）の所要の実測（「S4-4b-2 から移送した入力」の (3)）: **S4-4b-6** へ移す（待ちの実測と同じ行で測る。§2.6）。
  - 先読みと取得の並列（S4-4b-6）、HTTP の取得元（S4-3b-2）、Player（S4-5）、Domain Reload 有効。
  - Cell の粒度の単位（§2.3 の D-1）。27 章の軸 B の置き場そのものの変更と asset の移動。
  - Play の入口（候補の選び方・launcher）を Framework へ移すこと（program U11 の (an)）。
  - 版 1（単位に分けない目的 build）の batch・menu と、版 1 の Play の経路。
- 現況:
  - Framework には単位に分けた build・publish・版 2 の head・取得・起動・要求の時点の追加・出す入口（`ContentUnitRelease.Run`）が在る（§5.3 の S4-4b-1〜S4-4b-7）。どれも合成 fixture でだけ通した。SampleGame は単位を宣言していない（18 章 §4「SampleGame の宣言は単位を持たない」）。`SceneResourceUnitLayout.Create` の製品の呼び手は 0 件。
  - S4-4b-3・S4-4b-4 の実機の case は製品の initializer を `content:runtimeMode=addressables` で黙らせ、test が作った key で起動の関数を呼んだ。実際の Play ボタン → 製品の initializer の単位の分岐 → UICommon・SceneResourceMap・初回 Scene の通しは 1 度も走っていない。
  - **実データの境界の検査の結果（§0 の実測の方法）:** 境界 `{OutGameScene（bootstrap）, InGameScene（folder を明示）}` でも、それに季節の node（`Season_<季節>`、folder を明示）を足しても、`SceneResourceUnitLayout.Create` の issue は 0 件だった（`UnitFolderMissing`・`UnownedHostAsset`・`EmptyUnit` も無い）。兄弟の検査の近似で当たったのは 1 種類だけで、bootstrap の合成 root の SceneResourceMap（`Assets/OneStarMakerCommon/SceneMap/SceneResourceMap.asset`、common に入る）の閉包 458 件のうち、`Assets/SampleGame` の下の SceneResource の `.asset` 446 件が子の単位の folder の持ち物になる（`spring-full`・`all-full` とも、境界の組に依らず 446 件）。map は `_sceneResources` で全ての SceneResource を直接参照し、SceneResource は `_parent`・`_children` で SceneResource を直接参照する。SceneResource から Scene への参照は Addressables の GUID の文字列で、閉包に Scene は入らない。Scene の閉包どうしの兄弟の当たりは無かった（program の (6) の LightingData の 6 件は `Spring_Lighting` を境界にした時だけ当たり、`HpGauge` の項は実際は `ConfirmDialog` の folder が親 `HpGauge` の folder の下に無い形で、どちらも本スライスの境界では当たらない。`Seasons/Materials/` は 1 file（`DemoCellLit.mat`）を Full の payload 449 件中 432 件が参照する形で、`InGameScene` の folder の下なので祖先の持ち物になる）。
  - SampleGame の版 1 の batch（`SampleGameContentBatch`）は単位の無い経路で build → publish → head を行う。単位の revision を出す host の入口は無い。
- UC ごとの利用者の入力:

  | UC | 利用者が選ぶ・入れるもの（誰がいつ） | 機械が決めるもの | 目的からの正当化 |
  |---|---|---|---|
  | UC1 単位に分けた revision を出す | 宣言の名前（batch の引数 `-osmPurpose`、実行時。版 1 の batch と同じ入力） | 境界の node・bootstrap の node・単位の folder・host の root・Common の folder（D-1 の規則で宣言の plan と scene graph から導く。規則そのものは SampleGame の code の開発時の宣言で、node の段の 3 つの規則だけを持ち、asset ごとの宣言は無い）、mode（Full）、contentSet（宣言の名前）、artifacts root（今の規則） | 何を遊べる revision にするか（季節の組）は目的の「SampleGame を出す」の中身で、宣言の名前で選ぶ。単位の分け方は目的が「機械で決める」とする |
  | | 取得元の root（既存の設定 file `UserSettings/OSMContentOrigin.json` の `originRoot`、無ければ既定の `artifacts/bs2b/transport`） | head・索引・単位の置き場（`ContentUnitRelease` の規則） | 取得する側（Play の入口）と同じ設定を読むので、出す側だけの入力を足さない |
  | UC2 Play ボタンで遊ぶ | Play ボタンを押す（今の操作のまま）、遊ぶ中の操作（Title の開始、季節へ入る。今の game の操作のまま） | 候補の選び方（pin → 選んだ base の記録 → head）、取る単位（bootstrap の組と、要求された単位とその祖先） | 操作を増やさない（S4-4b-3 の入口のまま） |

## 2. 意思決定と受け入れ境界

### 2.1 用語

- **境界の node:** 単位の名前になる scene graph の node（`SceneResourceUnitLayoutInput.BoundaryNodes`）。
- **定義の asset:** scene graph の node を定義する SceneResource の `.asset`（例 `Seasons/Spring/Cells/Spring_Cell_0_0/Spring_Cell_0_0.asset`）。27 章の軸 B で node の folder に同居する。
- **出す:** S4-4b-7 の `ContentUnitRelease.Run` の 1 回の呼び出し（build・publish・版 2 の head）。
- **季節に入る:** Title から Home を経て `InGameSession` へ切り替え、季節の Scene（`Season_<季節>` の子孫の node の Scene）が読まれること。

### 2.2 理想の形と根

- **理想:** host は「どの宣言を出すか」だけを選び、単位の分け方は置き場（軸 B）と scene graph から機械で決まる。開発者が Play ボタンを押すと、起動に要る物（UICommon・SceneResourceMap・初回 Scene）だけを取って始まり、遊ぶ中で要求した Scene の単位を取り足す。置き場の規約を破る asset は build の前に拒まれ続ける。
- **根 1（実測で見つけた唯一の衝突）:** 軸 B は定義の asset を node の folder に置くと決め（27 章 :248、World Workspace の作成もそこへ書く）、SceneResourceMap は全ての定義の asset を直接参照し、map は起動の時に直接読むので bootstrap の組（common）に要る。folder から持ち主を決める今の adapter は、定義の asset を子の単位の物と読み、common の root（map）の閉包に子の単位の物が入るので planner が拒む。置き場の規則（作る人がどこに置くか）と配布の規則（起動の時に読む索引がどこに要るか）が、定義の asset でだけ食い違っている。
- **根 2:** SampleGame には単位の宣言を作る code と、単位の revision を出す入口が無い。
- **根 3:** 製品の initializer の単位の分岐は実際の Play で走ったことが無く、起動の失敗の後始末（`ContentUnitStartup.Install` の close）は元の例外を失う。

### 2.3 設計の決定（担当が決めた物。理由つき）

- **D-1 SampleGame の境界は 3 段（common の下に `OutGameScene` と `InGameScene`、`InGameScene` の下に季節）。**
  - 境界の node: `OutGameScene`（bootstrap の node。folder は Full の payload の folder `Assets/SampleGame/OutGame`）、`InGameScene`（payload が無いので folder を `Assets/SampleGame/InGame` と明示）、`Season_<季節>`（folder を `Assets/SampleGame/InGame/InGameSession/Seasons/<季節>` と明示）。季節の境界は、宣言の plan が選んだ root のうち、その node の季節が `<季節>` である root を 1 つ以上持つ季節だけにする（選ばない季節を境界にすると `EmptyUnit` になる。宣言の季節の一覧を別に写さず plan から導く）。node の季節は版 1 の季節の選択と同じ関数で決める: `SeasonSceneTagPolicy` の季節の表（`Seasons`）と祖先から季節を探す `FindSeason`（今は private）を internal にして共有し、規則を 2 か所に書かない（A2 の AG-7）。
  - 版 1 の `bs4-spring-full` は版 1 の caller が `Bs4FixtureComposer` を重ねる fixture で、単位の batch はそれを重ねない（単位の batch の準備は版 1 の `BuildUnchecked` の compose なしと同じ）。
  - host の root は `Assets/SampleGame` 1 つ、Common の folder は `Assets/SampleGame/Common`。UICommon（`Assets/OneStarMaker/Scenes/UISystem/UIScene.unity`）と SceneResourceMap は host の root の外にあり、合成の root として common に入る（adapter の規則 (iv)）。
  - 結果の bootstrap の組は `{common, OutGameScene}`。Title・HpGauge・ConfirmDialog・OutGame の背景は `OutGameScene` の単位、PlayerScene・InGameUI・Result・`Seasons/Materials/` は `InGameScene` の単位、季節の Scene と Cell は季節の単位に入る。
  - 置き場: SampleGame の Editor（`SampleGame/DependOnAll/Editor/Build/SampleGameUnitLayout.cs`、新規）。`SampleGame.DependOnAll.Editor` の asmdef は `OneStarMaker.Build.Selection`・`Materialization`・`Content` を既に参照しているので、参照は足さない。
  - **Cell の粒度を採らない理由:** (1) 単位ごとに Unity の build が直列に 1 回走り、季節あたり約 110 の Cell で build の所要が単位の数に比例する。(2) LightingData を兄弟の Cell が参照する形（program の (6)）が当たり、bake の置き場は Unity が決めるので folder の移動で直せない。(3) 配布で利用者が待つ単位は「季節に入る」で、Cell ごとの取得の価値は先読みの policy（S4-4b-6）が決める問い。季節の粒度でも Scene の直接の参照の衝突は 0 件だった（§1）。
- **D-2 定義の asset の持ち主は common にする（Framework の adapter の規則 (vi)）。外部計画レビューの P1-3 で、適用の条件と出所を絞った。**
  - **出所（provenance）:** `BuildGraphNode` に `internal` の欄 `DefinitionAssetGuid`（`string?`）と、それを受ける `internal` の constructor の overload を足す。public の constructor と public の面は変えない（Framework の公開 API を広げない。host が任意の GUID を入れる口を作らない）。欄を入れるのは `SceneResourceContentMaterializer` だけで、map の各 SceneResource の実物（`AssetDatabase` の main asset）から求めた GUID を入れる。`OneStarMaker.Build.Selection` の `AssemblyInfo.cs` に `InternalsVisibleTo("OneStarMaker.Build.Materialization")` を足す（asmdef の参照ではない）。既に IVT を持つ `SampleGame.DependOnAll.Editor`（`BuildPlan` の test 用の constructor のため）と test の assembly からも見えるが、SampleGame の Editor の製品の code は node を作らない（構造レビューで確かめる）。overload は null か 32 桁の小文字の 16 進だけを受け、それ以外は `ArgumentException`。summary に「Selection は解釈しない。Materialization の adapter のために定義の asset を運ぶ欄」と書く。
  - **materializer の読み:** gateway（internal の `IAssetDatabaseGateway`）に `string AssetPathOf(UnityEngine.Object)` を足し、Unity の実装は `AssetDatabase.GetAssetPath`、GUID は今の `PathToGuid`。path が空（asset の無い SceneResource）か、その object が path の main asset でない（sub-asset）時は null。
  - **規則 (vi) の適用の条件:** `SceneResourceUnitLayout.Create` は (iii) で folder の持ち主を決めた後、graph の node ごとに、その node の `DefinitionAssetGuid` の asset の folder の持ち主が **その node の単位（規則 (i) の `UnitOfNode(node)`）と同じ時だけ**、持ち主を `common` に変える。次のどれも規則の外で、今の結果のまま: (1) `DefinitionAssetGuid` が null。(2) 定義の asset が node の単位でない単位の folder にある（軸 B の誤り。map が直接参照するので planner が `SiblingAssetInClosure` で拒む）。(3) 定義の asset がどの単位の folder にも Common の folder にも無い（host の root の下なら今どおり `UnownedHostAsset`。host の root の外なら持ち主なしのまま）。root の割り当て（規則 (iv)）は (vi) の前の持ち主の表で決める（(vi) は root の単位を変えない）。選んでいない・閉包に無い node の定義も同じ条件で表に入る（閉包の外の GUID は planner が見ないので結果を変えない）。
  - **適用の範囲:** 規則は map を bootstrap に置くかに依らず全ての host に効く。定義の asset は scene graph の索引の中身で、common は全ての単位の祖先なので、どの単位の root が定義を参照しても planner の兄弟の検査を通り、配布の持ち主を祖先へ上げるだけで他の単位の閉包を変えない。
  - **fail-closed の意味（凍結する）:** 規則が効かない（欄が落ちる、null、条件に当たらない）時は、定義の asset は folder の持ち主のままで、map を common に置く host では planner が `SiblingAssetInClosure` で build の前に拒む。黙って誤った単位に入る経路は無い。規則が効くのは、materializer が実物から求めた GUID の asset が、軸 B どおり自分の node の単位の folder にある時だけである。
  - 理由: 定義の asset は scene graph の索引の中身で、索引（map）が起動の時に直接読まれる限り、配布では common に置くしかない（祖先の単位にしか置けない直接の参照を、全ての単位の祖先である common が受ける）。定義の asset は小さい ScriptableObject で（実データで 446 件）、common に入っても他の単位の閉包を大きくしない。規則は SceneResource を知る adapter の中で閉じ、core の planner は変えない。論理の持ち主（common）と物理の複製は D-7 で分けて測る。
  - 採らない案: (a) 446 件の定義の asset を Common の folder へ動かす（27 章 :248 と World Workspace の作成の置き場に反し、Editor の移動が大量）。(b) host が map の閉包の GUID を common の持ち物として渡す入力を足す（map を使う全ての host が同じ code を書く。入力を増やす）。(c) bootstrap の root の閉包を兄弟の検査から外す（定義の asset 以外の置き場の誤りも黙って通る）。(d) public の欄にする（A2 の時点の案。host が別の asset の GUID を入れると、その asset の sibling の拒否と root の割り当てが変わりうる。外部計画レビューの P1-3）。(e) snapshot の別の表に置く（composer が snapshot を public の constructor で作り直す時に表が落ちる。node は composer が `snapshot.Graph` をそのまま渡すので落ちない。graph は serialize されないので preflight の bytes も変わらない）。
- **D-3 SampleGame の単位の revision を出す batch は新しい class 1 つ（`SampleGameUnitReleaseBatch`）。**
  - 入口: `SampleGameUnitReleaseBatch.Run()`（`-executeMethod`、引数 `-osmPurpose <宣言名>`）。流れは materialize → 宣言の解決 → bootstrap の合成（版 1 の `BuildUnchecked` と同じ 3 つの関数を共有し、写さない）→ `SampleGameUnitLayout` → 単位の `BuildContentRequest`（Full、contentSet は宣言の名前、artifacts root は今の `ArtifactsRoot`）→ `ContentUnitRelease.Run(request, 取得元の root)`。取得元の root は `ContentOriginSettings.ResolveRoot`（Play の入口と同じ設定 file と既定）。
  - 終了コードは版 1 の `SampleGameContentBatch` の public の定数を参照し（値を写さない。A2 の AG-8）、0 `Released`、2 引数の誤りと `Rejected`、3 宣言の選択の失敗と layout の issue（release を呼ばない）、4 `BuildFailed`、5 `PublishFailed`、6 `HeadFailed`、1 それ以外の例外。結果 file は `artifacts/bs2b/batch/last-unit-result.json`（版 1 の `last-result.json` は `VerifyPlayLauncher` が読む形なので共有しない）。結果 file は状態・理由・revision・索引の digest・head の path・単位の名前の列・layout の issue と、layout の持ち主の要約（単位ごとの持ち主の件数と、common に入った定義の asset の件数。D-7 の (d)）を持ち、書き方は単位の batch の中に持つ（形が版 1 と違う）。
  - test のための注入（A2 の AG-2・CX-12）: 差し替える段は `AssetDatabase` が要る所と Unity の build だけにする。internal の `Stages` は 2 つの関数を持つ: **準備**（宣言 → plan・snapshot・requirements。materialize・解決・合成で、既定は `SampleGameContentBuild` の 3 つの関数）と **release**（既定は `ContentUnitRelease.Run`）。`SampleGameUnitLayout` の呼び出し、単位の `BuildContentRequest` の組み立て、取得元の root の解決（`ContentOriginSettings.ResolveRoot(settingsPath, defaultRoot)`）、終了コードの写し、結果 file の書き込みは注入しない core に置く。core は値として、設定 file の path・artifacts root・結果 file の directory を受け、public の `Run()` はそれぞれ製品の値（`UserSettings/OSMContentOrigin.json`、`ArtifactsRoot`、`artifacts/bs2b/batch`）と `Stages.Default` を渡すだけにする。test は run の root に、既定と違う `originRoot` を持つ設定 file を書き、checkout の `UserSettings` と `artifacts/bs2b/batch` に触れない。`Released` の test では準備の段が `SampleGameUnitLayout` の通る合成の graph と plan を返す（この負担は test の側に置く）。
  - 宣言の選択の失敗の例外から合成までの前半（`BuildUnchecked` の :76-85 の 10 行程度）は単位の batch の準備の既定にもう 1 つできる。版 1 の file を変えないために重複を許す（AG-8）。
  - 版 1 の batch（`SampleGameContentBatch`）は変えない。menu は置かない: 版 1 でも publish は batch だけが行い（menu は publish しない Incremental）、出す操作の利用者（開発者・CI）は batch を呼ぶ。
  - **同じ workspace の直列化（「S4-4b-7 から移送した入力」の S4-4b-5 の (2)）は仕組みを足さない。** 理由: (a) Unity は同じ project を 2 つの process で開かない（batch は Editor が閉じている時だけ走る）。(b) artifacts root は checkout ごと（`<checkout>/artifacts/bs2b`）で、別の checkout の build は別の workspace を使う。(c) batch の入口は main thread で同期に走り、遅延の呼び出し（`delayCall`）を使わない。この 3 つが崩れる変更（遅延の呼び出し、checkout をまたぐ artifacts root）を入れる時に lock を決める（18 章の「並んだ呼び出し」に SampleGame の根拠を足す）。取得元の root の別名（junction）は SampleGame の設定が持たない（今の設定は絶対 path の文字列だけ）ので扱わない。
- **D-4 単位の起動の後始末で元の例外を保つ（「S4-4b-3 から移送した入力」の S4-4b-5 の (2)）。** `ContentUnitStartup.Install` の 2 つの catch（install の失敗の後の `session.CloseAsync`、供給の作成・付けの失敗の後の `CloseContentDirectoryAsync`）で、close が例外を投げても `Debug.LogError` で close の失敗を 1 行残し、元の例外をそのまま投げ直す（目的 build の経路の `AbstractApplicationInitializer` :880-888 と同じ形）。2 つの catch はどちらも `onInstalled` の前なので、initializer が同じ session を二重に close する経路は生まれない（A2 の AG-5）。`Install` の remarks の「ここで close の失敗を扱う口を作らない」は上書きの段 (2) の話なので「(2) の段に限る」と直す。所有・再試行の契約（残った登録の片付け）は U11 の (ao) のまま変えない（供給の catch で close が投げた時に `AssetManagement` に directory が残るのは base と同じで、Play の停止が拾う）。
- **D-5 実際の Play ボタンの検証は窓のある Editor の scenario で行い、game の固有の操作と観測は型つきの小さな probe に置く（外部計画レビューの P1-2）。** batch の test では Play の入口が素通りする（`PlayEntryInterceptor` :270）ので、製品の initializer の単位の分岐を通す唯一の経路として、§9.1 の基盤の窓のある Editor の adapter で `EditorApplication.EnterPlaymode()` を送る（S4-3d の driver と同じ形）。
  - **probe（新規 `SampleGame/DependOnAll/Editor/Verification/SampleGameUnitPlayProbe.cs`、public static。eval の code は動的な assembly として compile され、Editor の assembly の internal の型を参照できないので public にする。A1 の実測の eval は Framework の Editor の public の型を直接参照して compile できた。SampleGame の Editor の型を eval から参照できることは Phase B の最初の疎通で確かめ、通らない時も reflection に戻さず公開の範囲を調整する。外部計画レビュー 2 巡目）:** driver が送る eval は probe の method を型で呼ぶ 1 行にする（`return SampleGame.DependOnAll.Editor.Verification.SampleGameUnitPlayProbe.ReadTitle();` の形。eval の code は Editor の assembly に対して compile されるので、型の依存は compile-time に現れる）。probe は文字列（JSON）を返し、driver は操作の送り方・待ち・証拠の退避だけを持つ。probe の method は例外を外へ投げず、JSON の `error` 欄に例外の型と message を入れて返す（eval の失敗と probe の内部の失敗を区別する。判定 C は `error` の在る観測を「観測が空」と同じに扱う。主担当の Phase C の見直し）。driver と probe に reflection（`GetField`・`GetMethod`・`BindingFlags`・`Type.GetType` の文字列）を置かない（AC-X1）。A1 の実測の eval（§0）の reflection は一時の調査で、継続して残す検証の code ではない。
  - **probe が使う口（全て型つき）:** (1) 実行中の `SceneDirector`: `AppInitializer` に `internal static SceneDirector? CurrentSceneDirector => s_instance.SceneDirector;` を足し（base の `protected SceneDirector` を返すだけ。新しい状態を持たない）、`SampleGame.DependOnAll` の `AssemblyInfo.cs` に `InternalsVisibleTo("SampleGame.DependOnAll.Editor")` を足す（asmdef の参照は既に在る）。(2) load の記録と Stable: `SceneDirector` の public の `GetContentLoadRecord`・`IsSceneStable`、候補の public の欄（`ProviderId`・`SourceKind`・`Identity`・`Facts`）。(3) installed の単位: 取得の後は public の `ContentUnitAcquisition.Inspect(store, index)`（中で `ReadUnitStates` を呼ぶ。receipt の `manifestSha256`・target を索引と照合する）。store と index は SampleGame の Editor の型つきの設定（Delivery の cache root）と、取得が cache に置いた索引の写しの公開の読みから作る（読み方は Phase B が既存の launcher の型つきの口から選ぶ）。取得の前（cold cache）は索引の写しが無いので Inspect を使わず、run が作った cache root の中に file が 1 つも無いことを driver が file の一覧で記録する。観測のために cache に索引を書かない（外部計画レビュー 2 巡目）。`VerifyInstalledSet(null)`（bootstrap の組だけを検証する）と cache の directory の一覧（取得は全単位の記録の写しを置く）は使わない。(4) 入口の record: `PlayEntryRecord`（同じ Editor の assembly の internal の型）。(5) log の種類: probe の static の記録器が `Application.logMessageReceived` を `StartLogRecorder()` で登録し `StopLogRecorder()` で外す（Domain Reload 無効なので Play をまたいで残る。script の reload で消えた時は「分からない」）。（時刻、`LogType`、先頭行）を集め、区間ごとに `Error`・`Exception`・`Assert` を数える（Editor.log の行は種類を持たず、正常な行にも `errors=0` が出るので文字列の grep で数えない）。(6) Title の開始の操作: `UICommon` の `PanelRenderer` の root の `start-button`（`TitleView` が `root.Q<Button>("start-button")` で引く）へ `NavigationSubmitEvent` を 1 回送る（`STREAMING_REFERENCE_FLIGHT_SPIKE.md` §2.1 の実測と同じ操作）。
  - **reflection を残さない理由と費用:** host（SampleGame の Editor）は製品と game の型を compile-time に知っているので、型の依存を runtime の文字列に隠す価値が無い。型つきにする費用は `AppInitializer` の 1 行、IVT の 1 行、probe 1 file（約 200 行）で、生の session を公開せず、検証用の service locator や汎用の reflection の橋も作らない。過去の driver は改修しない。
  - **観測しない物:** initializer の session の `VerifiedUnits` は読まない（private の session を読む口を作らない）。登録された単位は load の記録の候補の単位の identity（`<revision>.u.<単位>`）で示す。登録には install が要るので、installed が偽の単位は登録されていない。
  - **候補の identity:** 単位の供給元の候補は、`ProviderId` が `registered-content-units`、`SourceKind` が content directory、`Identity.Revision` が単位の identity（`<revision>.u.<単位>`）、`Identity.Digest` がその単位の `manifestSha256`、`Facts` の `UnitRevisionIndexSha256` が索引の digest である（A2 の CX-2）。AC はこの literal で書く。
  - **UICommon と map の起動の行:** `[AppInit] Bootstrap UICommon: source=content` と `[AppInit] Bootstrap SceneResourceMap: source=… hash=…` は content directory からの読みを示すが revision を持たない。revision は `from=units identity=` の行と Title の記録の候補で示し、この 2 行からは revision を結論しない（外部計画レビューの P2）。map の行の hash は証拠に残す。
- **D-6 季節に入る操作は game の開始の操作を 1 回だけ送り、Home から先は game に任せる（外部計画レビューの P1-1）。** Title が Stable で `start-button` が在る（probe が見つける）ようになってから、probe の (6) で開始の操作を 1 回だけ送る。`TitleScene` が Title → Home を呼び、`HomeScene.OnStabledImpl` が `SceneFlow.EnterInGame`（OutGameScene → InGameSession）を await する今の game の流れのまま進む。driver は `SwitchScene` を呼ばず、Home の一時の Stable を待つ条件にしない（driver が game の遷移と競合して 2 回目を出す、または game の経路を置き換えて成功させる試験を作らない）。初めの季節は Spring（`SessionSeasonController`）、`Spring_Lighting` は NecessaryAlways、初期の Cell は Session の `WorldStreamingController` が Focus から載せる（実測で `Spring_Cell_0_4`。§2.1 の spike は版 1・Whitebox の時の値で、今回の単位の成功の証拠ではない）。
  - **受付と、受付の後の失敗を分けて記録する:** 「受付」は、Title が Stable になってから上限（120 秒）の内に probe が `start-button` を見つけ、`NavigationSubmitEvent` を送れたこと（probe が送った事実と時刻を返す）。Title が上限の内に Stable にならないのは製品の起動の不成立で「成り立たない」（操作の手段の不備と混同しない。外部計画レビュー 2 巡目）。Title が Stable なのに `start-button` が見つからない・送れないのは操作の手段の不成立で「分からない」とし、B 適応で操作を選び直す。受付の後に季節の観測（AC-P3）が上限の内に揃わない・否定されるのは「成り立たない」で、「分からない」に逃がさない。`AddScene` を直接送る経路は使わない。
- **D-7 測って記録する項目（合否に使わず、証拠に残すことを受け入れ条件にする）:** (a) 子の単位の root の閉包に祖先の単位の root の asset が入る形の件数と一覧（「S4-4b-2 から移送した入力」の (1)。build で拒むかの判断の入力。判断は program の後続の入力に書く）。(b) 単位の間で同じ相対 path・違う SHA-256 の file の一覧（同 (2)。S4-4b-9 の入力）。(c) 単位ごとの build の所要と file の bytes、bootstrap の組（`common`・`OutGameScene`）の bytes と全体の bytes に対する比。(d) 論理の持ち主と物理の複製を分けた数: layout の持ち主の表で common に入った定義の asset の件数、`units.json` の複製の表（`duplications`）の件数と、複製された asset の単位ごとの数（外部計画レビューの P2。数値の閾値は置かない）。どれも E1 の 1 回の run の成果物（出した revision の `units.json`・`preflight.json`（root の GUID）・各単位の `transport.json`・batch の結果 file に書く layout の持ち主の要約）から判定 C の script が offline に数え、別の run や計測器を足さない。
- **D-8 risk は `normal`。** Framework の公開の型に任意の欄を 1 つ足し（`BuildGraphNode.DefinitionAssetGuid`）、adapter の規則を 1 つ足し、起動の後始末の log を足すが、状態・寿命・並行処理・asmdef の依存を変えない。adapter の規則は定義の asset にだけ効き、他の asset の拒否を緩めない（I1 を受け入れ条件で確かめる）。SampleGame の変更は新しい入口と宣言の導出で、版 1 の経路を変えない。

### 2.4 このスライスの問いと、進める最低条件

- **このスライスが答える問い:** SampleGame の単位の分け方を置き場と scene graph から機械で決め、SampleGame の batch から Unity の実 build で単位の revision を出し、実際の Play ボタンで製品の initializer の単位の分岐から起動して、起動に要る単位だけで Title まで進み、季節に入る時に季節の単位を取り足して遊べるか。
- **不変条件:**
  - **I1 置き場の誤りを黙って通さない。** 定義の asset でない asset が、それを閉包に持つ root の単位の祖先でない単位の folder にあれば、今どおり build の前に拒む（`SiblingAssetInClosure`）。崩しうる経路: 規則 (vi) を「common の root の閉包の asset は全て common」と広く書く、定義の asset の判定を folder や拡張子で近似する（`.asset` の全てを common にする）、`DefinitionAssetGuid` を map の閉包の全ての GUID から作る。探索した境界: adapter の (iii)・(iv) と planner の兄弟の検査。planner は変えない。
  - **I2 版 1 の経路を変えない。** `SampleGameContentBatch` の流れ・終了コード・結果 file、`SampleGameContentBuild` の menu と `BuildUnchecked`、版 1 の Play の経路、`SceneResourceUnitLayout` の (i)〜(v) の結果（`DefinitionAssetGuid` が null の node だけの snapshot）は今と同じ。崩しうる経路: 共有する 3 つの関数を単位の都合で変える、版 1 の結果 file を上書きする、materializer の欄の追加で graph の他の欄・順を変える。
  - **I3 起動の失敗の元の例外を失わない。** 単位の起動の install か供給の段が失敗し、その後始末の close も失敗した時、`Install` が投げるのは元の例外で、close の失敗は Error の log に残る。崩しうる経路: close を catch の中でそのまま await する（今の形）、close の例外を握って log しない、元の例外を包み直して型を変える。
  - **I4 起動に要る単位だけを取って始まる。** 空の cache から Play ボタンを押すと、Play を押した時の取得が bootstrap の組 `{common, OutGameScene}` だけを取り、Title が読まれた時点で installed の単位は bootstrap の組だけで、季節と `InGameScene` の単位は季節に入る要求の時点で取られる。崩しうる経路: 入口が全単位を取る、SampleGame の宣言が bootstrap の node を `InGameScene` か季節にする、定義の asset の規則が季節の Scene まで common に入れる（common が大きくなり、季節の単位が空になる）、Title の段の何かが `InGameScene` の単位を要求する。
- **成立条件:**
  - **S1 宣言が通る:** SampleGame の全ての宣言（`SampleGameBuildPurposes.All`）で、D-1 の境界の導出と D-2 の規則の下で `SceneResourceUnitLayout.Create` の issue が 0 件、`spring-full`・`all-full` で単位の build の計画（planner）が通る。
  - **S2 出せる:** `SampleGameUnitReleaseBatch.Run` を `spring-full` で Unity の実 build で 1 回呼ぶと終了コード 0（`Released`）で、取得元の root に 4 つの単位（`common`・`OutGameScene`・`InGameScene`・`Season_Spring`）と索引と版 2 の head が在る。
  - **S3 Play ボタンで起動する:** 空の cache から実際の Play ボタンを押すと、Play を押した時の取得が bootstrap の組を取り、製品の initializer が単位の分岐で bootstrap の組を登録し、UICommon・SceneResourceMap を content directory から、Title をその revision の `OutGameScene` の単位から読み、Error の log が無い。
  - **S4 季節に入れる:** 同じ Play の中で Title の開始の操作を 1 回送ると、game の流れで季節に入り、`InGameScene` と `Season_Spring` の単位が取られて登録され、初期の Cell と季節の Scene がその revision の季節の単位から読まれて Stable になり、Error の log が無い。
  - **S5 測った:** D-7 の (a)〜(c) が証拠に在る。

### 2.5 受け入れ条件

軸は 5 つ: **L**（宣言と置き場。offline）、**R**（出す入口。offline と実 build）、**S**（起動の後始末。offline）、**P**（Play ボタン。実機）、**M**（測定。実機の出力から offline）。offline の小項目は §5 の表で test の完全名を結ぶ。

- **AC-L1（I1、S1。Framework）** 合成の snapshot（node は internal の overload で作る）で、common に入る root（合成の root）の閉包に次を置く（A2 の CX-6、外部計画レビューの P1-3）。(1) 子の node の単位の folder にある、その node の定義の asset（file の名前は node の identity と違う任意の名前）。(2) 同じ folder にある、定義の asset でない ScriptableObject の `.asset`。(3) 同じ folder にある、どの node の `DefinitionAssetGuid` でもない SceneResource 型の `.asset`。(4) 同じ folder にある、名前が子の node の identity と同じ `<identity>.asset` で GUID が `DefinitionAssetGuid` と違う asset。(5) 別の単位（兄弟の単位）の folder に置いた、子の node の定義の asset（軸 B の誤り）。(6) host の root の下で、どの単位の folder にも Common の folder にも無い、子の node の定義の asset。期待: (1) だけの時、`Create` の issue は 0 件で `AssetOwners` の (1) の GUID は `common`、root の割り当ては (vi) の無い時と同じ、planner は通る。(1) に (2)・(3)・(4)・(5) のどれか 1 つを足した 4 件では、planner はその path で `SiblingAssetInClosure` を返す。(6) では `Create` が `UnownedHostAsset` を返す（(vi) が持ち主の無い定義を拾わない）。`DefinitionAssetGuid` が全て null の snapshot の結果は今の `SceneResourceUnitLayoutTests` の期待のまま。internal の overload は大文字・32 桁でない値を `ArgumentException` で拒む。失敗例: 規則を外す実装は (1) で拒む。規則を閉包全体・`.asset` の拡張子・SceneResource の型・file の名前で近似する実装は (2)・(3)・(4) のどれかを通す。folder の持ち主と node の単位の一致を見ない実装は (5) を通す。持ち主の無い定義まで common にする実装は (6) で issue を出さない。
- **AC-L1b（S1。Framework）** materializer の test（今の `SceneResourceContentMaterializerTests` の fake の gateway）で、gateway が返す path の main asset の SceneResource の node に GUID が入り、path が空の SceneResource（`CreateInstance` で作った asset の無い物）の node と、sub-asset の SceneResource（path の main asset でない物）の node は null。
- **AC-L2（S1、I1）** 実データ（`SampleGameContentBuild` の materialize）の graph の全ての node の `DefinitionAssetGuid` が、test が `AssetDatabase` で map の `_sceneResources` から独立に求めた「その identity の SceneResource の asset の GUID」と等しい（製品の materializer の値を期待に使わない）。
- **AC-L3（S1、I4）** 観測の点を分ける（外部計画レビューの P1-3）。build の前の持ち主の期待はここ（layout）で、実 build の計画の所属は AC-P1 の E1 の `units.json` で読む。**(i) layout（安い。実データの materialize だけ）:** `SampleGameBuildPurposes.All` の全ての宣言で、単位の batch の準備の既定の段と `SampleGameUnitLayout` の結果の issue が 0 件で、`spring-full` と `all-full` の `BuildUnitLayout` の単位の集合・bootstrap の単位・root の割り当て・持ち主の表（`AssetOwners`）が次の期待と等しい。期待は 27 章 §3 の置き場の木から test の literal で書く（製品の導出を使わない）: 単位 `spring-full` は `{common, OutGameScene, InGameScene, Season_Spring}`、`all-full` は加えて `Season_Autumn`・`Season_Summer`・`Season_Winter`。bootstrap の単位は `OutGameScene`（組は `{common, OutGameScene}`）。`samplegame:bootstrap:uicommon` と `samplegame:bootstrap:scene-resource-map` は `common`、`Title`・`HpGauge`・`ConfirmDialog` は `OutGameScene`、`PlayerScene` は `InGameScene`、`Spring_Cell_0_0` と `Spring_Lighting` は `Season_Spring`（`all-full` では加えて `Summer_Cell_0_0` が `Season_Summer`）。`Assets/SampleGame` の下の定義の asset（test が `AssetDatabase` で map の `_sceneResources` から独立に求めた GUID）の持ち主は全て `common`。（実の build の計画の通りは E1 の `units.json` で読む。AC-P1。fake の adapter の coordinator の重い test は置かない: E1 の実 build と同じ問いを重ねて確かめ、独立の保証を足さない。外部計画レビュー 2 巡目）失敗例: 季節を宣言から写さず 4 つとも境界にする実装は `spring-full` で `EmptyUnit`。bootstrap の node を誤る実装は bootstrap の単位が違う。
- **AC-L4（S3 の前提、13 章 (a)(b)）** AC-L3 (i) の `spring-full` の `BuildUnitLayout`（root の割り当てと単位の親子）で、(a) UICommon・map・初回 Scene（`Title`）の root が bootstrap の組の単位にある、(b) 付随 asset の root（候補の `Owner` が node の物）が、その node の Scene の単位かその祖先の単位にある。
- **AC-R1（S2、I2）** `SampleGameUnitReleaseBatch` の core（D-3 の値の注入）の終了コードの写し: 注入した release の関数が `Released`・`Rejected`・`BuildFailed`・`PublishFailed`・`HeadFailed` を返す 5 件と例外を投げる 1 件で、終了コードが D-3 の値。layout の issue がある時（準備の段が `SampleGameUnitLayout` の拒む graph を返す）は終了コード 3 で、release の関数の呼び出しは 0 回。`Released` の時、release の関数に渡った request は `Units` が null でなく、bootstrap の単位が `OutGameScene`、`Mode` が `Full`、contentSet が宣言の名前で、取得元の root は test が run の root に書いた設定 file の `originRoot`（既定の `artifacts/bs2b/transport` と違う値）。結果 file は注入した directory の `last-unit-result.json` に書かれ、同じ directory に置いた `last-result.json` は呼び出しの前の bytes と最終書き込み時刻のまま。`-osmPurpose` が無い・知らない宣言は 2。失敗例: 版 1 の `BuildUnchecked`（単位なし）の request を渡す実装は `Units` が null。取得元の root を固定する実装は設定 file の値と違う。
- **AC-R2（I2）** 既存の `SampleGameContentBatchTests`・`SceneResourceUnitLayoutTests`・`BuildContentUnitsTests`・`ContentUnitReleaseTests` が今の期待のまま通る（判定必須の全回帰で読む）。`SampleGameContentBatch.cs` は Phase B の差分に無い。
- **AC-S1（I3）** `ContentUnitStartup.Install` で (a) install の段の失敗（`ContentUnitStartupInstallTests` の `OtherPort` の形）と unregister の失敗（fixture の native の `FailUnregisterCount`）を重ねると、`Install` が投げる例外は install の段の元の例外そのもの（`Is.SameAs`）で、`Install` が投げた時点で close が試みられている（fixture の unregister の試行の回数が増えている。close を待たずに投げっぱなしにする形を殺す）、`LogType.Error` の log に close の失敗が 1 行ある（`LogAssert.Expect(LogType.Error, …)`）。(b) 供給の段の失敗（`SupplyCalls.Throw` の形）と close の失敗を重ねても同じ（A2 の CX-11）。(c) close が成功する単独の失敗は今の test の期待のまま。test は終わりに fixture の登録を片付け、後続の test へ残さない（program の「S4-4b-7 から移送した入力」の判定 C の運用の (3)）。失敗例: 今の形（catch の中で close を await）は (a)(b) で close の例外が出る。
- **AC-P1（S2）** 実機の case E1（§5）: `SampleGameUnitReleaseBatch.Run`（`spring-full`、run ごとの取得元の root）の終了コードが 0、結果 file の状態が `Released`、取得元の root の版 2 の head の JSON を driver が読んだ revision と `manifestSha256` が結果 file の revision・索引の digest と等しく、driver が `<root>/<revision>/revision.json` の bytes から求めた SHA-256 とも等しい（driver は製品の型を参照しない。A2 の CX-15）。索引の単位の名前の集合が `{common, OutGameScene, InGameScene, Season_Spring}`。E1 の `units.json` の単位の集合・bootstrap の組・root の割り当てが AC-L3 (i) の `spring-full` の literal と等しい（layout の期待と実 build の計画の所属を、ここで照合する）。
- **AC-P2（S3、I4）** 実機の case E2: 窓のある Editor で、§5 の共通の初期状態（経路 Built、RunPurpose `spring-full`、pin の file なし、選んだ base の記録なし、空の cache root、空の Scene（保存していない新しい Scene）だけを開く）から、Play ボタン（`EnterPlaymode`）を押す。Play を押した時の取得が head を調停して取り、Play に入る。区間は「`EnterPlaymode` を送った時の Editor.log の offset と log の記録器の時刻から、Title の記録が取れた時まで」。
  - (a) `EnterPlaymode` を送る前に、run が作った cache root の中に file が 1 つも無い（driver の file の一覧）。
  - (b) 入口の record の `acquisition` が Play を押した時の取得を記録し（`trigger` は Play の押下、`state` は成功の値。値の字面は Phase B が §6 に写す）、`revision` と `manifestSha256` が E1 の revision と索引の digest。record の `bootstrapUnits` が `{common, OutGameScene}`。`bootstrapUnits` は入口の計画の値で、取った単位の直接の証拠とは称さない。取った単位の事実は (f) の installed の真偽で読む。
  - (c) 区間の Editor.log に `from=units bootstrap=` の行がちょうど 1 行あり、名前の集合が `{common, OutGameScene}`、`identity=` が E1 の revision。区間に `[AppInit] Bootstrap UICommon: source=` と `[AppInit] Bootstrap SceneResourceMap: source=` の行が各 1 行あり、どちらも content directory からの読みを示す（D-5。revision はこの 2 行から結論しない）。
  - (d) 入口の record の `policy.route` が `Built`、`record.contentForm` が `Units`（`Form.ToString()` の表記。`PlayEntryRecord.cs` :519）。
  - (e) `GetContentLoadRecord("Title")` の候補が D-5 の literal: `ProviderId` が `registered-content-units`、`Identity.Revision` が `<E1 の revision>.u.OutGameScene`、`Identity.Digest` が E1 の索引の `OutGameScene` の `manifestSha256`、`Facts` の `UnitRevisionIndexSha256` が E1 の索引の digest。
  - (f) Title の記録が取れた時点で、installed の真偽が `common`・`OutGameScene` で真、`InGameScene`・`Season_Spring` で偽（季節に入る前に他の単位を取る経路を殺す）。
  - (g) 区間の log の記録器の `Error`・`Exception`・`Assert` が 0（§5 の除外の 1 句を除く）。
  - 本スライスが示すのは、空の cache からの Play ボタンで Play を押した時の取得が bootstrap の組だけを取り、その revision で起動すること（S4-4b-3 の入口の契約を実データで通す）までで、pin・選んだ base の記録が在る時の候補の選び方は S4-4b-3 の保証のまま。
- **AC-P3（S4、I4）** 実機の case E3: E2 の Play の中で、D-6 の開始の操作を 1 回送る。受付は D-6 の定義で決め、受付の前の不成立は「分からない」。区間は「操作を送った時から下の観測まで」。受付の後に、上限（各 120 秒）の内に次が揃う:
  - (a) `IsSceneStable("InGameSession")` と `IsSceneStable("Spring_Cell_0_4")` が真（初期の Cell。§2.1 の spike の実測の値で、Phase B が動作確認で版 1 と同じ初期の Cell かを確かめて §6 に写す）。
  - (b) installed の真偽が 4 つとも真。
  - (c) `GetContentLoadRecord("Spring_Cell_0_4")` と `GetContentLoadRecord("Spring_Lighting")` の候補が D-5 の literal で、`Identity.Revision` が `<E1 の revision>.u.Season_Spring`、`Identity.Digest` が E1 の索引の `Season_Spring` の `manifestSha256`。`GetContentLoadRecord("PlayerScene")` の候補の `Identity.Revision` が `<E1 の revision>.u.InGameScene`、`Identity.Digest` が `InGameScene` の `manifestSha256`。3 つの候補の `Facts` の `UnitRevisionIndexSha256` が全て E1 の索引の digest（1 回の Play が 1 つの revision だけを使う）。
  - (d) 区間の log の記録器の `Error`・`Exception`・`Assert` が 0（除外の 1 句を除く）。
  - 上限を切れた・否定されたら「成り立たない」（受付の後なので「分からない」にしない）。全ての Cell と描画は見ない。
  - E4: `ExitPlaymode` を送ってから Editor の Play の状態が止まるまでの区間の log の記録器の `Error`・`Exception`・`Assert` が 0。
- **AC-M1（S5）** D-7 の (a)〜(d) の数と一覧が evidence bundle に在る（E1 の出力から判定 C の script が数える。数の大小は合否にしない）。
- **AC-X1（機械検査）** `contract-audit`・`docs-audit` が通り、新しい・編集した `.cs` の先頭に `#nullable enable`、`record` なし、Runtime の asmdef に `UnityEditor` なし、asmdef の参照の追加なし、新しい file の path が `tools/path-budget.json` の予算に収まる。Phase B の commit が変える file は §3 の責務マップの file だけ。`SampleGameContentBuild.cs` と `SeasonSceneTagPolicy.cs` の差分は `private` → `internal` の修飾子だけ（A2 の CX-14）。`SampleGameContentBatch.cs` は差分に無い。`AppInitializer.cs` の差分は `CurrentSceneDirector` の 1 member だけ、2 つの `AssemblyInfo.cs` の差分は IVT の 1 行ずつ。driver（`tools/s44b5-samplegame-units.ps1`）と probe に `GetField(`・`GetMethod(`・`GetProperty(`・`BindingFlags`・`Type.GetType(` が 0 件（外部計画レビューの P1-2）。`BuildGraphNode` の public の constructor の引数は変わらない。

### 2.6 スライス分割の判断（A1 の終わり）

- 契機: 高リスクではないが実データの初回の実機スライスで、独立して失敗しうる未知が複数ある（実データの宣言が通るか、実 build で出せるか、製品の initializer の単位の分岐が実際の Play で通るか、上書きの 2 経路が実データで通るか、同じ id で bytes の違う shader が描画を壊すか）。受け入れ条件に別の問いの判定に使う物が混じる（描画）。
- 判断: 分ける。本スライスは「出して、Play ボタンで起動し、季節に入る」（S1〜S4）までを持つ。
  - **S4-4b-8（新しい行）:** 単位の base に上書きを重ねる 2 経路（Built + local edits、Built + open scenes）を実データで Play ボタンから通す、起動の組の大きさ、上書きだけが使う script の型（「S4-4b-4 から移送した入力」の S4-4b-5 の (1)〜(3) を移す）。上書きは本スライスの「単位の revision で起動できる」の上に重なる別の未知で、`Prepare` が SampleGame の SceneResourceMap を読む経路と複製の付随 asset の直接の読み（`EntryMissing` になりうる）を持つ。本スライスの Play が通らないと上書きの失敗の原因を分けられない。開始の条件は S4-4b-5 の Phase D の後。
  - **S4-4b-9（新しい行）:** 単位の間で id が同じで bytes の違う shader の file を並べた時の描画（行の問いの後半）。描画は graphics device が要り（今の基盤は `-nographics`）、正しい描画の期待（何と比べるか）と Editor の Play で shader が単位の bytes から読まれるかが未確認で、起動と取得の問いと独立に失敗しうる。本スライスの AC-M1 の (b)（同じ path・違う bytes の一覧）を入力にする。開始の条件は S4-4b-5 の Phase D の後。
  - **S4-4b-6 へ移す:** 「S4-4b-2 から移送した入力」の S4-4b-5 の (3)（追加の区間の所要）。製品に時間の口が無く、測る経路（Framework の計測か driver の包み）を決めるのは待ちの実測と同じ問い。
- program の割り当ての変更: 上の 2 行を §8 に足し、移送の項の受領先を書き換える。提供する機能・保証・優先順は変えない移し替えなので担当が決め、program を同じ変更で直す。
- 判定 C の運用の項（「S4-4b-3 から移送した入力」の CP-F4 の (2)、「S4-4b-7 から移送した入力」の判定 C の運用の (1)〜(4)）を §5 の判定 C の手順に取り込む。

### 2.7 判定定義と停止規則

判定 C の答えは軸ごとに 3 つ: **成り立つ**、**成り立たない**（NO-GO。戻り先は B）、**分からない**（証拠不足。NO-GO で、設計の答えにしない）。

| 軸 | 成り立つ | 成り立たない | 分からない（証拠不足） | 分からない時の出口 |
|---|---|---|---|---|
| L・R（offline）・S | AC の小項目ごとに §5 の表が test の完全名を結び、全 EditMode 回帰の XML でその test が `Passed`。§5 の 6 件の M の patch を当てると名指しの test が赤（名指しの test が XML で `Failed` で、その test の assert の行に失敗がある）。他の M は発見 C の構造レビューで、殺す assert が名指しの test にあると読める | 小項目の test が `Failed`（既知の受容の条件に当たらない失敗は全て含む） | 小項目に test が無い・XML に無い・`Passed` でない（`Inconclusive`・`Skipped`・`Ignored`）。6 件の M の patch で名指しの test が赤にならない。構造レビューで、チェックリストの M を殺す assert が無いと読める。**M の patch が compile できない・当たらない・名指しの test が XML に無い時は赤と読まず「分からない」とし、判定 C が patch を書き直して取り直す**（A2 の CX-5） | B に戻して test を足すか強める（patch の不成立は判定 C が書き直す） |
| P（実機） | E1〜E4 の record と Editor.log と probe の記録器と保存した出力が AC-P1〜P3 の全ての小項目を満たす | 小項目のどれかが観測で否定される（例: Title が上限の内に Stable にならない、Title の時点で季節の単位が installed、`from=units` の行が無い、Title の候補が単位の供給元でない、Error の記録がある）。開始の操作の受付（D-6）の後に AC-P3 の観測が上限の内に揃わない・否定される | case が走っていない・record か区間が無い・観測が空（記録が取れない）・probe の記録器が reload で消えた。Title が Stable なのに開始の操作が受付に至らない（`start-button` が見つからない・送れない）。probe の観測の `error` 欄が在る | 判定 C の実行担当が取り直す。受付に至らない時は B に戻して操作を選び直す（B 適応） |
| M | AC-M1 の 3 つが在る | — | 無い | 判定 C が出力から数える |
| 構造（D-1〜D-6 の形。規則 (vi) が `DefinitionAssetGuid` だけに、folder の持ち主が node の単位と同じ時だけ効き、root の割り当てを変えないこと、`DefinitionAssetGuid` が internal で materializer だけが入れること、driver が操作・待ち・退避だけを持ち game の操作と観測が probe にあること、public の `Run()` が `Stages.Default` に委ねるだけであること、版 1 の batch が差分に無いこと、`Install` の 2 つの catch の形） | 発見 C の構造レビューで責務マップと一致 | 一致しない | 構造レビューの記録が無い | 発見 C を取る |
| 機械検査（AC-X1） | 通る | 違反 | 走っていない・出力が無い | 走らせる |

- **GO:** 全ての軸が「成り立つ」。**NO-GO:** どれかの軸が「成り立たない」か「分からない」。判定 C の結論には、軸ごとの答えと、NO-GO なら理由の種類を書く。
- XML が完成していれば、その後の Unity の終了の stall は答えを変えない（[Harness README](../../tools/Harness/README.md#unity終了時の既知native-stallと調査の停止規則)。止めた run も証拠に入れる）。実 build の batch の process の終了の stall も同じで、結果 file と出力が揃っていれば答えを変えない。
- **停止規則:** 進める最低条件を満たし、現在の問いに致命的な反証がなければ GO で終了する。最低条件未達のまま終了しない。
- A3 後の例外承認: なし
- 決定記録: なし

### 2.8 ここでは答えない問いと所有する後続

- 上書きの 2 経路の実データの Play、起動の組の大きさ、上書きだけが使う script の型: **S4-4b-8**（§2.6）。
- 同じ id で bytes の違う shader の描画: **S4-4b-9**（§2.6）。
- 追加の区間の所要、先読みと取得の並列: **S4-4b-6**。
- 子の単位が祖先の root の asset を直接参照する形を build で拒むか: 本スライスは数と一覧を測る（D-7 の (a)）。拒むかの判断は Phase D で program の後続の入力に書き、所有の行は数を見て決める（判断を受け入れ条件にしない）。
- 起動の失敗の後に残った登録の片付けと再試行（所有の契約）: U11 の (ao) のまま。
- Play の入口を Framework へ移すこと: U11 の (an) のまま。
- 同じ workspace の直列化の仕組み: 作らない（D-3。前提が崩れる変更の時に決める）。

### 2.9 owner の裁定を待つ項目

なし（D-1〜D-8、risk、分割と program の移し替えは担当が決めた。owner には凍結の時に全体の承認だけを求める）。

### 2.10 本文へ転記した実装制約

- 依存は Game → Framework の一方向。SampleGame の Editor から Framework の Editor の public・internal（`InternalsVisibleTo` がある物だけ）を呼ぶ。asmdef の参照を足さない。
- 新規・編集する Unity 側の `.cs` は先頭に `#nullable enable`。`record` を使わない。Editor の code（`UnityEditor`）を Runtime の asmdef に置かない（D-4 の変更は Runtime の `ContentUnitStartup` で、`Debug.LogError` は `UnityEngine`）。
- 公開 API の log の抽象は `ILogger<T>`。D-4 の log は今の起動の経路と同じ `Debug.LogError`（公開 API の面を変えない）。
- test で `Task.Delay`・`Thread.Sleep` を使わない。
- Unity の偽 null: 破棄されうる `UnityEngine.Object`（map、SceneResource）に `?.`・`??`・`is null` を使わない。
- path の予算: 新しい file の repo 相対 path と、単位の出力の path（`<revision>.u.Season_Spring` 等）が `tools/path-budget.json` の予算と Harness README の注意に収まること。
- Scene・Prefab・SceneResource・map の asset を変えない（D-2 で移動しない）。Editor の操作で asset を Dirty にしたら戻す。
- Unity の test と build は Phase C（判定 C）が流す。Phase B は T1（§5 の起点 filter）を流してよい（A3 で起点 filter を凍結する）。実機の case の実行は動作確認と判定 C。
- 参照 0 を削除理由にしない。
- 実機の case の driver と probe に reflection を置かない（D-5）。game の固有の操作と観測は probe が型で行い、driver は操作の送り方・待ち・証拠の退避だけを持つ。

## 3. 責務マップ

| file | 責務 | 変更理由 | 所有者・寿命 | 依存 | 公開面 | テスト境界 | 配置の理由 | 行数（今 → 予想） |
|---|---|---|---|---|---|---|---|---|
| `unity/Assets/OneStarMaker/Scripts/Editor/Build/Selection/Model/BuildGraphNode.cs` | graph の node の値に定義の asset の GUID を運ぶ internal の欄と overload を足す（Selection は解釈しない） | 定義の asset を graph が運ぶ | 値（不変） | 今のまま（`noEngineReferences` のまま） | なし（internal。public の constructor と member は変えない） | AC-L1 | graph の値の型。composer が graph をそのまま渡すので欄が落ちない | 116 → 約 135 |
| `unity/Assets/OneStarMaker/Scripts/Editor/Build/Selection/AssemblyInfo.cs` | `InternalsVisibleTo("OneStarMaker.Build.Materialization")` を足す | materializer が internal の overload を呼ぶ | — | asmdef の参照は変えない | なし | — | 今の場所 | +2 |
| `unity/Assets/OneStarMaker/Scripts/Editor/Build/Materialization/AssetDatabaseGateway.cs` | gateway に `AssetPathOf(Object)` を足す（Unity の実装は `AssetDatabase.GetAssetPath`） | materializer が SceneResource の asset の path を読む | 今のまま | 今のまま | internal の interface に 1 member | fake の gateway | 今の場所（`AssetDatabase` の I/O の境界） | 今 → +約 5 |
| `unity/Assets/OneStarMaker/Scripts/Editor/Build/Materialization/SceneResourceContentMaterializer.cs` | map の各 SceneResource の main asset の GUID を node に入れる（path が空・main asset でない時は null） | 同上 | 今のまま | gateway 経由 | なし | AC-L1b（fake）・AC-L2（実データ） | materialize の場所 | 286 → 約 295 |
| `unity/Assets/OneStarMaker/Scripts/Editor/Build/Materialization/SceneResourceUnitLayout.cs` | 規則 (vi): 定義の asset の持ち主を common に（(iii) の後に上書き） | 配布の持ち主の規則 | 状態なし | 今のまま | remarks の規則の文 | AC-L1（合成） | 置き場を読む adapter の中で閉じる（core の planner は変えない） | 258 → 約 270 |
| `unity/Assets/OneStarMaker/Scripts/Runtime/Bootstrap/ContentUnitStartup.cs` | `Install` の 2 つの catch で元の例外を保ち close の失敗を log、remarks の (2) の文を直す | 起動の失敗の後始末 | 今のまま | 今のまま | なし | AC-S1 | 今の場所 | 376 → 約 395 |
| `unity/Assets/SampleGame/DependOnAll/Editor/Build/SampleGameUnitLayout.cs`（新規） | SampleGame の境界・bootstrap・folder を plan と graph から導いて adapter を呼ぶ（policy） | SampleGame の単位の分け方 | 状態なし static | `OneStarMaker.Editor.Build.Materialization`、`OneStarMaker.Build.Selection`、`SeasonSceneTagPolicy` の季節の表と `FindSeason` | internal | AC-L3・AC-L4（実データ、Unity の build なし） | host の宣言は host の Editor（版 1 の宣言 `SampleGameBuildPurposes` の隣） | 0 → 約 90 |
| `unity/Assets/SampleGame/DependOnAll/Editor/Build/SampleGameUnitReleaseBatch.cs`（新規） | batch の引数・段の順・request の組み立て・取得元の root の解決・終了コード・結果 file（orchestration と IO） | 出す入口の host の形 | 状態なし static | 準備の既定（`SampleGameContentBuild` の 3 つの関数）、`SampleGameUnitLayout`、`ContentUnitRelease`、`ContentOriginSettings`、版 1 の終了コードの定数 | public の `Run()`、internal の `Stages`（準備と release）と値を受ける core | AC-R1（段と値を注入、Unity なし） | 版 1 の batch の隣。版 1 の batch を変えないため別 class | 0 → 約 220 |
| `unity/Assets/SampleGame/DependOnAll/Editor/Verification/SampleGameUnitPlayProbe.cs`（新規） | 実機の case の game の固有の操作（Title の開始）と観測（load の記録、Stable、installed の単位、入口の record、log の種類）を型つきで行い JSON を返す（検証の道具。製品の動きを変えない） | 実機の case の観測と操作 | static。log の記録器は `StartLogRecorder` から `StopLogRecorder` まで（Editor の domain の間） | `AppInitializer.CurrentSceneDirector`、`SceneDirector` の public、`ContentUnitAcquisition.Inspect`、SampleGame の Editor の設定と `PlayEntryRecord`、UI Toolkit | public（Editor の assembly の中。eval から型で呼ぶため） | 動作確認と判定 C の実機の case（offline の test は置かない。観測の値は case の record で読む） | game の型を知る host の Editor。build の入口と分けて `Verification` の folder | 0 → 約 200 |
| `unity/Assets/SampleGame/DependOnAll/AppInitializer.cs` | `internal static SceneDirector? CurrentSceneDirector` を足す | probe が実行中の `SceneDirector` を型で読む | 今のまま（base の protected を返すだけ） | 今のまま | internal の 1 member | — | 今の場所 | +3 |
| `unity/Assets/SampleGame/DependOnAll/AssemblyInfo.cs` | `InternalsVisibleTo("SampleGame.DependOnAll.Editor")` を足す | 同上 | — | asmdef の参照は既に在る | なし | — | 今の場所 | +1 |
| `unity/Assets/SampleGame/DependOnAll/Editor/Build/SampleGameContentBuild.cs` | materialize・合成の 2 つの関数を新しい batch から呼べる可視性にする（解決と `ArtifactsRoot` は既に internal） | 共有 | 今のまま | 今のまま | private → internal（2 つ） | 今のまま | 今の場所 | 約 250 → +0（修飾子だけ） |
| `unity/Assets/SampleGame/...`（`SeasonSceneTagPolicy.cs`、今の場所） | `FindSeason` を internal にする | 季節の導出の共有（AG-7） | 今のまま | 今のまま | private → internal | 今のまま | 今の場所 | +0（修飾子だけ） |
| `unity/Assets/OneStarMaker/Tests/Editor/Build/Units/SceneResourceUnitLayoutTests.cs` | AC-L1 を足す | test | test | 今のまま | なし | offline | 今の場所 | 174 → 約 280 |
| `unity/Assets/OneStarMaker/Tests/Editor/Build/...SceneResourceContentMaterializerTests.cs`・`MaterializeAllowingAbsentSourcesTests.cs`（今の場所） | fake の gateway 3 つに `AssetPathOf` を足す（interface の追加への追随だけ）、AC-L1b を足す | test | test | 今のまま | なし | offline | 今の場所 | +約 40 |
| `unity/Assets/OneStarMaker/Tests/Editor/Build/Units/ContentUnitStartupInstallTests.cs` | AC-S1 を足す | test | test | 今のまま | なし | offline | 今の場所 | 261 → 約 330 |
| `unity/Assets/SampleGame/Tests/Editor/Build/SampleGameUnitLayoutTests.cs`（新規） | AC-L2〜L4 | test | test | 実データ（`AssetDatabase`）の materialize と layout | なし | offline（Unity の build なし） | SampleGame の build の test の隣 | 0 → 約 160 |
| `unity/Assets/SampleGame/Tests/Editor/Build/SampleGameUnitReleaseBatchTests.cs`（新規） | AC-R1 | test | test | 段の注入 | なし | offline | 同上 | 0 → 約 220 |
| `tools/s44b5-samplegame-units.ps1`（新規） | 実機の case E1〜E4 の列、操作の送り方・待ち・証拠の退避（利用者の driver。game の操作と観測は probe を型で呼ぶ 1 行の eval） | 実機の検証の case | run の間 | §9.1 の基盤（`ScenarioEditor`・`ScenarioUnity` の module）、probe | なし | 基盤の offline test は今のまま | S4-3d の driver と同じ置き場 | 0 → 約 350 |

- 文書（Phase D の harvest）: §0 の harvest to。Phase B は code と test と driver だけを変え、文書は変えない（program §9.1 の利用者表の行は Phase A の commit で足す）。
- 500 行・50% の警報: 新規 file（警報の対象外）以外で 50% を超えるのは `SceneResourceUnitLayoutTests.cs`（174 → 約 300、test の追加だけで責務は同じ）。driver は約 350 行の見込みで、case の列と待ち・退避が大半（game の操作と観測は probe）。分けない。

## 4. 実装計画

- 変更対象: §3 の file。
- 順序: (1) `BuildGraphNode`・Selection の IVT・gateway・materializer・adapter の規則 (vi) と AC-L1・AC-L1b。(2) `SampleGameUnitLayout` と AC-L2〜L4。(3) `SampleGameUnitReleaseBatch` と AC-R1。(4) `ContentUnitStartup` の 2 つの catch と AC-S1。(5) `AppInitializer` の 1 member・IVT・probe。(6) driver（E1〜E4）。(7) T1（§5 の起点 filter）、T0（`contract-audit`・`docs-audit`）。(8) commit して PR へ push。(9) 動作確認（§5 の検証経路を 1 回）。
- Phase B から Phase A へ差し戻す条件: 実データで D-1・D-2 の下でも layout か planner が拒む（実測の近似の外の衝突。asset の移動か規則の追加が要る）。規則 (vi) のために planner か `BuildUnitLayout` の契約を変える必要がある。asmdef の参照が要る。季節に入る操作が game の経路（D-6）の呼び方をどう選び直しても届かない。gateway に口を足す以外の方法で SceneResource の asset の path が取れず、materializer の依存を変える必要がある。`Install` の catch の変更で単独の失敗の結果が変わる。
- 対象外を維持する方法: `SampleGameContentBatch.cs`・Scene・Prefab・SceneResource・map の asset・Play の入口の code に触れない（差分の file の一覧で確かめる）。

## 5. テストとレビュー計画

- 単体テスト: §3 の test の file。AC の小項目と test の対応（test の名前は Phase B が決め、§6 にこの表を完全名で写す。判定 C はその表で読む）:

  | AC の小項目 | test（予定の名前） | 名指しの M |
  |---|---|---|
  | AC-L1 (1)（定義の asset は common、計画が通る） | `SceneResourceUnitLayoutTests.DefinitionAssetInChildFolder_IsOwnedByCommon` | M-1 |
  | AC-L1 (2)〜(5)（定義でない asset・別の単位の folder の定義は拒む） | `SceneResourceUnitLayoutTests.NonDefinitionOrMisplacedAsset_IsStillRejected`（TestCase 4 つ: ScriptableObject、SceneResource 型、`<identity>.asset`、別の単位の folder の定義） | M-3、M-16、M-17、M-18、M-21 |
  | AC-L1 (6)（持ち主の無い定義は拾わない）と root の割り当て | `SceneResourceUnitLayoutTests.DefinitionOutsideUnitFolders_IsStillUnownedHostAsset`、`DefinitionRule_DoesNotChangeRootAssignment` | M-22、M-23 |
  | AC-L1（overload の値の検査） | `SceneResourceUnitLayoutTests.DefinitionAssetGuid_RejectsNonCanonicalValues` | M-19 |
  | AC-L1b | `SceneResourceContentMaterializerTests.DefinitionAssetGuid_IsTheMainAssetGuid_OrNullWithoutAnAssetOrForASubAsset` | M-2、M-4、M-24 |
  | AC-L2 | `SampleGameUnitLayoutTests.EveryNodeCarriesItsDefinitionAsset` | M-2、M-4 |
  | AC-L3 (i)（全宣言の issue 0、2 宣言の単位・bootstrap・割り当て・持ち主） | `SampleGameUnitLayoutTests.EveryDeclaration_HasNoLayoutIssue`、`Layout_MatchesTheFolderTree`（TestCase 2 つ） | M-1、M-5、M-6、M-7 |
  | AC-L4 | `SampleGameUnitLayoutTests.DirectReads_AreInTheBootstrapOrAncestorUnits` | M-6 |
  | AC-R1（終了コード 6 件・layout の issue・引数） | `SampleGameUnitReleaseBatchTests.ExitCode_FollowsTheReleaseState`（TestCase 6 つ）、`LayoutIssue_ExitsThreeWithoutRelease`、`MissingOrUnknownPurpose_ExitsTwo` | M-8、M-9 |
  | AC-R1（request の中身と結果 file） | `SampleGameUnitReleaseBatchTests.Released_PassesAUnitRequestAndWritesTheUnitResultFile` | M-10、M-11、M-12 |
  | AC-S1 (a) | `ContentUnitStartupInstallTests.InstallFailure_WithCloseFailure_KeepsTheOriginalAndLogsTheClose` | M-13、M-15、M-20 |
  | AC-S1 (b) | `ContentUnitStartupInstallTests.SupplyFailure_WithCloseFailure_KeepsTheOriginalAndLogsTheClose` | M-14、M-15、M-20 |

- 誤った実装の一覧（外部計画レビュー 2 巡目で扱いを分けた）: 全件を test の設計と発見 C の構造レビューのチェックリストにする（各 M を殺す assert が名指しの test にあるかを読む）。**判定 C が patch を書いて Unity に当てるのは、新しい境界で検出力に具体的な疑いがある 6 件だけ: M-1・M-21・M-22・M-23（定義の asset の持ち主の例外と配置の検査）、M-13・M-14（元の例外を失う形）。** patch は凍結版のこの文から書き、製品の code だけを変え、1 件ずつ元の tree から当てて名指しの test だけを `-Filter` で流す。成り立つの条件は名指しの test のどれかが赤になること。それ以外の M は literal・assert が明瞭なので patch を当てない（program から移送された必須の反例は無い。CP-F4 の (2) の enum の M は該当なし）。
  - M-1 `SceneResourceUnitLayout` の規則 (vi) を外す。
  - M-2 materializer が `DefinitionAssetGuid` を入れない（null のまま）。
  - M-3 規則 (vi) を「common に入る root の閉包の asset は全て common」にする。
  - M-4 materializer が node の `DefinitionAssetGuid` に親の node の SceneResource の GUID を入れる。
  - M-5 `SampleGameUnitLayout` が宣言に依らず 4 つの季節を全て境界にする。
  - M-6 bootstrap の node を `InGameScene` にする。
  - M-7 `InGameScene` の folder を明示せず payload の folder に任せる（`UnitFolderMissing`）。
  - M-8 終了コードの写しで `HeadFailed` を 0 にする。
  - M-9 layout の issue があっても release を呼ぶ。
  - M-10 版 1 の `BuildUnchecked` の request（単位なし）を release へ渡す。
  - M-11 結果 file を `last-result.json` に書く。
  - M-12 取得元の root を `ContentOriginSettings` でなく `artifacts/bs2b/transport` に固定する。
  - M-13 `Install` の install の段の catch を base の形（close を catch の中でそのまま await）に戻す。
  - M-14 供給の段の catch を base の形に戻す。
  - M-15 close の失敗を握って log しない（元の例外は投げ直す）。
  - M-16 規則 (vi) を「common に入る root の閉包の `.asset` の拡張子の asset は common」にする。
  - M-17 規則 (vi) を「SceneResource 型の asset は common」にする（`DefinitionAssetGuid` を見ない）。
  - M-18 規則 (vi) を「file の名前が graph の node の identity と同じ `<identity>.asset` は common」にする。
  - M-19 `BuildGraphNode` の constructor の `definitionAssetGuid` の検査を外す。
  - M-20 close を待たずに投げっぱなしにして元の例外を投げ直す（log は出す）。
  - M-21 規則 (vi) で folder の持ち主と node の単位の一致を見ない（どの単位の folder の定義も common にする）。
  - M-22 規則 (vi) で持ち主の無い定義（どの単位の folder にも無い）も common にする。
  - M-23 root の割り当てを (vi) の後の持ち主の表で決める。
  - M-24 materializer が sub-asset の SceneResource にも GUID を入れる。
  - enum の順を動かす M は無い（「S4-4b-3 から移送した入力」の CP-F4 の (2) は該当なし。本スライスは enum を足さない）。

- 差し戻し中の起点 `-Filter`（C が根拠付きで変更可）: `SceneResourceUnitLayoutTests|SampleGameUnitLayoutTests|SampleGameUnitReleaseBatchTests|ContentUnitStartupInstallTests|SampleGameContentBatchTests|BuildContentUnitsTests|ContentUnitReleaseTests|SceneResourceContentMaterializer|MaterializeAllowingAbsentSources|BuildGraph|SeasonSceneTagPolicy|SampleGameBuildPurposes`（変えた型・member と、それを参照する既存の test）。T1 は Phase B の担当が流してよい。
- 判定必須テスト（GO 候補 head）: 全 EditMode 回帰（`pwsh tools/run-tests.ps1`、空 filter）1 回。合格は XML の failed 0 と root result `Passed`（`-nographics` の VFX の `Inconclusive` は既知。[flow.md](../../.agents/skills/osm-workflow/references/flow.md#取り直しと既知の失敗の受容) の既知の失敗の受容に従う）。M-1・M-13・M-14・M-21・M-22・M-23 の patch の検査（他の M は構造レビューのチェックリスト）。実機の case E1〜E4 を 1 回。
- 全 EditMode 回帰の適用除外: なし。
- 統合・Unity テスト: 上の EditMode と、実機の case（E1 は batch の実 build、E2〜E4 は窓のある Editor）。
- 操作・実行時・目視条件の検証経路（実機の case。driver `tools/s44b5-samplegame-units.ps1` が §9.1 の基盤の上で順に行う。基盤の process・worktree・証拠の退避の規則は Harness README のまま）:
  - **共通の初期状態:** 判定の対象の head の checkout 1 つ（基盤の検証用の worktree）。run ごとの root に取得元の root と空の cache root を作り、基盤の「Editor を開く前の設定 file の書き込み」で `UserSettings/OSMContentOrigin.json`（`originRoot` を run の取得元の root）と cache root の設定を置き、Play の入口の設定を経路 Built・RunPurpose `spring-full` にし、pin の file と選んだ base の記録を置かない（A2 の CX-9。`PlayEntrySettings` の既定は経路 Source）。Editor は閉じている。Unity の実行は直列（program U11 の (aq)）。
  - **E1（出す）:** 基盤の batch の起動（`Invoke-ScenarioBatch` で `-executeMethod SampleGame.DependOnAll.Editor.Build.SampleGameUnitReleaseBatch.Run -osmPurpose spring-full`、`-TimeoutMs` と `-KillOnTimeout` は S4-3d の driver と同じ形。A2 の AG-9。上限は 120 分にし、実際の所要を証拠に残す（SampleGame の単位の実 build の所要は未測定で、単位ごとに Unity の build が直列に 4 回走る。主担当の Phase C の見直し）。上限を切れて結果 file が無ければ E1 は「分からない」）。観測: 終了コード、`last-unit-result.json`、取得元の root の head・索引・単位の directory。driver は製品の型を参照せず、head の JSON を読み、`revision.json` の SHA-256 を自分で求めて照合する。build の process の終了の stall は基盤の timeout と Harness の停止規則に委ね（driver は process を止めない）、結果 file と出力が揃っていれば続ける。出力と batch の log は `Save-ScenarioArtifact` で退避する。
  - **E2（Play ボタンで起動）:** 窓のある Editor を起動し ready を待つ。新しい Scene（保存しない）だけを開く送る eval。driver が run の cache root の file の一覧（空）を記録する。probe の `StartLogRecorder()` を送る。`EditorApplication.EnterPlaymode()` を送り、その時の Editor.log の offset を記録する（Play を押した時の取得が走り、終われば入口が Play に入る。取得の進捗と結果は入口の record と取得の操作の結果で読む）。`-QuietMs` で移行を待つ。probe で入口の record と `GetContentLoadRecord("Title")` と `IsSceneStable("Title")` を、記録が取れて Title が Stable になるまで上限（取得を含めて 600 秒）つきで読み直す。記録が取れた時に probe の installed の真偽を読む。Editor.log の区間と probe の記録器の中身を退避する。
  - **E3（季節に入る）:** probe で `IsSceneStable("Title")` と `start-button` の在りかを上限（120 秒）まで読み直し、揃ったら probe の開始の操作を 1 回だけ送る（受付。probe が送った時刻を返す。送り直さない）。その後、probe で `IsSceneStable("InGameSession")`・`IsSceneStable("Spring_Cell_0_4")`・installed の真偽・`GetContentLoadRecord` の 3 つ（`Spring_Cell_0_4`・`Spring_Lighting`・`PlayerScene`）を上限（各 120 秒）まで読み直す。driver は `SwitchScene` も `AddScene` も送らない（D-6）。
  - **E4（停止）:** `EditorApplication.ExitPlaymode()` を送り、`-QuietMs` の後に Play の状態が止まったことを読む eval で確かめ、probe の `StopLogRecorder()` で記録器を外して中身を取り、Editor.log の区間と一緒に退避する。Editor を基盤の adapter で閉じる。
  - **Error の数え方:** probe の記録器（D-5）の `LogType` が `Error`・`Exception`・`Assert` の記録を区間ごとに数える。除くのは `Failed to handle /api/exec request: Main thread operation timed out`（eval を移行中に送った時の既知の行。[実測の事実](../../.agents/skills/osm-unity-editor/references/editor-eval-facts.md)）の 1 句だけ。Editor.log の文字列の grep では数えない（正常な行にも `errors=0` が出る）。
  - **保存する証拠:** E1〜E4 の record（送る eval の code・時刻・原応答、読む eval の応答）、Editor.log の区間と offset、probe の記録器の中身、batch の log、`last-unit-result.json`、取得元の root の head・索引・各単位の `transport.json`・`units.json`・`preflight.json` の写し、D-7 の (a)〜(d) の集計の出力（外部計画レビュー 3 巡目の非阻害のメモ。今の run の成果物を退避するだけで、新しい run は要らない）。対象 head は検証用の worktree の HEAD。判定 C は evidence bundle で受け渡す。
  - **担当:** 動作確認は Phase B の session が出口で 1 回行ってよい（観測は判定の入力にしない）。判定 C の実行担当が判定の run を 1 回取る。
- 未知の操作経路の疎通結果と、必要な検証支援・確認地点:
  - 実際の Play ボタン（`EnterPlaymode` の eval）で製品の initializer を走らせる経路: 既知（S4-3a・S4-3d の driver が同じ形で通した）。
  - 空の cache から Play を押した時の取得で単位の revision の bootstrap の組を取る経路: 既知（35 章「取得の操作」の「pin か head が単位に分けた revision を指す時は、bootstrap の組を取る」。S4-4b-3 の入口。合成 fixture で通した）。実データでは未確認。初回確認は動作確認。
  - Title の開始の操作（D-6）: 既知に近い（`STREAMING_REFERENCE_FLIGHT_SPIKE.md` §2.1 で、版 1・Whitebox の Play で `start-button` へ `NavigationSubmitEvent` を送り、InGameSession と `Spring_Cell_0_4` が Stable になった）。probe の型つきの実装と単位の revision での疎通は未確認。eval から probe の型を参照できることと開始の操作の送信は、Phase B の早い段階の小さな疎通（窓のある Editor で probe の 1 method を eval から呼ぶ）で確かめ、季節に入るまでの通しの初回確認は動作確認（担当: Phase B の session。確認地点: 動作確認の E3）。不成立時: 受付に至らなければ操作の送り方（待つ物、送る先の要素）を probe の中で選び直す（B 適応。§6 に記録）。受付の後に季節に入れないのは製品か宣言の欠陥として B に戻す。初期の Cell が `Spring_Cell_0_4` でなければ、版 1 と同じ値かを確かめて §6 に写し、判定 C は §6 の値で読む。
- 人間の判断が必要な条件: なし（描画の見た目は S4-4b-9）。
- 高コスト証拠: 実機の case E1〜E4（実 build と窓のある Editor）。取得の手順は上の検証経路。期待の導出: AC-P1〜P3 の値は E1 の結果 file と、case が取得元の root の file から自分で求めた値（`revision.json` の SHA-256、索引の単位の名前）と、本文の literal（単位の集合、bootstrap の組）から導き、製品の method で算出しない。
- 判定 C の照合 script の方式: 判定 C の offline 実行（判定 C が凍結版の本文から、E1〜E4 の record と Editor.log と出力を AC-P1〜P3・AC-M1 と突き合わせる script を書く。合成の場合と期待値の表は持たない）。照合の試行は対象外（合成 fixture の期待を凍結しない）。
- 判定 C の手順に取り込む運用: (1) M の検査を判定 C の実行担当の worktree（元の head と HANDOFF だけが違う commit）で流した時は、元の head との差が HANDOFF だけである `git diff --stat` の出力を evidence bundle に入れる。(2) enum の順を動かす M は無い。(3) 発見 C の構造レビューの記録と機械検査（AC-X1）の生の出力を evidence bundle に入れる。(4) 判定 C の実行担当を並行に起こす時も Unity の実行は直列にする。(5) AC-S1 の test は fixture の登録を片付け、M の赤の読みは名指しの test の assert の行で読む（失敗した `Install` の残りの連鎖で他の test が落ちても、名指しの test の失敗の行で検出を読む）。(6) Play の途中の追加の後の台帳は、E3 の load の記録の候補の単位の identity と installed の真偽で取る（private の session は読まない。D-5）。
- 機械検査: `pwsh tools/contract-audit.ps1`、`pwsh tools/docs-audit.ps1`、`#nullable enable` と `record` の grep、差分の file の一覧と §3 の照合、`SampleGameContentBatch.cs` が差分に無いこと。
- A0/A1 主担当・モデル・ベンダー: Anthropic Claude（進行役の session）。コードの調査は同じ系列の subagent 3 件（読むだけ）を使い、結論を主担当が code と実測で確かめた。
- 独立レビュー・証拠の監査の担当: 省略（`risk: normal`）。
- 独立性の推奨（別系列）を満たせない場合の記録: A2 は同じ系列の別 session（§5.1 に記録する）。

### 5.1 A2 の独立レビューと A3 の採否

- A2 独立レビュー（2026-12-07。3 件とも Anthropic Claude Opus の別 session（subagent）。起草と同じ系列で、共通の盲点がありうる。互いの指摘を渡していない）:
  - **目的レビュー:** 入力は §1 の目的と利用者の原文だけ（sha256 `8308f8c5993a05da3acf66833a62d3a4e665993141a74575221037222e648d13`）。問いは固定の 2 つ。tool は使っていない。
  - **アーキテクチャゲート:** 入力は固定 base `9ed15527` の clean な detached checkout と、A1 の本書の固定 copy（sha256 `3365f9fdcd45c1651f9700017f9105576bb17fa7a5ee3cea2eb9d4ac8b9fa94d`）。architecture-gates.md の 7 項目。
  - **反例と判定 C の答え分け:** 入力は同じ base と copy。計画の対象は実装済みと仮定する枠を prompt に書いた。
- A3 統合担当・モデル: 進行役（Anthropic Claude Opus、A1 と同じ session）。
- A3 の採否:

  | 指摘 | 内容 | 採否 | 反映 |
  |---|---|---|---|
  | 目的-1 | batch 1 回で単位と目録が取得元に在る | 採用（初稿のまま） | S2・AC-P1 |
  | 目的-2 | 単位の分け方が決定的（同じ入力で同じ集合と所属） | 一部採用 | 分け方は plan と graph の純粋な関数（D-1・D-2）で、AC-L3 が literal の期待で固定する。同じ入力を 2 回流す test は足さない（関数が状態を持たず、2 回目は同じ code の同じ入力で、誤った実装を殺す力が増えない） |
  | 目的-3 | SampleGame の asset はどれも 1 つの単位にちょうど 1 回入る | 不採用 | 単位に分けた build の契約で、子の root が直接参照する親の folder の asset と Packages の asset は使う単位の全てに写る（27 章 §3、18 章 §4）。「1 回だけ」は今の契約と食い違う。漏れは planner の閉包の検査が受け持つ |
  | 目的-4 | 参照が単位の中で閉じ、破れたら build が名指しで失敗する | 採用（初稿のまま） | planner の兄弟の検査（I1・AC-L1） |
  | 目的-5 | 置き場に asset を足せば次の batch で単位に入る（宣言の書き足し不要） | 採用（初稿のまま） | D-1（folder の規則）。test は足さない（adapter の (iii) の既存の契約） |
  | 目的-6 | Play の前に取るのは起動に要る単位だけ | 採用（初稿のまま） | I4・AC-P2 (a)(f) |
  | 目的-7 | 季節の単位を取り終えてから世界が始まる | 採用 | AC-P3 (c) で季節の Scene の候補が季節の単位の供給元であることを見る（CX-2 と合わせて literal にした） |
  | 目的-8 | 遊ぶ中身は取得元から取った単位から読まれ、どこから読んだか区別できる | 採用 | AC-P2 (b)(d)・AC-P3 (c) の provider・単位の identity の literal |
  | 目的-9 | 1 回の Play は 1 つの revision だけを使う | 採用 | AC-P2 (d)・AC-P3 (c) の `UnitRevisionIndexSha256` を同じ索引の digest で見る |
  | 目的-10 | 取得の失敗は単位を名指しして止まり、Editor の asset に切り替えない | 不採用（本スライスの AC にしない） | 要求の時点の取得の失敗の契約（`EntryMissing` に単位の名前、黙った切り替えなし）は S4-4b-2 が持ち、本スライスは変えない。判定必須の全回帰がその test を含む |
  | 目的-11 | 分ける仕組みは Framework の汎用、SampleGame 固有の知識は置き場と graph からだけ | 採用（初稿のまま） | D-2 の規則は adapter（Framework）、D-1 の 3 つの node の規則は SampleGame の code |
  | 目的（作らない物） | asset ごとの指定、分け方の調整 UI、Play の前の手操作、先読み、Editor の asset への fallback、配信基盤、Player、Framework の SampleGame 専用の規則、抽象層 | 採用（初稿のどれも作らない） | §1 の対象外、D-3（menu を置かない） |
  | AG-1（阻害） | materializer が SceneResource の GUID を取る口が gateway に無い。fake の gateway が §3 の外 | 採用 | D-2（gateway の `AssetPathOf`、path が空・main asset でない時は null）、§3 に gateway と fake の test 2 file、AC-L1b、差し戻しの条件 |
  | AG-2 | 注入の継ぎ目が広く M-10・M-12 を検出できない | 採用 | D-3（段は準備と release だけ、request・root・終了コード・結果 file は core、値の注入）、AC-R1 |
  | AG-3 | `BuildGraphNode` の summary と値の検査 | 採用 | D-2、AC-L1、M-19 |
  | AG-4 | 規則 (vi) の書き方と remarks | 採用 | D-2 |
  | AG-5 | D-4 の文言（close が結果を返す経路は無い）と remarks の (2) | 採用 | D-4、§3 |
  | AG-6 | fake の adapter は SampleGame の test が自前で持つ、artifacts root と所要 | 採用 | AC-L3 |
  | AG-7 | 季節の導出の規則が 2 か所になる | 採用 | D-1（`SeasonSceneTagPolicy.FindSeason` を internal にして共有）、§3、AC-X1 |
  | AG-8 | 版 1 の定数の参照、`BuildUnchecked` の前半の重複 | 採用 | D-3（定数は参照、結果 file の書き方は単位の batch の中、重複は許すと記録） |
  | AG-9 | 取得は internal の口に決める、E1 の stall は基盤に委ねる | 採用 | §5 の E1・E2 |
  | CX-1（阻害） | installed の読み方で I4 を破る実装が GO になる | 採用 | D-5（`ReadUnitStates` の規則、禁止の 2 つ）、AC-P2 (a)(f)・AC-P3 (b) |
  | CX-2（阻害） | revision と digest が単位の候補の形と合わない | 採用 | D-5 の literal、AC-P2 (d)・AC-P3 (c) |
  | CX-3（阻害） | Error の行の定義が無い | 採用 | D-5 の log の記録器、§5 の Error の数え方 |
  | CX-4（阻害） | 後退の経路で製品の失敗が GO になる | 採用 | D-6 の判定子、後退の経路を補助の観測に、§2.7 の P の行、差し戻しの条件 |
  | CX-5（阻害） | M の patch が compile できない時の答えが無い | 採用 | §2.7 の L・R・S の行 |
  | CX-6（阻害） | AC-L1 (2) の種類が決まらず近似の実装が通る | 採用 | AC-L1 (2)〜(4)、M-16〜M-18 |
  | CX-7 | Title の時点の台帳、UICommon・map の行 | 採用 | AC-P2 (b)(f)、AC-L3 の割り当てに HpGauge・ConfirmDialog |
  | CX-8 | 時点と区間の読み違い | 採用 | AC-P2・AC-P3 の区間、(c) の欄名、読み直しの上限 |
  | CX-9 | 共通の初期状態が足りない | 採用 | §5 の共通の初期状態 |
  | CX-10 | AC-L3 の出力の root・所要・request は core で組む・`bs4-spring-full` | 採用 | AC-L3、D-1 |
  | CX-11 | AC-S1 を強める | 採用 | AC-S1、M-20 |
  | CX-12 | AC-R1 で M-12 を見分けられない | 採用 | D-3、AC-R1（AG-2 と同じ） |
  | CX-13 | adapter は `DefinitionAssetGuid` を無条件に信じる | 採用（remarks に信頼の前提を書く。folder の照合は足さない: 欄は materializer だけが入れ、AC-L2 が実データで照合する） | D-2 |
  | CX-14 | 修飾子だけの差分の機械検査 | 採用 | AC-X1 |
  | CX-15 | AC-P1 と §5 の読み方の食い違い | 採用 | AC-P1 |

- 影響する A2 観点の再レビュー: 行わない。変更は各担当の修正案を採った物で、構成（境界の 3 段、定義の asset の持ち主の規則、単位の batch、起動の後始末、窓のある Editor の検証）は A1 から変えていない。外部計画レビューの 1 巡目（全体を読む）が統合案を見る。目的・利用者の 2 欄の文言は変えていないので、目的レビューのやり直しは要らない。
- 照合の試行: 対象外（判定 C の照合 script は判定 C の offline 実行で、合成 fixture の期待を凍結しない。§5）。

- 外部計画レビュー 1 巡目（2026-12-07、PR #249 のコメント、owner。対象 `b9d43142`。結論 NO-GO、P1 3 件と P2）の採否（主担当。目的・利用者の 2 欄は変えていないので目的レビューのやり直しは要らない）:

  | 指摘 | 内容 | 採否 | 反映 |
  |---|---|---|---|
  | P1-1 | E3 が game の経路を二重に駆動する（`HomeScene.OnStabledImpl` が既に `SceneFlow.EnterInGame` を await する）。開始の操作を 1 回だけ送り Home から先は game に任せる。受付と受付の後の失敗を分け、初期の Cell の Stable と load の記録まで見る | 採用 | D-6（開始の操作 1 回、受付の定義、受付の後は「成り立たない」）、AC-P3（`InGameSession`・`Spring_Cell_0_4` の Stable、3 つの load の記録を同じ索引の digest で）、§2.7 の P の行、§5 の E3 と未知の操作経路。`code` で `HomeScene.cs` :35-42 と spike の §2.1 を確かめた |
  | P1-2 | reflection を既定の検証方式にしない。game の固有の操作・観測は DependOnAll の型つきの小さな実装に置き、driver は操作・待ち・退避に専念 | 採用 | D-5（probe、`AppInitializer.CurrentSceneDirector`、IVT 1 行、`Inspect` の公開の口、`VerifiedUnits` は読まない）、§3（probe・`AppInitializer`・`AssemblyInfo`）、§2.10、AC-X1（driver と probe の reflection 0 件）。A1 の実測の reflection は一時の調査と区別した |
  | P1-3 | D-2 の common の例外が配置の検査を広げて無効化しないよう、出所・適用の条件・既存の検出と root の割り当てへの影響・sub-asset を詰める。owner の期待は layout の `AssetOwners` で照合し、実 build の所属は report で別に見る | 採用 | D-2（欄と overload を internal にし materializer だけが入れる、folder の持ち主が node の単位と同じ時だけ、持ち主の無い定義は拾わない、root の割り当ては (vi) の前の表、全ての host に効く理由、fail-closed の意味）、AC-L1 (5)(6) と root の割り当て、AC-L1b の sub-asset、AC-L3 を (i) layout と (ii) 実の計画に分けた、M-21〜M-24 |
  | P2-1 | E2 は取得の内部口で先に取るので、cold cache の通常の Play を証明しない。取得の前の cache が空であること、取得が選んだ単位を記録。UICommon・map の行で revision を結論できるか | 採用（取得の内部口をやめ、空の cache から Play を押した時の取得を通す形に変えた。外部レビューが許す 2 案のうち製品の経路を通す方） | §5 の共通の初期状態（空の cache、選んだ base の記録なし）、AC-P2 (a)(b)(f)、結論の範囲の 1 行、D-5 の UICommon・map の行（revision は結論しない） |
  | P2-2 | 定義の common 化で論理の持ち主と物理の複製を分け、bootstrap の bytes と全体比・複製の実体を見えるように | 採用（閾値は置かない） | D-7 の (c)(d)、D-3 の結果 file の持ち主の要約、AC-M1 |
  | P2-3 | AC-L3 の重い fake の coordinator を M のたびに起動しない。安い反例で同じ保証を得られる項目を整理 | 採用 | AC-L3 (i) を安い layout だけの test にし M-1・M-5〜M-7 をそこへ、(ii) の重い test は `spring-full` 1 件でどの M にも名指ししない（全回帰で 1 回） |
  | 支持する点 | 境界、Cell の粒度を採らない、batch の置き場、版 1 を変えない、後続の分割、D-4 | 変えない | — |

- 影響する A2 観点の再レビュー: 行わない。P1-1・P2-1 は検証の経路（driver の操作）の変更、P1-2 は観測の口の置き場の変更（製品の振る舞いは変えない。`AppInitializer` の 1 member と IVT 2 行）、P1-3 は規則 (vi) を狭めた変更で、A2 の 3 観点が見た構成（境界、規則の置き場、batch、起動の後始末）を変えない。外部計画レビューの 2 巡目が修正差分を読む。

- 外部計画レビュー 2 巡目（2026-12-07、PR #249 のコメント、owner。対象 `41f0573e`。前巡の P1 3 件は設計方針として解消、凍結へ進むことを推奨）の採否（主担当。前巡の解消と修正差分だけを読んだ巡で、阻害の指摘は無い）:

  | 指摘 | 内容 | 採否 | 反映 |
  |---|---|---|---|
  | C-1 | 判定 C は 3 層（新しく変わる D-2〜D-4 だけを既存の fixture に足した test で、T2 は最終候補で 1 回、T3 は E1〜E4 を 1 回）。既存の機能をもう一組の test として作らない | 採用（初稿から同じ層で、重ねていた所を下の C-2・C-3 で外した） | §5 の判定必須 |
  | C-2 | AC-L3 (ii) の重い fake の coordinator は E1 の実 build と同じ問いを重ねていないか。独立の保証が無ければ E1 の `units.json` との照合に寄せる。all-full の安い layout の照合は残す | 採用（独立の保証が無い: 計画の通りは E1 の実 build が同じ coordinator で示す） | AC-L3 から (ii) を外し、AC-P1 に E1 の `units.json` と AC-L3 (i) の literal の照合を足した。§3 の test の行、§5 の表 |
  | C-3 | M-1〜M-24 を全て Unity に当てることを GO の条件にしない。反例の一覧は test の設計と構造レビューのチェックリストに残し、patch を当てるのは新しい境界の代表に限る（M-1・M-21・M-22・M-23 と D-4） | 採用 | §5 の誤った実装の一覧（patch を当てるのは M-1・M-13・M-14・M-21・M-22・M-23 の 6 件）、§2.7 の L・R・S の行、判定必須。program から移送された必須の反例は無い |
  | C-4 | D-7 は E1〜E4 の 1 回の成果物から集計し、別の run や計測器を足さない | 採用 | D-7 |
  | E-1 | cold cache には索引の写しが無く Inspect の index を作れない。空の cache の確かめと取得の後の Inspect を分け、観測のために cache に索引を書かない | 採用 | D-5 の (3)、AC-P2 (a)、§5 の E2 |
  | E-2 | `contentForm` は `Form.ToString()`（`Units`）。`acquisition` の state・revision・digest と `bootstrapUnits` は既存の欄で、`bootstrapUnits` を取った単位の直接の証拠と称さない。record を増やさない | 採用（`PlayEntryRecord.cs` :123-140・:519 を確かめた） | AC-P2 (b)(d) |
  | E-3 | probe の型を eval が参照できることと開始の操作の送信は B の早い段階で確かめ、通らなければ公開の範囲を調整し reflection に戻さない。Title が Stable にならないのは製品の起動の不成立で「分からない」にしない | 採用 | D-5（probe を public にした。eval の code は動的な assembly で internal を参照できない）、D-6 の分類、§2.7 の P の行、§5 の未知の操作経路 |

- **主担当による判定 C の目での見直し（owner の依頼、2026-12-07）:** 判定 C の担当が凍結版だけで軸ごとに「成り立つ・成り立たない・分からない」を答えられるかを、E1〜E4 の流れに沿って読み直し、次を直した。(1) E1 の実 build の所要が未測定で、上限が無いと「止まっているのか遅いのか」を答えられない → 上限 120 分と、上限を切れて結果 file が無い時は「分からない」（§5 の E1）。(2) probe の内部の例外が eval の失敗と区別できないと、観測が空なのか製品の失敗なのかを読み分けられない → probe は例外を投げず `error` 欄で返し、判定 C は「観測が空」と同じに扱う（D-5、§2.7）。(3) D-7 の (a) は root の GUID が要り `units.json` だけでは数えられない → 入力に `preflight.json` を足した（D-7）。(4) AC-L4 は (ii) を外すと読む物が無くなる → layout の root の割り当てで読む形にした。確かめて直さなかった点: 実機の観測の口（`GetContentLoadRecord`・`IsSceneStable`・候補の public の欄・`Inspect`・record の欄・起動の行の字面）は全て base の code に在る。単位の identity の形（`<revision>.u.<単位>`）は `BuildContentUnits` の remarks のとおり。Play を押した時の取得が head の版 2 から bootstrap の組を取ることは 35 章の契約にある。初期の Cell の名前と record の成功の字面は Phase B が §6 に写し、判定 C はそこで読む（凍結版で値を推測しない）。
- 影響する A2 観点の再レビュー: 行わない（2 巡目の反映は検証の範囲の整理と観測の小さな修正で、構成と製品の変更を変えない）。

## 6. Phase B 実装結果

- 担当: Phase B（Anthropic Claude Opus、CLI の別 session。2026-12-07）。main checkout の branch `claude/content-unit-samplegame` で §4 の (1)〜(7) を行った。push はしていない。
- 変えた file: §3 の責務マップの file と、新しい file の `.meta`（Unity が生成）と新しい folder `Verification` の `.meta`。`SampleGameContentBatch.cs`・Scene・Prefab・SceneResource・map の asset・Play の入口の code・`UnitTopology.cs` は変えていない。`SampleGameContentBuild.cs`（`Materialize`・`ComposeBootstrap`）と `SeasonSceneTagPolicy.cs`（`FindSeason`）の差分は `private` → `internal` だけ。`AppInitializer.cs` は `CurrentSceneDirector` の 1 member、2 つの `AssemblyInfo.cs` は IVT の 1 行ずつ（Selection の行は行末の comment つき）。
- 実装の要点: (1) `BuildGraphNode` に internal の `DefinitionAssetGuid` と overload（null か 32 桁の小文字の 16 進。public の constructor は委ねるだけ）。materializer は gateway の `AssetPathOf`・`IsMainAsset` で main asset の時だけ GUID を入れる。adapter の規則 (vi) は (iii) の表を写した配布の表だけを上書きし、(iv) と持ち主の無い asset の検査は (iii) の表のまま。(2) `SampleGameUnitLayout`（境界 3 段、季節は plan の root から `FindSeason` で導く）。(3) `SampleGameUnitReleaseBatch`（`Stages` は準備と release の 2 つ。core は値として設定 file の path・artifacts root・結果 file の directory を受け、`Outcome`（終了コードと理由）を返す。core は error の log を出さず、public の `Run()` が失敗の理由を 1 行の error にする: Unity Test Framework は期待しない error の log を失敗にし、SampleGame の test の asmdef は LogAssert を持たないため）。結果 file `last-unit-result.json` は状態・理由・revision・索引の digest・head の path・取得元の root・単位（名前・identity・manifestSha256）・layout の issue・単位ごとの持ち主の件数・common に入った定義の asset の件数を持つ。(4) `ContentUnitStartup.Install` の 2 つの catch を「close を try で包み、失敗は `Debug.LogError` で 1 行、元の例外を `throw;`」にし、remarks を直した。(5) probe（public static、全 method が JSON を返し例外は `error` 欄）。(6) driver `tools/s44b5-samplegame-units.ps1`（case は `E1`、`E2E4`（E2〜E4 を 1 つの Editor で続ける）、`Cleanup`）。
- B 適応（凍結条件の合否を変えない実装の詳細。Phase A は再開しない）:
  - gateway に足した口は 2 つ（`AssetPathOf` と `IsMainAsset`）。§3 は 1 member と書くが、main asset かの判定を materializer の側に置かないと、fake の gateway の test で M-24 を殺せない（判定を Unity の実装に隠すと test が見られない）。差し戻しの条件の「gateway に口を足す以外の方法」には当たらない。
  - AC-S1 (a) の「元の例外そのもの」は `Is.SameAs` でなく、型（`InvalidOperationException`）・message・`InnerException` が null・stack trace に `InstallContentDirectory` で読む。install の段の例外は `AssetManagement` が作る instance で test は参照を受け取れず、Unity の Mono では `AppDomain.FirstChanceException` が届かなかった（T1 の 1 回目で確かめた）。close の失敗は `ContentDirectoryException` なので、置き換え・包み直しはどれかの assert が落ちる（M-13 を殺す）。(b) は `Is.SameAs(calls.Throw)` のまま。
  - AC-S1 (a) の後始末: install の段で失敗し close も失敗した session は `Install` の中で失われて誰も持たず、登録の印と OS の read lease が process に残って後続の test を落とした（T1 の 1 回目で同じ class の 7 件が連鎖して落ちた）。初めは test の finally で reflection と GC の finalizer で片付けたが、これは製品の持ち主の穴で、差し戻しの修正（3 巡目）で製品を直して reflection と GC の片付けを消した（下の「差し戻しの修正（3 巡目）」）。(b) は初め test の finally で解除を通るようにして手で閉じ直していたが、これも製品の持ち主の穴を補っていたので、差し戻しの修正（4 巡目）で製品を直して手の close を消した（下の「差し戻しの修正（4 巡目）」）。
  - AC-L1 の test は、§3 の外の `UnitTopology.cs` を変えず、test の file の中で `UnitTopology` の snapshot に合成の root `Map` の閉包と node の GUID を足して作り直す（`MapFixture`）。
  - probe の `start-button` は `UICommon` の `PanelRenderer` の root ではなく、`TitleView.Root`（public）から引く（`PanelRenderer` は root を公開しない。同じ element）。
  - driver の Play の入口の設定（経路 Built・RunPurpose）は、Editor を開く前の file の書き込みでなく、Editor の起動の後の eval で public の `EditorUserSettings.SetConfigValue` に書く（`EditorUserSettings.asset` の値は符号化されていて手で書けない）。選んだ base の記録は製品が書く file なので管理する file にしない（記録は cache root の key で引くので、run ごとの新しい cache root では前の記録に当たらない。E2 の前に有無と中身を証拠に残す）。pin の file があれば case を止める。
- probe の疎通（§4 の (5) の後）: main checkout の窓のある Editor（6000.6.9f1）で、eval `return SampleGame.DependOnAll.Editor.Verification.SampleGameUnitPlayProbe.ReadPlayState();` が compile されて JSON（`isPlaying:false`）を返した（eval から SampleGame の Editor の public の型を参照できる）。`StartLogRecorder`・`StopLogRecorder` も通り、記録器は Play の入口の 1 行を `LogType` つき（`Warning`）で記録した。**開始の操作の送信は B では確かめていない:** main checkout は利用者の Variant の profile が選ばれていて、Play の入口が `ConflictingState`（`A Variant profile is active and overrides the representation`）で Play を拒んだ。利用者の設定を変えて Play することは自動の権限の判定に拒まれたので、選択は元の値に戻した（file の SHA-256 は開始の前と同じ）。`start-button` の送信と季節に入るまでの初回確認は動作確認（検証用の checkout は UserSettings を持たず profile が無い）で行う。受付に至らなければ §5 のとおり B 適応で送り方を選び直す。Editor は未保存の変更 0 を確かめてから閉じ、working tree に差分は残っていない。
- T0: `pwsh tools/contract-audit.ps1` 違反なし（errors=0 warnings=0、検査 1〜9）。`pwsh tools/docs-audit.ps1` 検査 1・2 違反なし（警告 3 件は既存の HANDOFF の §7・§8 の印で今回の差分と無関係）。新しい・編集した `.cs` は全て先頭が `#nullable enable`、`record` なし。driver と probe に `GetField(`・`GetMethod(`・`GetProperty(`・`BindingFlags`・`Type.GetType(` は 0 件。driver は Harness の driver の走査（`Get-DriverScanFindings` の禁止の command・型・文字列）に当たる語を持たない（offline test の一覧には足していない。その test は §3 の外）。Editor の compile は batch の起動（`-batchmode -quit`）で error 0。
- T1（§5 の起点 filter そのまま、`pwsh tools/run-tests.ps1 -Filter '<起点 filter>'`）: 1 回目は 171 件中 10 件 Failed（AC-S1 (a) の test の不備と、その残りの登録の連鎖。製品の不成立ではない）。直した後の 2 回目は step `status=passed`・exit 0、XML total 171・passed 171・failed 0・inconclusive 0・skipped 0、root result `Passed`（process の所要 93.8 秒、XML の duration 44.0 秒）。
- AC-L3 (i) の所要（T1 の 2 回目の XML の test の duration）: `EveryDeclaration_HasNoLayoutIssue` 6.96 秒（6 宣言、宣言ごとに実データの materialize・解決・合成）、`Layout_MatchesTheFolderTree` spring-full 1.15 秒・all-full 1.28 秒、`DirectReads_AreInTheBootstrapOrAncestorUnits` 1.14 秒、`EveryNodeCarriesItsDefinitionAsset` 0.81 秒。
- AC の小項目 → test の完全名 → 名指しの M を殺す assert の行（行は差し戻しの修正 4 巡目の commit の file。4 巡目で動いたのは AC-S1 (b) の行だけ）:

  | AC の小項目 | test の完全名（TestCase） | 名指しの M → 殺す assert |
  |---|---|---|
  | AC-L1 (1) | `OneStarMaker.Tests.Editor.Build.Units.SceneResourceUnitLayoutTests.DefinitionAssetInChildFolder_IsOwnedByCommon` | M-1 → `SceneResourceUnitLayoutTests.cs` :190（持ち主が common）・:197（planner が通る） |
  | AC-L1 (2)〜(5) | `…SceneResourceUnitLayoutTests.NonDefinitionOrMisplacedAsset_IsStillRejected`（`"ScriptableObject"`・`"SceneResourceWithoutNode"`・`"IdentityNamedAsset"`・`"DefinitionInSiblingFolder"`。引数は kind・path・definitionOf） | M-3・M-16 → :215（ScriptableObject）、M-17 → :215（SceneResourceWithoutNode）、M-18 → :215（IdentityNamedAsset）、M-21 → :215（DefinitionInSiblingFolder）。どれも最初に落ちるのは :215（持ち主が U1 でなく common になる）で、:216-218 には届かない（2 巡目で直した） |
  | AC-L1 (6) | `…SceneResourceUnitLayoutTests.DefinitionOutsideUnitFolders_IsStillUnownedHostAsset`（1 つの method に 2 つの配置: host の root の下の定義と、host の root の外の定義） | M-22 → :240（host の root の外の定義が `AssetOwners` に入らない）。前半の host の root の下の配置（:227・:229-230）は、持ち主の無い asset の検査が規則 (vi) の前の表を読むので M-22 でも緑のまま（発見 C 1 回目の F-1。2 巡目で後半を足した） |
  | AC-L1 root の割り当て | `…SceneResourceUnitLayoutTests.DefinitionRule_DoesNotChangeRootAssignment` | M-23 → :258（(1) の test では定義の asset が root でないので M-23 を殺さない。2 巡目で直した） |
  | AC-L1 overload の値の検査 | `…SceneResourceUnitLayoutTests.DefinitionAssetGuid_RejectsNonCanonicalValues`（6 件: 大文字 32 桁、31 桁、33 桁、16 進でない、ハイフンつき、空） | M-19 → :271-273 |
  | 既存の期待（GUID が全て null の snapshot） | `…SceneResourceUnitLayoutTests` の既存 10 件 | 変えていない |
  | AC-L1b | `OneStarMaker.Tests.Editor.Build.SceneResourceContentMaterializerTests.DefinitionAssetGuid_IsTheMainAssetGuid_OrNullWithoutAnAssetOrForASubAsset` | M-2 → `SceneResourceContentMaterializerTests.cs` :82、M-4 → :83、M-24 → :85（:84 は asset の無い SceneResource） |
  | AC-L2 | `SampleGame.Tests.Editor.Build.SampleGameUnitLayoutTests.EveryNodeCarriesItsDefinitionAsset` | M-2・M-4 → `SampleGameUnitLayoutTests.cs` :33（期待は `AssetDatabase.TryGetGUIDAndLocalFileIdentifier` と `IsMainAsset` で map の一覧から求める） |
  | AC-L3 (i) | `…SampleGameUnitLayoutTests.EveryDeclaration_HasNoLayoutIssue`、`…SampleGameUnitLayoutTests.Layout_MatchesTheFolderTree`（`"spring-full"`・`"all-full"`） | M-1 → :80、M-5 → :57（spring-full）と :44（`EmptyUnit`）、M-6 → :58、M-7 → :44（`UnitFolderMissing`）。root の割り当ての literal は :70 |
  | AC-L4 | `…SampleGameUnitLayoutTests.DirectReads_AreInTheBootstrapOrAncestorUnits` | M-6 → :92（Title が起動の組の外）、(b) は :113 |
  | AC-R1 終了コード | `SampleGame.Tests.Editor.Build.SampleGameUnitReleaseBatchTests.ExitCode_FollowsTheReleaseState`（`Released`・`Rejected`・`BuildFailed`・`PublishFailed`・`HeadFailed`・`Throws`）、`…LayoutIssue_ExitsThreeWithoutRelease`、`…MissingOrUnknownPurpose_ExitsTwo`（`Missing`・`NoValue`・`ValueIsOption`・`Unknown`） | M-8 → `SampleGameUnitReleaseBatchTests.cs` :66（HeadFailed）、M-9 → :81 |
  | AC-R1 request と結果 file | `…SampleGameUnitReleaseBatchTests.Released_PassesAUnitRequestAndWritesTheUnitResultFile` | M-10 → :121、M-11 → :131 の `ReadResult`（`last-unit-result.json` の存在）と :142-143、M-12 → :128 |
  | AC-S1 (a) | `OneStarMaker.Tests.Editor.Build.Units.ContentUnitStartupInstallTests.InstallFailure_WithCloseFailure_KeepsTheOriginalAndLogsTheClose` | M-13 → `ContentUnitStartupInstallTests.cs` :284（型が close の例外になる）、:285・:287 も落ちる、M-15 → :276 の `LogAssert.Expect`（log が無いと test の終わりに失敗）、M-20 → 殺せない（等価な変異。§7 の決定記録 N-1。:281 は close の試行だけを見る）。3 巡目の持ち主の引き渡し（M でない。外部実装レビューの P1）→ :291（保留の巻き戻し）・:292（予約が残る）・:297-298（次の登録の前の再試行で解除が通る）・:300 |
  | AC-S1 (b) | `…ContentUnitStartupInstallTests.SupplyFailure_WithCloseFailure_KeepsTheOriginalAndLogsTheClose` | M-14 → :321、M-15 → :316、M-20 → 殺せない（同じく N-1。:320 は close の試行だけを見る）。4 巡目の持ち主の引き渡し（M でない。外部実装レビュー 2 回目の P1 の残り）→ :325（AssetManagement が directory を外す）・:326（保留の巻き戻し）・:327（予約が残る）・:332-333（次の登録の前の再試行で解除が通る）・:335 |
  | AC-S1 (c) | `…ContentUnitStartupInstallTests.InstallFailure_ClosesTheSessionAndLeavesNoReservation`、`…FailureAfterInstall_ClosesTheAssetManagementDirectory`（既存） | 変えていない |

  - M-17 の注: adapter は asset の型を知らない（snapshot は path と GUID だけ）ので、「SceneResource 型の asset は common」は path（`.asset`）で近似するしかなく、その近似は `SceneResourceWithoutNode` と `ScriptableObject` の case で落ちる。
- 未実行: 全 EditMode 回帰、M の patch の検査、実機の case E1〜E4（判定 C と動作確認の担当）。Title の開始の操作の送信（上の probe の疎通）。

### 動作確認

#### 1 回目（`50abf0eb`）

- 担当: 動作確認の実行担当（Anthropic Claude Opus、Phase B とは別の session。2026-12-07）。B の session ではないが同じ系列で、観測は判定の入力にしない（凍結版 §5 の「担当」）。
- 対象 head: `50abf0eb46d7329b714eabf2ef1f21156ea5a593`（基盤の検証用の checkout `osm-v/s44b5-X` の HEAD。driver の全 case の `case-end` の `head` も同じ値）。
- 開始の照合: HEAD・branch・clean・implementation head（親との差分に HANDOFF 以外の file がある）は規則どおり。他の Unity Editor は無かった（CIM。CLI の `unity.exe --internal-identity-serve` だけ）。PR #249 の状態ブロックの `引き継ぐ commit` は `b627224d` のままだった（B は push せず、状態ブロックは進行役の手順 4 で更新する設計なので、止めずに記録した）。
- コマンド: main checkout から `pwsh -NoProfile -File tools/s44b5-samplegame-units.ps1 -RunId r20261207-005543 -Head 50abf0eb46d7329b714eabf2ef1f21156ea5a593`（`Start-Process` で切り離して 1 回。case は E1 → E2E4 → Cleanup）。record と証拠は main checkout の ignore される `TestResults/scenario/s44b5/r20261207-005543/`（`driver.jsonl`、`base/`、`evidence/`）。driver の標準出力は `done` の行で終わり、3 case とも `case-end` の `base` は `ok`、`failure` は空だった（driver の process の終了コードは取っていない）。
- **E1（出す）:** 結果 file `last-unit-result.json` の状態は `Released`、`exitCode` 0、`layoutIssues` 空、`commonDefinitionAssets` 446、単位ごとの持ち主の件数は common 446・OutGameScene 11・InGameScene 494・Season_Spring 184。revision `20261207T010015876Z-256e92bc899d4b53a7940481254d13c7`。head の JSON（version 2、form `units`）の `revision`・`manifestSha256` は結果 file の revision・`indexSha256`（`5fb367ab…6abd19`）と同じ値で、`revision.json` の bytes の SHA-256（driver と、この担当の `sha256sum`）も同じ。索引の単位の名前は `{common, InGameScene, OutGameScene, Season_Spring}`。`units.json`: `state` `Succeeded`、`bootstrapUnit` `OutGameScene`、親は common←OutGameScene・common←InGameScene←Season_Spring、root は common が `samplegame:bootstrap:scene-resource-map`・`samplegame:bootstrap:uicommon`、OutGameScene が `Title`・`HpGauge`・`ConfirmDialog` を含む 4 件、InGameScene が `PlayerScene` を含む 4 件、Season_Spring が `Spring_Cell_0_0`・`Spring_Lighting` を含む 117 件。`issues` 空、`leftBehind` 0、`duplications` 1 件。結果 file は batch の起動の約 8.5 分後（01:04 UTC）に書かれた。**batch の process は既知の終了の stall になった**（`MemoryLeaks` の行の後で thread 1 本、10 秒ごとに user の CPU 時間が約 10 秒増え、log は増えない）。Harness README の停止規則に沿って、command line（`-projectPath …osm-v\s44b5-X\unity`、`-executeMethod …SampleGameUnitReleaseBatch.Run`）・作成時刻が run の開始の後・PID が `batch-start` の PID 19916 であることを確かめてから、CIM の `Terminate` で止めた（01:06:05 UTC、戻り値 0）。note は run root の `e1-batch-terminate-note.json`（最初の確かめの `verified:false` は担当の script の時刻の比較の誤りで、値は変わっていない。note に記載）。基盤の record は `status=exited`・終了コード 0・`forced` 偽（README のとおり、外から止めた終了を区別しない）。case の所要は 613 秒（stall を含む）。
- **E2（Play ボタンで起動）:** 入口の設定は `spring-full|Built`。`EnterPlaymode` の前に cache root の file は 0 件、pin の file も選んだ base の記録も無かった。入口の最終の行: `[PlayEntry] policy: purpose=spring-full route=Built action=Intervene rule=BuiltRoute … | record: state=EnteredPlay mode=directory revision=<E1 の revision> variantProfile=False initializer=unknown errors=0 exceptions=0 sealed=True | acquisition: trigger=PlayEntry #1 start=Started state=Acquired revision=<E1 の revision> digest=Declared target=samplegame-local-publish …`。区間の Editor.log には `[AppInit] Content directory registered: identity=<E1 の revision> from=units bootstrap=common,OutGameScene`、`[AppInit] Bootstrap UICommon: source=content`、`[AppInit] Bootstrap SceneResourceMap: source=content hash=1c7f335c98ef307a` が各 1 行ある。Title は Stable で、記録は `providerId` `registered-content-units`、`revision` `<E1 の revision>.u.OutGameScene`、`digest` が索引の OutGameScene の `manifestSha256`（`0248c8ee…071db7`）、`unitRevisionIndexSha256` が索引の digest だった（送ってから約 31 秒）。その時点の installed は common・OutGameScene が真、InGameScene・Season_Spring が偽（`presence` `Partial`）。後から読んだ入口の record: `policy.route` `Built`、`record.contentForm` `Units`、`bootstrapUnits` `[common, OutGameScene]`、`acquisition` は `trigger` `PlayEntry`・`startKind` `Started`・`state` `Acquired`（成功の字面）・`reason` `Acquired common, OutGameScene.`、`revision`・`manifestSha256` は E1 の値。**ただし `record.state` は `StartupFailed`、`exceptionCount` 1、`firstFailure` は `ArgumentOutOfRangeException: Index was out of range…`。** 区間の記録器（21 件）は `Error` 0・`Exception` 1・`Assert` 0。その例外の Editor.log の stack は `List.get_Item` ← `UnityEditor.Search.SearchDatabase+<EnumerateAll>.MoveNext` ← `SearchDatabase.GetDefaultSearchDatabase` ← `UnityEditor.Search.SearchInit.IndexationOnStartup` ← `EditorApplication.Internal_CallDelayFunctions` で、OSM・SampleGame の frame は無い（記録器の時刻は 01:06:58 UTC、Play を送ってから約 9 秒後）。
- **E3（季節に入る）:** `ReadTitleStart` で `titleStable` と `startButtonFound` が揃い、開始の操作を 1 回送った（受付: probe が `sent:true` と送った時刻を返した）。約 4〜5 秒で `InGameSession` と初期の Cell `Spring_Cell_0_4` が Stable（**初期の Cell は版 1 の spike と同じ `Spring_Cell_0_4`**）。installed は 4 つとも真（`presence` `Whole`）。記録: `Spring_Cell_0_4`・`Spring_Lighting` は `revision` `<E1 の revision>.u.Season_Spring`・`digest` が索引の Season_Spring の値（`d2143c84…6aa6755`）、`PlayerScene` は `<E1 の revision>.u.InGameScene`・InGameScene の値（`5004681f…762d64`）、3 つとも `providerId` `registered-content-units`、`unitRevisionIndexSha256` が索引の digest。区間の記録器は 0 件の増加で `Error`・`Exception`・`Assert` 0。driver は `SwitchScene`・`AddScene` を送っていない。
- **E4（停止）:** `ExitPlaymode` を送り、約 46 秒後の読みで `isPlaying` 偽・`isPlayingOrWillChangePlaymode` 偽。区間の記録器は 1 件増えて、`Error`・`Exception`・`Assert` 0。Editor は基盤の adapter で閉じた（終了コード 0、強制なし）。終了の後の cache root には索引と 4 単位の installed の file がある。Cleanup は管理する 2 file（`OSMContentOrigin.json`・`OSMContentDelivery.json`）を書く前へ戻した。終了の後、main checkout と検証用の checkout はどちらも clean。
- **期待との差:** 1 点。**E2 の区間の記録器の `Exception` が 1（AC-P2 (g) の期待は 0。§5 の除外の 1 句には当たらない）**。それに伴って、入口の record の `record.state` が、入口の行の時点の `EnteredPlay` から後で `StartupFailed` に変わっている。他の観測（E1 の値、E2 の (a)〜(f)、E3 の (a)〜(d)、E4）に期待との差は無い。凍結版の規則により、この差を持って B へ戻す（最初の動作確認なので巡に数えない）。直すのが製品・driver・probe のどれか、凍結した数え方に当たるかは B が決める（凍結した条件の意味が変わるなら Phase A へ戻す）。原因の調査と再実行はしていない。
- 未実施: なし（E1〜E4 を全て 1 回実施した）。

#### 2 回目（差し戻しの修正の後、`f970eb17`）

- 担当: 動作確認の実行担当（Anthropic Claude Opus、Phase B・1 回目の担当とは別の session。2026-12-07）。同じ系列で、B の session ではない（凍結版 §5 の「担当」）。原因の調査と再実行はしていない。
- 対象 head: `f970eb179f6ee07c3a27195a72d0feb0c85561d5`（基盤の検証用の checkout `osm-v/s44b5-X` の HEAD。`run-start` の `commit`、3 case の `case-end` の `head` も同じ値。基盤が `50abf0eb` から切り替えた）。
- 開始の照合: HEAD `9884ed13`・branch・clean は規則どおり。implementation head の欄 `f970eb17` は HEAD の祖先で、HEAD との差分は HANDOFF だけ。他の `Unity.exe` は無かった（CIM）。PR #249 の状態ブロックの `引き継ぐ commit` は `b627224d` のまま（push と状態ブロックの更新は進行役の手順 4 なので、止めずに記録した）。
- コマンド: main checkout から `pwsh -NoProfile -File tools/s44b5-samplegame-units.ps1 -RunId r20261207-012150 -Head f970eb179f6ee07c3a27195a72d0feb0c85561d5`（`Start-Process` で切り離して 1 回。case は E1 → E2E4 → Cleanup）。record と証拠は main checkout の ignore される `TestResults/scenario/s44b5/r20261207-012150/`。driver の標準出力は `done` の行で終わり、標準 error は空、3 case とも `case-end` の `base` は `ok`、`failure` は空（driver の process の終了コードは取っていない）。driver の開始から終了まで約 4.5 分（01:21:44〜01:26:08 UTC）。
- **E1（出す）:** `last-unit-result.json` の状態は `Released`、`exitCode` 0、`layoutIssues` 空、`commonDefinitionAssets` 446、単位ごとの持ち主の件数は common 446・OutGameScene 11・InGameScene 494・Season_Spring 184。revision `20261207T012212855Z-8adef389b55a47a2aed564bdcb53003a`。head の JSON（version 2、form `units`）の `revision`・`manifestSha256` は結果 file の revision・`indexSha256`（`c221bca5…f8d38`）と同じ値で、`revision.json` の bytes の SHA-256（driver と、この担当の `sha256sum`）も同じ。索引の単位の名前は `{common, InGameScene, OutGameScene, Season_Spring}`。`units.json`: `state` `Succeeded`、`bootstrapUnit` `OutGameScene`、親は common←OutGameScene・common←InGameScene←Season_Spring、root は common が `samplegame:bootstrap:scene-resource-map`・`samplegame:bootstrap:uicommon`、OutGameScene が `ConfirmDialog`・`HpGauge`・`OutGameScene`・`Title` の 4 件、InGameScene が `InGameSession:Lit`・`InGameUI`・`PlayerScene`・`Result` の 4 件、Season_Spring が `Spring_Cell_0_0` を含む 117 件。`issues` 空、`leftBehind` 0、`duplications` 1 件。**batch の process は自然に終わった**（`process-exit` は `signaled` 真・終了コード 0・`forced` 偽、log の最後は `Shut down.`。外から止めていない）。case の所要 113.7 秒（1 回目より短いのは検証用の checkout の `Library` の使い回しによると見られるが、確かめていない）。
- **E2（Play ボタンで起動）:** 入口の設定は `spring-full|Built`。`EnterPlaymode` の前に cache root の file は 0 件、pin の file は無かった。**選んだ base の記録は有った**（1 回目の run が製品に書かせた物。entry は 1 件で `cacheRoot` が 1 回目の run の cache root `…\r20261207-005543\cache`、revision は 1 回目の E1 の値。`e2-selection-before.json` に写し）。§6 の B 適応（「選んだ base の記録は製品が書く file なので管理する file にしない。記録は cache root の key で引くので、run ごとの新しい cache root では前の記録に当たらない。E2 の前に有無と中身を証拠に残す」）が想定した状態で、今回の取得は下のとおり `Started` だった。Editor.log の 2 つの `ScheduleIndexationOnStartup` は `IndexOnStartup:False`、`Start Indexing`・`[Indexing]`・`SearchDatabase` の行は無い。入口の最終の行: `[PlayEntry] policy: purpose=spring-full route=Built action=Intervene rule=BuiltRoute keys=10 … | record: state=EnteredPlay mode=directory revision=<E1 の revision> variantProfile=False initializer=unknown errors=0 exceptions=0 sealed=True | acquisition: trigger=PlayEntry #1 start=Started state=Acquired revision=<E1 の revision> digest=Declared target=samplegame-local-publish …`。区間の Editor.log に `[AppInit] Content directory registered: identity=<E1 の revision> from=units bootstrap=common,OutGameScene`、`[AppInit] Bootstrap UICommon: source=content`、`[AppInit] Bootstrap SceneResourceMap: source=content hash=1c7f335c98ef307a` が各 1 行ある。Title は Stable で、記録は `providerId` `registered-content-units`、`sourceKind` `ContentDirectory`、`revision` `<E1 の revision>.u.OutGameScene`、`digest` が索引の OutGameScene の `manifestSha256`（`117c6ee7…5f7f60`）、`unitRevisionIndexSha256` が索引の digest（送ってから約 29 秒）。その時点の installed は common・OutGameScene が真、InGameScene・Season_Spring が偽（`presence` `Partial`）。Title の観測の後に読んだ入口の record: `policy.route` `Built`、`record.state` `EnteredPlay`、`contentForm` `Units`、`candidateSource` `record`、`bootstrapUnits` `[common, OutGameScene]`、`errorCount` 0、`exceptionCount` 0、`firstFailure` 空、`acquisition` は `trigger` `PlayEntry`・`startKind` `Started`・`state` `Acquired`（成功の字面）・`reason` `Acquired common, OutGameScene.`、`revision`・`manifestSha256` は E1 の値。区間の記録器（20 件、`Log` 19・`Warning` 1）は `Error`・`Exception`・`Assert` 0。
- **E3（季節に入る）:** `ReadTitleStart` で `titleStable` と `startButtonFound` が揃い、開始の操作を 1 回送った（受付: probe が `sent:true` と送った時刻 01:24:59.910Z を返した）。約 3.6 秒で `InGameSession`、約 4.5 秒で初期の Cell `Spring_Cell_0_4` が Stable（初期の Cell は 1 回目・版 1 の spike と同じ `Spring_Cell_0_4`）。installed は 4 つとも真（`presence` `Whole`）。記録: `Spring_Cell_0_4`・`Spring_Lighting` は `revision` `<E1 の revision>.u.Season_Spring`・`digest` が索引の Season_Spring の値（`ab949328…10ae8`）、`PlayerScene` は `<E1 の revision>.u.InGameScene`・InGameScene の値（`c83e0d8a…dbb4e`）、3 つとも `providerId` `registered-content-units`、`unitRevisionIndexSha256` が索引の digest。区間の記録器は 0 件の増加で `Error`・`Exception`・`Assert` 0。driver は `SwitchScene`・`AddScene` を送っていない。
- **E4（停止）:** `ExitPlaymode` を送り、約 46 秒後の読みで `isPlaying` 偽・`isPlayingOrWillChangePlaymode` 偽。区間の記録器は 1 件（`Log`）増えて `Error`・`Exception`・`Assert` 0（全区間の記録器は 21 件、`Log` 20・`Warning` 1、`Error`・`Exception`・`Assert` 0）。Editor は基盤の adapter で閉じた（`process-exit` は `signaled` 真・終了コード 0・強制なし）。終了の後の cache root には索引と 4 単位の installed の file がある。Cleanup は管理する 3 file（`OSMContentOrigin.json`・`OSMContentDelivery.json`・`Search.settings`）を書く前へ戻した。終了の後、main checkout と検証用の checkout はどちらも clean で、`Unity.exe` は残っていない。
- **期待との差:** なし（E1 の値、E2 の (a)〜(g)、E3 の (a)〜(d)、E4 に期待と違う観測は無い。1 回目の差の E2 の `Exception` は 0 になり、入口の record も `EnteredPlay` のまま）。注記: E2 の前の選んだ base の記録の有りは、§5 の共通の初期状態の字面（「選んだ base の記録を置かない」）とは違うが、§6 の B 適応が前もって扱いを決めた状態なので差に数えていない。この読みの当否は発見 C が確かめる。
- 未実施: なし（E1〜E4 を全て 1 回実施した）。

### 差し戻しの修正（1 巡目）

- 担当: Phase B（Anthropic Claude Opus、CLI の別 session。2026-12-07）。引き継いだ commit `d9c34688`。main checkout の branch `claude/content-unit-samplegame`。修正の commit は `f970eb17`（1 commit、push していない）。動作確認の再実行はしていない。
- 原因: 動作確認の E2 の例外は Unity の Search の起動時の索引だった。Editor.log（`r20261207-005543` の `base/E2E4/1/editor-1.log`）で、起動の 2 回目の domain reload に `ScheduleIndexationOnStartup MainProcess:True IndexOnStartup:True`（:321）があり、索引の開始の行 `Start Indexing on Editor startup`（:809）は `Entering Playmode`（:724）と入口の `EnteredPlay` の行（:796）の後に出て、その直後に `SearchDatabase.EnumerateAll` の `ArgumentOutOfRangeException`（:823）が出た。索引は起動の後の遅延呼び出し（`EditorApplication.Internal_CallDelayFunctions` → `SearchInit.IndexationOnStartup`）で始まり、その時刻は Play の操作と関係なく決まる。入口の record の `StartupFailed` は同じ 1 件による（`PlayEntryRecord.ObserveLog` は観測の窓の中の `Exception` の log を全て数える。:288-）。製品・probe の欠陥ではない。
- 同じ形の過去の観測: main checkout の `TestResults/scenario/` の窓のある Editor の log 35 本は全て `IndexOnStartup:True` で、索引の開始が Play の後に来た run のうち s44c の b1・b2 の 4 本と s94b-ac11 の op1 で同じ `SearchDatabase+<EnumerateAll>` の例外が出ていた。検証用の checkout は UserSettings を持たないので、`UserSettings/Search.settings` は既定（`indexOnEditorStartup` が真）になる。
- 修正（driver だけ。`tools/s44b5-samplegame-units.ps1`）: `Set-RunSettings` で、基盤の「Editor を開く前の設定 file の書き込み」（`Set-ScenarioFile`）により `unity/UserSettings/Search.settings` を 1 行 `indexOnEditorStartup = false` で書く（E1 と E2E4 の両方。管理する file なので Cleanup が書く前の bytes へ戻す）。製品・probe・test・Scene・asset は変えていない。
- 修正の確かめ（2026-12-07）: 検証用の checkout `osm-v/s44b5-X`（HEAD `50abf0eb`）に同じ 1 行の file を置き、窓のある Editor（6000.6.9f1）を driver を通さずに 1 回起動した。log の 2 つの `ScheduleIndexationOnStartup` が `IndexOnStartup:False` になり、2 回目の `ScheduleIndexationOnStartup` の行が出てから 100 秒以上（動作確認の E2 では起動から索引の開始まで約 50 秒）待った間に `Start Indexing`・`[Indexing]`・`Exception` の行は出なかった。Editor を正常に閉じた（未保存の変更なし）後も file の bytes は書いた時と同じ（SHA-256 `00134902…5cea3c`）で、Unity が書き換えないので Cleanup の照合（今の bytes が書いた物と同じ時だけ戻す）が通る。終わった後に file を元の bytes（`{}`）へ戻し、checkout の working tree は clean。Play は送っていない（動作確認はしていない）。
- 凍結条件との関係: AC-P2 (g)・AC-P3 (d)・E4 の数え方（記録器の `Error`・`Exception`・`Assert`、除外は 1 句だけ）は変えていない。§5 の共通の初期状態の項目（経路・RunPurpose・pin・選んだ base の記録・cache root・空の Scene）も変えていない。止めたのは製品の経路に関わらない Editor の背景の仕事で、区間の観測から製品の例外を除く読みではないので、凍結条件の意味は変わらない（B 適応。Phase A は再開しない）。
- T0・T1（触った所）: driver の構文解析の error 0。Harness の driver の走査（`Get-DriverScanFindings`）0 件。`-DryRun`（run id `dry-b2fix`、Unity を起動しない）で 3 case とも `base` `ok`・exit 0。`pwsh tools/contract-audit.ps1` 違反なし、`pwsh tools/docs-audit.ps1` 検査 1・2 違反なし（警告 3 件は既存の HANDOFF の印）。Unity側の `.cs` の変更が無いので EditMode の起点 filter は流していない（前の T1 の 2 回目の結果の入力に届かない）。
- 未実行: 動作確認のやり直し（E1〜E4。進行役が別の実行担当を起こす）。

### 差し戻しの修正（2 巡目）

- 担当: Phase B（Anthropic Claude Opus、CLI の別 session。2026-12-07）。引き継いだ commit `0a21d96e`。main checkout の branch `claude/content-unit-samplegame`。修正は 1 commit（この §6 と §0 の票を含む commit。implementation head は §0 の欄）で、push していない。前の implementation head は `f970eb17`。
- 対象: §7 の発見 C 1 回目の阻害 F-1 と、同じ commit で直すと決めた N-2（対応表の行番号）と N-1 のコメント。製品の code・driver・probe・Scene・asset は変えていない。
- F-1 の修正（B 適応。test だけ）: `SceneResourceUnitLayoutTests.DefinitionOutsideUnitFolders_IsStillUnownedHostAsset` に 2 つ目の配置を足した。U1 の定義の asset を host の root の外（`Assets/Other/U1Definition.asset`）に置いて Map の閉包に入れ、issue が 0 件（:239）、`AssetOwners` にその GUID が無い（:240）、planner が通る（:242）を assert する。規則 (vi) を持ち主の無い定義まで広げる形（M-22、判定 C が書く「`!owners.TryGetValue(…) || 一致`」）では配布の表にその GUID が common で入るので :240 が落ちる（code を読んだ結論。patch を当てた run はしていない。patch の検査は判定 C の (b)）。前半の host の root の下の配置はそのまま残した。method の名前は変えていない（判定 C の名指しの test の名前のまま）。凍結条件は変えず、D-2 の (3)「host の root の外なら持ち主なしのまま」を test で見える形にしただけ。
- N-1 のコメント: `ContentUnitStartupInstallTests.cs` :279-280 のコメントを、事実（この fixture では close が最初の await の前に同期に完了するので、close を待たずに投げる形と区別できない。待つ事は code の構造で確かめる）に直した。assert は変えていない。コメントが 1 行増えたので、この class の :280 以降の行番号は 1 ずつ下がった。
- N-2: §6 の対応表の行番号を直した。M-3・M-16〜M-18・M-21 は :215 で先に落ちる。M-23 の「(1) の :194-195 も同じ」は消した（(1) では定義の asset が root でない）。F-1 の修正と N-1 のコメントで動いた行（M-22 → :240、M-23 → :258、M-19 → :271-273、AC-S1 の M-13 → :284、M-14 → :319、M-15 → :314）も今の file に合わせ、M-20 の欄は §7 の決定記録 N-1 の読み（等価な変異で殺せない）にした。
- T0: `pwsh tools/contract-audit.ps1` 違反なし（errors=0 warnings=0、検査 1〜9）。`pwsh tools/docs-audit.ps1` 検査 1・2 違反なし（警告 3 件は既存の HANDOFF の §7・§8 の印）。触った 2 本の `.cs` の先頭は `#nullable enable` のまま、`record` なし。
- T1（触った 2 class だけ。`pwsh tools/run-tests.ps1 -Filter 'OneStarMaker.Tests.Editor.Build.Units.SceneResourceUnitLayoutTests;OneStarMaker.Tests.Editor.Build.Units.ContentUnitStartupInstallTests'`、main checkout）: step `status=passed`・exit 0、XML total 37・passed 37・failed 0・inconclusive 0・skipped 0、root result `Passed`（process の所要 68.9 秒、XML の duration 19.4 秒）。Unity は自然に終わり、終わった後に `Unity.exe` は残っていない。起点 filter の他の class は、差分（test の 2 file だけ）が入力に届かないので流していない。
- 未実行: M-22 の patch を当てた run（判定 C の (b)）、全 EditMode 回帰と実機の case（判定 C）。動作確認は、製品・driver・probe の変更が無いので対象なし。

### 差し戻しの修正（3 巡目）

- 担当: Phase B（Anthropic Claude Opus、CLI の別 session。2026-12-07）。引き継いだ commit `c4dd4bed`。main checkout の branch `claude/content-unit-samplegame`。修正は 1 commit（この §6 と §0 の票を含む commit。implementation head は §0 の欄）で、push していない。前の implementation head は `21d2f12e`。
- 対象: §7 の外部実装レビューの P1（install の段の失敗の後始末の close も失敗した時、解除できなかった登録の持ち主が居なくなる）。変えた file は `ContentUnitStartup.cs`（§3 の file）と `ContentUnitStartupInstallTests.cs`（§3 の file）と本書だけ。
- 製品の修正（`ContentUnitStartup.Install` の 1 つ目の catch）: close（`session.CloseAsync`）が投げたら、今の Error の 1 行を残した後に `session.CompletePlayStop()` を呼び、元の例外を `throw;` で投げ直す。`CompletePlayStop` は Play 停止が使う既存の public の経路で、未解除の層からもう 1 度解除し、失敗すれば予約を gate に残したまま層の列を `DeferRollback` で次の登録の前の再試行（`RetryPendingRollback`）へ預ける。この経路は投げない（`StopSupply` は供給が無く、`TryUnregisterAll` は失敗を戻り値で返し、`DeferRollback` は lock の中の代入だけ）ので、元の例外を置き換えない。
- 理由: この session は `InstallContentDirectory` が投げたので `AssetManagement` に入っておらず、`onInstalled` の前なので呼び手も持たない。`CloseAsync` の失敗は `_closeFailure` に残るだけで、session を手放すと残った登録を誰も解除しない（外部レビューと §7 の進行役の確認のとおり）。持ち主の引き渡しを Install の catch の中の既存の公開の口 1 つで行い、`ContentDirectorySession`・`ContentDirectoryLayers` は変えない（AC-X1 の「変える file は §3 の file だけ」を保つ。`ContentDirectorySession` に専用の口を足す案は §3 の外の file を変えるので採らない）。
- remarks: 「残った登録の片付けと再試行は呼び手の Play の停止が受け持つ」を、install の前の失敗はここで次の登録の前の再試行へ預け（予約は解除が通るまで gate に残る）、install の後の失敗は `AssetManagement` が directory を持ち続けて呼び手の Play の停止が同じ再試行へ預ける、に直した。2 つ目の catch（供給の段）の code は変えていない（§7 のとおり穴が無い）。
- test（AC-S1 (a) の `InstallFailure_WithCloseFailure_KeepsTheOriginalAndLogsTheClose`）: `ContentRevisionGate._registration` を reflection で外し GC の finalizer に頼る `ForgetOwnerlessRegistration` と `using System.Reflection` を消した。今の 3 点（同じ例外の型・message・投げた場所、close の試行、Error の 1 行）は変えずに、続けて次を assert する: 保留の巻き戻しが在る（:291）、予約が gate に残る（:292。native の登録が残ったまま削除を許さない）、解除が通るようにした後の次の登録（`fixture.Register("common")`）が保留の再試行の後に通り、保留が消える（:297）、失敗した install が登録した 2 単位の解除が log にある（:298）、次の session の close の後に予約が残らない（:300）。この fixture では close の解除が boot で失敗し、`CompletePlayStop` の解除が boot を通して common で失敗し、次の登録の前の再試行が common を解除する。M-13・M-15・M-20 の読み（:284・:276・N-1）は変えていない。§6 の対応表の AC-S1 の行の番号を今の file に合わせた（(b) の M-14 → :320、M-15 → :315）。
- 凍結条件との関係: I3 と AC-S1 (a)(b)(c) の観測は変えず（(a) の観測を足しただけ）、close が成功する単独の失敗の結果は変わらない（`CompletePlayStop` は close が投げた時だけ呼ぶ）。状態・寿命・asmdef の依存・公開 API を足さず、既存の後始末の経路へ持ち主を渡すだけなので、§4 の Phase A へ差し戻す条件に当たらない（B 適応）。D-4 の「所有・再試行の契約は U11 の (ao) のまま」は、(a) の catch がその既存の契約（保留の巻き戻し）に乗るようにした形で、契約そのものは変えていない。
- T0: `pwsh tools/contract-audit.ps1` 違反なし（errors=0 warnings=0、検査 1〜9）。`pwsh tools/docs-audit.ps1` 検査 1・2 違反なし（警告 3 件は既存の HANDOFF の §7・§8 の印）。触った 2 本の `.cs` の先頭は `#nullable enable` のまま、`record` なし、test の file の reflection は 0 件になった。
- T1（startup・registration の関連。`pwsh tools/run-tests.ps1 -Filter 'ContentUnitStartupInstallTests|ContentUnitOverlayStartupTests|ContentOverlaySessionTests|ContentUnitOverlaySessionTests|ContentUnitDemandTests|ContentDirectorySessionTests|PlayEntryUnitTransactionTests'`、main checkout。`ContentUnitStartup.Install` を呼ぶ test の class と保留の巻き戻しを assert する既存の test の class）: step `status=passed`・exit 0、XML total 138・passed 138・failed 0・inconclusive 0・skipped 0、root result `Passed`（XML の duration 238.9 秒）。Unity は自然に終わり、`Unity.exe` は残っていない。
- 未実行: 修正の前の製品に新しい assert を当てて赤になる事の run（code では、`CompletePlayStop` が無いと保留が作られず :291 で落ちる）。全 EditMode 回帰と実機の case（判定 C。取り直しの範囲は判定 C の判断担当が決める）。動作確認は、driver・probe の変更が無く、変えた経路（起動の install の失敗と close の失敗が重なる時）は実機の case が通らないので対象なし。

### 差し戻しの修正（4 巡目）

- 担当: Phase B（Anthropic Claude Opus、CLI の別 session。2026-12-07）。引き継いだ commit `434d1ce2`。main checkout の branch `claude/content-unit-samplegame`。修正は 1 commit（この §6 と §0 の票を含む commit。implementation head は §0 の欄）で、push していない。前の implementation head は `95c5578e`。
- 対象: §7 の「外部実装レビュー 2 回目」の P1 の残り（供給の段の失敗の後始末の close も失敗した時、`AssetManagement` が directory を持ったまま initializer に手放され、解除できなかった登録の持ち主が居なくなる）。変えた file は `ContentUnitStartup.cs`（§3 の file）と `ContentUnitStartupInstallTests.cs`（§3 の file）と本書だけ。
- 製品の修正（`ContentUnitStartup.Install` の 2 つ目の catch）: `assetManagement.CloseContentDirectoryAsync()` が投げたら、今の Error の 1 行を残した後に `assetManagement.CompleteContentDirectoryPlayStop()` を呼び、元の例外を `throw;` で投げ直す。この既存の internal の口は、`AssetManagement` が持つ session の `CompletePlayStop()`（未解除の層からもう 1 度解除し、失敗すれば予約を gate に残したまま `DeferRollback` で次の登録の前の `RetryPendingRollback` へ預ける）を呼び、`AssetManagement` の `_contentDirectory` を外す。外部レビューの最小の修正候補そのもので、もう 1 つの案（initializer の終了の側が `AssetManagement` の保持の状態で回収する）は §3 の外の `AbstractApplicationInitializer.cs` を変え、単位でない目的 build の経路（N-11）にも触れるので採らない。
- 理由: close が投げると `AssetManagement` は directory を持ち続けるが、`onInstalled` の前なので initializer の `_contentDirectorySession` は null で、起動の失敗の close も `ReleaseAll()` の中の `CompleteContentDirectoryPlayStop()` も通らず、`_assetManagement = null` で手放される（§7 の進行役の確認）。ここで持ち主を引き渡すと、呼び手の後始末が `AssetManagement` の directory を見ない今の形のままで登録が回収される。この経路は投げない: 供給は close の最初の `BeginStop` で止まっていて（`ContentUnitSupply.Stop` は 2 回目は何もしない）、eviction は `onInstalled` の前で load の無い cache を prefix で走査するだけ、`TryUnregisterAll` は失敗を戻り値で返し、`DeferRollback` は lock の中の代入だけ。よって元の例外を置き換えない。1 つ目の catch（3 巡目）と同じく try で包まない。
- remarks: 「install の後の失敗では AssetManagement が directory を持ち続け、呼び手の Play の停止が同じ再試行へ預ける」は事実と違ったので、どちらの段の失敗も `onInstalled` の前で呼び手は session を持たないので、ここで次の登録の前の再試行へ預け、install の後の失敗では `AssetManagement` の directory も外す、に直した。3 巡目の記録の「2 つ目の catch は §7 のとおり穴が無い」と、§6 の B 適応の「(b) は解除を通るようにして閉じ直す」の誤りは、§7 の 2 回目の採否の記録と上の B 適応の項のとおり。
- test（AC-S1 (b) の `SupplyFailure_WithCloseFailure_KeepsTheOriginalAndLogsTheClose`）: finally の「失敗の注入を外して手で close する」を本筋から外し、3 巡目の (a) と同じ形で続けて assert する: `AssetManagement` が session を握り続けない（:325）、保留の巻き戻しが在る（:326）、予約が gate に残る（:327）、解除が通るようにした後の次の登録（`fixture.Register("common")`）が保留の再試行の後に通り、保留が消える（:332）、失敗した供給の段が登録した 2 単位の解除が log にある（:333）、次の session の close の後に予約が残らない（:335）。finally は assert が途中で落ちた時に後続の test へ残さない片付けだけ（通った時は何もしない）。今の 2 点（close の試行 :320、同じ例外 `Is.SameAs` :321）と `LogAssert.Expect`（:316）は変えていない（M-14・M-15・M-20 の読みは同じで、行が 1 ずつ下がった）。section の見出しのコメント（後始末の close の失敗の登録を誰が解除し直すか）も事実に合わせた。
- 凍結条件との関係: I3 と AC-S1 (a)(b)(c) の観測は変えず（(b) の観測を足しただけ）、close が成功する単独の失敗の結果は変わらない（`CompleteContentDirectoryPlayStop` は close が投げた時だけ呼ぶ）。状態・寿命・asmdef の依存・公開 API を足さず、既存の後始末の経路へ持ち主を渡すだけなので、§4 の Phase A へ差し戻す条件に当たらない（B 適応）。D-4 の所有・再試行の契約（U11 の (ao)）は変えていない。
- T0: `pwsh tools/contract-audit.ps1` 違反なし（検査 1〜9）。`pwsh tools/docs-audit.ps1` 検査 1・2 違反なし（警告 3 件は既存の HANDOFF の §7・§8 の印）。触った 2 本の `.cs` の先頭は `#nullable enable` のまま、`record` なし、reflection なし。
- T1（startup・registration の関連の 7 class、3 巡目と同じ filter。`pwsh tools/run-tests.ps1 -Filter 'ContentUnitStartupInstallTests|ContentUnitOverlayStartupTests|ContentOverlaySessionTests|ContentUnitOverlaySessionTests|ContentUnitDemandTests|ContentDirectorySessionTests|PlayEntryUnitTransactionTests'`、main checkout）: step `status=passed`・exit 0、XML total 138・passed 138・failed 0・inconclusive 0・skipped 0、root result `Passed`（XML の duration 239.0 秒、process 282 秒）。Unity は自然に終わり、`Unity.exe` は残っていない。
- 修正の前の製品で赤になる事の確かめ（追加の観測。判定の入力にしない）: main checkout の working tree で 2 つ目の catch の `CompleteContentDirectoryPlayStop()` の 1 行だけを一時的に消し、`OneStarMaker.Tests.Editor.Build.Units.ContentUnitStartupInstallTests` を 1 回流した: total 12・passed 11・failed 1、落ちたのは `SupplyFailure_WithCloseFailure_KeepsTheOriginalAndLogsTheClose` だけで、:325（`Expected: False But was: True`、`AssetManagement` が session を握り続ける）。finally の片付けで同じ class の後続の 11 件は通った。終わった後に file を修正の後の bytes へ戻した（commit の file は T1 で流した物と同じ）。
- 未実行: 全 EditMode 回帰と実機の case（判定 C。取り直しの範囲は判定 C の判断担当が決める。外部レビューは成功の経路の E1〜E4 と全回帰のやり直しを求めていない）。動作確認は、driver・probe の変更が無く、変えた経路（起動の供給の段の失敗と close の失敗が重なる時）は実機の case が通らないので対象なし。

## 7. Phase C

### 発見 C（1 回目、implementation head `f970eb17`）

- 担当: Anthropic Claude Opus の CLI の別 session。B・動作確認の担当と同じ系列なので「独立性制約あり（同じ系列の別 session）」。B の会話は渡していない。Unity は実行せず、code を読んで M の結論を導いた。全文の記録は PR #249 のコメント（発見 C 1 回目）にある。
- 機械検査: `contract-audit` は errors 0・warnings 0（検査 1〜9）。`docs-audit` は検査 1・2 で違反 0（警告 3 件は既存の HANDOFF の印）。新しい・編集した `.cs` 19 本は全て `#nullable enable`、`record` なし、asmdef の差分なし、driver と probe に reflection の語なし、Phase B の commit の file は §3 の file と `.meta` だけ。
- 構造の軸（§2.7）: 規則 (vi)、root の割り当てを変えない事、`DefinitionAssetGuid` の可視性と書き手、materializer の読み（gateway の口 2 つの B 適応は妥当）、driver と probe の分担、`Run()` の委譲、版 1 の batch に触れない事、`Install` の 2 つの catch、D-1 の 3 段の境界は全て計画と一致。行数の警報は §3 の予告の範囲。
- §5 の M のチェックリスト: M-22 と M-20 以外は名指しの test の assert で殺す（静的に読んだ結論）。
- **阻害 F-1（未解決。B へ戻す、2 巡目）:** M-22（規則 (vi) を持ち主の無い定義まで広げる形）は名指しの test `DefinitionOutsideUnitFolders_IsStillUnownedHostAsset` では赤にならない。持ち主の無い host の asset の検査（`SceneResourceUnitLayout.cs` :227）は (iii) の表 `owners` を読むので、host の root の下の loose な定義は M-22 の下でも `UnownedHostAsset` が出る。M-22 の違いは host の root の外の持ち主の無い定義（M-22 は `AssetOwners` に `common` を入れる）にだけ現れ、その形の test が無い。根拠: §2.7 の L の行（6 件の M の patch で名指しの test が赤にならなければ「分からない」・戻り先 B）、§5 の判定 C の 6 件、D-2 の (3)。直し方は B 適応（test と §6 の表だけ）: host の root の外の U1 の定義を閉包に置き、issue 0 件・`AssetOwners` にその GUID が無い・planner が通るを assert する。
- 非阻害: N-1（下の決定記録）。N-2（§6 の対応表の行番号: M-3・M-16〜M-18・M-21 は :215 で先に落ちる。M-23 の「(1) の :194-195 も同じ」は誤り。F-1 と同じ commit で直す）。N-6（AC-S1 (a) の test の後始末は reflection と GC の finalizer に頼るので、T2 で同じ class の後続の test が落ちたら先に疑う）。N-7（AC-S1 (a) の `Is.SameAs` の代わりの 4 つの assert は妥当）。後続の入力: N-3（probe の記録器は main thread の log だけを集める。U11 の観測の基盤へ）、N-4（driver が製品の SessionState・EditorUserSettings の key を文字列で持つ）、N-5（索引の写しの path の規則が 3 か所）、N-8（Search の起動時の索引を止める設定を Harness の基盤へ寄せる候補）。
- **決定記録（進行役、発見 C の推奨を採る。どの条件の合否も変えない読みの確定）:**
  - N-1: M-20（close を待たずに投げる形）は、2 つの catch に届く状態では close が最初の await の前に同期に完了する（`ContentDirectorySession.CloseAsync` と、競合の無い `SemaphoreSlim.WaitAsync`）ので等価な変異で、どの test でも殺せない。M-20 のチェックリストの答えは「構造レビューで両方の catch が close を `await` している事を確かめた（:345、:358）」と読む。AC-S1 (a) の観測の 3 点（同じ例外、close の試行、Error の 1 行）は test が assert している。`ContentUnitStartupInstallTests.cs` :279 のコメントは事実と違うので、B が F-1 の修正で同じ class に触れる時に直す（触れない時は後続の入力）。
  - §6 の動作確認の 2 回目の注記（E2 の前に 1 回目の run の選んだ base の記録が有った）は期待との差に数えない。`ContentBaseSelection.Read` は正規化した cache root が一致する entry だけを返し、残った entry の cache root は 1 回目の run の物だった。`PlayEntryCandidates.Select` は `<cacheRoot>/installed` が無ければ記録を読む前に候補なしで返す。判定 C の判断担当は、`e2-selection-before.json` の entry の `cacheRoot` が今回の cache root と違う事を確かめれば同じ読みで足りる。

### 発見 C（2 回目、修正差分 `f970eb17..21d2f12e`）

- 担当: 1 回目と別の Anthropic Claude Opus の CLI の session（独立性制約あり、同じ系列の別 session）。修正差分だけを読み、Unity は実行していない。全文の記録は PR #249 のコメント（発見 C 2 回目）にある。
- **F-1 は閉じた。** `DefinitionOutsideUnitFolders_IsStillUnownedHostAsset` の後半（host の root の外 `Assets/Other/U1Definition.asset` の U1 の定義）は、正しい実装で issue 0 件・`AssetOwners` に GUID が無い・planner が通る。凍結文の M-22（`!owners.TryGetValue(…) || 一致`）では :240 が赤になる（:242 と前半は緑のまま）。
- N-1（:279-280 のコメント、§6 の M-20 の欄）と N-2（§6 の対応表の行番号）は直った事を今の file と全件照合して確かめた。
- 新しい阻害: なし。非阻害: N-9（M-22 を「host の root の下の持ち主の無い定義だけ common にする」形で書くとどの assert でも殺せないが、その形では `UnownedHostAsset` が必ず出て release が止まり製品の挙動は正しい実装と同じ。判定 C の (b) は凍結文の自然な形で当てる。対応不要）、N-10（1 回目の F-1 の記録の行番号: 持ち主の無い host の asset の検査は :227 ではなく :229）。
- 発見 C は収束した（未解決の阻害なし）。B と発見 C の巡は 2 巡を使った。次は判定 C。

### 判定 C（implementation head `21d2f12e`）

- **結論: GO。** 5 つの軸（L・R・S の offline、P の実機、M の測定）と構造の軸・AC-X1 が全て「成り立つ」。戻り先なし、取り直しなし。
- 担当: 実行担当と判断担当は別の Anthropic Claude Opus の CLI の session（B・動作確認・発見 C とも別の session）。同じ系列なので「独立性制約あり（同じ系列の別 session）」で、共通の盲点がありうる。判断担当は実行担当の最終メッセージと発見 C の会話を受け取らず、Unity を実行していない。独立レビューと証拠の監査は省略（risk: normal）。
- 実行（実行担当、Unity は直列、終了の stall なし・強制終了なし）:
  - (a) 全 EditMode 回帰（main checkout、HEAD は発見 C 2 回目の記録 commit `5869e67f`。implementation head との差は HANDOFF だけ）: root `Passed`、total 3562 / passed 3486 / failed 0 / inconclusive 25 / skipped 51。`step` は `failed`・exit 1（Unity の終了コード 2）で、理由は Inconclusive。25 件は全て `SampleGame.Tests.Rendering.Vfx` の「No graphics device」で、§0・§5 の既知の受容（`-nographics` の VFX の `Inconclusive`）に当たる。failed 0 なので flow.md の失敗の受容の手続きは要らない。§6 の対応表の名指しの test は TestCase を含め全て XML にあり Passed。
  - (b) M の patch（implementation head からの捨てる detached worktree。共用の基準 run 12/12 Passed、compile error 0）: M-1（:190、`SampleGameUnitLayoutTests.cs` :80 の 2 件）、M-21（:215）、M-22（:240）、M-23（:258）、M-13（名指しの test の `LogAssert.Expect` :276）、M-14（同 :314）で、6 件とも名指しの test が XML で `Failed`。判断担当は M-13・M-14 を、§2.7 の「名指しの test が `Failed` で、その test の assert の行に失敗がある」を満たすので赤と読んだ（型の assert :284・:319 の結果は XML からは見えない）。
  - (c) 実機の case E1〜E4（driver、基盤の検証用の checkout を implementation head に切り替え）: 3 case とも基盤の失敗なし、batch と Editor は自然に終了。
- 判断（照合 script で 43 項目、失敗 0）:
  - AC-P1: 終了コード 0・`Released`、head（版 2、form `units`）の `manifestSha256`・結果 file の `indexSha256`・`revision.json` の bytes の SHA-256 が一致、単位は `{common, OutGameScene, InGameScene, Season_Spring}`、`units.json` の親子・bootstrap・AC-L3 の root の割り当てが一致。
  - AC-P2: 空の cache・pin なしから `PlayEntry` / `Started` / `Acquired`、`bootstrapUnits` は `[common, OutGameScene]`、起動の行（units・UICommon・SceneResourceMap）が各 1 行、`Built` / `Units`、Title の候補は `registered-content-units` / OutGameScene の単位、installed は common と OutGameScene だけ、記録器の Error・Exception・Assert は 0。前の run が残した選んだ base の記録 2 件は cache root が今回と違い、§7 の決定記録の読みで足りる。
  - AC-P3: 開始の操作の受付の後、InGameSession と `Spring_Cell_0_4` が Stable、installed は 4 単位とも真、3 つの候補の revision・digest が期待どおり、記録器 0 件。E4 は停止を確認し Error 系 0。
  - AC-M1（大小は合否にしない）: (a) 祖先の root の asset を子の閉包に持つ形 111 件（全て Season_Spring の root が InGameScene の `DemoCellLit.mat` を参照）、(b) 単位の間で同じ path で bytes の違う file は `BuildManifestHash.txt` の 1 件、(c) 単位ごとの build の所要と bytes（bootstrap の組は全体の 0.2803）、(d) common に入った定義の asset 446 件、`duplications` 1 件。
- 記録だけ（判定を変えない）: E3 の Editor.log の区間は 0 bytes（game が log を出していない。AC-P3 は Editor.log を使わない）。Editor.log の `ObjectDisposedException` は E4 の区間の後の Editor の終了の時の物で区間の外。
- 証拠: 実行担当の bundle と判断担当の照合 script（本体と出力）は task `content-unit-samplegame` で `evidence stage` 済み（locality `local`）。判断担当が別 session で fetch し、222 件の hash を照合した。取得案内は owner の手元の取得案内の置き場（git 管理外）にある 2 つ（判定 C の bundle 1、判断担当の照合 1）。

### 外部実装レビュー（`dfca11a9`、implementation head `21d2f12e`）と進行役の採否

- 外部レビュー（PR #249 のコメント、owner が依頼。静的に差分と関連 code・記録を読んだ物）は本筋の GO を支持し、P1 を 1 件出した。
- **P1（採る。阻害として B へ戻す、3 巡目）:** install の段の失敗の後始末の close も失敗した時（`ContentUnitStartup.Install` の 1 つ目の catch）、session の持ち主が居なくなる。進行役が code で確かめた事実: `InstallContentDirectory` が投げたので `AssetManagement` は session を持たず、`onInstalled` の前なので initializer も持たない（`AbstractApplicationInitializer` の起動の失敗の後始末は `_contentDirectorySession != null` が条件）。`ContentDirectorySession.CloseNow` は解除の失敗を `_closeFailure` に残すだけで、`CloseNowForPlayStop` や登録の途中の失敗のように `DeferRollback` へ預けないので、残った登録を誰も再試行しない。AC-S1 (a) の test が `ContentRevisionGate._registration` を reflection で外し GC に頼るのはこの穴のため。この形は base から在る（以前は close の失敗が元の例外を置き換えていた）が、このスライスが足した remarks の「残った登録の片付けと再試行は呼び手の Play の停止が受け持つ」は (a) では事実と違う。供給の段（2 つ目の catch）は、close の失敗で `AssetManagement` が directory を持ち続け、Play 停止の `CloseNowForPlayStop` が `DeferRollback` へ預けるので穴は無い。
- 採否の根拠: 直し方（(a) の close が失敗した時に既存の保留の巻き戻しの経路へ預ける）は凍結条件の観測（I3、AC-S1 (a) の 3 点）と単独の失敗の結果を変えず、§4 の Phase A へ差し戻す条件に当たらない。B 適応で直す。test は private の gate の改変と GC に頼らず、再試行で解除が通り次の登録が通る事を確かめる形にする。
- 非阻害（harvest の時に確かめる）: 実測の値（起動の組 28.03%、common の定義 446、複製 1、同名・異 bytes の file 1 件）は shader の描画を示さないので S4-4b-9 の問いを保ち、S4-4b-6 の入力にする。evidence は local の固定で未昇格なので Phase D の引渡しの確認を行う。

### 発見 C（3 回目、修正差分 `21d2f12e..95c5578e`）

- 担当: 別の Anthropic Claude Opus の CLI の session（独立性制約あり、同じ系列の別 session）。修正差分だけを読み、Unity は実行していない。全文の記録は PR #249 のコメント（発見 C 3 回目）にある。
- **外部実装レビューの P1 は閉じた。** `Install` の 1 つ目の catch は close が投げた時に Error の 1 行の後で `session.CompletePlayStop()` を呼び、元の例外を投げ直す。`CloseNowForPlayStop` が未解除の層から解除を続け、失敗なら `DeferRollback` へ預けて予約を gate に残し、次の登録の前の `RetryPendingRollback` が解除し直す。この経路は投げない（供給・eviction は null、`TryUnregisterAll` は例外を戻り値で返す）ので I3 と AC-S1 (a) の 3 点は保たれ、close が成功する単独の失敗の結果も変わらない。remarks は事実と合う。test は reflection と GC を消し、保留が在る・予約が残る・次の登録の後に保留が消える・解除の log・次の close の後に予約が残らない、の 5 つの assert を足した（修正の前の製品は :291 で落ちる。code を読んだ結論で、patch の run はしていない）。§6 の対応表の行番号は今の file と一致する。
- 新しい阻害: なし。非阻害: N-11（後続の入力。目的 build の起動の経路 `AbstractApplicationInitializer.cs` :874-888 に同じ形の穴が base から在る。本スライスはこの file を変えていない）、N-12（起動の失敗の経路から Play 停止の名前の口を呼ぶ。harvest で 04 章 §4.7 を書く時は「install の段の失敗で close も失敗したら保留の巻き戻しへ預ける」と書き、Play 停止の口である事を文書の契約にしない）、N-13（取り直しの範囲の情報: 変わった製品の経路は 1 つ目の catch の close の失敗の時だけで E1〜E4 と L・R の code は通らない。名指しの test が変わったのは M-13 だけ。§7 の判定 C の記録の :276・:314 は `21d2f12e` の行番号）。
- 発見 C は収束した。B と発見 C の巡は 3 巡を使った（上限 4 巡）。次は判定 C の取り直し（範囲は判断担当が決めて記録する）。

### 判定 C の取り直し（最終 implementation head `95c5578e`）

- **結論: GO。** 全ての軸（L・R・S・P・M、構造、AC-X1）が最終 head で「成り立つ」。戻り先なし、追加の取り直しなし。
- 担当: 実行担当と判断担当は、前の判定 C の担当とも別の Anthropic Claude Opus の CLI の session（独立性制約あり、同じ系列の別 session、共通の盲点がありうる）。判断担当は実行担当の最終メッセージと発見 C の会話を受け取らず、Unity を実行していない。
- 取り直した物（実行担当、最終 head、Unity は直列で 5 本、全て自然終了）: (1) startup・registration の 7 class（main checkout、HEAD `79fdec3c`）138 件 Passed・failed 0。test 名の集合は前の全回帰の同じ 7 class の 138 件と一致し、test から `ContentUnitStartup.Install` を呼ぶ 3 class と保留の巻き戻しを assert する class を含む。(2) 捨てる worktree で AC-S1 の名指しの 2 本: 基準 2 件 Passed。M-13 の patch で (a) が Failed（`LogAssert.Expect` の Error の行 :276）、M-14 の patch で (b) が Failed（同 :315）。追加の観測として修正の前の catch（`21d2f12e` の形）を当てると (a) が新しい assert の :291（保留が在る）で落ち、足した assert が外部実装レビューの P1 の形を殺す事を実行で確かめた。(3) AC-X1 は最終 head で違反なし（AC-S1 の test の file の reflection も 0 件）。
- 再利用した物と根拠（判断担当が決めた。flow.md の取り直し）: 修正差分 `21d2f12e..95c5578e` が変える製品の経路は `Install` の 1 つ目の catch で close も投げた時だけで、test でそこに入るのは名指しの test 1 本だけ（他の呼び手は毎回新しい `AssetManagement` を作り、Play が条件の case と initializer の経路は EditMode で通らない）。test の変更が触れる process に 1 つの状態は、通った時の終わりの状態を test 自身が assert し（:297、:300）、前の形が強制的に作っていた状態と同じなので後続の class が見る状態は変わらない。共有 fixture は変わっていない。よって全 EditMode 回帰の 7 class 以外の結果、L・R の offline の test と M-1・M-21・M-22・M-23 の patch の run（名指しの test と patch の対象の file は差分に無い）、実機の case E1〜E4 と AC-M1 の集計（E1 の code が `ContentUnitStartup` から使うのは定数 1 つ、E2 は install が成功していて catch に入らない）は前の判定 C（`21d2f12e`）の証拠を使う。
- 既知の失敗の受容: 受容の手続きが要る失敗はない（前の全回帰の Inconclusive 25 件は既知の受容、failed 0）。
- 行番号: 前の判定 C の記録の :276・:314 は `21d2f12e` の行番号で、最終 head では M-13 の型の assert が :284、Error の行の `LogAssert.Expect` は (a) :276・(b) :315。
- 証拠: 取り直しの bundle 2 と判断担当の照合 2 は task `content-unit-samplegame` で `evidence stage` 済み（locality `local`）。判断担当は bundle 1・bundle 2・照合 1 を別 session で fetch して hash を全件照合した。照合 2 の別 session での取得の確認は未実施（Phase D の引渡しの確認で行う）。取得案内は owner の手元の取得案内の置き場（git 管理外）にある。

### 外部実装レビュー 2 回目（`d54e1d88`、implementation head `95c5578e`）と進行役の採否

- 外部レビュー（PR #249 のコメント「更新版 外部実装レビュー」）は、1 つ目の catch の P1 が閉じた事、関連 7 class の取り直しと E1〜E4 の証拠の再利用を支持し、P1 の残りを 1 件出した。
- **P1 の残り（採る。阻害として B へ戻す、4 巡目）:** 供給の段の二重失敗（`ContentUnitStartup.Install` の 2 つ目の catch で `CloseContentDirectoryAsync` も投げる）でも、initializer の終了まで辿ると持ち主が居なくなる。進行役が code で確かめた事実: close が投げると `AssetManagement` は `_contentDirectory` を持ち続けるが、`onInstalled` の前なので initializer の `_contentDirectorySession` は null。起動の失敗の close（`AbstractApplicationInitializer` の `_contentDirectorySession != null` の条件）は通らず、`ReleaseAll()` の中でも `CompleteContentDirectoryPlayStop()` は `_contentDirectorySession != null` の時だけ呼ばれ（:1153-1155。この method の呼び手はここだけ）、その後 `_assetManagement = null` で手放す。`AssetManagement.ReleaseAll()` は directory の Play 停止を呼ばない。よって発見 C 3 回目と §7 の前の記録の「供給の段は Play 停止が `DeferRollback` へ預けるので穴は無い」は誤りで、ここで訂正する。今の `SupplyFailure_WithCloseFailure_…` の finally は失敗の注入を外して手で close するので、製品の回収を示していない。
- 採否の根拠: 1 つ目の catch と同じく、2 つ目の catch の close が失敗した時に既存の口（`AssetManagement.CompleteContentDirectoryPlayStop()` 等）で保留の巻き戻しへ預ける直し方は、凍結条件の観測（I3、AC-S1 (b)）と単独の失敗の結果を変えず、§4 の Phase A へ差し戻す条件に当たらない。B 適応で直す。test は手で close して製品の欠落を補わず、保留・予約が残る・次の登録の前の回収を 1 つ目の catch と同じ形で観測する。B と発見 C の巡は 4 巡目で上限に当たるので、この修正で収束しなければ残る指摘と根拠を書いて owner に返す。
- 非阻害: N-11（単位でない目的 build の経路の同じ穴）は本スライスで直さず、Phase D の harvest で program の後続の入力に残す。N-12 の名前に依らない契約の記述を支持。

### 発見 C（4 回目、修正差分 `95c5578e..888e920d`）

- 担当: 別の Anthropic Claude Opus の CLI の session（独立性制約あり、同じ系列の別 session）。修正差分を読み、initializer の起動の失敗の経路を `ReleaseAll` の終わりまで辿った。Unity は実行していない。全文の記録は PR #249 のコメント（発見 C 4 回目）にある。
- **外部実装レビュー 2 回目の P1 の残りは閉じた。** 2 つ目の catch は close が投げた時に Error の 1 行の後で `assetManagement.CompleteContentDirectoryPlayStop()` を呼び、元の例外を投げ直す。session の `CompletePlayStop` が未解除の層から解除をやり直し、失敗なら予約を gate に残して `DeferRollback` へ預け、`AssetManagement` は directory を外す。initializer の後始末（`_contentDirectorySession` は null のまま、`ReleaseAll` の directory の枝にも入らない）で取り残される登録は無く、二重の close の経路も無い。この経路は投げない（`_supply` は null、eviction は該当なし、`TryUnregisterAll` は戻り値で返す）ので I3 と AC-S1 (b) の 3 点（:321、:320、:316）と単独の失敗の結果は保たれる。test は手の close で欠落を補わず、修正の前の製品は :325 で落ち、誤った直し方は :325〜:335 のどれかで落ちる（code を読んだ結論。§6 に B の 1 行を消した run で :325 だけが落ちた観測がある）。§6 の対応表の行番号は今の file と一致する。
- 新しい阻害: なし。非阻害: N-14（2 つ目の catch のコメントと §6 の 4 巡目の「供給は close の BeginStop で止まっていて」は実態と違い、この catch では供給は付いていない。結論は変わらない。harvest か次にこの file に触れる時に直す候補）、N-15（名指しの test は `createSupply` が投げる形だけで `AttachUnitSupply` が投げる形は無いが、同じ catch で `_supply` は null なので穴ではない）、N-11（既記録）、N-16（取り直しの範囲の情報: 変わった製品の経路は 2 つ目の catch で close も投げた時だけ。名指しの test で変わったのは AC-S1 (b) だけで、M-14 の `LogAssert.Expect` は :316）。
- 発見 C は収束した。B と発見 C の巡は上限の 4 巡を使った。次は判定 C の取り直し（範囲は判断担当が決めて記録する）。

### 判定 C の取り直し 2 回目（最終 implementation head `888e920d`）

- **結論: GO。** 全ての軸（L・R・S・P・M、構造、AC-X1）が最終 head で「成り立つ」。戻り先なし、追加の取り直しなし。
- 担当: 実行担当と判断担当は、これまでの担当とも別の Anthropic Claude Opus の CLI の session（独立性制約あり、同じ系列の別 session、共通の盲点がありうる）。判断担当は実行担当の最終メッセージと発見 C の会話を受け取らず、Unity を実行していない。
- 取り直した物（実行担当、最終 head、Unity は直列で 5 本、全て自然終了）: (1) startup・registration の 7 class（main checkout、HEAD `13f569b5`）138 件 Passed・failed 0、test 名の集合は前の全回帰の同じ 7 class の 138 件と一致。(2) 捨てる worktree で AC-S1 の名指しの 2 本: 基準 2 件 Passed、M-13 の patch で (a) が Failed（`LogAssert.Expect` :276）、M-14 の patch で (b) が Failed（同 :316）。追加の観測として修正の前の 2 つ目の catch（`95c5578e` の形）を当てると (b) が新しい assert の :325（AssetManagement が session を握り続ける）で落ち、足した assert が外部実装レビュー 2 回目の P1 の残りを殺す事を実行で確かめた。(3) AC-X1 は最終 head で違反なし。
- 再利用した物と根拠（判断担当が決めた）: 最終 head から見た修正差分 `21d2f12e..888e920d` の `unity/`・`tools/` は `ContentUnitStartup.cs` と `ContentUnitStartupInstallTests.cs` の 2 つだけで、変わった製品の行は 2 つの catch で close も投げた時だけ実行される。test から `ContentUnitStartup.Install` を呼ぶ class は 7 class に全て入る（他の 2 つは `Explicit` で全回帰では流れない）。変えた test は通った時の終わりの状態を自分で assert し（:325、:332、:335）、前の形が作っていた終わりの状態と同じなので、7 class の外で process に 1 つの登録の状態を見る test が見る状態は変わらない。共有の fixture は変わらない。よって全 EditMode 回帰の 7 class 以外の結果、L・R の名指しの test と M-1・M-21・M-22・M-23 の patch の run、E1〜E4 と AC-M1（E1 の batch と probe は `ContentUnitStartup` を参照せず、E2 は install と供給に成功していて catch に入らない）は、前の判定 C（`21d2f12e`）の証拠を使う。
- 既知の失敗の受容: 受容の手続きが要る失敗はない（前の全回帰の Inconclusive 25 件は既知の受容、failed 0）。
- 行番号（最終 head）: (a) の `LogAssert.Expect` :276、M-13 の型の assert :284、(b) の `LogAssert.Expect` :316、`Is.SameAs` :321、4 巡目で足した assert :325〜:335。前の判定 C の記録の :276・:314 は `21d2f12e` の行番号。
- 証拠: 取り直しの bundle 3 と判断担当の照合 3 は task `content-unit-samplegame` で `evidence stage` 済み（locality `local`）。判断担当は bundle 1・2・3 と照合 1・2 を別 session で fetch して hash を照合し、照合 2 の別 session での取得もここで確かめた。照合 3 の別 session での取得は未確認（Phase D の引渡しの確認で行う）。取得案内は owner の手元の取得案内の置き場（git 管理外）にある。

## 8. Phase C'

- 状態（工程ごと）: 独立レビュー 省略（risk: normal）、証拠の監査 省略（risk: normal）。

## 9. Phase D

### 外部実装レビューの経過（PR #249 のコメント）

- 1 回目（`dfca11a9`、implementation head `21d2f12e`）: 本筋の GO を支持し、P1 を 1 件（install の段の二重失敗で登録の持ち主が居なくなる）。採って B の 3 巡目で直した（§7）。
- 2 回目（`d54e1d88`、implementation head `95c5578e`）: 1 つ目の catch の P1 が閉じた事と証拠の再利用を支持し、P1 の残りを 1 件（供給の段の二重失敗）。採って B の 4 巡目で直した（§7）。
- 最終版（`dfb0aa5c`、implementation head `888e920d`）: P1 の残りは解消、新しい阻害なし、Phase D・マージを推奨。N-11 を D の harvest で program の後続の入力に残す事、N-14・N-15 を非阻害とする判断を支持した。外部のレビューは静的に code と記録を読んだ物で、Unity の再実行と bundle の直接の監査はしておらず、証拠の監査の代わりではない（レビュー自身がそう書いた）。
- 1 回目の非阻害（実測の値は shader の描画を示さないので S4-4b-9 の問いを保ち、S4-4b-6 の入力にする）は program の「S4-4b-5 から移送した入力」に書いた。

### Evidence の保存・引渡し確認（2026-12-07）

- 判定 C の bundle 1・2・3 と判断担当の照合 1・2: 判断担当が別 session で取得案内の reference と期待 hash で fetch し、hash を照合した（§7）。照合 3: 進行役が別 session で fetch して `passed`、6 file を閲覧した。状態: **確認済み**（6 つとも locality local の固定、未昇格）。取得案内は owner の手元の取得案内の置き場（git 管理外）にある。
- 未保存分: 無い。発見 C・外部実装レビューの全文は PR #249 のコメント、判断担当の答えと取り直しの範囲は §7（git 履歴）、結論と後続は harvest 先と program に移した。B の T1 と動作確認の run（main checkout の ignore される `TestResults/`）は判定の入力にしていないので保存しない。
- 昇格しない理由: 読み手は同じ PC・同じ Windows ユーザーの session と owner で、Cloud・別 host の読み手も owner の昇格の指示も無い。保持は Storage の条件（task の終了 + 30 日）。
- Evidence の日次清掃 job: `evidence schedule status` が `passed`（進行役が確かめた）。

### harvest（2026-12-07）

- 18 章: §4「単位に分けた build」の「SampleGame の宣言は単位を持たない」を SampleGame の単位の宣言と出す batch の現況に直し、adapter の規則 (vi)（定義の asset の配布の持ち主）を足し、重なっていた「出す入口」の 2 行を 1 行にし、「確かめた範囲」に実データを足した。「単位に分けた revision を出す入口」の「確かめた範囲」に Unity の実 build を足した。「SampleGame の宣言と Editor build」に `SampleGameUnitReleaseBatch` を足した（同じ workspace を直列にする根拠を含む。D-3）。
- 27 章 §3.4: 定義の asset は軸 B の node の folder に置いたまま、配布では common に入る事（規則 (vi)）と、SampleGame の境界の 3 段。
- 13 章「単位に分けた revision の供給元」: 直接の読みの host の規約 (a)(b) を SampleGame の境界と置き場で満たした事実。
- 04 章 §4.7: 起動の後始末の close の失敗の文を、元の例外を保ち close の失敗を Error の 1 行に残し、残った登録を保留の巻き戻しへ預ける形に直した（N-12 のとおり、Play 停止の口の名前を契約にしない）。
- `CONTENT_DIRECTORY_BUILD_FACTS.md`: 節「SampleGame を単位に分けて出し、Play ボタンで遊ぶ（Editor、6000.6.9f1）」、冒頭の範囲の 1 文、「測り直し」の段落、「確かめていないこと」の実データの重複の量。
- program: §8 の S4-4b-5 の行を完了に、S4-4b-8・S4-4b-9・S4-4b-6 の行の開始の条件と入力、§5.3 の結論、§9.1 の利用者表の S4-4b-5 の行、S4-4b-5 の受領の項（「S4-4b-2 から移送した入力」「S4-4b-3 から移送した入力」「S4-4b-7 から移送した入力」）を閉じ、「S4-4b-5 から移送した入力」と U11 の (ax)〜(ba)、(ao) への N-11 を足した。D-7 の (a)（祖先の root の asset を子の root が直接参照する形を build で拒むか）の判断は U11 の (ba)。`docs/README.md` に段落を足した。
- `ContentUnitStartup.cs`: 2 つ目の catch のコメントの「供給は close の BeginStop で止まっていて」を事実（この catch では供給はまだ session に付いていない）に直した（N-14。コメントだけで code は変えていない。[取り直し](../../.agents/skills/osm-workflow/references/flow.md#取り直しと既知の失敗の受容)の範囲は無い）。
- 対応不要で閉じた物: N-1・N-2・N-6・N-7・N-9・N-10・N-13・N-15・N-16（§7 で閉じたか、取り直しの範囲の情報）。

### マージの判断

- owner（2026-12-07、会話）:「外部レビューしてコメント来た blockerなし / phaseDやってマージして後始末して」。
