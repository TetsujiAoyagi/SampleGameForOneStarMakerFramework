# 遊べる Windows Player が、入る前に残りの単位を揃える（S4-5b）

## 0. メタデータ

- type: slice
- status: `A`（A2 の独立レビュー 3 件と A3 の統合案 revision 1。**未凍結。実装キューではない**）
- branch: `claude/s4-5b-player-content-readiness` / PR base: `develop`
- implementation base commit: `65c834b3f8b7f94c316153bd02a3961d61c2bee2`（計画を書いた時の `develop`。凍結の時に進んでいれば §1 の現況と §3 の行番号を確かめ直す）
- implementation head commit: `未固定`
- A3 凍結記録: `未凍結`（統合案 revision 1 の内容と採否は §5.1）
- risk: `high`（Framework に game が呼ぶ公開の口を 1 つ足す。Player の process の中で、先読みの worker が Title の表示と並んで初めて走る。合否に実機の Player の証拠が要る）
- owner: root
- created: 2026-12-24
- expires: 2027-02-28（親 program と同じ）または置換 revision。期限までに凍結されなければ、§1 の現況と §2 の問いを [PLAY_CONTENT_RESOLUTION_PROGRAM.md](PLAY_CONTENT_RESOLUTION_PROGRAM.md) の「S4-5a から移送した入力」へ移してから本書を削除する
- harvest to: [13 章](../../unity/Assets/Docs/Architecture/13-resource-system.md)「単位の追加」の「先読み」（始める所に遊べる Player の単位の起動を足す）と、揃うのを待つ口の契約の節。[04 章](../../unity/Assets/Docs/Architecture/04-app-startup.md) §4.6（初回 Scene の後の先読みと、待つ口を作る時点）。[実測の事実](../unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md)（Player の先読みと、止まる取得元の実測の節）。同じ文書の S4-5a の節（先読みが働いた後は、単位の Player の AC5・AC6・AC9 の観測がその時点の物である事の 1 文）。親 program §8 の S4-5 の行と S4-5b の行、「S4-5a から移送した入力」、§9.1 の表の行
- Phase A snapshot の取得案内・状態: 不要（Git 外の補助 file は無い。入力は base commit と本書だけ）
- Phase B result snapshot の取得案内・状態: 未生成
- evidence bundle の取得案内・状態: 未生成
- C' blind bundle の取得案内・状態: 未生成
- 引継ぎ票: 次は外部計画レビューと owner の凍結判断。凍結の前に主担当が行う事は 2 つ: base を `develop` の head へ取り直す事と、判定 C の照合の試行（§5）。凍結の後は Phase B の実装担当が §1〜§5 を読んで始める。必要な権限は、B は file の編集と機械検査、判定 C と全回帰ゲートは Unity と Player の build・起動と desktop の操作ができる Windows の環境。停止規則は §4 の差し戻し条件。引き渡さないものは無い

現在の承認は、この計画の文書と Draft PR まで（owner の言葉の要旨。2026-12-12: phase に入る前の計画だけなら draft PR を出してよい。2026-12-24: S4-5 の次の提案を draft PR にする）。本書の公開は Phase B、Unity の実行、マージを承認しない。
今の差分は本書と `docs/README.md` の 1 段落だけで、Runtime、Editor、test、asset、`.meta`、asmdef を変えていない。
この計画は Unity も Player も実行せずに書いた。行番号と呼び出し元は base commit の source を読んで確かめた。

## 1. 目的と対象外

- 目的: 単位の起動（S4-5a）をした遊べる Windows Player で、次を成り立たせる。
  - Framework は、初回 Scene（Title）を出した後、残りの単位を自分で cache へ先読みする（game は何も呼ばない）。
  - game は、遷移を出す前に「残りの単位が全て登録済みになる事」を、game が決めた時間の上限つきで Framework に求められる。登録済みとは、取得と検証を終えて native に登録され、その単位の load が取得元へ行かない状態である。揃ったと返った後、その起動の間の Scene と asset の要求は取得元へ行かない。揃わなかった時（取得の失敗、上限切れ）は、game は今の Scene を出したまま、失敗の種類を区別できる結果を受け取り、同じ求めをもう一度出せる。上限切れは待ちを止めるだけで、走っている取得は続き、次の求めはその続きを待つ。
  - 求めずに出した遷移の動きは変えない。今は、取得が要る遷移は古い Scene を外した後で取得し、失敗すると画面に Scene が残らず、少しずつ bytes を送り続ける取得元には待ちの上限が無い。この slice はその経路を直さず、game が先に求めればその経路に入らない形を足す。
