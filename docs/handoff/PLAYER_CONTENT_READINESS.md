# 遊べる Windows Player が、入る前に残りの単位を揃える（S4-5b）

## 0. メタデータ

- type: slice
- status: `C`（判定 C GO、証拠の監査 PASS、グラフィックス有効の全回帰ゲート通過。§7・§8）
- branch: `claude/s4-5b-player-content-readiness` / PR base: `develop`
- task ID: `s4-5b-player-content-readiness`
- implementation base commit: `3f5872952593bbcc9eb9e5df5c09f2a8847f4fef`（凍結時の `develop`。計画レビューの起点 `65c834b3` からの差分は §5.1）
- implementation head commit: `a46408332f9d071f74b012d9b329ad771bc55efe`（判定の実装 SHA を保持するローカル tag `evidence/s4-5b-player-content-readiness/1`）
- A3 凍結記録: 2026-12-25、owner（root）がチャットで、追加コメントを確認して必要な対応を行った後の凍結を指示。対象は revision 4。[再確認](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/343#pullrequestreview-6502271689) は `df3a740d` に凍結を止める指摘が無いことを確認した。既存の説明コメントの制約を AC15 本文に明記し、この版を凍結した
- risk: `high`（Framework に game が呼ぶ公開の口を 1 つ足す。Player の process の中で、先読みの worker が Title の表示と並んで初めて走る。合否に実機の Player の証拠が要る）
- owner: root
- created: 2026-12-24
- expires: 2027-02-28（親 program と同じ）または置換 revision。Phase D の保存・引渡し確認後に harvest する
- harvest to: [13 章](../../unity/Assets/Docs/Architecture/13-resource-system.md)「単位の追加」の「先読み」（始める所に遊べる Player の単位の起動を足す）と、揃うのを待つ口の契約の節（全単位を同時に収める cache 予算の前提と、不足時の `Other`）。[04 章](../../unity/Assets/Docs/Architecture/04-app-startup.md) §4.6（初回 Scene の後の先読みと、待つ口を作る時点）。[実測の事実](../unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md)（Player の先読みと、止まる取得元の実測の節）。同じ文書の S4-5a の節（先読みが働いた後は、単位の Player の AC5・AC6・AC9 の観測がその時点の物である事の 1 文）。親 program §8 の S4-5 の行と S4-5b の行、「S4-5a から移送した入力」、§9.1 の表の行
- Editor の harvest 先も同じ[実測の事実](../unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md)。S4-3b-2・S4-3b-4（同じ LAN の節）、S4-3c-2・S4-3c-3、S4-4b-5・S4-4b-6・S4-4b-8 の記録に、単位の Play で Title を押した後の要求の組・時刻・到達・失敗の読みは各測定時点のものと注記する。実データの上書きで残り全単位を追加する経路が未確認であることは、親 program §8 の「S4-5b から移送した入力」に記録する
- Phase A snapshot の取得案内・状態: 不要（凍結入力は implementation base と本書の commit。判定 C の照合は offline 実行方式で、Git 外の補助 file・期待値 file は凍結時点に無い）
- Phase B result snapshot の取得案内・状態: 初回と修正 3 巡分の旧 PC 内の固定記録は、この PC では未取得。実装履歴とレビュー状況の確認には公開 commit と PR を使う。
- evidence bundle の取得案内・状態: 旧 PC の判定 C 原記録は未取得。この PC の限定 EditMode、M1〜M8、BuildPlayable 3 回分とキーなし操作の事前確認の原記録はローカル固定済み。限定 run、M1〜M8、BuildPlayable 3 回分、事前確認の取得を確認した。正式シナリオ c26c の Player・HTTP・runner の原記録、操作時刻の境界と目視用の原画像、全回帰の XML・Unity ログ・runner 原記録をローカル固定した。全回帰の読み戻しも確認した。取得案内は判定担当が保持。
- C′ blind bundle の取得案内・状態: 旧 PC の独立レビュー用入力は未取得。固定入力と補足記録をローカル固定し、未関与の Codex（OpenAI）セッションが全内容の取得を確認した。同系列の共通の盲点がありうる。
- 引継ぎ票: 次は判定 C の実行担当。revision 4 の凍結条件と実装 SHA を使う。限定 EditMode、M1〜M8 とキーなし操作の事前確認は §7 のとおり。BuildPlayable の成果物は owner が受容した c26c を使い、同じ RunId で AC10〜AC14 の実機証拠を取得して照合した。証拠の監査と所見の突き合わせを完了し、グラフィックス有効の全回帰ゲートも通過した。引渡し先は Phase D の担当。必要な権限は専用 checkout、Windows の Unity 6000.6.9f1 と Player・desktop の操作。先行 PC の取得不能な原記録を合否に使わない。C′ には先行所見と判定 C の結論を渡さない。

§1〜§5 は Phase B の凍結入力。凍結時の差分は本書と `docs/README.md` の 1 段落で、Unity と Player は未実行だった。計画の行番号と呼び出し元は base commit に対応する。

## 1. 目的と対象外

- 目的: 単位の起動（S4-5a）をした遊べる Windows Player で、次を成り立たせる。
  - Framework は、初回 Scene（Title）を出した後、残りの単位を自分で cache へ先読みする（game は何も呼ばない）。
  - game は、遷移を出す前に「残りの単位が全て登録済みになる事」を、game が決めた時間の上限つきで Framework に求められる。登録済みとは、取得と検証を終えて native に登録され、その単位の load が取得元へ行かない状態である。揃ったと返った後、その起動の間の Scene と asset の要求は取得元へ行かない。揃わなかった時（取得の失敗、上限切れ）は、game は今の Scene を出したまま、失敗の種類を区別できる結果を受け取り、同じ求めをもう一度出せる。上限切れは待ちを止めるだけで、走っている取得は続き、次の求めはその続きを待つ。
  - 求めずに出した遷移の動きは変えない。今は、取得が要る遷移は古い Scene を外した後で取得し、失敗すると画面に Scene が残らず、少しずつ bytes を送り続ける取得元には待ちの上限が無い。この slice はその経路を直さず、game が先に求めればその経路に入らない形を足す。
- 利用者: SampleGame の Title で「スタート」を押す人（遊べる Player を開発・検証で起動する開発者）、Framework の口を呼ぶ game の code を書く人、判定の case を書いて読む人。
- 範囲の制約: 単位の起動そのものは S4-5a と同じく検証の case が環境変数で行い、製品の入口は足さない。SampleGame の Title は Editor の Play と共有なので、Editor の単位の Play（上書きを重ねた Play を含む）でも「スタート」は同じく揃うのを待ってから遷移を出す。
- cache 予算の前提: 単位の Player と Editor の単位の Play で `Ready` に到達するには、有効な cache 予算にこの revision の全単位を同時に収める余裕が要る。cache の保持記録に予算がある場合はその値、無い場合は `content:unitDiskBudgetBytes` を供給が使う。単位の bytes に加え、索引・manifest・保護対象など、既存の cache の見積りに入る使用量を含む。供給は既に登録した単位を回収しないため、同じ設定で全単位が収まらない時は取得元が正常でも SampleGame は Title に留まる。予算や対象 content を変更して起動し直す。2 倍の予算は実機 fixture の設定で、製品の必要量の計算式にはしない。
- 対象外:
  - Scene System（`Runtime/SceneSystem/`）。遷移の段の順（Show → RemoveFrom → AddTo）、`SceneDirector`、`SceneTransitions` を変えない。遷移の途中の取得を取り消す口も足さない
  - 取得と cache の実装（`Runtime/BuildContent/Distribution/`）。期限（応答 30 秒・無通信 30 秒）、取得元の順、再試行の規則、追い出しの規則を変えない。自動の再試行と backoff を足さない
  - 場面ごと・単位ごとの部分的な門、進みの量（bytes・件数）の公開、streaming の保温としての先読みの最適化（親 program の U10）
  - exe と content の互換を登録の前に確かめる契約、別の checkout・別の build の revision を利用者の Player が遊ぶ経路（S4-5a の裁定の範囲のまま。開発・検証の明示の起動に限る）
  - 遊べる Player で単位の base に上書きを重ねる事、target の固定（3 つの定数）を解く事、Android・iOS の build・転送・起動、Player の native の hash、cache の根と回収を Player が持つ事、別の PC の取得元（実の LAN）
  - 失敗の報告の文を Player 向けに書き分ける事（今の「次の操作」の文は `OSMContentOrigin.json` と Play の停止を言う Editor 向けの文で、Player の log にもそのまま出る）
  - 単位でない起動（通常の遊べる Player、動作確認の Player、Editor の directory の Play、Addressables の Play）の挙動と log
- 現況（base commit で読んだ）:
  - 先読みの仕組みは在り、Player では始めていない。ただし先読みは「揃うのを待つ」には使えない（1 単位につき 1 回だけ試し、最初の失敗でその Play の先読みを止め、要求は先読みの仕事に合流しない）。揃えるのは要求で、先読みは先に cache へ入れておく助走である。供給（`ContentUnitSupply`）は `StartPrefetch` の後、要求の列が空の時だけ、未登録でまだ試していない単位を索引の順に 1 つずつ取得・検証して cache へ入れる。登録はしない。installed を追い出さず、失敗したらその Play の先読みを止める（`ContentUnitSupply.cs` 40〜52 行、177 行、301 行、551 行）。起動がこれを呼ぶのは Editor の初回 Scene の経路だけで、遊べる Player の経路（`LoadPlayerFirstSceneAsync`）は呼ばない（`AbstractApplicationInitializer.cs` 521〜533 行）。S4-5a の実測でも、Title に 60 秒居た単位の Player の cache は bootstrap の組のままだった（[実測の事実](../unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md)「遊べる Windows Player で単位に分けた revision を起動・取得する」の AC5）。
  - 遷移は、古い Scene を外してから新しい Scene を足す。段の順は Show → RemoveFrom → AddTo（`SceneTransitions.cs` 206〜288 行）。新しい Scene の単位の取得は AddTo の中の load で起き（`SceneDirector.Loading.cs` の `LoadThroughContentLoaderAsync` → loader → `RegisteredUnitsProvider.PrepareAsync` 134〜143 行 → `EnsureRegisteredAsync`）、失敗は `ContentResolutionException`（`CandidatePreparationFailed`）として遷移の結果（`SceneTransitionResult` の `Failed`・`FailedStage=AddTo`・`Failure`）に載る。この時 from は既に無い。SampleGame の Home → InGame は結果を Error の log に書くだけで（`HomeScene.cs` 46〜53 行）、画面に戻る先が無い。
  - 遷移の中の取得は誰も取り消せない。`SceneDirector` は loader に `CancellationToken.None` を渡す（`SceneDirector.Loading.cs` 1723 行。遷移の commit の後は取り消さない設計）。HTTP の取得口は応答と無通信の期限だけを持ち、合計の上限を持たない。少しずつ bytes が来続ける取得元を止めるのは呼び手の取消だけである（`ContentArtifactSource.cs` 43〜46 行）。HTTP の取得口は再試行せず、検証の取得元は 1 つなので、止まる取得元での 1 回の失敗は約 30 秒で決まる。だから遅い取得元に当たった遷移は、古い Scene を外したまま終わらない。Editor の実測（S4-3b-4）でも、8302 bytes / 秒の転送の要求の組は 703 秒かかって成功し、実時間の期限は無かった。
  - 失敗の型は game から読めない。取得の失敗の例外 `ContentUnitSupplyException` は internal で、分類（`unreachable`・`not-found`・`integrity`）は報告の文字列の中にだけ在る（`ContentUnitSupply.cs` 752 行、`ContentUnitSupplyRecords.cs` 204〜262 行）。分類の元の値（`ContentExhaustedClass`）は取得の結果が持ち、報告の文を作る所（`ContentUnitSupplyRecords.cs` 225〜228 行）が失敗した単位の値を選ぶ。容量の不足、lease の中の検証の失敗、追加の区間の失敗にはこの値が無い。
  - 待ち手の取消は、その待ちだけを止める。`EnsureRegisteredAsync` の `waitToken` は待ち手 1 つを外すだけで、走っている組は完了まで走り、失敗した組の単位は次の要求が取り直す（同 20〜35 行、134〜171 行）。要求は走っている先読みの仕事に合流せず、その終わりを待ってから始まる（同 151〜165 行）。供給が止まった後（Play の停止、終了、追加の巻き戻しの失敗で session が止まった時。`ContentDirectorySession.cs` 310〜315 行、351 行）の要求は、供給の停止の token の `OperationCanceledException` で終わる。供給を待つ呼び手は今 3 つで、選ぶ単位が違う（要求された単位: `RegisteredUnitsProvider`、上書きの前の起動の組の残り: `ContentUnitStartup.cs` 387〜388 行、Play の複製の Scene の単位: 同 440〜441 行）。
  - 既に cache に在る単位の要求は取得元へ行かない。単位の取得は revision を固定して呼ぶので取得元への照会の段を通らず、取得元から取る段の前に到着点を見て、installed なら `AlreadyInstalled` で終わる（`ContentAcquisition.cs` 173〜178 行、224〜228 行）。登録済みの単位の要求は供給に入らない（`RegisteredUnitsProvider.cs` 140 行）。先読みで cache に入っただけの単位は登録するまで保護されず、後の要求の追い出しの対象になりうるので、「取得元へ行かない」を保証するのは登録済みだけである。Editor の実測でも、先読みの後の要求の組は `deliveredBytes=0`・`alreadyInstalled=1` だった。Player では未実行。
  - game は loader にも供給にも届かない。`ContentLoader` は initializer の protected な property（`AbstractApplicationInitializer.cs` 142 行）で、SampleGame の game の code は使っていない。Scene は `GameSceneFactory` が作る（`AppInitializer.cs` 89〜117 行、`GameSceneFactory.cs` 80 行）。factory を作る時点（initializer 422 行）で session が在るとは限らない: content を先に登録するのは起動の計画がそう決めた時だけで（368〜372 行）、それ以外は factory の後に登録する（429〜433 行）。
  - SampleGame の流れは、Title の「スタート」→ Title → Home の遷移 → Home の `OnStabled` が OutGame → InGameSession の遷移を出す（`TitleScene.cs` 70〜93 行、`HomeScene.cs` 36〜53 行、`SceneFlow.cs` 19〜20 行）。取得が起きるのは Title → Home ではなく Home → InGame で、Home は操作なしでその遷移を出す。Title と Home は bootstrap の組に在る。やり直しの操作を受けられる最後の場所は Title である。`spring-full` の単位は `common`・`OutGameScene`（この 2 つが bootstrap の組）・`InGameScene`・`Season_Spring` で、全体は約 8.8 MB（実測の事実「SampleGame を単位に分けて出し、Play ボタンで遊ぶ」の E1）。
  - Editor では、止まる取得元・切れる取得元・遅い転送・先読みの失敗の後の要求を測ってある（実測の事実「別の PC から LAN で取る」の S4-3b-2 と S4-3b-4 の項）。Player では測っていない。Editor の失敗の後の操作は「Play を止めてやり直す」で、Player にはその操作が無い。
  - 検証の道具は在る。S4-5a の driver（`tools/s45a-player-units.ps1`）と Player の case（`PlayerUnitEndToEndTests.cs`、308 行。case は観測を記録するだけで、合否は判定の照合が決める）、模擬の server（`tools/s43b-lan-server.ps1`。`stallBeforeHeaders`・`stallAfterBytes`・`bytesPerSecond` の規則を持ち、`program.json` を request ごとに読み直す。止めた応答は `stall-start` の行と、client が切った時の `client-closed` の行を残す）。offline の供給の test の足場は `UnitDemandHarness`（`unity/Assets/OneStarMaker/Tests/Editor/Build/Units/`。取得元の呼び出しを数え、組を保留点で止められる）、取得元の失敗の形を決める `ScriptedUnitOrigin`、上書きを重ねた起動の足場（`ContentUnitOverlayStartupTests`）。
  - この slice で S4-5a の観測の一部は過去の物になる。単位の Player の AC5（Title に 60 秒居た後も cache は bootstrap の組だけ）、AC6（click の後に GET）、AC9（壊れた file に最初に当たるのは要求）は、先読みが働くと成り立たない（cache は Title の間に埋まり、click の後の要求は `deliveredBytes=0` になり、壊れた file には先読みが先に当たる）。S4-5a の単位の case は記録の道具として残るが、その読みは S4-5a の時点の物である。
  - Editor の既存の検証でも、§3 の 7 本の driver は `SampleGameUnitPlayProbe.SendTitleStart()` で「スタート」を 1 回だけ送る。単位の Play ではこの押下が場面の遷移より先に残り全単位を要求するため、要求の組の数・対象・時刻が変わりうる。取得に失敗すれば Title の `Start blocked` が出て、Title から遷移を出さない。残りの登録が 120 秒以内に揃わなければ、取得が進行中でも `Start blocked: content is not ready (status=Canceled kind=None)` になり、押下を送り直さない driver は季節に着かない。S4-3b-4 の 8302 bytes / 秒で `acquireMs` が 163549・703932 だった成功は、Title の待ちに期限を設ける前の測定である。取得元の応答・無通信の期限と供給の継続は従来の契約どおり。
- UC ごとの利用者の入力:
  - UC1「スタートを押す」: 利用者が入れるのは押す操作だけ。待ちの上限は SampleGame の定数（120 秒。開発時に game が決める。先読みが有効で止まっていない間は、要求の組の間に列が空くと worker が次の単位の先読みを始めることもある。止まる取得元に同じ箇所で先読み・要求が続けて当たる検証の構成では、各約 30 秒の期限で失敗する。120 秒は約 60〜70 秒と見込むこの経路のための設定で、他の構成の総取得時間は保証しない）。取得する単位は索引から機械が決める（残り全部）。目的からの正当化: 利用者が場面ごとに何を取るかを選ぶ必要は無い。
  - UC2「game の code が待つ口を呼ぶ」: game が渡すのは取消の token だけ（上限と中断は game の物）。どの単位を揃えるかは渡さない（host と game は単位を知らない。今の契約のまま）。

## 2. 意思決定と受け入れ境界

- このスライスが答える問い:
  - Q1: 遊べる Windows Player（IL2CPP）で、Title を出したまま、worker が残りの単位を HTTP で取り、検証して cache へ入れられるか。
  - Q2: game が遷移の前に「全部揃う」を待てて、揃った後の遷移は取得元へ行かないか。
  - Q3: 取得元が止まる時、Player の中で期限が働いて失敗の結果になり、game は Title に居るまま結果を受け、取得元が直った後の 2 回目で入れるか。
  - Q4: 先読みの取得の最中に Player を閉じても、正常に終わるか。
  - Q5: それを足しても、単位でない起動は今と同じか。
- 進める最低条件:
  - 不変条件:
    - I1: 単位の session でない起動（session が無い、目的 build の session、動作確認の Player）では、待つ口は取得も登録もせずに「揃っている」を返し、先読みは始まらない。起動の分岐、判定が読む log の行、終了コードは今と同じである。崩しうる経路: 先読みの開始を全ての遊べる Player に広げる事、待つ口が供給の無い session で例外を投げる事。探索した境界: 先読みの開始は initializer の 526 行の 1 か所。`StartPrefetch` は供給の無い session で何もしない（`ContentUnitStartup.cs` 401〜405 行）。
    - I2: 待つ口は Scene を変えない。どの結果で返っても、この呼び出しは load 済みの Scene の集合や遷移の状態を変更しない。崩しうる経路: 待つ口が `SceneDirector` や遷移を呼ぶ事。守り方: 待つ口の file は `Runtime/SceneSystem/` の型を参照しない（AC9）。
    - I3: 待ち手の取消は、その待ちだけを止める。走っている取得の組、供給、session を止めず、cache に半端な物を公開しない（供給の今の規則のまま）。崩しうる経路: 待つ口が取消で供給の `Stop` を呼ぶ事、game の token を取得に渡す事。
    - I4: 先読みは登録しない。installed を追い出さない。失敗しても Play を止めない（供給の今の契約を Player でも保つ）。先読みが失敗で止まった後も、先読みの仕事が走っている最中も、待つ口は残りの単位を要求として揃えられる。
    - I5: 待つ口が Ready を返した後、同じ session の Scene と asset の要求は、この単位 revision の取得元へ行かない（全ての単位が登録済みで、供給に入らない）。
    - I6: 対象外を触らない。差分に `Runtime/SceneSystem/`、`Runtime/BuildContent/Distribution/`、`unity/Assets/SampleGame/DependOnAll/Editor/Build/` の path が無く、target を定める 3 つの定数の宣言は base と同じである。
    - I7: `Canceled` は呼び手の token が取り消された時だけ返る。供給が止まっている時（終了、Play の停止、巻き戻しの失敗で止まった session）は `Failed` と `Stopped` で返り、game は自分の上限切れ（もう一度求めれば続きを待てる）と、この起動ではもう揃わない事を区別できる。崩しうる経路: 供給の停止の取消の例外を呼び手の取消と同じに扱う事。
    - I8: 上書きを重ねた単位の session（Editor の Play）でも、待つ口は残りの単位を上書きの後ろに足して Ready を返す。上書きより先に要る単位は起動が既に登録している（起動の組の導出。13 章「単位に分けた base に重ねる上書き」）ので、後から足す単位の root は上書きの root と重ならない。崩しうる経路: 待つ口が登録の順や上書きの層に手を入れる事。
    - I9: SampleGame の Title が準備を待つ間、同じ押下を重ねても新しい待ちも遷移も始まらない。時間切れなら Title に留まる。退場開始後や Title の破棄後に待ちが終わっても、その結果から表示・log・遷移を出さない。崩しうる順序は、待ち中の連打、`IsClosing` と PreUnload の間の ViewOut、PreUnload を経ない論理破棄。
  - 成立条件:
    - P1: 単位の起動の Player は、Title に着いた後、操作なしで、bootstrap の外の全ての単位を先読みで cache へ入れる。その間、登録は bootstrap の組のままである。
    - P2: P1 の後に「スタート」を押すと InGame の `Player ready at Cell stream spawn` まで進み、押した後に取得元の content の file への request が無い。
    - P3: 取得元が単位の file で止まる時、先読みは失敗で止まり、「スタート」の後 game は Title に居るまま失敗の結果（分類は届かない）を log に出し、遷移を出さない。規則を外した後の 2 回目の「スタート」で `Player ready` まで進む。
    - P4: 待つ口は、単位の session で残りの単位を索引の順に揃えて Ready を返し、失敗の分類（届かない・持っていない・bytes が違う・供給が止まった）と呼び手の取消を型で返す（offline）。
    - P5: 先読みが止まった応答を読んでいる最中に窓を閉じると、Player は期限の中に終了コード 0 で終わる。
- 受け入れ条件:

| ID | 条件 | 守る物 | 証拠 |
|---|---|---|---|
| AC1 | session が無い時と、目的 build の session（単位でない）の時、`EnsureAllAsync` は同期で終わって `Ready` を返し、供給と取得元を 1 回も呼ばない | I1 | EditMode（`ContentReadinessTests`） |
| AC2 | 単位の session（登録済みは bootstrap の組だけ、取得元は全単位を持つ）で `EnsureAllAsync` を呼ぶと、全ての単位が登録済みになり（組の順は索引の順で、祖先が子より先）、`Ready` を返す。その後、索引の全ての root の要求を loader で読んでも、取得元の呼び出しの数は増えない。2 回目の `EnsureAllAsync` は取得元を呼ばずに `Ready` | P4、I5 | EditMode |
| AC3 | 先読みを開始していない fixture の既定の木（索引の順は `common`・`boot`・`group`・`u2`・`u1`。起動の組は `common`・`boot`）で、`group` の取得が (a) 届かない (b) 持っていない (c) 違う bytes を返す の各場合に、`Failed` と `FailureKind` の `Unreachable`・`NotFound`・`Integrity` を返し、`Failure` は元の例外である。`group`・`u1`・`u2` は登録されず、取得元の照会と open の記録に `u2` が無い（最初の失敗で止まり、後ろの単位を試さない）。取得元を直した後の `EnsureAllAsync` は `Ready`。容量の例では bootstrap と途中の単位を fixture で事前に取得・登録し、正常な取得元と、残りを加えると既存の容量検査を超える予算を使う。残りの取得が容量不足になると `Failed` / `Other` と元の例外を返し、取得元が正常でも同じ予算の再呼び出しは `Ready` にならない。登録済みの単位は保持する | P4、I2 | EditMode |
| AC4 | 取得と検証の後の保留点で最初の組を止めたまま token を取り消すと、保留を解く前に `Canceled` を返し、`Failure` は null である。供給は止まらない（`IsStopped` が偽）。保留を解くと組は `Succeeded` で終わり、その組の単位は登録済みになる。次の `EnsureAllAsync` はその単位を取り直さずに（取得元の open の記録にその単位が増えない）残りを揃えて `Ready` | I3、I7 | EditMode |
| AC5 | 先読みの最初の仕事が失敗して先読みが止まった後、`EnsureAllAsync` は残りの単位を要求の組で取り、`Ready` を返す。先読みの仕事の記録は `registerCalls` が 0 で、区間に入っていない | I4 | EditMode |
| AC6 | 先読みの仕事を取得元の門で止めたまま `EnsureAllAsync` を呼ぶと、門を開けるまで終わらない。門を開けると、先読みの仕事が終わった後に要求の組が走り、`Ready` を返す。先読みが入れた単位の要求の組は `deliveredBytes` が 0 である | I4 | EditMode |
| AC7 | 単位の session で、未登録の単位が残る場合と全登録済みの場合の両方について、供給を止めた後の `EnsureAllAsync` は呼び手の token が有効なら `Failed` / `Stopped` を返す。最後の要求を待つ間に供給が停止した場合も同じ。呼び手の取消が先に待ちを終えた場合は `Canceled`。いずれも投げない | I7 | EditMode |
| AC8 | 起動の組と上書きを登録した単位の session（`ContentUnitOverlayStartupTests` の足場。上書きの root は残りの単位の root と重ならない）で `EnsureAllAsync` を呼ぶと `Ready` を返し、後始末の台帳の順は 起動の組 → 上書き → 後から足した単位 である | I8 | EditMode |
| AC9 | 待つ口の file（`ContentReadiness.cs`）に `OneStarMaker.Runtime.SceneSystem` の using と型の参照が無い | I2 | 機械検査（grep） |
| AC10 | `LaunchPlayableUnitsPrefetchHuman`（取得元は loopback の HTTP だけ、故障なし）の click の前: 起動の前の cache は bootstrap の組だけ。初回 Scene の行の後、Player の log に、bootstrap の外の単位のそれぞれについて `kind=Prefetch`・`state=Succeeded` の終わりの行が 1 つずつ在り、その行は `deliveredBytes` が 0 でなく、`registerCalls=0`・`sectionMs=-` である。`kind=Request` の行は無い。その時点の cache の installed は索引の全ての単位で、manifest の SHA-256（test が計算し直す）は索引と一致する。server の記録に、bootstrap の外のそれぞれの単位の content の file への GET（`status` 200、`event` completed、`rule` -1）が在る。先読みの完了は初回 Scene の行から最後の成功終端の観測まで 300 秒以内。期限切れと証拠の欠けは不合格 | P1、I4 | 実機（Player） |
| AC11 | 同じ case の click の後: 「スタート」を 1 回 click すると、game の log に `Start requested.` と `Player ready at Cell stream spawn` が出て、Error 以上の行と `Start blocked` の行が無い。Player の log の `kind=Request`・`state=Succeeded` の終わりの行が bootstrap の外の全ての単位を覆い、どの行も `deliveredBytes=0` で `registerCalls` が 1 以上である。server の記録に、click の記録時刻以降の request の行が無い（server の制御 URL を除く）。窓は、全ての `supply start` に同じ番号で開始より後の終端の行が出てから閉じる。終了の後の cache は click の前と同じ | P2、I5 | 実機（Player と desktop の操作） |
| AC12 | `LaunchPlayableUnitsStallRecoverHuman`（取得元は loopback の HTTP だけ。準備は `SelectFault` と同じ規則で、Scene root `PlayerScene` を持つ bootstrap 外の単位の manifest から最大の file を選ぶ。同率は manifest の記載順。1 byte を送っても応答が残るように file は 2 bytes 以上とする）。(1) 先読み: server は対象の file の応答を head の前で止める。Player の log に、対象の単位の `kind=Prefetch`・`state=Failed` の終わりの行と、同じ番号の `Unit prefetch failed` の行（分類 `unreachable`）が在る。対象の失敗以降は 1 回目の click までに `kind=Prefetch` の終わりの行が増えず、case の起動から 1 回目の click までに、索引で対象より後ろの単位の file への GET が無い。server の記録に、対象の file の `stall-start`（`status` 0、`bytesSent` 0）の行と、同じ接続の `client-closed` の行が在る。(2) test が規則を「body の 1 byte の後で止める」に替えてから、1 回目の click: game の log に `Start requested.` の後、`Start blocked: content is not ready (status=Failed kind=Unreachable)` が出る。Player の log に、対象の単位を含む `kind=Request`・`state=Failed`・`registerCalls=0` の終わりの行と、同じ番号の `Unit request failed` の行（分類 `unreachable`）が在る。server の記録に、対象の file の `stall-start`（`status` 200、`bytesSent` 1）の行と、同じ接続の `client-closed` の行が、1 回目の click 以降かつ 2 回目の click より前に在る。click から blocked の行までは 90 秒以内。この間、game の log に `Title → Home 失敗`・`Home → InGame 失敗`・`Player ready` の行が無い。(3) test が規則を全て外してから、2 回目の click: game の log に 2 つ目の `Start requested.`（Title が生きていて入力を受けた事）と `Player ready at Cell stream spawn` が出る。server の記録に、対象の file の `rule` -1・`status` 200・`event` completed の行が 2 回目の click 以降に在る。終了の後の cache は索引の全ての単位。どの待ちも有限の期限を持ち、期限切れと証拠の欠けは不合格 | P3、I2、I4 | 実機（Player と desktop の操作） |
| AC13 | `LaunchPlayableUnitsCloseDuringPrefetch`（取得元は loopback の HTTP だけ。操作なし）。AC12 と同じ選択で、server は対象の file の応答を body の 1 byte の後で止める。test は server の記録に対象の file の `stall-start` の行を観測した次の操作で、初回 Scene の行から 60 秒以内に閉窓を要求し、`closeMessageSent=true` を記録する。同じ `remote`・`path` の `client-closed`・`released`・`closed` が閉窓要求より前にあれば不合格。Player は閉窓の要求から 120 秒以内に正常終了（終了コード 0、強制終了なし）し、Player の log に `[AppInit] Application quitting.` が在り、その行より後に Error 以上の行と `[ContentUnits]` の失敗の行が無い。終了の後の cache の installed は、bootstrap の組と、索引で対象より前に在る単位（先読みが済んだ物）だけで、対象の単位は無い。`staging/` に残った物が在れば名前を記録する（合否には使わない） | P5、I3、I4 | 実機（Player） |
| AC14 | 単位の key なしで `LaunchPlayable` と `LaunchSmoke` を流す。どちらも timeout・強制終了なしで exit 0。playable は `from=directory` で登録し、起動から 120 秒以内に baked の identity の初回 Scene に着き、そこから閉窓要求を出す前に 60 秒の生存を確認する（`survivedObservation=true`）。閉窓要求から 120 秒以内に終了し、smoke receipt は出さない。smoke は起動から 300 秒以内に自発終了し、schema 2、`succeeded=true`、`stage=completed` の receipt に `completedStages` の `ui-common-ready` → `content-directory-registered` → `first-scene-stable` → `fixture-loaded` → `fixture-instantiated` → `fixture-behavior-verified` → `fixture-destroyed` → `fixture-handle-released` → `first-scene-unloaded` → `content-directory-closed` と完全に一致する。両方の Player の log に `[ContentUnits]` と `[AppInit] Content resolution:` の行がなく、game の log に `Start blocked` の行が無い | I1 | 実機（Player） |
| AC15 | Phase B の commit が変える file の集合（`git diff --name-status <base>...<head>`）が、§3 の表の file、新規の file の `.meta`、本書、`docs/README.md`、§0 の harvest 先の文書の中に収まる。§3 の Editor driver 7 本の差分は、各 file の先頭の説明コメントの中だけに収まる。I6 の 3 つの folder の path が集合に無い。3 つの定数の宣言の行（`BuildContentCoordinator.cs` の `TargetName`、`ContentCacheDamage.cs` の `SupportedTarget`、`AbstractApplicationInitializer.cs` の `ContentDirectoryTarget`）が base と head で同じ | I6 | 機械検査 |
| AC16 | 単位の取得元や Player を使わず、Ready 状態の Title の押下処理を偽の待ち口と計時で駆動する。(a) 120 秒が計時に渡り、待機中に偽の期限を発火すると `Start blocked: content is not ready (status=Canceled kind=None)` が 1 回出る。失敗の字幕へ移り、遷移は 0 回。次の押下を受けられる。(b) 待機中の連打では待ち口・期限の登録・`Start requested.` が各 1 回のままで、遷移は 0 回。(c) PreUnload または直接の Dispose で待つ token が取消済みになり、その後の偽の完了から log・字幕の変更・遷移を出さない。停止を重ねても安全で、Title の source は停止時、押下ごとの source は待機処理の終了時に解放する。(d) PreUnload 前に `Self.IsAvailable=false` になり token はまだ有効な場合にも、遅れて届く失敗から log・字幕の変更・遷移を出さない | I9 | SampleGame EditMode |

- ここでは答えない問いと所有する後続スライス: どれも [PLAY_CONTENT_RESOLUTION_PROGRAM.md](PLAY_CONTENT_RESOLUTION_PROGRAM.md) §8 の S4-5 の行と「S4-5a から移送した入力」が持つ。
  - 次に進める物: exe と content の表現・script の互換を登録の前に確かめる契約。開発・検証に限った今の承認を外す前提になる。
  - Windows の Player で進められる物: 単位の base への上書きと Editor の起動口、native の SHA-256、Player が持つ cache の根と回収、失敗の報告の文の Player 向けの書き分け、場面ごとの門と進みの量の公開、先読みの間の frame への影響の計測。
  - Windows で設計できる物: 環境変数に依らない設定の渡し方、target の固定の解消。
  - 実の LAN が要る物: 別の PC の取得元から Player が取る事。
  - 端末か toolchain が要る物: Android・iOS の Player（cache の置き場と lock、baked の `StreamingAssets`、設定の受け渡しと転送、ARM64 の build、cleartext の制限、大文字小文字を区別する file system、GPU と shader variant、suspend と kill）。置き場は S4-5 の行と §9.1 の表の S4-5 の行で、着手の時期は owner が決める。この slice の口と SampleGame の流れは platform に依らない code で書き、端末で変わるのは取得と cache の側である。
  - Scene System へ送る観察: AddTo が失敗した遷移は from を失ったまま終わる。content に限らない形である。この slice の後は、既存 Editor driver の押下を含む SampleGame の通常の単位起動では、取得に失敗した時点で Title が遷移を止める。Scene System 側で失敗した遷移の後に game が戻る先の契約と、古い Scene を外す前に入る Scene の分だけを揃える段は [SCENE_SYSTEM_PROGRAM.md](SCENE_SYSTEM_PROGRAM.md) の入力にする（Phase D で移送する）。
  - Editor の実データ上書きは、Title から残り全単位を追加する経路を未確認のまま親 program へ送り、Editor の単位と上書きの経路を次に検証するときに扱う。観察するのは押下後の残りの登録、季節の Stable、`Result` の候補が引き続き上書きであること。
- スライス分割の判断:
  - 先読み（P1・P2）と、待つ口と失敗（P3・P4）を分けない。同じ Player の build・publish・driver を使い、先読みだけでは「取れなかった時」が今のまま（Scene の無い画面）で残る。待つ口だけでは、押してから全部を取る待ちになり、Title に居る時間を使えない。2 つで 1 つの利用者の体験（Title の間に取り、入る時に待たず、取れなければ Title に残る）である。worker・HTTP・検証が IL2CPP で動く事は S4-5a が要求の組で示していて、先読みで変わるのは意図と、登録に渡さない事だけなので、先読みだけの slice に Player の build をもう 1 回払う価値は無い。
  - 遷移の中で止める形（AddTo の前に取得を済ませる段を遷移に足す）は、設計としては正しいが、この slice では採らない。遷移の順と失敗の後の状態は Scene System の program が持ち、今 SS-5 の前で動いている。待つ口を遷移の外に置けば、Scene System を変えずに同じ結果（古い Scene を外す前に取得が済む）になる。代わりに、game が求め忘れれば今の経路に入る（目的の 3 つ目の項）。
  - 取消で走っている取得も止める形（待つ口が自分の組を持ち、上限切れで HTTP の読みを切る）は採らない。供給の「止めるのは停止だけ」の規則と、合流した他の待ち手を守る数え方と、組の新しい終わりの状態が要り、供給の最も繊細な所に並行の欠陥を入れる。得るのは「応答の途中で取得元が直った時」だけである。止まる取得元では期限（約 30 秒）が型のある失敗を上限より先に返し、遅いが健全な取得元では、続きを保つ方が 2 回目の押下に有利である。
  - 待つ API を持たずに、先読みを「取得して登録する」に変え、状態（準備中・揃った・失敗）と再試行を公開する形は採らない。失敗が押す前に見える点は良いが、先読みの契約（登録しない、追い出さない、1 回だけ）を書き直し、公開面（状態、通知、再試行）が広がり、合否に人の目視が要る。
  - 上限切れ（P4 の取消）を実機の case にしない。取消は待ち手 1 つを外すだけの platform に依らない code で、offline の AC4 が保留点で決定的に確かめる。実機が答えるのは、IL2CPP の `HttpClient` で応答と無通信の期限が働くか（AC12）と、取得の最中の終了（AC13）である。
  - スパイクにしない。供給・先読み・期限は Editor で実証済みで、足すのは呼び出し 1 つと薄い口 1 つである。分からないのは実行時の事実で、判定 C の実機の case が答える。
- 判定定義: GO は AC1〜AC16 の全ての合格。NO-GO は 1 つでも不合格。CONDITIONAL ACCEPT は定義しない。
- 停止規則: 進める最低条件を満たし、現在の問いに致命的な反証がなければ GO で終了する。最低条件未達のまま終了しない。
- A3 後の例外承認: なし
- 決定記録: §5.1 の revision 2 の採否。
- 本文へ転記した実装制約:
  - 待つ口は 1 つの公開の型 `ContentReadiness` で、公開の操作は `EnsureAllAsync(CancellationToken)` の 1 つである。`UniTask<ContentReadiness.Result>` で返す。結果は game 側の差し替えでも構築できる readonly struct とする（`Status`: `Ready`・`Failed`・`Canceled`、`FailureKind`: `None`・`Unreachable`・`NotFound`・`Integrity`・`Stopped`・`Other`、`Failure`: 元の例外。例外の無い失敗では null。`Ready` と `Canceled` は `FailureKind=None` で `Failure` は null）。取得の失敗、取消、供給の停止、供給の無い単位の session（`Other`）のどれでも投げない（Title は結果を await し、押下 handler から起動した処理の内部で扱う）。進みの量と単位の名前の専用メンバーは設けず、結果の `Failure` は既存例外の診断情報を保持する。供給の型は internal に留める。
  - `EnsureAllAsync` は Unity の main thread で呼ぶ。単位の session では、最初と各要求の await の後に同じ session の受付と供給の停止を確かめ、全登録済みの経路でも停止を `Ready` にしない。登録済み一覧と停止を読んだ時点が `Ready` の判定時点である。待ち手の取消で await が終わった時は `Canceled` とし、その後の停止で上書きしない。供給の停止で待ちが終わった時、または巻き戻し失敗で session が受付を閉じた時は `Failed` / `Stopped`。停止していない単位 session の呼び出しでは、次の要求を出す前と `Ready` を返す前に呼び手の取消を確認する。入口では停止、呼び手の取消、登録済みの順で判定する。単位でない session の即時 `Ready` は AC1 のとおり。
  - `EnsureAllAsync` は、索引の順に、未登録の単位ごとに既存の `EnsureRegisteredAsync(unit, token)` を待つだけにする。供給に新しい経路（全部をまとめる組、新しい取得の意図、組ごとの取消）を足さない。最初の失敗で止まり、残りは試さない。取消後はこの呼び出しから次の単位を要求しない。既に供給へ渡した要求は、列にいる間も従来どおり供給が処理する。
  - 口は session を呼ばれた時に読む（作る時に掴まない）。initializer は口を `CreateSceneFactory` より前に作り、protected な property で host に渡す。factory の時点で session がまだ無い起動の形でも、呼ばれた時の session で答える。session が無い時と単位でない session の時も null にせず、`Ready` を返す（game の code が起動の形で分岐しない）。
  - 分類は、取得の結果が持つ `ContentExhaustedClass` を例外に持たせて読む。失敗した単位を選ぶ式は報告の文を作る所と 1 つにする（2 つ書かない）。報告の文字列を解析しない。供給と session が稼働中で、取得元の尽きた印が無い失敗（容量の不足、lease の中の検証、受付を閉じずに終わった追加の区間）は `Other`。停止によって放棄した組は `Stopped`。
  - 遊べる Player の先読みの開始は、Editor の経路と同じ条件（単位の session の時だけ）と同じ呼び出しを `LoadPlayerFirstSceneAsync` の後に置くだけにする。`StartPrefetch` と供給の先読みの規則を変えない。
  - `GameSceneFactory` と `TitleScene` の既存の直接生成経路を保つ。`AppInitializer` の経路は待つ口を必ず注入し、引数を渡さない既存のテスト用直接生成は今までの単位を使わない動きとする。既存の asmdef 参照で `OneStarMaker.Runtime` の型を渡せる。 `AppInitializer` は `GameSceneFactory` に待つ口を渡し、factory が `ContentReadiness.EnsureAllAsync` を `Func<CancellationToken, UniTask<ContentReadiness.Result>>` として Title に渡す。Title は具象の待つ口を保持しない。
  - SampleGame の Title は、「スタート」で遷移を出す前に待つ口を待つ。上限は定数 120 秒で、新しい config の key を足さない。押下ごとに Title の token とリンクした source を作り、`Action<CancellationTokenSource, TimeSpan>` に同じ source と 120 秒を渡す。既定実装は渡された期間を `source.CancelAfter(timeout)` に設定する。テストはこの処理を、渡された source と期間を記録して任意の時点で `Cancel` する処理に替える。時計や寝待ちに依存せず、取消は token への通知のみ。log・字幕・遷移は呼び出し元の main thread で扱う。`OnPreUnLoadedImpl` と `Dispose(bool)` の両方から冪等に Title 側の受付を閉じて取消を通知する。shutdown は通常の unload を通らず `SceneDirector.Dispose` から `SceneBase.Dispose` へ進む。待機継続は解除前に取得した token を確認し、取消後は破棄済みの表示・logger・遷移に触れない。Title の取消 source は停止処理が取得・取り外しを一度だけ行い、取消後に解放する。押下ごとの linked source と timer は待機側が終了時に一度だけ解放する。待つ間と揃わなかった時は、既存の subtitle の表示（`TitleViewModel.SubtitleText`）に 1 行出す（UXML と Scene の asset を変えない）。待つ間の押下は捨てる。未完了の待ちにだけ準備中の字幕を出し、同期で `Ready` が返る起動の字幕は今のままにする。待ちの後は Title の取消と `Self.IsAvailable` を全ての結果の副作用より先に確認する。通常 unload は PreUnload の前に `IsClosing` を立てるため、既に退場中なら失敗の log・字幕にも進まない。揃った時は `SceneFlow.CanStartSwitch` を確かめ直してから遷移を出す。揃わなかった時は遷移を出さず、次の押下を受け付ける。容量不足は既存診断を `Failure` に残して `Other` とし、専用の公開値や失敗別の操作は追加しない。SampleGame の字幕は共通で、分類は log に記録する。`Stopped` や恒常的な容量不足は同じ条件での再押下では解消しない。
  - Title の UI handler は待機処理を起動する。処理は private の `UniTask` として完了を待てる形にし、AC16 が同じ入口を呼ぶ。テスト用の公開操作は追加しない。
  - game の log の行は判定が読むので文言を固定する。`Start requested.`（今の文言。待ちを始める押下の時だけ出す。捨てる押下では出さない）、`Start blocked: content is not ready (status=<Status> kind=<FailureKind>)`（Warning）。単位でない起動では待つ口が同期で `Ready` を返すので、行の並びは今と同じである。
  - 実機の case は S4-5a と同じく、case ごとの新しい cache root（bootstrap の組だけ）、取得元の全体の 2 倍以上の `content:unitDiskBudgetBytes`、`content` を空にした Player の写しを使う。待ちは全て有限の期限を持ち、期限切れを合格にしない。server の `program.json` の書き替えは、別名に書いてから置き換える（server は request ごとに読むので、半端な file を読ませない）。
  - S4-5a の driver（`tools/s45a-player-units.ps1`）の冒頭の説明に、単位の case の AC5・AC6・AC9 の読みは S4-5a の時点の物で、今の読みは新しい driver が持つ事を書く。S4-5a の case の code は変えない。
  - §3 の Editor driver 7 本は冒頭の説明だけを更新し、単位の Play での押下後の観測を取り直す際は S4-5b より前の記録と同じ合否の読みを使えないことを明記する。旧条件を取り直す時は各実測の記録にある head を使う。AC15 が許すこの 7 本の変更は説明コメントに限る。
  - 互換の case や fallback、使わない引数、Player 用の新しい config の key、Player の起動の製品の口を足さない。
- 未決事項: なし。凍結した判断は次のとおり。
  - Framework に game が呼ぶ公開の口を 1 つ足すべきである。取得の待ちに上限を付けられるのは token を持つ呼び手だけで、遷移の中の取得は誰も取り消せない。口が無ければ、game は「取れなかった時に画面を残す」を書けない。
  - 門の粒度は「残り全部」にすべきである。host と game は単位を知らないという今の契約を保て、遊んでいる最中に取得元へ行く場面が無くなる。場面ごとの門は、content が大きくなって全部を先に取れなくなった時の後続で、その時の置き場は遷移の中である。
  - 上限切れは待ちだけを止めるべきである（走っている取得は止めない）。理由は上の「スライス分割の判断」の 3 つ目。

## 3. 責務マップ

| file（base の行数） | 責務と変更 | 所有・寿命・依存・公開面 | 予想増分と警報 |
|---|---|---|---|
| `unity/Assets/OneStarMaker/Scripts/Runtime/ContentResolution/ContentReadiness.cs`（新規） | 登録した directory の session の残りの単位が全て登録済みになるのを待つ口と、その結果の値。orchestration だけで、取得・検証・登録は供給が持つ | 状態を持たない（session を読む口だけを持つ）。寿命は initializer と同じ（App）。入力の依存は `ContentDirectorySession`・`ContentUnitSupply`（同じ assembly の internal。同じ namespace の `RegisteredUnitsProvider` が既に持つ向き）。公開面は型 1 つ、操作 1 つ、結果の値と 2 つの enum。置き場の理由: host が initializer から受け取る content の公開の型（`ContentRequestLoader`）と同じ folder と namespace。`Directory/` の型は全て internal なので、そこには置かない。供給を待つ既存の 3 つの呼び手とは選ぶ単位が違う（未登録の全部）ので、数行の loop を共有しない | 110〜150。警報なし |
| `unity/Assets/OneStarMaker/Scripts/Runtime/BuildContent/ContentUnitSupply.cs`（781） | 取得の失敗の例外に、取得の結果の分類（`ContentExhaustedClass`）を internal の値として持たせる。供給の動きは変えない | 今のまま | +5〜10。500 行の警報は既に出ている。非分割妥当: 足すのは例外の値 1 つ |
| `unity/Assets/OneStarMaker/Scripts/Runtime/BuildContent/ContentUnitSupplyRecords.cs`（284） | 失敗した単位の分類を選ぶ式を 1 つの internal の口にし、報告の文と例外の値の両方がそれを使う。報告の文は変えない | 今のまま | +5〜8 |
| `unity/Assets/OneStarMaker/Scripts/Runtime/Bootstrap/AbstractApplicationInitializer.cs`（1565） | (a) 待つ口を `CreateSceneFactory` の前に作り、protected な property で渡す。(b) 遊べる Player の初回 Scene の後に、単位の session なら先読みを始める | 所有と寿命は今のまま。公開面は protected な property 1 つ | +15〜25。警報は既に出ている。非分割妥当: 起動の分割は `RUNTIME_REFACTOR_CONTENT_DIRECTORY_STARTUP.md` が持ち、この slice は呼び出しを 2 つ足すだけ |
| `unity/Assets/SampleGame/DependOnAll/AppInitializer.cs`（475） | 待つ口を `GameSceneFactory` に渡す | host | +3〜5 |
| `unity/Assets/SampleGame/DependOnAll/GameSceneFactory.cs`（148） | 待つ口のメソッドを delegate として `TitleScene` に渡す | host | +5〜8 |
| `unity/Assets/SampleGame/OutGame/Title/TitleScene.cs`（109） | 「スタート」で、待つ口を上限つきで待ってから遷移を出す。待つ間と揃わなかった時の表示と log。Title の寿命の取消 | Scene（Title）の寿命。通常 unload と論理破棄の両方で待ちを取り消す。待つ delegate、期限の設定、linked source、結果の UI／遷移反映を結ぶ。開始と終了は既存の Scene の hook に従う | +55〜75。50% 増加の警報。押下の判断と解除処理はともに Title の待機の寿命を持つため Title 内に置く |
| `unity/Assets/SampleGame/OutGame/Title/TitleViewModel.cs`（29）・`TitleView.cs`（124） | subtitle に状態の 1 行を出す口 | 表示 | +10〜20 |
| `unity/Assets/OneStarMaker/Tests/Editor/Build/Units/ContentReadinessTests.cs`（新規） | AC1〜AC8 の case（`UnitDemandHarness`・`ScriptedUnitOrigin`・上書きの起動の足場の上） | test | 300〜400 |
| `unity/Assets/SampleGame/Tests/Editor/OutGame/TitleStartReadinessTests.cs`（新規と `.meta`） | AC16 の時間切れ、連打、PreUnload、Dispose、PreUnload 前の退場開始 | 既存 `SampleGame.Tests.Editor`。待つ delegate と期限設定を差し替え、log・字幕・遷移を観測する。Unity Scene のロード、`AssetDatabase`、Network は使わない | 180〜280 |
| `unity/Assets/SampleGame/Tests/Editor/Build/PlayerUnitEndToEndTests.cs`（308） | `[Explicit]` の Player の case を 3 つ足す（AC10・AC11 の `LaunchPlayableUnitsPrefetchHuman`、AC12 の `LaunchPlayableUnitsStallRecoverHuman`、AC13 の `LaunchPlayableUnitsCloseDuringPrefetch`）。AC12 と AC13 の準備は S4-5a の対象の選び方を使い、AC12 の起動の case が server の規則を 2 回書き替える。case は server の記録の path を driver から受け取って読む | test | +170〜220。この範囲の上限で 500 行を超えるため、S4-5b の観測を下の別 file に置く |
| `unity/Assets/SampleGame/Tests/Editor/Build/PlayerUnitEndToEndTests.Readiness.cs`（新規 partial と `.meta`） | S4-5b の 3 case の起動後の観測、規則の切り替え、期限と raw record の保存。準備は既存 fixture と共用 | Editor test。case ごとの Player と loopback server の原記録を読む。実行・終了管理は既存の `PlayerProcessRun` | 上の 170〜220 行の内訳 |
| `tools/s45b-player-readiness.ps1`（新規） | 判定の process の列。S4-5a の driver と同じ基盤の scenario で、合否は判定しない。`-Only` を持ち、単位用の Player の写しを独立の case にする（S4-5a の実装レビューの非阻害の指摘を入れる） | 検証の driver。基盤と server は変えない | 240〜300 |
| `tools/s45a-player-units.ps1`（204） | 冒頭の説明に、単位の case の読みが S4-5a の時点の物である事を書く。動きは変えない | 検証の driver | +2〜3 |
| `tools/s43b2-lan-cross-machine.ps1`（1134）、`tools/s43b4-lan-outage.ps1`（632）、`tools/s43c2-cache-repair.ps1`（373）、`tools/s43c3-cache-retention.ps1`（503）、`tools/s44b5-samplegame-units.ps1`（334）、`tools/s44b6-samplegame-prefetch.ps1`（378）、`tools/s44b8-samplegame-overlay-play.ps1`（516） | 冒頭の説明に、単位の Play で Title を押した後の従来の観測が各スライスの時点のものになることを書く | 既存の Editor 検証 driver。各 driver が既に持つ手順と説明を同じ file に置く | 各 +2〜4。500 行を超える file は既存。説明のみのため分割しない |

docs（13 章、04 章、実測の事実、親 program）は Phase D の harvest で変える。

## 4. 実装計画

- 変更対象: §3 の表の file。
- 順序: (1) AC1〜AC8 と AC16 の EditMode テストを書く。(2) 分類を選ぶ口、例外の値、`ContentReadiness`。(3) initializer の 2 つの呼び出し。(4) SampleGame の Title の流れ。(5) Player の case と driver。(6) XML doc と code の comment。Phase B の Unity 確認は Editor のコンパイルまで。EditMode テスト実行、Player build、publish、起動は判定 C が行う。
- Phase B から Phase A へ差し戻す条件:
  - 既に cache に在る単位の要求が取得元へ行く（AC2・AC11 が成り立たない）。「揃った後は取得元へ行かない」が崩れるので、口の意味を決め直す。
  - 待つ口を足すのに、供給か `Distribution/` か `SceneSystem/` の動きを変える必要がある。
  - Title の表示に UXML か Scene の asset の変更が要る。または AC16 を既存の asmdef と fixture の上で観測できず、製品の公開面や Scene System の変更が要る。
  - AC12 の条件（先読みの失敗、要求の失敗、分類）を既存の log の欄と server の記録で示せない。
  - 上書きを重ねた session で、起動の組の外の単位の追加が `EntryAmbiguous` で拒まれる（AC8 が成り立たない）。I8 の前提（起動の組の導出）が崩れているので、Editor の単位の Play の門の範囲を決め直す。
- 対象外を維持する方法: AC9 と AC15 の機械検査。`ContentReadiness` は `EnsureRegisteredAsync` を呼ぶだけで、供給の列・合流・取消の規則に手を入れない。

## 5. テストとレビュー計画

- 単体テスト: AC1〜AC8（`ContentReadinessTests`）と AC16（`TitleStartReadinessTests`）。既存の `ContentUnitDemandTests`・`ContentUnitPrefetchTests`・`ContentUnitSupplyFailureReportTests`・`ContentUnitOverlayStartupTests` は変えずに通す。
- 差し戻し中の起点 `-Filter`: `ContentReadinessTests|ContentUnitDemandTests|ContentUnitPrefetchTests|ContentUnitSupplyFailureReportTests|ContentUnitOverlayStartupTests|TitleStartReadinessTests`
- 判定必須テスト（GO 候補 head）:

| 条件 | test の完全名または証拠 |
|---|---|
| AC1 | `OneStarMaker.Tests.Editor.Build.Units.ContentReadinessTests.NoUnitSession_IsReadyWithoutSupply` |
| AC2 | `…ContentReadinessTests.EnsureAll_RegistersEveryUnitInIndexOrder_AndLaterRequestsStayLocal` |
| AC3 | `…ContentReadinessTests.EnsureAll_ReturnsFailureKind_AndStopsAtTheFirstFailure`（届かない・持っていない・不一致の 3 例）、`…ContentReadinessTests.EnsureAll_SucceedsAfterTheOriginIsRepaired`、`…ContentReadinessTests.EnsureAll_ReturnsOther_WhenBudgetCannotHoldAllUnits` |
| AC4 | `…ContentReadinessTests.Cancel_StopsOnlyTheWait_AndTheNextCallContinues` |
| AC5 | `…ContentReadinessTests.EnsureAll_FetchesAfterThePrefetchHalted` |
| AC6 | `…ContentReadinessTests.EnsureAll_WaitsBehindARunningPrefetch` |
| AC7 | `…ContentReadinessTests.StoppedSupply_IsFailedStopped_NotCanceled`（未登録あり・全登録済みの 2 例）、`…ContentReadinessTests.StopWhileWaiting_ReturnsStopped_UnlessCallerCanceledFirst`（停止・呼び手取消のそれぞれが先着する 2 例） |
| AC8 | `…ContentReadinessTests.EnsureAll_AddsTheRestAfterTheOverlay` |
| AC9・AC15 | 機械検査（下） |
| AC10〜AC14 | 実機の case の原記録と判定 C の照合 |
| AC16 | `SampleGame.Tests.Editor.OutGame.TitleStartReadinessTests.Timeout_BlocksWithoutSwitching_AndAllowsRetry`、`…TitleStartReadinessTests.DuplicateStart_DoesNotStartAnotherWait`、`…TitleStartReadinessTests.UnloadOrDispose_CancelsWait_AndIgnoresLateResult`（PreUnload と Dispose の各経路に遅れた Ready・Failed）、`…TitleStartReadinessTests.ClosingBeforePreUnload_IgnoresLateFailure` |

  限定 run の filter は上の起点と同じ。namespace は既存の同じ folder の test に合わせる。
- AC3 の容量 fixture は、既存の `UnitDemandHarness.Start` と容量不足の test と同じく、保持したい単位と索引を先に cache に置き、その使用量を予算にする。要求の失敗 log は 2 回を予期する。登録済みの保持と、後続要求の容量不足を確認する。
- AC16 の足場: `HpGaugeScriptViewTests` と `OutGameBackgroundControllerTests` と同じく、テストだけで Scene と View を生成し、既存の非公開 member に reflection で接続する。実際の `TitleView` に合成 root の Label を結び、`SceneBase` の `_self` と `_transitions` には公開契約 `ISceneInstance`・`ISceneTransitions` の fake を設定する。logger は記録用 `ILoggerFactory`。本番と同じ押下処理に入り、`UniTaskCompletionSource<ContentReadiness.Result>` で完了順を制御する。fixture では Title の source と、計時へ渡した linked source を捕捉する。取得済み token の取消と source の `Token` 取得が解放後に拒まれる事を別々に観測する。通常時の繰り返し停止に加え、解放箇所が各所有者に 1 箇所である事を実装レビューで確かめる。`Dispose()` は公開入口、PreUnload は既存の hook を使う。退場開始の例では fake の `IsAvailable` だけを落とし、token が有効な間に `Failed / Unreachable` を返す。実時間の待機は行わない。
- 誤った実装の patch（patch の file は判定 C の担当が言明から書く）:

| ID | 言明 | 落ちる条件と test |
|---|---|---|
| M1 | 単位でない session で待つ口が供給を探して例外を投げる | AC1 `NoUnitSession_IsReadyWithoutSupply` |
| M2 | `EnsureAllAsync` が最初の 1 単位だけを揃えて `Ready` を返す | AC2 `EnsureAll_RegistersEveryUnitInIndexOrder_AndLaterRequestsStayLocal` |
| M3 | 取消で供給の `Stop` を呼ぶ | AC4 `Cancel_StopsOnlyTheWait_AndTheNextCallContinues` |
| M4 | 分類を全て `Other` にする | AC3 `EnsureAll_ReturnsFailureKind_AndStopsAtTheFirstFailure` の 3 例 |
| M5 | 最初の失敗の後も残りの単位を試し、最初の失敗を返す | AC3 `EnsureAll_ReturnsFailureKind_AndStopsAtTheFirstFailure`（`u2` が登録され、取得元の記録に `u2` が在る） |
| M6 | 供給の停止の取消を `Canceled` で返す | AC7 `StopWhileWaiting_ReturnsStopped_UnlessCallerCanceledFirst` の供給停止が先着する例 |
| M7 | 全単位が登録済みなら供給の停止を確認せず `Ready` にする | AC7 `StoppedSupply_IsFailedStopped_NotCanceled` の全登録済みの例 |
| M8 | Title で待機完了後、結果の副作用を出す前の `Self.IsAvailable` の確認を外す | AC16 `ClosingBeforePreUnload_IgnoresLateFailure`。token は有効のままなので、退場中に blocked の log または失敗の字幕が出て赤になる |

  実機だけが落とす patch は使わない。AC10〜AC13 の合格の証拠は、起きた事の行（先読みの成功の行、blocked の行、2 つ目の `Start requested.`、止めた応答の最中の終了）を含み、足していない実装では出ない。
- 全回帰ゲートの適用除外: なし
- 全回帰ゲートの実行条件: `-WithGraphics`
- 統合・Unity テスト: 実機の case（下）。
- 操作・実行時・目視条件の検証経路（driver `tools/s45b-player-readiness.ps1`、新しい RunId）:
  1. `BuildPlayable`（S4-5a と同じ）。別の case で、`content` を空にした単位用の Player の写しを作る。
  2. 単位の publish（`SampleGameUnitReleaseBatch`、`-osmPurpose spring-full`、run 固有の取得元の root）。結果 file の revision と索引の digest を取得元の head と索引の実 bytes に照らす。
  3. AC10・AC11: 新しい cache root に `AcquireBootstrap`。模擬の server を規則なしで loopback に起動し、ready を確かめてから `LaunchPlayableUnitsPrefetchHuman`。test は初回 Scene の行の後、bootstrap の外の全ての単位について先読み成功の行と server の対応する GET の完了記録を待ち（初回 Scene から 300 秒）、cache の一覧を `prefetched.json` に残す。実行担当は `prefetched.json` を見てから、Title の画面を保存し、空の `click` を置いた直後に「スタート」を 1 回 click する。`observed.json`（`Player ready`）の後、InGame の画面を保存し、全ての `supply start` の終わりを確かめて空の `close` を置く。
  4. AC12: 新しい cache root に `AcquireBootstrap`（止める対象を選んで準備の record に書く）。driver が server の規則を「対象の file を head の前で止める」にして起動し、ready を確かめてから `LaunchPlayableUnitsStallRecoverHuman`。test は対象の単位の先読みの失敗の行と、head の前の停止に対応する `client-closed` を待ち（120 秒）、`program.json` を「対象の file を 1 byte の後で止める」に置き換えて `prefetch-failed.json` を残す。実行担当はそれを見てから、空の `click` を置いた直後に「スタート」を click する。test は game の log の `Start blocked` の行を待ち（click から 90 秒）、同じ batch の失敗の終端と報告および (2) の `client-closed` が揃うまで待つ（click から最大 120 秒）。揃ってから `program.json` の規則を空に置き換えて `blocked.json` を残す。実行担当はそれを見てから Title の画面を保存し、空の `click2` を置いた直後に「スタート」をもう 1 回 click する。規則の置き換えは準備側で時刻とその版を保存する。server の止まりと切断は `remote`・`path` で対応を付け、別の request を流用しない。`observed.json`（`Player ready`）の後、空の `close` を置く。
  5. AC13: 新しい cache root に `AcquireBootstrap`。driver が server の規則を「対象の file を 1 byte の後で止める」にして起動し、`LaunchPlayableUnitsCloseDuringPrefetch`。test は server の記録の `stall-start` の行を待ち（初回 Scene の行から 60 秒）、閉窓を要求して終了を待つ（120 秒）。`EnvironmentFor` では、この操作なしの case も HTTP 専用にする。閉窓要求の UTC と server の同じ接続の原記録を保存する。操作は無い。
  6. AC14: `LaunchPlayable`、`BuildSmoke`、`LaunchSmoke`（S4-5a と同じ）。
  - 担当: 判定 C の実行担当（Unity と Player の build・起動と desktop の操作ができる Windows の環境）。保存する証拠は case ごとの起動の引数、渡した key、索引と manifest、cache の一覧（起動の前、`prefetched`、終了の後）、click と閉窓の UTC、期限と実測の時刻、未抽出の Player の log と game の log、server の規則の各版と `requests.jsonl`、保存した画面。
- 未知の操作経路の疎通結果と、必要な検証支援・確認地点: 次は source から読んだだけで、Player では未確認。全て Unity の build を要するので、初回確認は判定 C の実行担当が行う。
  - IL2CPP の Player で、先読みの worker が Title の表示と並んで走る事（AC10）。frame への影響は測らない（後続）。
  - IL2CPP の `HttpClient` で、応答の期限（head の前の止まり）と無通信の期限（body の途中の止まり）が働いて、止まった読みが終わり、接続を手放す事（AC12 の (1) と (2)）。Editor の Mono では約 31 秒と約 35 秒だった。Player で終わらなければ AC12 は期限切れで不合格になり、§4 の差し戻しではなく、取得口の Player での問題として親 program へ送る。
  - 取得の最中の終了（AC13）。Editor の Play の停止では、止まる server に先読みが当たっている間の停止から約 2 秒で接続が 0 になり、`staging/` は空だった（実測の事実の S4-3b-4 の項）。Player の終了は同じ停止の経路（`Application.quitting` → `ReleaseAll`）を通るが、未実行。
  - game の log（ZLogger）が行を file に出す遅れ。AC12 の 90 秒はこの遅れを含む。S4-5a の `Player ready` の待ちは同じ読み方で通っている。
  - desktop の操作で「スタート」を click する経路。S4-5a の AC6 の最初の run は操作画面を取得できず click の期限に達した。実行担当は判定の run の前に、単位の key の無い Player で click の経路を 1 回確かめる（合否には使わない）。
- 人間の判断が必要な条件と合意した担当・証拠の受け入れ方: なし（保存した画面は観察の記録で、合否は log と記録で決める）
- 高コスト証拠: Player の build 2 回（playable と smoke）と単位の publish 1 回、desktop 操作のある起動 2 回（click は合計 3 回）、操作の無い起動 3 回。期待する単位・manifest は索引と bootstrap の閉包から導く。installed の比較は identity と manifest bytes の SHA-256 の組で行う。server の `requests.jsonl` は `utc`・`path`・`remote`・`status`・`bytesSent`・`rule`・`event` を持つ。AC12 は 3 版の規則と書き替え UTC を保存する。Player の log 内は行順、game の log と server の記録は UTC、Player の log と操作境界の照合は case が各目印を観測した UTC とログ上の位置を使う。期限や証拠の欠けは不合格。
- 判定 C の照合 script の方式: 判定 C の offline 実行。入力は case ごとの Player の log、game の log、record、cache の一覧、server の記録。AC10〜AC14 の条件ごとに、観測の有無・順序・値・時刻を照合する。AC10〜AC14 ごとに全記録が揃う正例を 1 件置き、下記の各負例では対応する正例の記録だけを 1 箇所変える。試行が生成する script と record は破棄し、判定 C は凍結版から作り直す。
  - AC10: 合格の組（合格）、先読みの成功の行が 1 単位ぶん無い（不合格）、先読みの行の `registerCalls` が 1（不合格）、click の前に `kind=Request` の行が在る（不合格）、`prefetched` の一覧に単位が欠ける（不合格）、manifest の SHA-256 が索引と違う（不合格）、単位の GET が server の記録に無い（不合格）、300 秒の期限切れ（不合格）。
  - AC11: 合格の組（合格）、click の後に server の request の行が在る（不合格）、要求の行の `deliveredBytes` が 0 でない（不合格）、要求の行が単位を 1 つ覆わない（不合格）、`registerCalls=0` の成功の行（不合格）、`Player ready` が無い（不合格）、game の log に Error の行（不合格）、`Start blocked` の行（不合格）、終わりの行の無い `supply start`（不合格）、終了の後の cache が click の前と違う（不合格）。
  - AC12: 合格の組（合格）、先読みの失敗の行が無い（不合格）、先読みの失敗の後に `kind=Prefetch` の終わりの行が増える（不合格）、対象より後ろの単位の GET が 1 回目の click の前に在る（不合格）、`Start blocked` の行が無い（不合格）、blocked の `kind` が `Other`（不合格）、blocked の `status` が `Canceled`（不合格）、要求の失敗の組の `registerCalls` が 1（不合格）、1 回目の click と blocked の間に `Home → InGame 失敗` の行（不合格）、同じ間に `Player ready`（不合格）、blocked まで 90 秒を超える（不合格）、`status` 0 の `stall-start` が無い（不合格）、`status` 200・`bytesSent` 1 の `stall-start` が無い（不合格）、どちらかの `client-closed` が無い、または別接続の `client-closed` が在るだけ（それぞれ不合格）、2 つ目の `Start requested.` が無い（不合格）、2 回目の後に `Player ready` が無い（不合格）、2 回目の click より前の正常 GET が在るだけ（不合格）、終了の後の cache に単位が欠ける（不合格）。
  - AC13: 合格の組（合格）、終了コードが 0 でない（不合格）、120 秒の期限切れ（不合格）、`Application quitting` の行が無い（不合格）、その行の後に Error の行（不合格）、閉窓の要求が `stall-start` より前（不合格）、同じ接続の `client-closed` が閉窓より先（不合格）、強制終了で exit 0（不合格）、`closeMessageSent=false`（不合格）、終了の後の cache に対象の単位が在る（不合格）、bootstrap の単位が欠ける（不合格）。
  - AC14: 合格の組（合格）、playable の初回 Scene の identity が baked と異なる、playable の 60 秒の生存が欠ける、playable が smoke receipt を出す、smoke receipt の成功段階が欠ける、片方に `[ContentUnits]`、片方に `[AppInit] Content resolution:`、game の log に `Start blocked`、片方が強制終了で exit 0（それぞれ不合格）。
- 機械検査: AC9 は `ContentReadiness.cs` に対する `SceneSystem` の検索が 0 件。AC15 は S4-5a と同じ手順で file の集合を確認し、§3 の Editor driver 7 本の差分は先頭の説明コメント内に収まることも確認する。`pwsh tools/docs-audit.ps1`。
- A0/A1 主担当・モデル・ベンダー: Claude（Anthropic）。モデルの版は記録しない
- 独立レビュー・証拠の監査の担当・モデル・ベンダー: A2 は §5.1。C' はこの slice の Phase A・B・C と照合試行に参加しない Codex（OpenAI）の新規 session 枠を予約する。開始時に別系列の未関与担当を使えると確認できた場合はその担当を優先する。独立レビューと証拠監査は所定の blind 入力で行い、固定差分または証拠だけを渡す。
- 独立性の推奨（別系列）を満たせない場合の記録: Phase A で Claude と Codex を使用した。別系列が確保できなければ C' は `独立性制約あり`（Codex と Phase A の一部に共通の盲点がありうる）として、新規 session・入力固定・所見の隔離で独立させる。revision 2 の照合試行を実行した session はこの枠に充てない。

### 5.1 A2 の独立レビューと A3 の採否

A2 は 2026-12-24 に、主担当と同じ系列（Claude、Anthropic）の別 session 3 つが、互いの結果と主担当の議論を見ずに行った。入力は固定した file だけで、source は base commit（`65c834b3`）の、初稿を含まない checkout を読んだ。Unity は誰も実行していない。

| レビュー | 入力（SHA-256 の先頭 12 桁） | 結果 |
|---|---|---|
| アーキテクチャゲート | 初稿の全文（`208473717731`）と base の source | 阻害なし。重要 8 件、軽微 5 件。§1 の行番号は 1 件を除いて一致 |
| 目的レビュー | 目的と利用者の 2 行だけ（`3b924aaff5b6`） | 手段と成果の混在、「登録済み」「上限」の未定義、求めない遷移の扱いと上限切れの後の取得の扱いの欠け、利用者の行に範囲の制約が混ざる |
| 代替案レビュー | §1 と問いだけ（設計なし。`8d3f11cffaed`）と base の source | 3 案（薄い門、取消できる専用の組、待つ API の無い状態の公開）を出し、薄い門を 1 slice で選んだ。現況の誤解を招く記述 4 件 |

採否（主担当が指摘ごとに base の source を読み直して決めた）:

| 指摘 | 採否 | 本書の扱い |
|---|---|---|
| factory の時点で session が在るとは限らない（content を先に登録しない起動の形が在る） | 採用 | §1 の現況を直し、口は session を呼ばれた時に読む制約にした。差し戻し条件から factory の項を外した |
| AC12 の server の条件が (1) と (2) を区別できない（どちらも規則 0 番） | 採用 | `stall-start` の `status`・`bytesSent` と、同じ接続の `client-closed` で分けた |
| Title は Editor と共有で、Editor の単位の Play（上書きつきを含む）も門を通る | 採用 | §1 の範囲の制約、I8、AC8、差し戻し条件。上書きの後の追加が拒まれないのは起動の組の導出に依る事を I8 に書いた |
| S4-5a の単位の case と実測の読みが、先読みで過去の物になる | 採用 | §1 の現況、harvest、S4-5a の driver の冒頭の説明（§3） |
| `Canceled` が呼び手の取消と供給の停止を混ぜる | 採用 | I7、`Stopped`、AC7、M6 |
| 置き場の理由が誤り（供給を待つ呼び手は 1 つではない。`Directory/` の型は全て internal） | 採用（置き場は変更） | `ContentResolution/` の直下に置く。`Bootstrap/` に置く案は採らない: host が受け取る content の公開の型は `ContentResolution` の namespace に在り、`ContentResolution` から `Bootstrap` を呼ぶ向きを作らない。loop は共有しない（選ぶ単位が違い、数行） |
| M5 を AC3 が落とせない。AC4 の最後の節が fixture に依る | 採用 | AC3 は `group` を失敗させて `u2` が試されない事を見る。AC4 は保留した組の単位に限って言う |
| 失敗の経路の AC が 2 つ無い（先読みの最中の click、取得の最中の終了） | 採用 | AC6（offline）、AC13（実機、操作なし） |
| 先読みには始まりの行が無いので「先読みの仕事が始まらない」は観測できない | 採用 | AC12 (1) を、終わりの行が増えない事と、後ろの単位の GET が無い事にした |
| 分類を選ぶ式が `ContentUnitSupplyRecords.cs` に在り、§3 の表に無い | 採用 | §3 に足し、式を 1 つにする制約 |
| 未規定: 放棄された組、供給の無い単位の session、`Canceled` の時の `Failure` | 採用 | 実装制約（`Other`、投げない、null） |
| Title の寿命の取消、待ちの後の `CanStartSwitch` の確かめ直し、捨てる押下で `Start requested.` を出さない | 採用 | 実装制約 |
| `program.json` を半端に読ませない | 採用 | 実装制約 |
| 目的: 手段と成果を分け、「登録済み」と「上限」を定義し、求めない遷移と上限切れの後を書く。利用者の行から範囲の制約を分ける | 採用 | §1 の目的・利用者・範囲の制約 |
| 目的: 先読みが Title の操作や frame を妨げない事 | 不採用（後続へ） | この slice は測らない。後続の一覧と未知の経路に書いた。理由: 合否にできる計測の道具が無く、8.8 MB の content では差が出にくい |
| 目的: 待ちの間と失敗の時に画面に何が見えるかを Framework の契約にする | 不採用 | 表示は game の物。SampleGame は subtitle に 1 行出すが、合否は log で決める |
| 代替案: 取消で走っている取得も止める | 不採用 | 「スライス分割の判断」の 3 つ目。代替案レビュー自身も採らなかった |
| 代替案: 待つ API を持たない状態の公開 | 不採用 | 同 4 つ目 |
| 代替案: 門は遷移の中の段の代わりである事を明記する | 採用 | 「Scene System へ送る観察」と立場の 2 つ目 |
| 代替案: 取得が起きる遷移は Home → InGame で、Title は最後の再試行の場所である事 | 採用 | §1 の現況 |
| 代替案: 上限は待ちを止めるだけで、供給を空けない事を明記する | 採用 | 目的、`Canceled` の意味の制約 |
| 代替案: 先読みの最中に押した時、型のある失敗までの最悪の時間が 120 秒を超えないか | 採用（offline で読んだ） | UC1。HTTP は再試行せず取得元は 1 つなので約 60〜70 秒。Player での実測は AC12 が (2) の 90 秒だけを見て、先読みの最中の押下は実機で測らない |
| 段の順の出所は `SceneTransition.cs` の comment ではなく `SceneTransitions.cs` | 採用 | §1 の現況 |

A2 の誰も確かめられなかった事（凍結の判断の材料）: IL2CPP の実行時の全て（期限、接続の解放、worker と Title の並走、終了）、`spring-full` 以外の content、git の外の照合 script。上書きの後の追加が拒まれない事は、起動の組の導出の code と 13 章の記述から読んだだけで、この slice の AC8 は合成の fixture で確かめる（SampleGame の実の上書きでは確かめない）。

#### revision 2 の外部計画レビュー第 1 巡と採否

Codex（OpenAI）が Draft PR #343 の `9955e6ad4b67231c866372b4538dc42c45810a66` と base `65c834b3` の source を照合した。統合時点の `develop` は同じ base だった。PR 上に先行する外部所見は無かった。

| 所見 | 採否 | 確認した経路と反映箇所 |
|---|---|---|
| 全登録済みだと待つ loop が空になり、停止済みでも Ready を返しうる | 採用 | `ContentUnitSupply.EnsureRegisteredAsync` の登録済み即時経路は停止を確認する lock より前。`ContentDirectorySession.BeginStop` は受付を閉じる。main thread 呼び出し、停止と取消の扱い、呼び出し前と待機後の確認を §2 に固定し、AC7 に全登録済み経路と待機中の停止を足した |
| `GameSceneFactory` と `TitleScene` の既存呼び出しが新引数で壊れうる | 採用 | `GameSceneLoggingTests`、`OutGameBackgroundControllerTests`、VFX のテストから直接生成される。既存呼び出しの意味を保ち、実起動からの注入を明記した。asmdef は現行参照を使う |
| Phase B の compile 失敗の確認と EditMode 実行の境界が曖昧。観測用の分割先も AC15 の許可集合に無い | 採用 | §3 に partial の path と責務を足し、§4 を Editor のコンパイル確認と判定 C の実行に合わせた |
| AC12 の切断・回復が別の接続や前段の応答で成立しうる。AC13 は close の前に切断済みでも成立しうる | 採用 | 既存 server の `remote`・`path` と UTC、目印の観測位置で対応を固定。AC12 の回復 GET は再押下後とし、AC13 の閉窓時は接続が止まりの最中である事を照合する |
| AC14 が harvest 済みの AC10 と試行例の記述に依存し、単独で合否を読めない | 採用 | PR #305 の HANDOFF の判定を読み直し、playable と smoke の条件を AC14、合成例を §5 に転記した |

**独立した修正差分の確認。** Codex（OpenAI）の別 session が base `65c834b3` と HANDOFF 固定 copy（SHA-256 `1ff21a68e79ab6596fe9f57fb902150c3cd7fb10906f4e5ebd8f6b528bfbe302`）を読み、停止条件、公開面と依存、Title の寿命、実機の観測経路を再確認した。第 1 巡の所見・採否は渡していない。

| 所見 | 採否 | 確認した経路と反映箇所 |
|---|---|---|
| Title の待機が同期終了と通常退場の途中に表示・log を更新しうる | 採用 | `ReleaseAll` は SceneDirector の論理破棄から `SceneBase.Dispose` へ進む。通常退場では `IsClosing` の設定と PreUnload の間に ViewOut の await がある。§2・§3 に PreUnload と Dispose の両方での取消、継続の全結果に対する `Self.IsAvailable` の確認を追加 |
| 閉窓 UTC だけでは閉窓メッセージを送れた事を証明できない | 採用 | `PlayerProcessRun.RequestClose` は送信結果と時刻を別に保存する。AC13 に `closeMessageSent=true` の照合を追加 |
| 操作なしの終了 case が既存の Human suffix の条件から外れる | 採用 | §5 に AC13 の HTTP 専用環境を明示。directory の既存 fallback をこの case に渡さない |

停止と呼び手取消の先着判定、依存と既存コンストラクタ、規則切り替えと接続の記録について、再確認で他の阻害は見つからなかった。統合担当は上の修正差分を既存の `SceneLifetime.IsAvailable`、閉窓記録、fixture の分岐と照合した。変更は停止時の副作用を防ぎ、既定の実機条件に対応した観測を指定するものなので、同じ観点の再レビューは追加しない。

**改稿済みの目的欄の再レビュー。** Codex（OpenAI）の未関与 session に目的と利用者の原文だけを渡した（原文の SHA-256 `c2d7db54211ab61548766c5d069f5b0e6352f9b2aeb71a21c9d78dfbea2c356a`）。自動先読み、登録完了後のローカル要求、Title を維持した失敗・取消と再試行、門を呼ばない遷移の維持が必要との所見は §1・§2 の現案と一致した。単位の手選択、待ち上限の入力、専用の取消・再試行 UI、全遷移での門の強制は範囲外とする。目的と利用者の欄は revision 1 の原文を維持する。

#### 判定 C の照合の試行

統合を担当していない Codex（OpenAI）の別 session が、固定した HANDOFF copy（SHA-256 `59ed6c388d7a594ba12c0e4d5c76315472ad4976e555f2c9dcc198d7f6c1b282`）から、AC10〜AC14 の判定規則と証拠の読み方だけを抜き出して受け取った。試行の事前期待、所見、採否を渡していない。条件の記述が合否を示唆する場合はあるが、試行の case 別の正解は入力に含めていない。同じ系列の別 session のため独立性に制約がある。

固定した各合成例の期待と実出力を統合担当が照合し、**一致 56 件、不一致 1 件、未実施 0 件**。内訳は AC10 が 8 件、AC11 が 10 件、AC12 が 19 件、AC13 が 11 件、AC14 が 9 件。試行では各 AC の標準例 5 件を合格、変異 52 件を不合格と出力した。AC14 の標準例だけは、閉窓要求より前に 60 秒生存するという既存 case の条件で統合担当が原記録を読むと不合格だった。通信・ファイル・資格情報へのアクセスを使わず、隔離した実行環境に渡した合成記録だけを 1 回照合した。この結果は固定 copy の計画条件の試行であり、実機の成否は判定 C が確かめる。試行の script と生成 record は保存対象から外した。

| 読み分けと採否 | 反映と期待の整合 |
|---|---|
| AC10 の GET は bootstrap 外だけ。300 秒の終点は最後の成功終端の観測 | 採用。bootstrap は事前取得するため HTTP GET の期待に足さない。cache と GET の記録も click 前に揃える。標準例の合格と 301 秒の負例は現案でも同じ |
| AC11 は click 境界の非制御 request、同番号で開始後の供給終端、click 以降の game の行を読む | 同時刻の request は操作側に含める。早い終端を開始済みの組へ流用しない。時刻境界の変更は試行の記録に等時刻の行が無いため結果を変えない |
| AC12 の接続は同じ remote/path。現行 server の content request の記録に method 欄は無い。試行は中央の単位を使った | 接続と境界の読みは採用。実機の対象 file は `SelectFault` の選択と、body が 1 byte より長い条件を明記した。90 秒の失敗例と 2 回目の click より前の GET は現案でも不合格。その他の実機の待機期限は §5 の手順と case record から確認する |
| AC13 の「直後」は stall を観測した次の操作。同じ接続の終端が先なら不合格 | 採用。独立の stall-to-close 期限は設けず、初回 Scene 後 60 秒と閉窓後 120 秒を用いる。installed は bootstrap と対象より前の単位の和集合とし、試行の組の期待は変わらない |
| AC14 は閉窓要求前に生存確認を終える。receipt は既存の完了段階の列と完全一致 | 試行の「exit まで」を不採用。標準例は Scene から閉窓まで 58 秒、exit まで 61 秒だったため不一致。修正後の正例は閉窓要求前までが 60 秒以上で、59 秒の負例は引き続き不合格。receipt の enum 名を実際の `completedStages` の値に直した。追加段階の有無が異なる入力は試行していない |

修正後の読みは既存の `LaunchPlayable`、`ToReceiptStage`、server record と照合した。上の件数は試行した版の結果である。変更は実機の記録と既定の合格条件の対応を明示するため、A2 で確認した機能・所有者・依存の再レビューは要しない。

#### revision 3 の外部計画レビュー第 2 巡と採否

[PR #343 のレビュー](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/343#pullrequestreview-6494242874) が `e0ab7ba9` を対象に挙げた 5 件を採否した。目的と利用者の原文は維持する。

| 所見 | 採否 | 根拠と反映 |
|---|---|---|
| Title の時間切れ・退場・終了・連打を判定する受け入れ条件が無い | 採用 | I9・AC16・M8 と、待ちとタイマーを置き換える口を追加。`SceneDirector` の退場開始から PreUnload までを fake で再現し、取消 token が有効な場合でも誤実装を検出する。既存の公開 Scene 契約と既存の EditMode assembly を使う |
| 全単位が同時に収まる予算が要る | 採用 | `ContentUnitSupply.RunBatchAsync` は登録済みと要求中の単位を保護し、`ContentUnitAcquisition.AcquireUnitsAsync` は `CheckDemandFits` で容量を確かめる。Editor と Player の前提を §1・AC3・13 章の harvest に記録。容量不足は `Other` を維持し、SampleGame の操作は失敗種別で分けない |
| C' の未関与担当と独立性の条件が不明 | 採用 | §5 に未関与の新規 Codex 枠と別系列の優先条件を記録。Phase A と同じ系列で行う場合は独立性の制約を明示する |
| 全登録済みかつ停止済みの誤実装を patch で検出できない | 採用 | M7 と AC7 の全登録済みの例を対応付けた |
| 先読みと要求の競合の説明と AC3 の前提が不足 | 採用 | `RunAsync` は要求後に列が空なら先読みしうる。UC1 を修正し、AC3 は先読みを開始しない fixture と明記。供給の列と先読みの規則は現行どおり |

revision 3 は判定 C の offline script が読む AC10〜AC14 とその合成例を変更しない。AC16 と容量不足、M7・M8 は EditMode として別に判定する。§5.1 の照合試行は revision 2 の固定 copy の結果を読み継ぐ。

`develop` の `65c834b3` から `b5633d9a` への差分は S5-c1 の Editor 入口と状態表示が中心。供給・取得・Title・AppInitializer・今回の既存実機 case と driver は差分なし。Player build coordinator の変更は menu の移設で、§5 の batch 経路は同じ。固定済みレビューの base は §0 のままとし、凍結時に最新の `develop` を取り込んで再確認する。

AC16・M8 の検証経路と AC3 の容量 fixture は、Codex（OpenAI）の未関与 session が base `65c834b3` と固定 HANDOFF（SHA-256 `2350da5a7f00b243e1e2859e78abecca68ef0b5b3f14b7ac25cac8f47d322325`）から再確認した。同じ系列の別 session で、外部所見と採否を渡していない。Title の通常退場と直接 Dispose、fake での M8 の検出、既存 asmdef と容量の fixture に、他の阻害は見つからなかった。索引の順は `ContentRevisionIndex` と `ContentUnitPrefetchTests` に合わせて AC3 を `common → boot → group → u2 → u1` に訂正した。group の失敗で u2 を要求しない条件と M5 の期待は同じ。

再確認後の調整は、既存 API が観測できる取消 source の解放、実際の容量 fixture の組み方、索引順の訂正に限る。目的と利用者の原文および実機の入出力は変えていないため、目的レビューと実機照合の追加試行は行わない。

#### revision 3 の修正差分の再確認と統合完了

[外部計画レビューの再確認](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/343#pullrequestreview-6494907257) は `e0ab7ba9..9e925250` を読み、前巡の 5 件すべての解消と、新たな阻害事項がないことを確認した。外部計画レビューは完了。再確認で挙がった 2 件の扱いを以下に記録する。

| 所見 | 採否 | 根拠と扱い |
|---|---|---|
| AC16 の fixture が `SceneBase` の非公開 field 名に依存する | 採用 | fixture で `_self` と `_transitions` を検索した直後に、欠けた field の名前を示して失敗させる。Scene System の改修で名前が変わった時に、Title の振る舞いの失敗と区別できる |
| 既定のタイマーを実時間で動かした証拠は得られない | 記録を採用 | AC16 は 120 秒と待機用の source が期限設定に渡り、擬似的な期限発火で同じ source を取り消した時の結果を確認する。既定の `CancelAfter` への接続は実装レビューで確認する。実時間の 120 秒経過は検証対象外とする |

M1〜M5 は §5 の判定必須テストから対象メソッドを patch 表に明記した。fixture の診断と検証範囲の明記を含め、目的・利用者・受け入れ条件・実機照合の入力は同じなので、A2 の再レビューと照合の追加試行は不要。

統合担当は `develop` の `b5633d9a..3f587295` を確認した。偽 null のコンパイル警告と VFX の修正、および Scene Kernel の測定結果を記録する文書が入った。供給、起動、Title、Scene の寿命、既存 Player case と driver に変更はないため、レビュー済みの計画を凍結候補とする。凍結時に最新の `develop` で再照合する。

#### revision 4 の外部計画レビュー反映

[追加レビュー](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/343#pullrequestreview-6502206661) は `62606ba5` の計画と `develop` の `3f587295` の source を照合し、凍結を止める指摘は無いとした。起草担当と同じ Claude 系列の別 session で、共通の盲点がありうる。

| 所見 | 採否 | 根拠と反映 |
|---|---|---|
| Editor の既存 driver の押下後の読みが変わる | 採用 | 固定 base の source で、指摘の 4 本に加え S4-3b-2・S4-3c-2・S4-3c-3 も `SendTitleStart()` を呼ぶことを確認した。§1 に 120 秒で止まる場合と失敗の出方を記録し、§0・§2 に実測の注記と Scene System への移送を追加。§3・§5 で 7 本の冒頭の説明だけを AC15 の許可範囲に加えた |
| S4-4b-8 の実データの上書きを判定 C で参考実行する | 後続へ | 既存の Built + local edits の fixture は S4-4b-8 の観測では E2 の時点で 3 単位を登録し、E3 で残る `Season_Spring` 1 単位を追加した。参考実行でも単位の release build と上書き build が必要。AC8 の合成 fixture で登録順を判定し、実データでの追加は §2 の観測点を添えて親 program へ移送する |

revision 4 は AC15 の許可範囲に説明コメントを加える。製品の設計・AC1〜AC14 および AC16 の判定・判定 C の照合入力は同じで、A2 の再レビューと合成例の追加試行は不要。Editor driver の追加実行は判定 C に含めない。

#### revision 4 の再確認と凍結

[修正差分の再確認](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/343#pullrequestreview-6502271689) は `62606ba5..df3a740d` を対象とし、前回の 2 件の解消と凍結を止める指摘が無いことを確認した。[任意指摘](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/343#discussion_r5051179376) を採用し、§2・§5 にあった Editor driver 7 本の説明コメント限定を AC15 の行にも入れた。判定票を AC 表から作る際にも同じ条件を読める。合否の境界・実機照合の入力は同じなので、追加レビューや照合の再試行は行わない。

凍結時の最新 `develop` は `3f587295`。レビュー起点 `65c834b3` からの差分と統合後の tree を照合し、§1・§3 が依拠する供給、起動、Title、Scene の寿命、既存 Player case と Editor driver の前提を確認した。この `develop` を取り込んで implementation base とする。

## 6. Phase B 実装結果

- Codex（OpenAI）が A3 revision 4 を実装した。単位起動の Playable Player は初回 Scene の後に既存の先読みを始める。 `ContentReadiness.EnsureAllAsync` はその時点の session を読み、未登録単位を索引順に既存の要求で登録する。取得元の分類、供給停止、呼び手の取消を結果で返す。
- Title は遷移前に上限 120 秒で待機する。連打を抑止し、PreUnload と Dispose で Title の待機を取り消す。退場開始後の結果は字幕・log・遷移に反映しない。字幕の表示には既存の View と ViewModel を使う。
- AC1〜AC8 と AC16 の EditMode fixture、AC10〜AC13 の観測 case 3 件、`tools/s45b-player-readiness.ps1` を追加した。既存 Editor driver 7 本の変更は先頭の説明コメントのみ。
- 機械検査は `contract-audit` がエラー・警告 0、`docs-audit` がエラー 0・既存警告 6。AC9 は該当 0 件。AC15 は凍結したファイル範囲、除外 3 フォルダ、説明コメントと 3 定数の宣言を照合した。新しい driver の PowerShell 構文も確認した。
- 専用 worktree の Unity 6000.6.9f1 を最終ソースで起動し、対象の Runtime・SampleGame・Editor テスト assembly のコンパイルを確認した。最新のコンパイル結果はエラー 0。新規のテスト型と Player case が生成された assembly に含まれることを確認した。
- 未実行: EditMode テスト、Player build・publish・起動、実機操作、AC10〜AC14 の判定、誤実装 patch の実行、判定 C の照合 script、全回帰。動作確認および後続のレビューと判定に引き渡す。

### 動作確認

- 対象 head: `d8a1e727c8d079c8099c262b54c7c8617f5a324c`。別の Codex（OpenAI）session が Windows で実施。Phase B の manifest 全 8 件と対象版のコンパイル済み assembly 5 件を照合した。専用ブランチの worktree は clean。
- 対象 head の登録済み detached checkout で `tools/s45b-player-readiness.ps1` の `-DryRun` を 1 回実行した。ケース登録時に `case の名前 は 32 文字までです: LaunchPlayableUnitsStallRecoverHuman`、exit 1。ケースが始まる前に停止した。生の出力は同一 PC 内に保存し、Phase B の修正担当へ案内する。
- 期待との差: 凍結済みの検証 driver がケースを登録できないため、Phase B へ差し戻す（第 1 巡）。
- 未実施: 対象版の key 無し Player が手元に無いため、Title の押下疎通は判定 C の Windows 実行担当が BuildPlayable 後、実機判定用の起動前に行う。Build・単位 publish・AC10〜AC14 の実機操作と記録は判定 C に引き継ぐ。
- 発見 C、独立レビュー、判定 C、証拠の監査、全回帰ゲート: 未実施。

### Phase B の差し戻し修正（第 1 巡）

- Codex（OpenAI）が §3 の driver 内で B 適応として修正した。Harness のケース名とキャッシュ用途名の上限は 32 文字。単位の 3 ケースに短い Harness 名を割り当て、NUnit filter、`S45A_CASE`、Player 観測記録のパス、公開 `-Only` には凍結済みの正式名を使用する。driver の `unit-case` 記録から、Harness の試行と正式名を対応付けられる。
- オフライン機械検査では、既存 Harness に全 9 ケースを順に登録し、キャッシュ用途名、完全一致 filter、正式名による `-Only` の選択を照合した。この修正の `contract-audit` と `docs-audit` も通過した。生出力と対象 SHA は同一 PC 内の manifest に固定する。
- 修正後の公式 `-DryRun` は次の動作確認担当が実行する。この修正では Unity の再コンパイル、バッチテスト、Build、publish、Player の起動は未実施。

### 動作確認（第 1 巡の修正後）

- 対象 head: `13022dff5029074ad5ab89352107b4a8b22edba7`。別の Codex（OpenAI）session が Windows で修正記録の hash を照合し、登録済みの検証専用 checkout を同じ head に合わせた。
- 新しい RunId の公式 `-DryRun` を 1 回実行し、全 9 ケースの計画を順に記録した。各 `case-end` は `base=ok`。単位起動 3 ケースの正式な NUnit filter と Harness 内部名の対応を確認した。生の記録は同一 PC 内に固定し、取得案内を担当に渡す。
- 期待との差: DryRun で観測した範囲ではなし。
- 未実施: 対象版の key 無し Player での押下疎通と、Build・単位 publish・AC10〜AC14 の操作と実機記録は判定 C の Windows 実行担当へ引き継ぐ。

### Phase B の差し戻し修正（第 2 巡）

- Codex（OpenAI）が 2 件を B 適応として修正した。AC3 の失敗分類 3 例、取得元を直した後の再試行、容量不足の再試行は、供給 worker の終了を待ってから main thread のログを処理する。既存の期待ログの回数、結果と後続単位の assert は維持した。
- AC10〜AC12 は、初回 Scene、先読み完了・失敗、要求失敗、Start blocked、Player ready、操作 marker 観測と閉窓要求を記録する。各 `log-*.json` の UTC と生の `player.log` prefix の長さ・行位置から最終ログへ照合できる。blocked と ready の行は game の生ログ内の位置も記録する。操作担当は driver 冒頭の手順で空 marker とスタート入力の直前の prefix、marker 作成と入力の前後 UTC を残す。閉窓要求の直前の prefix から、全ての供給開始を対応する終端と照合できる。読取りと操作の間に出た行の順序が確定しない場合は、その区間に置いたまま扱う。
- AC12 の先読み失敗と要求失敗は、既存の供給終端、同じ番号の失敗報告、server の path・remote・status・bytesSent を照合する。観測側の追加で §5 の証拠を取る経路が成立し、§4 の A 再開条件に当たる変更は要らなかった。
- `contract-audit` と `docs-audit`、AC9・AC15、driver の PowerShell 構文と prefix 採取例のオフライン確認を実施。専用の Unity 6000.6.9f1 で再コンパイルし、エラー 0 件。修正したメソッドを両テスト assembly で確認した。
- 公式 `-DryRun` の再確認、Unity バッチテスト、Build・publish、Player と desktop の操作、実機条件の合否は後続へ渡す。第 2 巡の機械検査とコンパイルの記録は起動指示の同一 PC 内 manifest から取得する。

### 動作確認（第 2 巡の修正後）

- 対象 head の登録済み検証 checkout を使い、別の Codex（OpenAI）session が新しい RunId で公式 `-DryRun` を 1 回実行した。exit 0、全 9 ケースの計画順と `base=ok` を確認。生の記録と独立レビュー用の固定入力は同一 PC 内に保存した。
- 期待との差: DryRun で観測した範囲ではなし。
- 未実施: 判定 C の実行担当が、対象版の key 無し Player で Title の押下疎通を確認した後、Build・publish・実機ケースの証拠を揃える。

### Phase B の差し戻し修正（第 3 巡）

- Codex（OpenAI）が AC2 と外部所見の採用 2 件を B 適応として修正した。AC2 は `IReadOnlyList` の公開 `Count` を 3 と照合する。索引順、Scene と asset の要求、取得元への追加照会・取得が無いことの assert を維持した。
- Title は、待機後の寿命確認を通った `Ready` で既存の初期字幕に戻す。既存の時間切れ・再試行テストで、失敗後に同期完了する押下の直後に初期字幕が見えることを確認する。偽の待ち口が `Ready` を返す時点で遷移中にし、同じ Title の表示を観測する。
- `ContentReadiness.EnsureAllAsync` の XML doc に、単位 session の登録前・解除後も同期で `Ready`、現存する単位 session の供給停止は `Stopped` と記した。
- `contract-audit` はエラー・警告 0、`docs-audit` はエラー 0・harvest の定型警告 7 件。AC9 と AC15、凍結範囲、4 本の C# の変更範囲を機械照合した。生記録は同一 PC 内の manifest から取得する。

### 動作確認への引継ぎ（第 3 巡の修正後）

- 対象 head はこの票を含む commit。Codex（OpenAI）が専用 checkout の Unity 6000.6.9f1 の起動時 refresh で Runtime、Title と両 Editor テスト assembly のコンパイルを確認した。コンパイルエラー 0 件。AC2・AC16 の名指しメソッドと同期再試行用の fixture member がロードされていることを確認した。
- 期待との差: コンパイルと assembly の観測範囲ではなし。公式 `-DryRun` は driver と Harness 入力の同一性を照合した上で、第 2 巡の記録を参照できる。
- 未実施: Unity バッチテスト、誤実装 patch の実行、Build・publish、対象版の key 無し Player の押下疎通と実機ケースを判定 C へ引き継ぐ。

## 7. Phase C

- 発見 C: 実装 head `13022dff5029074ad5ab89352107b4a8b22edba7` の構造・契約を Codex（OpenAI）の別 session が確認した。責務配置・依存と M1〜M8 の検出経路をソースで確認し、`contract-audit` はエラー・警告 0。
- 初回の阻害 1（AC3）: 待ち手の完了後に worker が失敗ログを main thread に渡す。必須テストの flush と終了がその前に進むと、正しい結果でも期待ログが未充足になる。テストの同期を B で修正する。
- 初回の阻害 2（AC10〜AC12、凍結 §5）: 現行の観測記録は Player ログ上の位置を操作境界と照合できない。キャッシュ内の登録要求がクリック前か後か、閉窓前に要求が全て終わったか、初回クリックまでに追加の先読みが終わったかを判定できるよう、既存の観測ケースを B で修正する。
- 生の所見の取得案内: 同一 PC 内に固定し、修正担当へ起動指示で渡す。実データの Editor 上書きは凍結済みの後続。
- 修正差分の再確認: 実装 head `7baaa6e8dfeb4857115f801403c329f4726aaa17` で発見 C の阻害 2 件が解消し、新規阻害はなし。worker 完了後のログ処理と、操作境界の生ログ断面・UTC の保存を確認した。
- 判定 C（実装 head `7baaa6e8dfeb4857115f801403c329f4726aaa17`）: 凍結 filter の限定 EditMode は 110 件中 109 Passed、1 Failed。runner は `failed` / exit 1、Unity は自然終了・exit 2・コンパイルエラー 0。AC2 の名指しテスト `EnsureAll_RegistersEveryUnitInIndexOrder_AndLaterRequestsStayLocal` はコレクションの実体へ NUnit の `Has.Count` を適用し、`Property Count was not found` で失敗した。公開されている `Count` 値の比較に B で修正する。
- AC9 と AC15 は同じ head の機械検査で通過。M1〜M8 の patch は作成済み、実行は未実施。BuildPlayable の起動前の環境エラー 2 回は生記録に残した。Unity や Player はそこで起動していない。標準の既定経路から同じ Unity 6000.6.9f1 を指す一時的な環境設定を確認した。Player の Build・実機証拠、証拠の監査、全回帰ゲートは未実施。
- 実機照合用の合成例は凍結例と追加の時間境界を含む 63 件で期待と一致。実機の合否は未確定。操作と対象行の順序を生記録から確定できない場合は、該当する条件の証拠不足とする。

### 外部実装レビュー（第 1 巡）

- [外部所見](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/343#pullrequestreview-6503166465) は `7baaa6e8dfeb4857115f801403c329f4726aaa17` を読んだ Claude（Anthropic）の所見。阻害指摘なし。
- 採用: 再押下が同期で `Ready` になった場合にも失敗字幕を解消する。通常起動の初期字幕と、Title の退場開始後に副作用を出さない契約を維持する。追加の log は採用しない。
- 採用: session が無ければ登録前と解除後も `Ready`、現存の単位 session の供給停止では `Failed / Stopped` という現行の契約を公開口の XML doc に明記する。Phase D の harvest へも反映する。
- 保留: `program.json` の一時的な共有違反は実測されておらず、凍結条件の証拠経路を妨げた場合に扱う。`ContentUnitStartup` の古い XML doc は AC15 の変更範囲外のため後続へ送る。

### 別 PC での再開

- owner の依頼で、公開済みの実装 a46408332f9d071f74b012d9b329ad771bc55efe を再開の基準にした。PR が以前示した引継ぎ commit は旧 PC にあり、GitHub から取得できなかった。凍結版は revision 4 のまま。以前の発見 C・独立レビューの第 3 巡完了は PR の状態記録に基づく。
- 再開担当の Codex（OpenAI）が第 3 巡の修正と凍結条件を照合した。AC2 の公開 Count、AC16 の同期 Ready 時の字幕と退場・取消のガード、AC1 の単位 session 不在時の契約が成立する実装になっている。新規の阻害指摘はなし。AC9・AC15 を機械照合し、contract-audit はエラー・警告 0、docs-audit はエラー 0・定型警告 7。
- 再取得は凍結 filter の限定 EditMode、M1〜M8 と AC10〜AC14。旧 PC で採取した XML・patch・原記録・照合 script は取得できていない。M1〜M8 は §5 の言明から個別の patch を作り直し、実装 SHA に適用できることを確認した。
- 旧 PC の実機経路は PR の記録によれば詳細 packed asset データの取得で停止した。この PC では既存の DetailedBuildReport と packed assets 検査を使い、初回の Player build を専用 checkout で BuildPlayable 1 件に絞る。成功したら同じ RunId で凍結済みの残りのケースを取得し、失敗したら原記録から次の取得範囲を決める。
- Workflow は sandbox 内では store-not-migrated と返った。Unity を実行する通常の Windows ユーザーでは既存 task が active、先行の保存済み artifact は 0 件。限定 run と最初の BuildPlayable の原記録をローカル保存した。限定 run は別 process の取得・SHA-256 検証と XML の閲覧まで確認。独立した証拠の監査と全回帰ゲートは未実施。

### 判定 C の途中結果

- Unity 6000.6.9f1 の凍結 filter の限定 EditMode は 110 件中 110 Passed、failed・skipped・Inconclusive は 0。名指しの 22 leaf が XML にあり Passed。runner は passed / exit 0、Unity は自然終了・exit 0、コンパイルエラー 0。機械検査 AC9・AC15 も確認済み。
- M1〜M8 は実装 SHA に一件ずつ個別の patch を適用し、各 run 後に元へ戻した。8 件とも期待したテストが失敗し、Unity は自然終了・exit 2、runner は failed / exit 1、コンパイルエラー 0。検出は M1 1/1、M2 1/1、M3 1/1、M4 3/3、M5 3/3、M6 1/2（False）、M7 1/2（True）、M8 1/1。patch・XML・runner の原記録と照合結果を保存した。
- 公式の DryRun は 9 件とも base=ok。最初の BuildPlayable（c26a）は Unity の Player build 自体が Success で、詳細レポートの SceneResource 除外照合対象は 457 件、開始 Scene の pack は 1。凍結済みテストは URP Lit の DX11 コンパイルから out of memory during compilation が Error で出たため 1 Failed。Unity は自然終了・exit 2、runner は failed / exit 1。後続ケースと AC10〜AC14 の判定は未実施。
- 2 回目の BuildPlayable（c26b）は同じ実装 SHA、Unity 版、設定とシェーダーキャッシュで実行した。Player build は Success、詳細レポートの照合対象は 457 件・開始 pack 1、DX11 のコンパイル時のメモリ不足は再発しなかった。XML は 1 Passed。Build 後の Project Auditor が C# 9 で再コンパイルし、初回と今回ともに CS8773 を 63 件出した。既知の [ビルド後監査の事象](../unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md) と同じ診断を確認した。
- c26b の Unity は終了処理で停滞した。PID・親 runner・作成時刻・同じ checkout とログの引数・CPU 時間の増加を確認し、CIM で終了した。runner は failed / exit 1。runner に記録された Unity の exit 0 は強制終了時の値。判定 C の BuildPlayable 成功条件は未成立で、後続ケースへの入力には使わない。停止 note は初回と分けて c26b の原記録に保管した。
- 3 回目の BuildPlayable（c26c）では、他の Unity と待ち札が空いた時点で Editor の Project Auditor のビルド後診断を 1 件の間だけ無効にし、結果 XML の生成後に設定を復元した。実装 SHA、Unity 版、Player 設定は同じ。Player build は Success、詳細レポートの照合対象は 457 件・開始 pack 1。XML は 1 Passed、コンパイルエラー 0、DX11 のメモリ不足 0。
- c26c も XML の後に Unity の終了処理が停滞した。単一スレッドで CPU 時間が増え、親 runner、作成時刻、checkout・XML の引数を確認して規則に従い強制終了した。step は passed / exit 0 と Unity exit 0 を記録した。いずれも終了要求後の値で、停止の原記録を併記した。owner は 2026-12-26 にこのチャットで、c26c の BuildPlayable の Unity 自然終了がなくても受容して進めると決定した。受容と強制終了を個別に記録し、c26c の成果物で正式な後続ケースを実行する。
- c26b から隔離した Player のコピーを単位起動の環境変数なしで起動した。画面操作ツールは接続時にタイムアウトしたため、owner がデスクトップでスタートを 1 回押下し InGame 到達を確認した。同じ起動のゲームログに Start requested. と Player ready at Cell stream spawn があり、キーなし操作の事前確認は完了。Player を閉じるところまで確認し、生ログは事前確認の証拠として保存した。

- c26c の CopyUnitPlayer と Publish は base=ok。Publish の Unity は自然終了・exit 0。正式な publish の起動口と spring-full を確認し、結果の revision、取得元 head と索引の SHA-256 が一致した。
- 実機の offline 照合を作り直し、AC10〜AC14 の各合成正例と、凍結条件で指定した異常例 57 件（ログ・時系列・終了等 51 件、cache 6 件）で期待結果を確認した。実行 script と合成記録はローカル固定済み。c26c の実機の原記録にも適用した。

- AC10・AC11: 初回 Scene の観測から 1.57 秒で必要な先読みが揃った。bootstrap 2 単位から索引の 4 単位を cache に収めた。owner のスタート押下 1 回でキャッシュから登録して InGame に到達し、その押下境界以降の HTTP 要求は 0。Title と InGame の原画像、押下と閉窓の UTC 区間、生ログ断面を保存した。Player は閉窓を受けて自然終了・exit 0。
- AC12: 応答ヘッダー前と body 1 byte 後を止めた 2 接続で、同じ接続からの切断まで照合した。最初の押下から blocked 観測までは 33.21 秒。owner は再試行字幕を撮影し、規則解除後の 2 回目の押下で InGame へ到達した。対象 file の成功 GET と全 4 単位の cache、Player の自然終了・exit 0 を確認した。
- AC13: body 1 byte の停止後、初回 Scene から 0.77 秒で閉窓を要求し、Player は要求から 1.08 秒で自然終了・exit 0。bootstrap と索引で対象より前の単位だけが残った。AC14: key なしの playable は 60 秒生存を確認して自然終了した。smoke は 3.62 秒で自発終了し、schema 2 の receipt に指定の全 10 段階が順番どおり記録された。両方 exit 0。
- 実機での照合時にファイルの marker 時刻と PowerShell の操作区間に 1 ms 未満の差があった。fixture が使った marker の原時刻、byte 数で固定したログ境界、別に保存した操作区間を照合した。bootstrap の closure は索引からたどった集合と照合した。原記録の変更なしに、実機条件と凍結済みの異常例 57 件を確認した。
- 限定 EditMode、M1〜M8、AC1〜AC16 の機械・実機・実装照合を終了し、判定 C は GO。現 head の原記録を固定し、C′ の独立した証拠の監査へ送る。

### 全回帰ゲート

- 状態: 通過。判定 C GO と証拠の監査 PASS を突き合わせた後、実装 SHA の checkout で空 filter・`-WithGraphics` の全 EditMode を実行した。Unity 6000.6.9f1 は Direct3D 11 で起動。XML は 6,046 件中 5,979 Passed、67 Skipped、Failed・Inconclusive は 0。Vfx 名前空間の 222 leaf は全件 Passed。Unity と runner は自然終了・exit 0、コンパイルエラー 0。原ログ・XML・step と監視記録はローカル固定して読み戻しを確認した。

## 8. Phase C′

- 独立レビュー: 完了（初回）。発見 C と同じ実装 head の固定した凍結条件、実装差分、機械記録を別の Codex（OpenAI）session で照合。PR、先行担当の会話・所見は入力に含めなかった。同じ OpenAI 系列の共通の盲点がありうる。
- 独立レビューの初回の阻害: AC3 の失敗報告の競合、AC10〜AC12 の操作境界の記録欠落。両担当が所見を確定した後に突き合わせ、2 件とも B に差し戻した。
- 独立再レビュー: 実装 head `7baaa6e8dfeb4857115f801403c329f4726aaa17` の修正差分で 2 件の解消と新規阻害がないことを確認した。前回と同じ独立 session が判定し、他担当の所見を渡さなかった。
- 証拠の監査: PASS。実装 `a4640833` の AC1〜AC16 と M1〜M8 を、凍結 revision 4 と固定した原証拠から未関与の新規 Codex（OpenAI）セッションが照合した。限定 run について、Unity の実行区間に checkout HEAD が `7e1e035b` であったことを元の reflog と原記録のハッシュで確認。実装との差分は HANDOFF だけで、Unity と tools の Git tree が一致した。展開時に変わった操作 marker 5 件の時刻は、原ファイルの時刻・ハッシュと Unity 側の実行時観測が一致した。原画像 4 枚を閲覧し、合成異常例 57 件も独立に再現した。c26c の BuildPlayable Editor の強制終了は owner が受容した範囲に限定し、5 回の Player はすべて自然終了した。未解決の阻害 0 件。Windows と loopback HTTP の凍結範囲で確認した。
