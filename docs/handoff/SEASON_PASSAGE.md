# 季節の通過を、公開の契約の上の Game の手順として書く（S-5-1）

遊んでいる途中に、谷の季節を入れ替えられるようにする。旧い季節を外し、次の季節を出し、出せなければ元の季節へ戻る。この 1 続きを「通過」と呼び、SampleGame の手順として書く。入口は Editor の debug の口だけで、トンネルの Scene は次のスライス（S-5-2）が作る。

[世界設計](SEASON_WORLD_DESIGN.md) の S-5 を 3 つに分けた 1 本目である。分けた理由と残りの 2 本は、世界設計の §6 に在る。

## 0. メタデータ

- type: `slice`
- status: A（A1 の初稿。A2・A3 は未実施）
- branch: `claude/season-passage`
- implementation base commit: `40c5cca914d7b882d4f692a6ba763ae1ed992fdd`（`develop`。着手の時に取り直す）
- implementation head commit: 未固定
- A3 凍結記録: 未凍結
- risk: `normal`。Framework の file は変えない。SampleGame の中に非同期の手順を 1 つ足し、既存の季節の controller には、源流を出さない入り方を足すだけである。公開 API・asmdef・`SceneState`・所有者と寿命の規則は変えない。再入の口は、受理の同期の区間 1 か所に閉じる（§2 の I3）。
- owner: root（依頼者）
- created: 2026-12-30
- expires: 2027-02-28 または Phase D
- harvest to: `unity/Assets/Docs/Architecture/21-scene-streaming.md`（「シーンツリー構成」の季節切替の段落に、通過の手順と結果）、`05-scene.md` §5.13（debug の口）、`docs/streaming/STREAMING_CURRENT_SPEC.md`（製品が出す季節）、[世界設計](SEASON_WORLD_DESIGN.md) の §6 の S-5-1 の行と §10 の W-3・W-6
- Phase A snapshot / Phase B result / evidence bundle / C' blind bundle: 未生成。tracked HANDOFF を使う。
- 引継ぎ票: 次は A2（独立レビュー 2 件: アーキテクチャゲートと目的レビュー）。その後に A3 で owner の凍結を受ける。起草の担当は cloud の session で、Unity・.NET・pwsh を実行できない。この文書の事実は、base の code と文書を読んで確かめた物である（§5 の「実装前の読解」）。[PR #383](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/383)（branch `codex/s5-d2-play-entry`）と [PR #386](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/386)（branch `claude/source-asset-selection`）の branch・worktree・task には触らない。

## 1. 目的と対象外

- 目的: SampleGame を遊んでいる途中に、谷の季節を別の季節へ入れ替えられるようにする。入れ替えは、旧い季節の物が全部終わってから次の季節を出す。次の季節を出せない時は、元の季節へ戻して、出せなかった事を見せる。別の季節で黙って代えない。
- 利用者: (a) SampleGame で季節ごとの Scene を作る制作担当者（Editor の Play の中で、作っている季節へ移って確かめる）。(b) OSM の利用者（枝の入れ替えを公開の契約の上にどう書くかの実例として読む）。
- 対象外:
  - トンネルの Scene・扉・内装・プレイヤーの移動（S-5-2）。
  - 遊べる Player の同梱 content を 4 季節にする事（S-5-3）。
  - Framework の変更。遷移の層（`ISceneTransitions`）を枝の入れ替えに使える形へ広げる事、照明の lease の引き継ぎ、content に Scene が在るかを先に聞く口は作らない（理由は §2 の「ここでは答えない問い」）。
  - 入れ替えの所要の合否。今の content は仮なので、所要の値を受け入れ条件にしない。
  - Player での確認（S-5-3）。
- 現況:
  - **入れ替えの手順は既に在る。** `SessionSeasonController.RequestSeasonAsync` は、発行元（距離・companion・major Event）を止め、旧い季節の個体を 1 回 `Remove` し、その戻りの後に次の季節を `AddChild` で出す（`SessionSeasonController.cs:170-275`、`:319-364`）。待ちは `Remove` と `AddChild` の await だけで、台帳も polling も無い。これは SS-3（PR #306）で移した code である。
  - **製品が出す季節は Spring だけである。** `RequestSeasonAsync` を呼ぶ製品の code は初回の `EnsureInitialWorldAsync` の 1 か所で、引数は `"Spring", 0, 4` に固定されている（`:144`）。`tools/` の driver に Summer・Autumn・Winter を指す物は無い。Summer・Autumn・Winter の Scene（各 54 Cell と Lighting）は、今の製品の経路では 1 度も載らない。test の季節の切替は、合成の木（`DistanceWorld`）で行っている。
  - **源流のセルが必須である。** `RequestSeasonAsync` は季節の Ready の後に、引数の座標のセルを `AddChild` して待つ。途中の入れ替えでは、プレイヤーは谷のどこにでも居るので、源流を決められない。
  - **戻る手順は無い。** 次の季節の Add が失敗すると、controller は受理された季節を外して例外を投げる（`:260-269`）。元の季節は外した後なので、季節の無い状態で終わる。
  - **Framework の遷移の層は、この用途に使えない。** `SceneTransitions` は行き先を名前だけの `Add` で出し（`SceneTransitions.cs` の段 AddTo）、履歴に積み、結果に依らず最後に `Hide` を呼び、進行の印は Director に 1 つである。[05 章 §5.14](../../unity/Assets/Docs/Architecture/05-scene.md) は、枝をまたいで生き残りうる発行元は親の個体を指す `AddChild` で書く、と定めている。季節の入れ替えは `InGameSession` の下の枝なので、この層ではなく `IScenes` の上に Game の手順として書く。
  - **content の側。** 単位に分けた revision では、季節は単位（`Season_<季節>`）である。単位の起動では、Title が InGame へ入る前に、その revision の全部の単位の登録を待つ（`TitleScene` と `ContentReadiness.EnsureAllAsync`）。だから InGame の中で起きる content の不在は、「その revision に季節が入っていない」（宣言 `spring-full` など）である。季節の node は payload を持たない論理 node で、必須の子の `{Season}_Lighting` が payload を持つ。revision に無い季節は、Lighting のロードの失敗が季節の失敗になる（[05 章 §5.7](../../unity/Assets/Docs/Architecture/05-scene.md) の `NecessaryAlways`）。
  - **照明の側。** `RenderEnvironment` の持ち主は 1 つで、2 件目の取得はその場で失敗する（[24 章 §9.1](../../unity/Assets/Docs/Architecture/24-rendering-system.md)）。季節の Lighting は `OnLoaded` で取り、`OnPreUnLoaded` で返す。外してから出す順なら 2 件が重ならない。旧い季節を返してから次の季節が取るまでの間、描画の設定は baseline に戻る。

### 利用例と入力

Editor の Play の中で、DebugStudio の CLI から送る。

```text
debugstudio-cli send --command debug.season --payload '{"season":"Summer"}'
debugstudio-cli send --command debug.season --payload '{"season":"next"}'
```

| UC | 人が決める入力と、要る理由 | 機械が決めるもの |
|---|---|---|
| 季節を名指して移る（制作担当者、Play の中） | 季節の名前（`Spring`・`Summer`・`Autumn`・`Winter`）。どの季節を見たいかは本人だけが知る | 旧い季節を外す時点、次の季節を出す時点、距離の候補の入れ替え、出せなかった時に戻る季節（出発した季節） |
| 次の季節へ移る（同上） | `next`。順に見て回る時に、今の季節を調べて名前を打つ手間を省く | 今の季節の次（Spring → Summer → Autumn → Winter → Spring） |

源流の座標、待つ時間、戻り先は入力にしない。戻り先を選ばせると、出せなかった季節の代わりに別の季節を出す道になる。

## 2. 意思決定と受け入れ境界

- このスライスが答える問い: **季節の通過（旧い季節を外し、次の季節を出し、出せなければ元の季節へ戻る）を、公開の契約の上の Game の手順として書いた時、Game が書く待ちは、季節の `Remove` と `AddChild` の await だけで足りるか。実際の 4 季節の Scene で、その手順は成り立つか。**
- 進める最低条件:
  - 不変条件
    - **I1 重ならない。** `IsAvailable` な `Season_*` の個体は、どの時点でも高々 1 つである。次の季節の `AddChild` は、旧い季節の `Remove` が戻った後にだけ出る。
      - 崩しうる経路: (1) 通過の入口の二重の受理（debug の連打。S-5-2 では扉）。(2) 初回の Ensure と通過の重なり。(3) 戻りの `AddChild` が、失敗した季節の終わりの前に出る事。(4) 旧い枝の発行元が遅れて出す Add。
      - 探索した境界: (1)(2) は受理の同期の区間で拒む（AC5・AC6）。(3) は、controller が失敗した季節の `Remove` を await してから投げる（`:263-266`）ので、戻りはその後になる。(4) は、発行元が親の個体を指すので Framework が拒む（既存の `DistanceSeasonIntegrationTests` の `OldBranchDistanceAdd_AfterSameSeasonReentry_IsRejected` ほか）。
      - 未確認: 実際の content で、失敗した季節の必須の子（Lighting）が残らない事（AC13 の run で見る）。
    - **I2 代えない。** 出せなかった季節の代わりに出してよいのは、出発した季節だけである。それも出せなければ、季節の無い状態で終わる。出発した季節でも要求した季節でもない季節を出さない。結果が `Arrived` なのは、要求した季節が Ready に達した時だけである。
      - 崩しうる経路: 戻り先を定数（Spring）で書く事。戻りの失敗を握りつぶして `Returned` と報告する事。初回の Ensure の再実行で埋める事。
      - 探索した境界: 戻り先は受理の時に固定した「出発した季節」だけを使う（AC2・AC3）。戻りの失敗は `Lost` と報告する（AC4）。
    - **I3 始まったら決着する。** 受理した通過は、`Arrived`・`Returned`・`Lost`・`RemoveFailed`・`Interrupted` のどれか 1 つで終わり、その後は次の通過を受理できる。呼び手が通過を取り消す口は無い（受理が引き返さない点である）。前提は [05 章 §5.14](../../unity/Assets/Docs/Architecture/05-scene.md) の有限性と同じで、Game の hook と I/O が有限の時間で戻る事である。
      - 崩しうる経路: 手順の途中の例外で進行の印が立ったまま残る事。Session の停止・Director の閉鎖の後に戻りを出そうとする事。旧い季節の解放の失敗。
      - 探索した境界: 進行の印は手順の終わりの 1 か所で下ろす。停止と閉鎖は `Interrupted`（AC8）。解放の失敗は `RemoveFailed` で、次の要求が controller の既存のやり直し（`:333-347`）を通る（AC9）。
      - 未確認: 戻らない hook を持つ季節。Framework も打ち切らないので、通過も終わらない。見限りの公開面（[Scene System の program](SCENE_SYSTEM_PROGRAM.md) §9）の範囲で、このスライスでは扱わない。
    - **I4 Game の待ちを増やさない。** 通過の手順の型が待つのは、季節の枝へ入る 1 つの口（中身は既存の `Remove` 1 回と `AddChild`）だけである。frame ごとの照合、時間の待ち、通知の購読で Scene の状態を待たない。通過の型は `IScenes`・`ISceneQuery`・`SceneDirector` を直接に参照しない。
      - 崩しうる経路: 「次の季節が載ったか」を `Find` や `IsAvailable` の polling で確かめる事。失敗の検出のために `Events` を購読する事。
      - 探索した境界: IL の参照の検査で見る（AC10）。
    - **I5 既存の入り方を変えない。** 初回の Ensure（Spring と源流 → WorldReady → Teleport → 距離の Tick）と、源流つきの `RequestSeasonAsync` の振る舞いは変わらない。
      - 崩しうる経路: 源流を省ける形にする変更が、源流つきの経路の順（源流の Ready の後に WorldReady）を変える事。
      - 探索した境界: 既存の test の言明を変えずに通す（AC11）。
    - **I6 Framework に季節の語を出さない**（世界設計の W-1）。`unity/Assets/OneStarMaker/` の差分は 0 である。
  - 成立条件
    - **S1 着く。** WorldReady の後に通過を要求すると、旧い季節の枝の全部が終わった後に次の季節が Ready になり、距離の候補が次の季節の子だけになり、結果は `Arrived` である。源流のセルは出さない（セルは、再開した距離の Tick が載せる）。
    - **S2 戻る。** 次の季節が Ready に達しない時、出発した季節が出し直され、結果は `Returned` で、要求した季節と元の例外を持つ。
    - **S3 実際の 4 季節で成り立つ。** Editor の Play で Spring → Summer → Autumn → Winter → Spring を 1 周できる。`spring-full` の content の Play では、Summer への通過が `Returned` になり、Spring で遊び続けられる（世界設計の W-6）。
    - **S4 見える。** 今の季節と、直前の通過の結果が、HUD とログで読める。debug の口の応答は、受理か、拒否とその理由である。
- 受け入れ条件（test の class は、指定の無い物は新しい `OneStarMaker.Tests.Streaming.SeasonPassageTests`。木は既存の `DistanceWorld`）:

  | # | 条件 | 検証する物 | test |
  |---|---|---|---|
  | AC1 | Spring の unload を止めたまま Summer への通過を要求する。止めている間、Summer の季節は作られない。放すと `Arrived` で終わる。Summer を出す直前の Spring の枝の残りは 0、季節の `Remove` は 1 回、距離の候補は Summer の子、源流の Add は 0 回 | S1・I1 | `Passage_ArrivesAfterOldBranchEnds` |
  | AC2 | Summer の季節の hook が Ready の前に投げる。結果は `Returned`（出発 Spring、要求 Summer、元の例外つき）。`Season_Summer` は残らず、`Season_Spring` の 2 つ目の世代が `IsAvailable` で、距離の候補は Spring の子。必須の子（`Summer_Lighting`）の `OnLoaded` が投げる場合も同じ | S2・I2 | `Passage_ReturnsToDepartedSeason_WhenNextSeasonFailsBeforeReady`、`Passage_ReturnsToDepartedSeason_WhenRequiredChildFails` |
  | AC3 | Summer に居る状態から、Ready の前に失敗する `Season_Autumn`（合成の木に足す）へ通過を要求する。戻るのは Summer で、Spring は作られない | I2 | `Passage_ReturnsToTheSeasonItLeft_NotToADefault` |
  | AC4 | 次の季節も、出し直した出発の季節も Ready に達しない。結果は `Lost` で、`Season_*` の個体は 1 つも残らず、距離の Tick は止まっている。その後の通過の要求は受理され、成功すれば `Arrived` になる | I2・I3 | `Passage_EndsWithNoSeason_WhenReturnAlsoFails` |
  | AC5 | 通過の途中の 2 つ目の要求（同じ季節でも別の季節でも）は、同期に `Rejected(Busy)` で、1 つ目の結果を変えない | I1・I3 | `Passage_WhileRunning_RejectsSecondRequest` |
  | AC6 | WorldReady の前（初回の Ensure の途中）の要求は `Rejected(NotReady)` で、初回の Ensure は正常に終わる | I1・I5 | `Passage_BeforeWorldReady_IsRejected` |
  | AC7 | 今の季節への要求は `Rejected(SameSeason)` で、`Remove` は呼ばれない。登録の無い名前は `Rejected(UnknownSeason)` | S4 | `Passage_ToActiveSeason_IsRejectedWithoutRemove`、`Passage_ToUnknownSeason_IsRejected` |
  | AC8 | Spring の unload を止めている間に Session を停止する。結果は `Interrupted` で、放した後も Summer と Spring の新しい世代は作られない。Director の閉鎖でも同じ | I3 | `Passage_SessionStopDuringRemove_EndsInterrupted`、`Passage_DirectorClosedDuringRemove_EndsInterrupted` |
  | AC9 | Spring の解放が失敗し続ける。結果は `RemoveFailed` で、Summer は作られない。失敗を解いた後の次の要求は `Arrived` になる | I3 | `Passage_OldSeasonReleaseFails_EndsRemoveFailed_AndNextRequestRetries` |
  | AC10 | 通過の型（手順と、その async の状態機械）が参照する member を IL で読む。`IScenes`・`ISceneQuery`・`SceneDirector`・`SceneEvent` の member と、`UniTask` の `WaitUntil`・`WaitWhile`・`Delay`・`DelayFrame`・`Yield`・`NextFrame` を参照しない。検査器が違反を拾う事も、違反する型 1 つで確かめる | I4 | `SeasonPassageBoundaryTests.Passage_WaitsOnlyOnTheSeasonBranch`、`Scanner_FlagsPolling` |
  | AC11 | 既存の `SessionSeasonControllerTests`・`DistanceSeasonIntegrationTests`・`DistanceBranchClosureTests`・`SeasonMajorEventPlayTests`・`PlayerWorldReadySequenceTests` が、既存の行を変えずに通る（test の file の差分は追加だけ） | I5 | 既存の 5 class |
  | AC12 | debug の口: Editor でなければ登録しない。payload の誤り・Session が無い時・通過が拒否した時は `rejected: <理由>` で、何も変えない。受理は `accepted: <出発> -> <要求>`。順の関数は Spring → Summer → Autumn → Winter → Spring。HUD の行の文は、通過の写しから純関数で作る（通過中は行き先、`Returned`・`Lost`・`RemoveFailed` の後は結果と要求した季節） | S4 | `SeasonPassageDebugCommandTests`（class）、`SeasonCycleTests`（class）、`SeasonPassageViewTests`（class） |
  | AC13 | 実機（Editor の Play、§5 の検証経路）。経路 Source で `next` を 4 回送り、4 回とも `Arrived` のログが出て、各回の後の `osm.scenes` に `Season_*` の行が 1 つだけ在り、その `state` が `Stable` で `closing` が偽である。単位に分けた `spring-full` の Play で `Summer` を送り、`Returned` のログが出て、`osm.scenes` に `Season_Spring` の行（`instanceSeq` は通過の前より大きい）が在り、`Season_Summer` と `Summer_Lighting` の行が無い。どちらの run にも、通過の区間に Error・Exception のログは、`Returned` の元の例外の 1 件のほかに無い | S3・I1 | 実機の証拠 |

  - **AC1 の合格例と不合格例。** 合格: Spring の unload の gate を放す前に `CreatedCount(Season_Summer)` が 0。不合格: gate を放す前に Summer の `PreLoading` が始まっている（Summer が Ready でなくても不合格）。
  - **AC2 の「残らず」。** `Find("Season_Summer")` が null で、`Find("Summer_Lighting")` も null である事。閉じている途中の個体が残る時点で `Returned` を報告するのは不合格である。
- ここでは答えない問いと所有する後続:
  - トンネルという場所が入れ替えを隠せるか、扉と滞在、照明が baseline に戻る間の見え方: **S-5-2**（世界設計 §6）。
  - 遊べる Player で 4 季節を持つ事: **S-5-3**（同）。
  - 遷移の層を、親の個体の下の枝の入れ替えに使える形にするか: [Scene System の program](SCENE_SYSTEM_PROGRAM.md) §7 の入力。S-5-1 と S-5-2 が済むと、公開の契約の上に書いた手順が製品に 2 つ（`SceneTransitions` と通過）並ぶ。枝を指す遷移を Framework に入れるかは、その 2 つを比べて決める。今は入れない。使い手が 1 つの時に一般の形を決めると、もう一方の要求（戻る段、表示を結果に依って閉じる事）を落とす。
  - 照明の lease を baseline を挟まずに引き継ぐ口: [24 章](../../unity/Assets/Docs/Architecture/24-rendering-system.md) の後続。S-5-2 の目視が「baseline に戻る間が見えて困る」と判定した時の入力である。
  - content に Scene が在るかを、ロードせずに Game が聞く口: 作らない。ロードの失敗から戻る道は、content の不在の他の失敗（hook の例外など）にも要る。道を 1 つにする。
  - 戻らない hook の見限り、K4（一様な入れ子の撤去の順、遅らせた解放、予算で持つ形）: [Scene System の program](SCENE_SYSTEM_PROGRAM.md) §9。このスライスの読解では、通過はどちらの使い手にもならない（content の取得は応答 30 秒・無通信 30 秒で失敗に決着する。`ContentArtifactSource.cs:56-57`。解放を遅らせる必要も無い）。
- スライス分割の判断: S-5 を S-5-1（手順と実際の content）、S-5-2（トンネルという場所）、S-5-3（Player の同梱）に分けた。独立に失敗しうる未知が 3 つ在るからである: 寿命と content の上の手順、Editor で作る Scene と見え方、Player の build。S-5-1 は Scene を作らず、Editor の authoring が要らない。このスライスの中は分けない。debug の口は手順を実際の content で動かす唯一の入口で、切り離すと S3 を確かめられない。
- 判定定義: GO は、AC1〜AC13 が全部成立し、誤った実装の patch（§5）が全部、名指しの test を赤にする事。NO-GO はそれ以外。
- 停止規則: 進める最低条件を満たし、現在の問いに致命的な反証がなければ GO で終了する。最低条件未達のまま終了しない。
- A3 後の例外承認: なし
- 決定記録: なし
- 本文へ転記した実装制約:
  - Unity の側の `.cs` は先頭に `#nullable enable`、`record` を使わない、破棄されうる `UnityEngine.Object` に `?.`・`??`・`is null` を使わない、test に `Task.Delay`・`Thread.Sleep` を使わない（[AGENTS.md](../../AGENTS.md)）。
  - Scene・asset の YAML を手で編集しない。このスライスは Scene も asset も作らない（HUD の `.uxml` は UI Toolkit の text で、Scene の YAML ではない）。
  - debug の口は書き込みのコマンドなので Editor だけに出す。handler は Session を登録の時に捕まえず、実行の時に引く（[debug command の構想](DEBUG_COMMAND_VISION.md) の原則 4）。
- 未決事項: なし。担当が決めた事と理由:
  1. **戻りも失敗したら、季節の無い状態で終わる。** 別の季節や初回の Ensure で埋めない。世界設計 §5 の「暗黙フォールバック禁止」を、戻りの失敗にも当てる。
  2. **通過に取消の口を置かない。** 今の controller の「どこでも取り消せて、次の要求が片付け直す」形は、初回の Ensure のために在る。通過は受理を引き返さない点にするので、取り消した後の片付け直しの状態を足さない。
  3. **例外の型で分岐しない。** 戻るかどうかは「要求した季節が Ready に達したか」と「Session が停止・Director が閉鎖したか」だけで決める。content の不在を表す例外の型に手順を結ばない。
  4. **要求の口を `IInGameSessionServices` に足さない。** major Event の要求と同じく `InGameSession` の internal の口にする（[05 章 §5.13](../../unity/Assets/Docs/Architecture/05-scene.md) の「入口と開始」と同じ形）。debug の口は SampleGame.InGame に置き、登録の関数だけを public にする。`IInGameSessionServices` は Player と HUD の起動のための面で、member を足すと、実装している test の fake 2 つ（`PlayerWorldReadySequenceTests`・`ReferenceFlightWiringTests`）も変わる。

## 3. 責務マップ

| file | 責務と変更理由 | 所有・寿命 | 依存と公開面 | test の境界 | 行数 |
|---|---|---|---|---|---|
| `SampleGame/InGame/InGameSession/Streaming/Runtime/Season/SeasonPassage.cs`（新規） | 通過の手順: 受理（同期）、出発の季節の固定、次の季節へ入る、戻る、結果の確定。進行の印と直前の結果を持つ。変わる理由は、通過の順と結果の種類 | `InGameSession` が作り、Session と同じ寿命 | `ISeasonBranch`（同じ file の internal の port）だけ。`IScenes` を参照しない。internal | 合成の木の実 Director（`SeasonPassageTests`）と IL の検査 | 約 170 |
| 同 `SeasonCycle.cs`（新規） | 季節の順（次の季節）と、名前の検査。純関数 | static | なし。internal | `SeasonCycleTests` | 約 40 |
| 同 `SessionSeasonController.cs` | `ISeasonBranch` を実装する（今の季節の名前、通過を受けられるか、源流を出さずに季節へ入る）。`RequestSeasonAsync` の源流を省ける形にする。変わる理由は今までと同じ（枝の直列化と発行元） | 変えない | 変えない（`IScenes`）。internal | 既存の 3 class と `SeasonPassageTests` | 467 → 約 490。500 行の警報の手前。超えるなら、源流つきの入り方の検査（`ThrowIfStopped` の 2 か所）を local 関数へ寄せて戻す。型は分けない（枝の印の書き手を 2 つにしない） |
| `SampleGame/InGame/InGameSession/SeasonPassageDebugCommand.cs`（新規。Session の internal の口を呼ぶので、Session の隣に置く。既存の `debug.set-active` は Session を知らないので `DependOnAll` に在る） | `debug.season` の payload の解析、実行の時の Session の解決、応答の文。変わる理由は debug の口の形 | static。catalog への登録は App の寿命、Session は実行のたびに引く | `DebugCommandCatalog`（OneStarMaker.Runtime。参照は既に在る）、`ISceneQuery.GetLoadedScene`（`MajorEventStartBinder` が Session を引くのと同じ形）。`Register` だけ public | `SeasonPassageDebugCommandTests` | 約 110 |
| `SampleGame/InGame/InGameSession/InGameSessionScene.cs` | `SeasonPassage` を作り、internal の `RequestSeasonPassage` と通過の写しを出す | 変えない | internal の口を 2 つ足す | 既存の Play 系 test | 165 → 約 190 |
| `SampleGame/InGame/InGameSession/InGameUI/InGameUI.cs`・`InGameHudViewModel.cs`・`InGameHudView.cs`・`InGameHud.uxml` | HUD に季節の行を 1 つ足す（今の季節、通過中の行き先、直前の結果）。既存の 10 Hz の表示の更新に載せる。文は通過の写しの純関数が作り、HUD は写すだけ | 変えない | 変えない | 文の関数を `SeasonPassageViewTests` が見る。HUD の配線は AC13 の run で目に入るが、合否にはしない | 各 +5〜15 |
| `SampleGame/DependOnAll/AppInitializer.cs` | `debug.season` を catalog に登録する 1 か所（`CreateDebugCommandDispatcher`。Editor の時だけ catalog を作る既存の分岐の中） | 変えない | 変えない | 既存の登録の test の形 | 481 → 約 484 |
| `SampleGame/Tests/Streaming/SeasonPassageTests.cs`・`SeasonPassageBoundaryTests.cs`・`SeasonCycleTests.cs`・`SeasonPassageViewTests.cs`、`SampleGame/Tests/DebugCommands/SeasonPassageDebugCommandTests.cs`（新規） | AC1〜AC12 | test | `DistanceWorld`、`SceneContractScanner.ReadInstructions`（OneStarMaker.Tests の internal。SampleGame.Tests から見える） | — | 約 380・90・40・40・120 |
| `SampleGame/Tests/Streaming/DistanceSeasonIntegrationTests.World.cs` | 合成の木に `Season_Autumn`（と Lighting）を足す引数（AC3） | test | — | — | 718 → 約 740（追加だけ） |

配置の理由: 通過は季節の枝の手順なので、controller と同じ folder に置く。controller に書き足さないのは、変わる理由が違うからである。controller は「枝を 1 つに保ち、発行元を枝に結ぶ」を持ち、通過は「どの順で入れ替え、失敗したらどうするか」を持つ。[Scene System の program](SCENE_SYSTEM_PROGRAM.md) §3 の、寿命の調停と遷移の分け方と同じである。

## 4. 実装計画

- 変更対象: §3 の file。`unity/Assets/OneStarMaker/` は変えない。
- 順序:
  1. `SeasonCycle` と test。
  2. `SessionSeasonController` に源流を省く入り方を足し、`ISeasonBranch` を実装する。既存の test を流す（AC11）。
  3. `SeasonPassage` と `SeasonPassageTests`（AC1〜AC9）、`SeasonPassageBoundaryTests`（AC10）。
  4. `InGameSession` の配線、debug の口、HUD の行（AC12）。
  5. 動作確認（AC13 の 2 本を各 1 回）。
- 手順の形（型名と引数は例。B が決めてよい）:

  ```csharp
  // 受理は同期。ここが引き返さない点で、以後に取消の口は無い。
  internal SeasonPassageStart TryBegin(string? season)
  {
      // 拒否: Busy / NotReady（WorldReady の前・停止の後）/ UnknownSeason / SameSeason。拒否は状態を変えない。
      // 受理: 出発の季節（無ければ null）と要求の季節を固定し、進行の印を立て、RunAsync を始める。
  }

  private async UniTask RunAsync(string? departed, string requested)
  {
      var arrived = await EnterAsync(requested);              // controller: 発行元を止める → 旧い季節を Remove → 次の季節を AddChild
      if (arrived.Ok)            { Finish(Arrived); return; }
      if (arrived.RemoveFailed)  { Finish(RemoveFailed); return; }   // 旧い季節が片付いていない。出し直さない
      if (_branch.IsStoppedOrClosed) { Finish(Interrupted); return; }
      if (departed == null)      { Finish(Lost); return; }
      var returned = await EnterAsync(departed);              // 出発した季節だけ。定数の季節を書かない
      Finish(returned.Ok ? Returned : _branch.IsStoppedOrClosed ? Interrupted : Lost);
  }
  ```

  `EnterAsync` は port の呼び出しを包み、例外を値にする。`Finish` は進行の印を下ろし、結果を写しに書き、ログを 1 行出す（`Season passage: <結果> from=<出発> to=<要求> active=<今の季節>`。`Returned`・`Lost`・`RemoveFailed` は Warning で元の例外を添える）。
- Phase B から Phase A へ差し戻す条件:
  - 源流を省く入り方が、既存の test の言明の変更なしに入らない時。
  - 通過が `IScenes` か polling を要る時（I4 が成り立たない。足りない契約が在るという答えなので、何が足りないかを書いて戻す）。
  - 実際の content の Play で、季節の `Remove` の後に必須の子が残る・名前が隔離されるなど、[05 章](../../unity/Assets/Docs/Architecture/05-scene.md) の契約と違う観測が出た時（Framework の欠陥の疑い。このスライスで直さず、観測を書いて戻す）。
- 対象外を維持する方法: Tunnel の Scene・扉・`ILoadingDisplay` の実装・Player の build の設定に触らない。`git diff --name-only` が §3 の file と文書だけである事を、push の前に確かめる。

### 進行中の作業との重なり

| 相手 | 重なる file | 扱い |
|---|---|---|
| [PR #383](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/383)（S5-d2、head `dda90abb`、222 file） | なし。`SampleGame/InGame/`、`Tests/Streaming/`、`AppInitializer.cs`、`GameSceneFactory.cs`、世界設計、05・21 章に差分が無い事を `git diff --name-only` で確かめた | 順を問わない。S-5-3 は `SampleGamePlayerBuildCoordinator.cs` を触るので、#383 のマージの後にする |
| [PR #386](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/386)（元アセット取得の 2 本目、head `ed0ce271`、文書 2 file） | なし | 順を問わない |

## 5. テストとレビュー計画

### 実装前の読解（2026-12-30）

起草の担当が base `40c5cca9` で読んで確かめた事。Unity・.NET は実行していない。

- 入れ替えの手順、製品が出す季節、源流、失敗の時の扱い: `SessionSeasonController.cs` の全文。
- 遷移の層が行き先を名前で出し、最後に必ず `Hide` を呼ぶ事: `SceneTransitions.cs` の `RunAsync`。
- 契約（`Remove` の戻り、受理の拒否、失敗した個体の回収、名前の次の世代、有限性）: 05 章 §5.5・§5.7・§5.8・§5.14。
- 単位と、Title の登録の待ち: 13 章「要求時の Content 解決」、`ContentReadiness.cs`、`TitleScene.cs` の参照。
- 経路 Source が季節で絞らない事: `PurposeLaunchSettings.PlayAs`（`content:runtimeMode` を `addressables` にし、表現と companion の既定値だけを置く）。
- 読んでいない・確かめていない事:
  - revision に無い季節の Lighting のロードが、どの型の例外で失敗するか。手順は型で分岐しないので結果は変わらない。HUD とログに出る文が変わる。AC13 の run で確かめる。
  - Summer・Autumn・Winter の実際の Scene が、hook の例外なしに載るか。今の製品の経路では載っていないので、このスライスの AC13 が最初の確認になる。載らない季節が在れば、その季節は `Returned` になり、原因は content の側の欠陥として別に直す（このスライスの手順の合否ではない。ただし S3 は満たせないので、content を直してから AC13 を取り直す）。
  - 経路 Source の Play で、DebugStudio の `send` が `debug.set-active` と同じに届く事（同じ catalog なので届く見込み。動作確認で最初に確かめる）。

### テストと判定

- 単体テスト: §2 の表の AC1〜AC12。
- 差し戻し中の起点 `-Filter`: `OneStarMaker.Tests.Streaming.SeasonPassage`、`OneStarMaker.Tests.Streaming.SeasonCycleTests`、`SeasonPassageDebugCommandTests`、既存の `SessionSeasonControllerTests`・`DistanceSeasonIntegrationTests`・`DistanceBranchClosureTests`。
- 判定必須テスト: AC1〜AC12 の表の test の限定 run（上の filter に `SeasonMajorEventPlayTests`・`PlayerWorldReadySequenceTests` を足す）、誤った実装の patch の run、AC13 の実機の証拠。
- offline .NET の証拠の出所: なし（.NET の project を変えない）。
- 15 分以上の実行:
  - 誤った実装の patch 11 本。1 本ごとに名指しの test の限定 run。1 本の所要は Unity の起動と compile が大半なので、合計は 15 分以上 60 分未満と見込む（値は測っていない。判定の担当が、同じ PC の直近の patch の run の所要で見込みを置き直す）。1 巡。
  - AC13 の `spring-full` の単位の revision。取得元に同じ commit の revision が無い時だけ batch を 1 回（既存の実測で約 23〜29 分）。在れば build しない。
  - 60 分以上の単位は無い。
- 誤った実装の patch（file は判定 C の担当が言明から書く）:

  | patch | 言明（製品の code に入れる誤り） | 受け入れ条件 | 名指しの test |
  |---|---|---|---|
  | P1 | 旧い季節の `Remove` の戻りを待たずに次の季節を出す | AC1 | `Passage_ArrivesAfterOldBranchEnds` |
  | P2 | 次の季節の失敗の後に、出発の季節を出し直さずに `Returned` と報告する | AC2 | `Passage_ReturnsToDepartedSeason_WhenNextSeasonFailsBeforeReady` |
  | P3 | 戻り先を、出発の季節でなく `Spring` の定数にする | AC3 | `Passage_ReturnsToTheSeasonItLeft_NotToADefault` |
  | P4 | 戻りの失敗を無視して `Returned` と報告する | AC4 | `Passage_EndsWithNoSeason_WhenReturnAlsoFails` |
  | P5 | 手順が例外で抜けた時に進行の印を下ろさない | AC4 | 同上（その後の要求が受理される事） |
  | P6 | 受理の時に進行の印を見ない | AC5 | `Passage_WhileRunning_RejectsSecondRequest` |
  | P7 | WorldReady を見ずに受理する | AC6 | `Passage_BeforeWorldReady_IsRejected` |
  | P8 | 今の季節への要求を拒まない | AC7 | `Passage_ToActiveSeason_IsRejectedWithoutRemove` |
  | P9 | 停止の後にも出発の季節を出し直す | AC8 | `Passage_SessionStopDuringRemove_EndsInterrupted` |
  | P10 | 旧い季節の解放の失敗の後に、次の季節を出す | AC9 | `Passage_OldSeasonReleaseFails_EndsRemoveFailed_AndNextRequestRetries` |
  | P11 | 通過の手順の中で、次の季節の到着を `UniTask.WaitUntil` と `IScenes.Find` で待つ | AC10 | `SeasonPassageBoundaryTests.Passage_WaitsOnlyOnTheSeasonBranch` |

- 全回帰ゲート: `流さない`。Framework を変えず、既存の季節の test は判定必須に入っている。
- 統合・Unity テスト: 上の限定 run。
- 操作・実行時・目視条件の検証経路（AC13。実行の担当は、窓のある Editor を使える PC の担当）:
  1. **4 季節の 1 周。** 対象 head の checkout で Editor を開き、Play Entry の窓で経路 Source を選んで Play する。Title の開始の操作を 1 回行い、ログの `Player ready at Cell stream spawn` を待つ。`debugstudio-cli send --command debug.season --payload '{"season":"next"}'` を送り、ログの `Season passage: Arrived` を待つ。`debugstudio-cli send --command osm.scenes` を取る。これを 4 回繰り返す。観測: send の応答 4 件、`Season passage:` の行 4 件、`osm.scenes` の出力 4 件、Play の区間の Error・Exception の行。期待: 4 件とも `accepted` と `Arrived`、各 `osm.scenes` で `Season_*` の行が 1 つ（`state` は `Stable`、`closing` は偽）、4 回目の後は `Season_Spring`。
  2. **content に無い季節。** 単位に分けた `spring-full` の revision を、`tools/s44b5-samplegame-units.ps1` の E1 と同じ batch で取得元へ出す（同じ commit の物が在れば出さない）。経路 Built で Play し、Title の開始の操作を 1 回行い、`Player ready` を待つ。通過の前の `osm.scenes` を取る。`debug.season` に `{"season":"Summer"}` を送り、`Season passage: Returned` を待ち、`osm.scenes` を取る。期待: 応答は `accepted: Spring -> Summer`、ログは `Returned`（元の例外つき）、`osm.scenes` に `Season_Spring` の行が在り（`instanceSeq` は通過の前より大きい）、`Season_Summer`・`Summer_Lighting` の行が無い。
  - 保存する証拠: 各 run の Editor のログ、send の応答、`osm.scenes` の出力、対象 head の SHA。画像は要らない（構造と値の検査で、見た目の判断は無い）。
  - 待ちは、ログの行の出現で行う。時間の上限は、行が出ない時に run を失敗として止めるためだけに置く（1 回の通過に 120 秒）。所要の値は合否に使わない。
- 未知の操作経路の疎通結果: 未確認。初回確認は動作確認（実行の担当）。確かめる事は 1 つ: 経路 Source と経路 Built（単位）の Play の中で、DebugStudio の `send` が `debug.season` と `osm.scenes` に届く事（`osm.scenes` の行の項目 `id`・`state`・`closing`・`instanceSeq` は `ScenesDebugCommand.cs` で読んだ）。届かない時は、送る・読む操作を SampleGame の Editor の probe（`SampleGame.DependOnAll.Editor.Verification` の既存の形）に 1 つ足して `eval` で呼ぶ。この支援は実装計画に含めてよく、受け入れ条件は変えない。
- 人間の判断が必要な条件: なし。
- 高コスト証拠: なし。
- 判定 C の照合 script の方式: なし（ログの行と `osm.scenes` の出力を、判定の担当が期待と突き合わせる。件数が 4 と 1 で、script にするほどの量が無い）。
- 機械検査: `pwsh tools/contract-audit.ps1`、`pwsh tools/docs-audit.ps1`。世界設計の W-1 の grep（`unity/Assets/OneStarMaker/` に季節の語が 0 件）。
- A0/A1 主担当・モデル・ベンダー: cloud の session（Claude、Anthropic）。Unity を実行できない。
- 独立レビュー・証拠の監査の担当: `省略`（risk: normal）。A2 が risk を上げた時は割り当てる。
- 独立性の推奨を満たせない場合の記録: なし

### 5.1 A2 の独立レビューと A3 の採否

未実施。A2 に見てほしい事:

- I1 の崩しうる経路の外に、季節が 2 つ重なる順が在るか（通知の受け手の中からの再入を含む）。
- `Lost`（季節の無い状態で終わる）を採った事。戻りが失敗した時に、Session を閉じて Title へ戻す方が利用者に良いか。起草の担当は、季節の無い状態を見せて次の要求を受ける方を採った。Title へ戻すと、content の一部が壊れた checkout で InGame に入れなくなる。
- risk を `normal` とした事。

## 6. Phase B 実装結果

未着手。

## 7. Phase C

未着手

## 8. Phase C'

- 状態（工程ごと）: 独立レビュー 省略（risk: normal）、証拠の監査 省略（risk: normal）

## 9. Phase D

未着手。