- 利用者: SampleGame の Title で「スタート」を押す人（遊べる Player を開発・検証で起動する開発者）、Framework の口を呼ぶ game の code を書く人、判定の case を書いて読む人。
- 範囲の制約: 単位の起動そのものは S4-5a と同じく検証の case が環境変数で行い、製品の入口は足さない。SampleGame の Title は Editor の Play と共有なので、Editor の単位の Play（上書きを重ねた Play を含む）でも「スタート」は同じく揃うのを待ってから遷移を出す。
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
- UC ごとの利用者の入力:
  - UC1「スタートを押す」: 利用者が入れるのは押す操作だけ。待ちの上限は SampleGame の定数（120 秒。開発時に game が決める。止まる取得元に先読みの仕事が当たっている最中に押すと、先読みの失敗（約 30 秒）と要求の失敗（約 30 秒）が続く。上限はこの合計（約 60〜70 秒）より長くして、型のある失敗が上限切れより先に返るようにする）。取得する単位は索引から機械が決める（残り全部）。目的からの正当化: 利用者が場面ごとに何を取るかを選ぶ必要は無い。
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
    - I2: 待つ口は Scene を変えない。どの結果で返っても、load 済みの Scene の集合と遷移の状態は、呼ぶ前と同じである。崩しうる経路: 待つ口が `SceneDirector` や遷移を呼ぶ事。守り方: 待つ口の file は `Runtime/SceneSystem/` の型を参照しない（AC9）。
    - I3: 待ち手の取消は、その待ちだけを止める。走っている取得の組、供給、session を止めず、cache に半端な物を公開しない（供給の今の規則のまま）。崩しうる経路: 待つ口が取消で供給の `Stop` を呼ぶ事、game の token を取得に渡す事。
    - I4: 先読みは登録しない。installed を追い出さない。失敗しても Play を止めない（供給の今の契約を Player でも保つ）。先読みが失敗で止まった後も、先読みの仕事が走っている最中も、待つ口は残りの単位を要求として揃えられる。
    - I5: 待つ口が Ready を返した後、その session の Scene と asset の要求は取得元へ行かない（全ての単位が登録済みで、供給に入らない）。
    - I6: 対象外を触らない。差分に `Runtime/SceneSystem/`、`Runtime/BuildContent/Distribution/`、`unity/Assets/SampleGame/DependOnAll/Editor/Build/` の path が無く、target を定める 3 つの定数の宣言は base と同じである。
    - I7: `Canceled` は呼び手の token が取り消された時だけ返る。供給が止まっている時（終了、Play の停止、巻き戻しの失敗で止まった session）は `Failed` と `Stopped` で返り、game は自分の上限切れ（もう一度求めれば続きを待てる）と、この起動ではもう揃わない事を区別できる。崩しうる経路: 供給の停止の取消の例外を呼び手の取消と同じに扱う事。
    - I8: 上書きを重ねた単位の session（Editor の Play）でも、待つ口は残りの単位を上書きの後ろに足して Ready を返す。上書きより先に要る単位は起動が既に登録している（起動の組の導出。13 章「単位に分けた base に重ねる上書き」）ので、後から足す単位の root は上書きの root と重ならない。崩しうる経路: 待つ口が登録の順や上書きの層に手を入れる事。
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
| AC3 | 既定の木（索引の順は `common`・`boot`・`group`・`u1`・`u2`。起動の組は `common`・`boot`）で、`group` の取得が (a) 届かない (b) 持っていない (c) 違う bytes を返す の各場合に、`Failed` と `FailureKind` の `Unreachable`・`NotFound`・`Integrity` を返し、`Failure` は元の例外である。`group`・`u1`・`u2` は登録されず、取得元の照会と open の記録に `u2` が無い（最初の失敗で止まり、後ろの単位を試さない）。容量の不足で失敗した時は `Other`。取得元を直した後の `EnsureAllAsync` は `Ready` | P4、I2 | EditMode |
| AC4 | 取得と検証の後の保留点で最初の組を止めたまま token を取り消すと、保留を解く前に `Canceled` を返し、`Failure` は null である。供給は止まらない（`IsStopped` が偽）。保留を解くと組は `Succeeded` で終わり、その組の単位は登録済みになる。次の `EnsureAllAsync` はその単位を取り直さずに（取得元の open の記録にその単位が増えない）残りを揃えて `Ready` | I3、I7 | EditMode |
| AC5 | 先読みの最初の仕事が失敗して先読みが止まった後、`EnsureAllAsync` は残りの単位を要求の組で取り、`Ready` を返す。先読みの仕事の記録は `registerCalls` が 0 で、区間に入っていない | I4 | EditMode |
| AC6 | 先読みの仕事を取得元の門で止めたまま `EnsureAllAsync` を呼ぶと、門を開けるまで終わらない。門を開けると、先読みの仕事が終わった後に要求の組が走り、`Ready` を返す。先読みが入れた単位の要求の組は `deliveredBytes` が 0 である | I4 | EditMode |
| AC7 | 供給を止めた後（呼び手の token は取り消していない）、`EnsureAllAsync` は `Failed` と `Stopped` を返す。`Canceled` を返さない。投げない | I7 | EditMode |
| AC8 | 起動の組と上書きを登録した単位の session（`ContentUnitOverlayStartupTests` の足場。上書きの root は残りの単位の root と重ならない）で `EnsureAllAsync` を呼ぶと `Ready` を返し、後始末の台帳の順は 起動の組 → 上書き → 後から足した単位 である | I8 | EditMode |
| AC9 | 待つ口の file（`ContentReadiness.cs`）に `OneStarMaker.Runtime.SceneSystem` の using と型の参照が無い | I2 | 機械検査（grep） |
| AC10 | `LaunchPlayableUnitsPrefetchHuman`（取得元は loopback の HTTP だけ、故障なし）の click の前: 起動の前の cache は bootstrap の組だけ。初回 Scene の行の後、Player の log に、bootstrap の外の単位のそれぞれについて `kind=Prefetch`・`state=Succeeded` の終わりの行が 1 つずつ在り、その行は `deliveredBytes` が 0 でなく、`registerCalls=0`・`sectionMs=-` である。`kind=Request` の行は無い。その時点の cache の installed は索引の全ての単位で、manifest の SHA-256（test が計算し直す）は索引と一致する。server の記録に、それぞれの単位の content の file への GET（`status` 200、`event` completed、`rule` -1）が在る。先読みの完了は初回 Scene の行から 300 秒以内。期限切れと証拠の欠けは不合格 | P1、I4 | 実機（Player） |
| AC11 | 同じ case の click の後: 「スタート」を 1 回 click すると、game の log に `Start requested.` と `Player ready at Cell stream spawn` が出て、Error 以上の行と `Start blocked` の行が無い。Player の log の `kind=Request`・`state=Succeeded` の終わりの行が bootstrap の外の全ての単位を覆い、どの行も `deliveredBytes=0` で `registerCalls` が 1 以上である。server の記録に、click の時刻より後の request の行が無い（制御の URL を除く）。窓は、全ての `supply start` に同じ番号の終わりの行が出てから閉じる。終了の後の cache は click の前と同じ | P2、I5 | 実機（Player と desktop の操作） |
| AC12 | `LaunchPlayableUnitsStallRecoverHuman`（取得元は loopback の HTTP だけ。止める対象の file は S4-5a の AC9 と同じ選び方で準備の case が選ぶ）。(1) 先読み: server は対象の file の応答を head の前で止める。Player の log に、対象の単位の `kind=Prefetch`・`state=Failed` の終わりの行と、同じ番号の `Unit prefetch failed` の行（分類 `unreachable`）が在る。その行から 1 回目の click までの間に `kind=Prefetch` の終わりの行が増えず、server の記録に索引で対象より後ろの単位の file への GET が無い。server の記録に、対象の file の `stall-start`（`status` 0、`bytesSent` 0）の行と、同じ接続の `client-closed` の行が在る。(2) test が規則を「body の 1 byte の後で止める」に替えてから、1 回目の click: game の log に `Start requested.` の後、`Start blocked: content is not ready (status=Failed kind=Unreachable)` が出る。Player の log に、対象の単位を含む `kind=Request`・`state=Failed`・`registerCalls=0` の終わりの行と、同じ番号の `Unit request failed` の行（分類 `unreachable`）が在る。server の記録に、対象の file の `stall-start`（`status` 200、`bytesSent` 1）の行と、同じ接続の `client-closed` の行が、2 回目の click より前に在る。click から blocked の行までは 90 秒以内。この間、game の log に `Title → Home 失敗`・`Home → InGame 失敗`・`Player ready` の行が無い。(3) test が規則を全て外してから、2 回目の click: game の log に 2 つ目の `Start requested.`（Title が生きていて入力を受けた事）と `Player ready at Cell stream spawn` が出る。server の記録に、対象の file の `rule` -1・`status` 200・`event` completed の行が (2) の行より後に在る。終了の後の cache は索引の全ての単位。どの待ちも有限の期限を持ち、期限切れと証拠の欠けは不合格 | P3、I2、I4 | 実機（Player と desktop の操作） |
| AC13 | `LaunchPlayableUnitsCloseDuringPrefetch`（取得元は loopback の HTTP だけ。操作なし）。server は対象の file の応答を body の 1 byte の後で止める。test は server の記録に対象の file の `stall-start` の行が出た直後（初回 Scene の行から 60 秒以内）に閉窓を要求する。Player は閉窓の要求から 120 秒以内に終了コード 0 で終わり、Player の log に `[AppInit] Application quitting.` が在り、その行より後に Error 以上の行と `[ContentUnits]` の失敗の行が無い。終了の後の cache の installed は、bootstrap の組と、索引で対象より前に在る単位（先読みが済んだ物）だけで、対象の単位は無い。`staging/` に残った物が在れば名前を記録する（合否には使わない） | P5、I3、I4 | 実機（Player） |
| AC14 | `LaunchPlayable` と `LaunchSmoke`（単位の key なし）は S4-5a の AC10 と同じ合格の形で、Player の log に `[ContentUnits]` の行と `[AppInit] Content resolution:` の行が無く、game の log に `Start blocked` の行が無い | I1 | 実機（Player） |
| AC15 | Phase B の commit が変える file の集合（`git diff --name-status <base>...<head>`）が、§3 の表の file、新規の file の `.meta`、本書、`docs/README.md`、§0 の harvest 先の文書の中に収まる。I6 の 3 つの folder の path が集合に無い。3 つの定数の宣言の行（`BuildContentCoordinator.cs` の `TargetName`、`ContentCacheDamage.cs` の `SupportedTarget`、`AbstractApplicationInitializer.cs` の `ContentDirectoryTarget`）が base と head で同じ | I6 | 機械検査 |

- ここでは答えない問いと所有する後続スライス: どれも [PLAY_CONTENT_RESOLUTION_PROGRAM.md](PLAY_CONTENT_RESOLUTION_PROGRAM.md) §8 の S4-5 の行と「S4-5a から移送した入力」が持つ。
  - 次に進める物: exe と content の表現・script の互換を登録の前に確かめる契約。開発・検証に限った今の承認を外す前提になる。
  - Windows の Player で進められる物: 単位の base への上書きと Editor の起動口、native の SHA-256、Player が持つ cache の根と回収、失敗の報告の文の Player 向けの書き分け、場面ごとの門と進みの量の公開、先読みの間の frame への影響の計測。
  - Windows で設計できる物: 環境変数に依らない設定の渡し方、target の固定の解消。
  - 実の LAN が要る物: 別の PC の取得元から Player が取る事。
  - 端末か toolchain が要る物: Android・iOS の Player（cache の置き場と lock、baked の `StreamingAssets`、設定の受け渡しと転送、ARM64 の build、cleartext の制限、大文字小文字を区別する file system、GPU と shader variant、suspend と kill）。置き場は S4-5 の行と §9.1 の表の S4-5 の行で、着手の時期は owner が決める。この slice の口と SampleGame の流れは platform に依らない code で書き、端末で変わるのは取得と cache の側である。
  - Scene System へ送る観察: AddTo が失敗した遷移は from を失ったまま終わる。content に限らない形である。この slice の待つ口は「game が全部を先に求める」という粗い代わりで、本来の置き場は遷移の中（古い Scene を外す前に、入る Scene が要る物だけを揃える段）である。失敗した遷移の後に game が戻る先の契約と、その段は [SCENE_SYSTEM_PROGRAM.md](SCENE_SYSTEM_PROGRAM.md) の入力にする（Phase D で移送する。この slice は遷移を変えない）。
- スライス分割の判断:
  - 先読み（P1・P2）と、待つ口と失敗（P3・P4）を分けない。同じ Player の build・publish・driver を使い、先読みだけでは「取れなかった時」が今のまま（Scene の無い画面）で残る。待つ口だけでは、押してから全部を取る待ちになり、Title に居る時間を使えない。2 つで 1 つの利用者の体験（Title の間に取り、入る時に待たず、取れなければ Title に残る）である。worker・HTTP・検証が IL2CPP で動く事は S4-5a が要求の組で示していて、先読みで変わるのは意図と、登録に渡さない事だけなので、先読みだけの slice に Player の build をもう 1 回払う価値は無い。
  - 遷移の中で止める形（AddTo の前に取得を済ませる段を遷移に足す）は、設計としては正しいが、この slice では採らない。遷移の順と失敗の後の状態は Scene System の program が持ち、今 SS-5 の前で動いている。待つ口を遷移の外に置けば、Scene System を変えずに同じ結果（古い Scene を外す前に取得が済む）になる。代わりに、game が求め忘れれば今の経路に入る（目的の 3 つ目の項）。
  - 取消で走っている取得も止める形（待つ口が自分の組を持ち、上限切れで HTTP の読みを切る）は採らない。供給の「止めるのは停止だけ」の規則と、合流した他の待ち手を守る数え方と、組の新しい終わりの状態が要り、供給の最も繊細な所に並行の欠陥を入れる。得るのは「応答の途中で取得元が直った時」だけである。止まる取得元では期限（約 30 秒）が型のある失敗を上限より先に返し、遅いが健全な取得元では、続きを保つ方が 2 回目の押下に有利である。
  - 待つ API を持たずに、先読みを「取得して登録する」に変え、状態（準備中・揃った・失敗）と再試行を公開する形は採らない。失敗が押す前に見える点は良いが、先読みの契約（登録しない、追い出さない、1 回だけ）を書き直し、公開面（状態、通知、再試行）が広がり、合否に人の目視が要る。
  - 上限切れ（P4 の取消）を実機の case にしない。取消は待ち手 1 つを外すだけの platform に依らない code で、offline の AC4 が保留点で決定的に確かめる。実機が答えるのは、IL2CPP の `HttpClient` で応答と無通信の期限が働くか（AC12）と、取得の最中の終了（AC13）である。
  - スパイクにしない。供給・先読み・期限は Editor で実証済みで、足すのは呼び出し 1 つと薄い口 1 つである。分からないのは実行時の事実で、判定 C の実機の case が答える。
- 判定定義: GO は AC1〜AC15 の全ての合格。NO-GO は 1 つでも不合格。CONDITIONAL ACCEPT は定義しない。
- 停止規則: 進める最低条件を満たし、現在の問いに致命的な反証がなければ GO で終了する。最低条件未達のまま終了しない。
- A3 後の例外承認: なし
- 決定記録: なし
- 本文へ転記した実装制約:
  - 待つ口は 1 つの公開の型（仮の名前 `ContentReadiness`）で、公開の操作は `EnsureAllAsync(CancellationToken)` の 1 つである。結果は値で返す（`Status`: `Ready`・`Failed`・`Canceled`、`FailureKind`: `None`・`Unreachable`・`NotFound`・`Integrity`・`Stopped`・`Other`、`Failure`: 元の例外。`Ready` と `Canceled` では null）。取得の失敗、取消、供給の停止、供給の無い単位の session（`Other`）のどれでも投げない（game は結果を待たずに投げっぱなしで呼ぶ）。進みの量、単位の名前、供給の型を公開しない。
  - `Canceled` は呼び手の token が取り消されている時だけ返す。意味は「待ちを止めた。走っている取得は続き、次の呼び出しはその続きを待つ」で、XML doc に書く。供給の停止で待ちが終わり、呼び手の token が取り消されていない時は `Failed` と `Stopped` を返す。
  - `EnsureAllAsync` は、索引の順に、未登録の単位ごとに既存の `EnsureRegisteredAsync(unit, token)` を待つだけにする。供給に新しい経路（全部をまとめる組、新しい取得の意図、組ごとの取消）を足さない。最初の失敗で止まり、残りは試さない。
  - 口は session を呼ばれた時に読む（作る時に掴まない）。initializer は口を `CreateSceneFactory` より前に作り、protected な property で host に渡す。factory の時点で session がまだ無い起動の形でも、呼ばれた時の session で答える。session が無い時と単位でない session の時も null にせず、`Ready` を返す（game の code が起動の形で分岐しない）。
  - 分類は、取得の結果が持つ `ContentExhaustedClass` を例外に持たせて読む。失敗した単位を選ぶ式は報告の文を作る所と 1 つにする（2 つ書かない）。報告の文字列を解析しない。取得元の尽きた印の無い失敗（容量の不足、lease の中の検証、追加の区間、放棄された組）は `Other`。
  - 遊べる Player の先読みの開始は、Editor の経路と同じ条件（単位の session の時だけ）と同じ呼び出しを `LoadPlayerFirstSceneAsync` の後に置くだけにする。`StartPrefetch` と供給の先読みの規則を変えない。
  - SampleGame の Title は、「スタート」で遷移を出す前に待つ口を待つ。上限は定数 120 秒で、新しい config の key を足さない。待ちの token は、Title が持つ取消（`OnPreUnLoadedImpl` で取り消す）と上限の合成にする。待つ間と揃わなかった時は、既存の subtitle の表示（`TitleViewModel.SubtitleText`）に 1 行出す（UXML と Scene の asset を変えない）。待つ間の押下は捨てる。待ちの後、Title の取消が立っていれば何もしない（log も表示も出さない）。揃った時は `SceneFlow.CanStartSwitch` を確かめ直してから遷移を出す。揃わなかった時は遷移を出さず、次の押下でやり直す。
  - game の log の行は判定が読むので文言を固定する。`Start requested.`（今の文言。待ちを始める押下の時だけ出す。捨てる押下では出さない）、`Start blocked: content is not ready (status=<Status> kind=<FailureKind>)`（Warning）。単位でない起動では待つ口が同期で `Ready` を返すので、行の並びは今と同じである。
  - 実機の case は S4-5a と同じく、case ごとの新しい cache root（bootstrap の組だけ）、取得元の全体の 2 倍以上の `content:unitDiskBudgetBytes`、`content` を空にした Player の写しを使う。待ちは全て有限の期限を持ち、期限切れを合格にしない。server の `program.json` の書き替えは、別名に書いてから置き換える（server は request ごとに読むので、半端な file を読ませない）。
  - S4-5a の driver（`tools/s45a-player-units.ps1`）の冒頭の説明に、単位の case の AC5・AC6・AC9 の読みは S4-5a の時点の物で、今の読みは新しい driver が持つ事を書く。S4-5a の case の code は変えない。
  - 互換の case や fallback、使わない引数、Player 用の新しい config の key、Player の起動の製品の口を足さない。
- 未決事項: なし（計画全体の凍結は未承認）。担当の立場は次のとおりで、凍結がこれを認める。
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
| `unity/Assets/SampleGame/DependOnAll/GameSceneFactory.cs`（148） | 待つ口を `TitleScene` に渡す | host | +5〜8 |
| `unity/Assets/SampleGame/OutGame/Title/TitleScene.cs`（109） | 「スタート」で、待つ口を上限つきで待ってから遷移を出す。待つ間と揃わなかった時の表示と log。Title の寿命の取消 | Scene（Title）の寿命。待ちの token は Title の取消と上限の合成 | +45〜65 |
| `unity/Assets/SampleGame/OutGame/Title/TitleViewModel.cs`（29）・`TitleView.cs`（124） | subtitle に状態の 1 行を出す口 | 表示 | +10〜20 |
| `unity/Assets/OneStarMaker/Tests/Editor/Build/Units/ContentReadinessTests.cs`（新規） | AC1〜AC8 の case（`UnitDemandHarness`・`ScriptedUnitOrigin`・上書きの起動の足場の上） | test | 300〜400 |
| `unity/Assets/SampleGame/Tests/Editor/Build/PlayerUnitEndToEndTests.cs`（308） | `[Explicit]` の Player の case を 3 つ足す（AC10・AC11 の `LaunchPlayableUnitsPrefetchHuman`、AC12 の `LaunchPlayableUnitsStallRecoverHuman`、AC13 の `LaunchPlayableUnitsCloseDuringPrefetch`）。AC12 と AC13 の準備は S4-5a の対象の選び方を使い、AC12 の起動の case が server の規則を 2 回書き替える。case は server の記録の path を driver から受け取って読む | test | +170〜220。500 行を超えるので、Player の単位の準備と観測を別の file に分ける（分け方は実装が決め、既存の case の動きを変えない） |
| `tools/s45b-player-readiness.ps1`（新規） | 判定の process の列。S4-5a の driver と同じ基盤の scenario で、合否は判定しない。`-Only` を持ち、単位用の Player の写しを独立の case にする（S4-5a の実装レビューの非阻害の指摘を入れる） | 検証の driver。基盤と server は変えない | 240〜300 |
| `tools/s45a-player-units.ps1`（204） | 冒頭の説明に、単位の case の読みが S4-5a の時点の物である事を書く。動きは変えない | 検証の driver | +2〜3 |

docs（13 章、04 章、実測の事実、親 program）は Phase D の harvest で変える。

## 4. 実装計画

- 変更対象: §3 の表の file。
- 順序: (1) AC1〜AC8 の test を先に書く（待つ口が無いので compile しない事を確かめてから、口を足す）。(2) 分類を選ぶ口、例外の値、`ContentReadiness`。(3) initializer の 2 つの呼び出し。(4) SampleGame の Title の流れ。(5) Player の case と driver。(6) XML doc と code の comment（先読みを始める所の記述、`Canceled` の意味）。
- Phase B から Phase A へ差し戻す条件:
  - 既に cache に在る単位の要求が取得元へ行く（AC2・AC11 が成り立たない）。「揃った後は取得元へ行かない」が崩れるので、口の意味を決め直す。
  - 待つ口を足すのに、供給か `Distribution/` か `SceneSystem/` の動きを変える必要がある。
  - Title の表示に UXML か Scene の asset の変更が要る。
  - AC12 の条件（先読みの失敗、要求の失敗、分類）を既存の log の欄と server の記録で示せない。
  - 上書きを重ねた session で、起動の組の外の単位の追加が `EntryAmbiguous` で拒まれる（AC8 が成り立たない）。I8 の前提（起動の組の導出）が崩れているので、Editor の単位の Play の門の範囲を決め直す。
- 対象外を維持する方法: AC9 と AC15 の機械検査。`ContentReadiness` は `EnsureRegisteredAsync` を呼ぶだけで、供給の列・合流・取消の規則に手を入れない。

## 5. テストとレビュー計画

- 単体テスト: AC1〜AC8（`ContentReadinessTests`）。既存の `ContentUnitDemandTests`・`ContentUnitPrefetchTests`・`ContentUnitSupplyFailureReportTests`・`ContentUnitOverlayStartupTests` は変えずに通す。
- 差し戻し中の起点 `-Filter`: `ContentReadinessTests|ContentUnitDemandTests|ContentUnitPrefetchTests|ContentUnitSupplyFailureReportTests|ContentUnitOverlayStartupTests`
- 判定必須テスト（GO 候補 head）:

| 条件 | test の完全名または証拠 |
|---|---|
| AC1 | `OneStarMaker.Tests.Editor.Build.Units.ContentReadinessTests.NoUnitSession_IsReadyWithoutSupply` |
| AC2 | `…ContentReadinessTests.EnsureAll_RegistersEveryUnitInIndexOrder_AndLaterRequestsStayLocal` |
| AC3 | `…ContentReadinessTests.EnsureAll_ReturnsFailureKind_AndStopsAtTheFirstFailure`（4 つの TestCase）、`…ContentReadinessTests.EnsureAll_SucceedsAfterTheOriginIsRepaired` |
| AC4 | `…ContentReadinessTests.Cancel_StopsOnlyTheWait_AndTheNextCallContinues` |
| AC5 | `…ContentReadinessTests.EnsureAll_FetchesAfterThePrefetchHalted` |
| AC6 | `…ContentReadinessTests.EnsureAll_WaitsBehindARunningPrefetch` |
| AC7 | `…ContentReadinessTests.StoppedSupply_IsFailedStopped_NotCanceled` |
| AC8 | `…ContentReadinessTests.EnsureAll_AddsTheRestAfterTheOverlay` |
| AC9・AC15 | 機械検査（下） |
| AC10〜AC14 | 実機の case の原記録と判定 C の照合 |

  限定 run の filter は上の起点と同じ。namespace は既存の同じ folder の test に合わせる。
- 誤った実装の patch（patch の file は判定 C の担当が言明から書く）:

| ID | 言明 | 落ちる条件と test |
|---|---|---|
| M1 | 単位でない session で待つ口が供給を探して例外を投げる | AC1 |
| M2 | `EnsureAllAsync` が最初の 1 単位だけを揃えて `Ready` を返す | AC2 |
| M3 | 取消で供給の `Stop` を呼ぶ | AC4 |
| M4 | 分類を全て `Other` にする | AC3 |
| M5 | 最初の失敗の後も残りの単位を試し、最初の失敗を返す | AC3（`u2` が登録され、取得元の記録に `u2` が在る） |
| M6 | 供給の停止の取消を `Canceled` で返す | AC7 |

  実機だけが落とす patch は使わない。AC10〜AC13 の合格の証拠は、起きた事の行（先読みの成功の行、blocked の行、2 つ目の `Start requested.`、止めた応答の最中の終了）を含み、足していない実装では出ない。
- 全回帰ゲートの適用除外: なし
- 全回帰ゲートの実行条件: `-WithGraphics`
- 統合・Unity テスト: 実機の case（下）。
- 操作・実行時・目視条件の検証経路（driver `tools/s45b-player-readiness.ps1`、新しい RunId）:
  1. `BuildPlayable`（S4-5a と同じ）。別の case で、`content` を空にした単位用の Player の写しを作る。
  2. 単位の publish（`SampleGameUnitReleaseBatch`、`-osmPurpose spring-full`、run 固有の取得元の root）。結果 file の revision と索引の digest を取得元の head と索引の実 bytes に照らす。
  3. AC10・AC11: 新しい cache root に `AcquireBootstrap`。模擬の server を規則なしで loopback に起動し、ready を確かめてから `LaunchPlayableUnitsPrefetchHuman`。test は初回 Scene の行の後、bootstrap の外の全ての単位の先読みの成功の行を待ち（300 秒）、cache の一覧を `prefetched.json` に残す。実行担当は `prefetched.json` を見てから、Title の画面を保存し、空の `click` を置いた直後に「スタート」を 1 回 click する。`observed.json`（`Player ready`）の後、InGame の画面を保存し、全ての `supply start` の終わりを確かめて空の `close` を置く。
  4. AC12: 新しい cache root に `AcquireBootstrap`（止める対象を選んで準備の record に書く）。driver が server の規則を「対象の file を head の前で止める」にして起動し、ready を確かめてから `LaunchPlayableUnitsStallRecoverHuman`。test は対象の単位の先読みの失敗の行を待ち（120 秒）、`program.json` を「対象の file を 1 byte の後で止める」に置き換えて `prefetch-failed.json` を残す。実行担当はそれを見てから、空の `click` を置いた直後に「スタート」を click する。test は game の log の `Start blocked` の行を待ち（click から 90 秒）、server の記録に (2) の `client-closed` の行が出てから `program.json` の規則を空に置き換えて `blocked.json` を残す。実行担当はそれを見てから Title の画面を保存し、空の `click2` を置いた直後に「スタート」をもう 1 回 click する。`observed.json`（`Player ready`）の後、空の `close` を置く。
  5. AC13: 新しい cache root に `AcquireBootstrap`。driver が server の規則を「対象の file を 1 byte の後で止める」にして起動し、`LaunchPlayableUnitsCloseDuringPrefetch`。test は server の記録の `stall-start` の行を待ち（初回 Scene の行から 60 秒）、閉窓を要求して終了を待つ（120 秒）。操作は無い。
  6. AC14: `LaunchPlayable`、`BuildSmoke`、`LaunchSmoke`（S4-5a と同じ）。
  - 担当: 判定 C の実行担当（Unity と Player の build・起動と desktop の操作ができる Windows の環境）。保存する証拠は case ごとの起動の引数、渡した key、索引と manifest、cache の一覧（起動の前、`prefetched`、終了の後）、click と閉窓の UTC、期限と実測の時刻、未抽出の Player の log と game の log、server の規則の各版と `requests.jsonl`、保存した画面。
- 未知の操作経路の疎通結果と、必要な検証支援・確認地点: 次は source から読んだだけで、Player では未確認。全て Unity の build を要するので、初回確認は判定 C の実行担当が行う。
  - IL2CPP の Player で、先読みの worker が Title の表示と並んで走る事（AC10）。frame への影響は測らない（後続）。
  - IL2CPP の `HttpClient` で、応答の期限（head の前の止まり）と無通信の期限（body の途中の止まり）が働いて、止まった読みが終わり、接続を手放す事（AC12 の (1) と (2)）。Editor の Mono では約 31 秒と約 35 秒だった。Player で終わらなければ AC12 は期限切れで不合格になり、§4 の差し戻しではなく、取得口の Player での問題として親 program へ送る。
  - 取得の最中の終了（AC13）。Editor の Play の停止では、止まる server に先読みが当たっている間の停止から約 2 秒で接続が 0 になり、`staging/` は空だった（実測の事実の S4-3b-4 の項）。Player の終了は同じ停止の経路（`Application.quitting` → `ReleaseAll`）を通るが、未実行。
  - game の log（ZLogger）が行を file に出す遅れ。AC12 の 90 秒はこの遅れを含む。S4-5a の `Player ready` の待ちは同じ読み方で通っている。
  - desktop の操作で「スタート」を click する経路。S4-5a の AC6 の最初の run は操作画面を取得できず click の期限に達した。実行担当は判定の run の前に、単位の key の無い Player で click の経路を 1 回確かめる（合否には使わない）。
- 人間の判断が必要な条件と合意した担当・証拠の受け入れ方: なし（保存した画面は観察の記録で、合否は log と記録で決める）
- 高コスト証拠: Player の build 2 回（playable と smoke）と単位の publish 1 回、人の操作のある起動 2 回（click は合計 3 回）、操作の無い起動 3 回。期待値は実装から独立に導く: 先読みの対象は索引の単位から bootstrap の閉包を引いた集合、cache の一覧は test が directory と manifest の bytes から採り、取得元への request は server の `requests.jsonl` が持つ。AC12 の 3 つの規則の版と書き替えの時刻は test が record に残す。
- 判定 C の照合 script の方式: 判定 C の offline 実行。入力は case ごとの Player の log、game の log、record、cache の一覧、server の記録で、AC10〜AC14 の行の有無・順序・値・時刻を照合する。合成 fixture の場合と期待は次のとおりで、file は凍結の直前の照合の試行で主担当が作る。script と fixture は git に入れず、判定の evidence bundle に置く。
  - AC10: 合格の組（合格）、先読みの成功の行が 1 単位ぶん無い（不合格）、先読みの行の `registerCalls` が 1（不合格）、click の前に `kind=Request` の行が在る（不合格）、`prefetched` の一覧に単位が欠ける（不合格）、manifest の SHA-256 が索引と違う（不合格）、単位の GET が server の記録に無い（不合格）、300 秒の期限切れ（不合格）。
  - AC11: 合格の組（合格）、click の後に server の request の行が在る（不合格）、要求の行の `deliveredBytes` が 0 でない（不合格）、要求の行が単位を 1 つ覆わない（不合格）、`registerCalls=0` の成功の行（不合格）、`Player ready` が無い（不合格）、game の log に Error の行（不合格）、`Start blocked` の行（不合格）、終わりの行の無い `supply start`（不合格）、終了の後の cache が click の前と違う（不合格）。
  - AC12: 合格の組（合格）、先読みの失敗の行が無い（不合格）、先読みの失敗の後に `kind=Prefetch` の終わりの行が増える（不合格）、対象より後ろの単位の GET が 1 回目の click の前に在る（不合格）、`Start blocked` の行が無い（不合格）、blocked の `kind` が `Other`（不合格）、blocked の `status` が `Canceled`（不合格）、要求の失敗の組の `registerCalls` が 1（不合格）、1 回目の click と blocked の間に `Home → InGame 失敗` の行（不合格）、同じ間に `Player ready`（不合格）、blocked まで 90 秒を超える（不合格）、`status` 0 の `stall-start` が無い（不合格）、`status` 200・`bytesSent` 1 の `stall-start` が無い（不合格）、どちらかの `client-closed` が無い（不合格）、2 つ目の `Start requested.` が無い（不合格）、2 回目の後に `Player ready` が無い（不合格）、終了の後の cache に単位が欠ける（不合格）。
  - AC13: 合格の組（合格）、終了コードが 0 でない（不合格）、120 秒の期限切れ（不合格）、`Application quitting` の行が無い（不合格）、その行の後に Error の行（不合格）、閉窓の要求が `stall-start` より前（不合格）、終了の後の cache に対象の単位が在る（不合格）、bootstrap の単位が欠ける（不合格）。
  - AC14: S4-5a の AC10 の合成例に、game の log の `Start blocked` の行（不合格）を足した物。
- 機械検査: AC9 は `ContentReadiness.cs` に対する `SceneSystem` の検索が 0 件。AC15 は S4-5a と同じ手順。`pwsh tools/docs-audit.ps1`。
- A0/A1 主担当・モデル・ベンダー: Claude（Anthropic）。モデルの版は記録しない
- 独立レビュー・証拠の監査の担当・モデル・ベンダー: A2 は下の §5.1。C' は未定（Phase A に関与していない担当を予約する）
- 独立性の推奨（別系列）を満たせない場合の記録: A2 の 3 件は主担当と同じ系列の別 session である。別系列は外部計画レビューで補う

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
