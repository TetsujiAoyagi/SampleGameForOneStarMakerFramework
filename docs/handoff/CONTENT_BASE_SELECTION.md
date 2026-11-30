# 「自分の base」の選び方と pin の経路 — S4-3d

## 0. メタデータ

このtracked文書の全Phase欄では、各成果物の取得案内を渡す既存の引渡し先・担当と状態（未生成／未保存／ローカル固定済み（未昇格）／引渡し未完了／確認済み）を、公開可能な範囲で記録する。取得に使うreference・期待packageSha256の実値、ローカルpath、内部catalog/receiptはこの文書へ転記しない。空欄を保存済み・引渡し済みと扱わない。

- type: `slice`（[program](PLAY_CONTENT_RESOLUTION_PROGRAM.md) §8 の S4-3d。分け方は §2.5）
- status: `A`（A3 の統合案。外部計画レビュー 5 巡を反映済み。未凍結）
- branch: `claude/content-base-selection`（PR の base は `develop`）
- implementation base commit: `3b79733b5c43ac0a9ef71393d6df831b5c1fe415`（`develop`、2026-11-28。Phase B は S4-3b・S4-3c の merge の後に base を取り直す。§4）
- implementation head commit: `未固定`
- A3 凍結記録: 未凍結
- risk: `normal`（変えるのは SampleGame の Editor の internal の型だけで、Framework の public の面・asmdef の参照・`Scripts/Runtime/`・`Scripts/Editor/`・所有者と寿命・並行処理を変えない。program の行の risk のまま）
- owner: root（依頼者）
- created: 2026-11-28
- expires: 2026-12-31、または Phase D で harvest・削除した時点
- harvest to: [18 章](../../unity/Assets/Docs/Architecture/18-asset-description.md)「宣言からの Play 経路」（取得の操作の pin、Play の候補の pin の拘束）、[13 章](../../unity/Assets/Docs/Architecture/13-resource-system.md)「取得元と取得」の digest の出所（host が pin を運ぶ例）と「まだ保証しないこと」、[program](PLAY_CONTENT_RESOLUTION_PROGRAM.md) §8 の S4-3d の行と後続へ送る入力
- Phase A snapshot の取得案内・状態: 該当なし（機械向けの期待値・照合 script は無い。§5。レビューの入力は本書と base の code だけ）
- Phase B result snapshot / evidence bundle / C' blind bundle の取得案内・状態: 未生成
- 引継ぎ票:
  - 次の Phase・役割: Phase A の A3（owner）。
  - 次の作業: owner の凍結の判断（§2.9 の O-0〜O-4 の裁定を含む。外部計画レビューは 5 巡目まで反映済み、§5.1）。凍結の後、S4-3c の merge の後に base を取り直してから Phase B。
  - 読む範囲: 既定（全節）。
  - 引き継ぐ commit: この票を含む commit（SHA は PR の状態ブロックと起動指示で渡す）。
  - 必要な権限: 読み取りだけ（凍結の判断は owner）。
  - 停止規則: §2.7。凍結の前に Phase B を始めない。
  - 引き渡さないもの: なし（C' 用の入力はまだ無い）。

### 実測の方法

- base `3b79733b` の worktree（clean）で code と文書を読み、行数は `Get-Content` の行の数で数えた。Unity は起動していない。
- S4-3b の HANDOFF（未凍結の案。S4-3b の worktree の `docs/handoff/LAN_CONTENT_ORIGIN.md`）は「他の行との境界と前提」の節だけを読んだ。S4-3c の HANDOFF は読んでいない（未確認）。4 巡目（2026-11-30）で、S4-3c の凍結版（commit `a0401187`）の §2.1・§2.8・§2.9・D-1〜D-6 と、merge 済みの S4-3b の `ContentAcquireLauncher.cs`（`develop` `f0bad7c0`）の `ContentAcquireKey`・`Admit`・`Start` を読んだ。本書の §1 の現況の行と行番号は base `3b79733b` の時の物のままで、Phase B が取り直す（§4 の (1)）。

## 1. 目的と対象外

- 目的: 自分の checkout に対応する base（同じ目的の目的 build のうちの 1 つの revision）を、取得元の head（最後に publish された物）ではなく、bytes と別の経路で届く pin で選んで取得し、Editor の Play（経路 Built と Built + local edits）の base に使えるようにする。pin を書く者（CI、VCS の adapter、人）を後から足せるよう、pin を受け取る側の形（置き場所、形、読む時点、読めない時の扱い）をここで決める。pin が読めない・取得元に無い・digest が合わない時は、head や別の revision に黙って切り替えずに理由を示し、pin の無い利用者の動きは今のまま変えない。
- 利用者: (a) 部分 checkout で編集し、上書きの Play で確かめる開発者（自分の変更から作られた base や、自分の checkout と同じ時点の base を使いたい人）。(b) pin を書く道具の作り手（CI の publish、VCS の adapter、checkout hook。program の外か後続の行）。
- 目的・利用者の改訂の記録: A0 の文言のまま（改訂なし）。
- 対象外（所有は §2.6）:
  - pin を書く仕組み: CI の publish（program §10 の U9）、VCS の adapter と「作業中の変更を CI に渡す手順」（S5）、checkout hook と Play を押した時の取得（S4-3c）。本書は pin を受け取る側だけを持つ。
  - 取得の走り方（LAN の取得元、期限、進捗、合流。S4-3b）と始め方（S4-3c）。`ContentAcquisition` と取得元の型は変えない。
  - 遊べる Player の入口: S4-2 から来た欠陥 (1)(2) と S4-2 の driver の再実行（S4-3d-2 の案）、複数の Player から選ぶ UI（作らないと決めた。§2.2 の D-11）。
  - 上書きの計画の側の「記録の無い base」の 2 件と、manifest の `index` からの見分け（S4-3d-3 の案）。
  - 取得元が持つ revision の一覧、目的をまたぐ catalog、互換でない head の下の古い互換な revision へ進むこと（要らない・進まないと決めた。D-5・D-6）。`ContentPurposeIndex.Select` の製品の呼び手（D-7）。
  - 選んだ base の記録の file が壊れている時の上書き（program §10 の U11 の (x)。所有なしのまま）。

- 現況（base `3b79733b`）:

| 事実 | 場所 | 本書に効く点 |
|---|---|---|
| 取得の要求は任意の pin（`ContentPin`: revision と小文字 64 字の digest。生成の時に形を検査する）を持ち、調停は pin があれば head と申告を使わず、pin の組を対象にする。`PinnedOnly` の取得元は pin が無ければ「pin が要る」と残して飛ばす | `Runtime/BuildContent/Distribution/ContentAcquisitionTypes.cs`（143 行。`:9-21`、`:37-57`）、`ContentAcquisition.cs`（332 行。`:85-99`）、test `ContentAcquisitionTests.cs:172,190` | pin を運ぶ口は Framework に既にある。本書は Framework を変えずに、host が pin を入れる |
| 製品で `ContentPin` を作る code は無い。取得の操作は要求を pin なしで作る | `SampleGame/DependOnAll/Editor/Build/ContentAcquireLauncher.cs`（286 行。`:180-181`）。`new ContentPin(` の grep は test だけ | 今の取得は常に head（申告）で対象を決める |
| 取得の設定は開始のたびに読む（Delivery の窓の cache root と budget、入口の RunPurpose、取得元の列、選んだ base の記録の path）。取得元の列は手元の publish 済みの directory 1 つで、申告を認める。場所の上書き file（`UserSettings/OSMContentOrigin.json`）が壊れている時は既定に戻して Warning にする | `ContentAcquireLauncher.cs:76-96,278-284`、`ContentOriginSettings.cs`（57 行。`:37-55`） | pin も同じ時点（開始のたび）に読む |
| 取得元は revision を指定した照会に、head の revision と違えば root の直下の `<revision>/transport.json` を開けた時に申告の digest の無い `Found` で答える。publish の公開先は `artifacts/bs2b/transport/<identity>/` で、manifest の `revision` は build の identity と同じ | `IndexedContentOrigin.cs`（147 行。`:65-80`）、`Editor/Build/Content/ContentTransportPublisher.cs:123`、`SampleGameContentBatch.cs:112` | 手元の publish 済みの directory から、pin の revision を Runtime を変えずに取れる |
| batch は publish の後に結果 file `last-result.json`（`identity`・`manifestSha256`・`declaration` などの欄）を確定し、その後に取得元の head を今回の publish に書き換える。head は「最後に成功した publish」で、同じ取得元の root に publish する全ての checkout が動かす | `SampleGameContentBatch.cs`（202 行。`:117-128`） | 別の checkout や後の publish が head を動かすと、head の取得は自分の checkout と違う時点の base を取る。結果 file の 2 欄は pin の値そのもの |
| 取得が `Acquired` か `AlreadyInstalled` で終わると、選んだ base の記録（`UserSettings/OSMContentBaseSelection.json`、cache root・contentSet・target ごと）に対象の組と digest の出所を書く。Play ボタンの入口は記録を読み、記録の組と同じ install を「選んだ時刻より後の新しい install が無い限り先頭」に並べて検証する。記録が使えない時は Warning で、Play を拒まない | `ContentAcquireLauncher.cs:188-218`、`ContentBaseSelection.cs`（135 行）、`PlayEntryInterceptor.cs`（289 行。`CollectFacts` の `:239-248`）、`PlayEntryCandidates.cs`（209 行。`Select` の `:40-111`） | pin で取った組は、今の記録の経路で Play に届く。Play の並びの規則は変えずに済む |
| 経路 Built + local edits の上書きの base は、入口が選んだ候補の install である。計画は base の manifest の `sourceFiles` と閉包の記録を手元の file と比べて編集を出すので、base が checkout と違う時点の物なら、開発者が触っていない差も編集として出る（18 章は「base より古い checkout は編集として計画に出る」と既知の制約に書く） | `PlayEntryCandidates.cs:83-86`、`Editor/Build/Content/ContentOverlayPlanner.cs`（225 行。`:46-78`）、[18 章](../../unity/Assets/Docs/Architecture/18-asset-description.md)「上書きの build と逆引き」の「検出に現れないもの」 | 「自分の base」を取れば、計画に出るのは自分の差だけになる。逆に違う時点の base では要らない上書きが作られる |
| 取得元の差込口は照会（`FindAsync`）と bytes を開くこと（`OpenArtifacts`）だけで、revision の一覧を返す口は無い。調停は digest が対象と同じで互換でない時 `TargetUnusable` で終わり、別の revision へ進まない。13 章は一覧と古い互換な revision へ進むことを「まだ保証しないこと」に書く | `ContentOrigin.cs`（118 行。`:23-36`）、[13 章](../../unity/Assets/Docs/Architecture/13-resource-system.md)「取得元と取得」の段 3 と「まだ保証しないこと」 | 一覧が無いと「古い互換な物へ進む」は作れない（D-5・D-6） |
| `ContentPurposeIndex.Select` の製品の呼び手は無い（grep で test だけ）。13 章は「選んだ build は install と登録の検証を省かずに通す」と書く | `ContentPurposeIndex.cs`（282 行。`:181`）、13 章「目的 build の索引と選択」 | 本書が呼び手を足さなければ、検証に通す項目の対象が生じない（D-7） |
| 遊べる Player の入口は、`players/` の下の ordinal で最大の identity の Player だけを選び、使えなければ古い Player へ戻らない。base は Player 自身の build の revision と digest の install だけに決める | `PlayablePlayerLocator.cs`（112 行。`:65-80`）、`PlayEntryCandidates.ResolvePlayerBase`（`:156-191`）、18 章「遊べる Player に上書きを重ねて起動する」の 1・2 | Player の base は pin と別の規則で既に固定されている（D-11） |
| 入口は `player-compat.json` を `PlayerCompatibility.FromJson`（schema の版と記録の digest の自己照合だけ）で読み、記録の `identity` を選んだ Player の identity と比べない。観測の 1 回分は Player の log を読んでから process の生死を見る。log の読みの `IOException` は空の文字列になる | `PlayerOverlayLaunch.cs`（350 行。`:130-144,301`）、`PlayerCompatibility.cs`（151 行。`:115-126`）、`PlayerOverlayStartupObserver.cs`（200 行。`:123,167-177`） | program の「S4-2 から移送した入力」の (1)(2) の現況。本書は変えない（S4-3d-2 の案） |
| 計画は記録の有無と root の状態から「作り直せない」理由を決め、`NotInBase` は記録が「あり」で集合に無い root の source が欠けた時に付く。Play は理由を 3 つの組に分けて毎回示し、止めない | `ContentOverlayPlanner.cs:151-165,202-208`、`PlayEntryOverlay.cs`（236 行。`:187-191`）、18 章「宣言からの Play 経路」の 9 の「作り直せない root」 | 「NotInBase で止めるか」は S3-4b の owner の裁定（止めずに示す、黙らせる設定は無い）と同じ答えにする（D-10） |
| S4-3a の検証の driver は基盤の上で、X の batch の publish（`Invoke-ScenarioBatch`）、Y の管理する file（Delivery の設定・取得元の場所）、窓のある Editor での取得（`ContentAcquireLauncher.Start` と `LastResultJson`）と Play、固定 patch（`PlayerOverlayEdits/ac01-title.patch`）を使う。基盤の offline test は driver の列を構文木で走査する | `tools/s43a-local-origin.ps1`（507 行。`:207-227,341,476-489`）、`tools/Harness/Tests/ScenarioDriver.Tests.ps1`（459 行。`:284-285`）、[Harness README](../../tools/Harness/README.md)「実機の検証の scenario」 | 本書の E 系列は同じ形で書け、基盤に足す操作は無い |
| S4-3b の案（base の時点で未凍結。2026-11-30 時点で merge 済み、PR #221。merge 後の形は §2.8）は、pin を `ContentAcquisitionRequest.Pin` のまま使い、HTTP の取得元も revision を指定した照会に `<revision>/transport.json` で答えるとする。S4-3b は `ContentAcquireLauncher` の `ContentAcquirePorts`・`Start(ContentAcquirePorts)`・`RunAndStore`・`RunAsync`（取得の呼び出しと進捗の受け取り）を変える | S4-3b の HANDOFF「他の行との境界と前提」 | pin の経路は取得元の種類に依らない。`RunAsync` を両方の行が触る（§2.8） |

- UC ごとの利用者の入力:

| UC | 利用者が選ぶ・入れるもの | 機械が決めるもの（誰がいつ） | 目的からの正当化 |
|---|---|---|---|
| U1 pin を置く・変える | checkout の `UserSettings/OSMContentPin.json` の entry 1 件（contentSet・target・revision・manifestSha256）。実行時の操作。CI・VCS の adapter・hook が書くまでの間は人か外部の道具が書く（値は batch の結果 file の `identity` と `manifestSha256` を写す） | pin を読む時点（取得の開始のたびと Play の入口の判定のたび。自動）。pin が head より優先すること（規則。既定値） | 目的の「bytes と別の経路で届く pin で選ぶ」。どの revision が自分の checkout に対応するかは、pin を書く者だけが知る事実で、program の中に機械が導ける出所が無い（U9・S5） |
| U2 取得する（今ある操作） | 「Acquire content」のボタン（変えない） | pin があれば pin の組、無ければ head（自動）。結果の digest の出所 `Pinned`（自動） | 入力を増やさない |
| U3 Play を押す（今ある操作） | なし（変えない） | pin がある時は pin の組の install だけで Play し、無ければ取得（S4-3c）して入り、取れない時と pin が読めない時は理由を示して止まる（自動。D-4） | 目的の「自分の base を使う」「黙って切り替えずに理由を示す」 |
| U4 pin を外す | entry か file を消す（実行時の操作） | 外した後は head の規則（既定値） | pin の無い利用者と同じ動きに戻れる |
| U5 pin を書く道具を作る（利用者 (b)） | file の形に従って書く（開発時の宣言） | 読む側の検査と規則（host。変えない） | 目的の「pin を書く者を後から足せる」。読む側の形を決めれば、書く側は API なしで足せる |

自己点検: 目的が求める入力は pin そのもの（U1）だけで、U2・U3 の操作は今と同じ。pin を置かない利用者に入力は無く、動きも変わらない（§2.3 の N2）。target は host の固定値だが entry に持たせる（D-2 の理由）。

## 2. 意思決定と受け入れ境界

### 2.1 用語（S4-3a の用語に足す物）

- **自分の base:** 開発者の checkout に対応する目的 build の revision。対応を決めるのは pin を書く者で、本書の code は対応の正しさを判定しない。
- **pin の file:** checkout ごとの `UserSettings/OSMContentPin.json`（git 管理外）。host（SampleGame）の形で、Framework は知らない。
- **pin の経路:** pin の file → 取得の要求の `Pin` と合流の key → 選んだ base の記録 → Play の候補（pin がある時は pin の組の install だけ。D-4）。

### 2.2 設計の決定（担当が決めた物。理由つき）

- **D-1 規則:** 取得の対象は、(1) この checkout の pin の file にその contentSet と target の entry があれば、その組、(2) 無ければ申告を認める取得元の head（今のまま）、(3) どちらも無ければ `NotFound`。revision の名前の大小、install の時刻、publish の新しさでは選ばない。理由: 「自分の」を決める事実は checkout の側にあり、取得元の head は全ての checkout が動かす共有の値なので、head を規則の主にすると後の publish に引きずられる（§1 の現況の 5 行目）。
- **D-2 pin の置き場所と形:** checkout の `UserSettings/OSMContentPin.json`。形は `{"version":1,"pins":[{"contentSet","target","revision","manifestSha256"}]}`。取得の開始のたびに読み、Editor の中に写しを持たない（取得元の場所の file と同じ扱い）。製品の code は pin の file を書かない。理由と退けた代替:
  - git 管理外の checkout ごとの file にするのは、pin が「この checkout の」事実で、書く者（hook・VCS の adapter・人）が checkout の操作と一緒に書けるからである。
  - 退けた: (i) tracked の file（VCS が checkout と一緒に運ぶ）。CI が build の後に commit する仕組み（U9）が要り、build と commit の順で pin が 1 つ遅れ、commit が増える。(ii) 取得元の側で source の revision から build を引く対応表。checkout の source の revision を知る口（VCS の adapter、S5）が要る。どちらも後から書く側として足せる（書いた結果を同じ file に置けばよい）。
  - target を entry に持たせるのは、head と選んだ base の記録が (contentSet, target) の key なので、target の無い pin が後で足す target に黙って当たらないようにするためである。
- **D-3 読めない pin:** file はあるが読めない・版が 1 でない・その contentSet と target の entry が 2 件以上・entry の値が `ContentPin` の検査に落ちる時は、取得を始めずに拒む（理由に pin の file の path と読めない理由。cache と選んだ base の記録に触れない）。head に戻らない。理由: 利用者は pin を置いた時点で head を使わない意思を示しているので、読めない pin を「pin なし」と読むと別の base へ黙って切り替わる（program §4.1）。他の contentSet の entry だけが壊れていても、その entry だけを無視しない（file 全体を読めないとして扱う）。理由: 1 つの file の一部だけを信じる規則を作らない。**拒否の形（横断計画レビュー P1-2 を採用。S4-3c の凍結版 `a0401187` の §2.1・§2.9 に揃えた）:** 読めない pin は、S4-3c が launcher に足す internal の `Start(trigger)` の始まり方の `Refused`（同じ入力では何度呼んでも始まらない）として返す。S4-3c の Play の入口はこれで `Blocked` に、依頼の処理は Warning を出して依頼を消す（毎秒の再試行にならない）。本書は S4-3c が作る `Refused` の枝（設定の読みの失敗）に、pin の読みの失敗を 1 つの条件として足す。internal の `Refused` は番号を使わず直近の結果を変えない（S4-3c の決め）。public の `Start()` と internal の `Start(ContentAcquirePorts)` の wrapper は、今の設定の読みの失敗と同じく新しい番号の `Failed`（`reason` に pin の file の path と読めない理由）を直近の結果に置いて返す（今の wrapper は設定の読みの例外を `Failed` にする。`ContentAcquireLauncher.cs:241-250`（`develop` `f0bad7c0`）。S4-3c の `Refused` の 2 つの原因を wrapper で分けずに済み、wrapper の契約が変わらない。5 巡目の V5-1 を採用）。`reason` の文字列で制御を分けない（以前の版の「`reason` の頭（`The pin file `）で見分ける」をやめた）。`ContentAcquireOutcome.state` の doc の文（`:19`）に、`Failed` の理由に pin の file が読めないことを含むと足す。
- **D-3a 合流の判断に pin を入れる（外部計画レビュー X-1・Y-1 の (b)。横断計画レビュー P1-2 で merge 済みの S4-3b の形と凍結した S4-3c に揃えた）:** pin の file は `Start` の設定の読み（S4-3b が main thread で 1 回読む `LoadSettings`）の中で 1 回だけ読み、その (contentSet, target) の読みの結果（pin なし、または revision と digest）を合流の key `ContentAcquireKey` の欄に足す。操作はその key と読んだ設定を持って `RunAsync` に渡し、`RunAsync` は pin を読み直さない。合流・待ち・始めるかは S4-3b の純粋な関数 `Admit` が key の等しさで決めるので、pin が違えば `Admit` は `Reject` を返し、S4-3c の internal の `Start(trigger)` では走っている操作の id を持つ `Deferred`（その操作の終わりを待ってから自分の取得を始める）、public の wrapper では今のまま「他の取得が走っている」の新しい番号の `Rejected` になる。新しい比較の関数は並べない（外部計画レビュー Z-2）。合流を判断する入口（窓のボタン、S4-3c の Play の入口と依頼の処理）は全て `Start` を通り、pin を自分で読まない（Z-1）。S4-3c の `SameInputsAsNow(operationId)`（取得の後に、その操作の key と今の設定の key を `Admit` で比べる）も key を比べるので、pin の変化を同じ規則で見る。設定の読みの例外は、S4-3c の決めのとおり internal では `Refused`、wrapper ではその番号の `Failed` の結果として `_last` に置き、`Start` の外へ出さない（Z-3）。理由: 合流の判断は `Start` の main thread の同期の区間で決まり、規則は key の 1 か所だけになる。払う物: 走っている取得と pin が違う時、窓のボタンは終わるまで待ってもう一度押す。Play の入口は待ってから自分で始める。
  - **待ちの間に pin が変わった時（横断計画レビュー P1-2 の後半）:** pin A で始まった取得を Play が待っている間に pin を B に書き換えると、取得は A を取って記録を書く（A の取得を頼んだので切り替えではない）。待ちの後の再判定は D-4 で A を候補にしない。B が install 済みでなければ `NoVerifiedCandidate` になり（B が install 済みなら S4-3c の D-3 の ③ で B の Play に入り、これも pin の revision での Play である）、S4-3c の D-3 の ⑤（`SameInputsAsNow` が偽）で「取得の間に設定が変わった。もう一度 Play を押す」の `Blocked` になる。もう一度押すと B を取って B で Play する。A で Play に入ることは無い。合流しない（N1a）ことと、最後に pin の revision で Play する（N4）ことを別の主張として持ち、両方を単体（AC10）と実経路（E6）で確かめる。
- **D-4 Play の扱い（横断計画レビュー P1-1 の推奨を採用。owner の裁定は §2.9 の O-4）:** Play ボタンの入口は pin の file を読み、その宣言と target の pin がある時は、pin の組（revision と digest）の install だけを Play の候補にし、他の install を候補にしない。pin の組の install が無い・検証に通らない時は、候補が無いとして `Failure` に pin の行（pin の revision と file の path）を足す。pin の file が読めない時も候補を作らず、`Failure` に読めない理由と file の path を足す。判定（`PlayEntryDecision`）は今のまま `NoVerifiedCandidate` になり、S4-3c の Play を押した時の取得が pin の組を取って Play するか、理由を示して止まる（読めない pin は `Refused`、取れない pin は取得の理由）。pin が無い時の並び・`Warnings`・`Failure` は今のまま（N2）。`NoVerifiedCandidate` より前の判定の行（明示の Play の設定を含む）は今のまま pin より先に当たる。経路: `Select` に任意の pin の読みの結果の引数を足し、`CollectFacts` は pin の読みを渡すだけで、`Failure` は今の経路で拒否の理由に載る（`PlayEntryDecision.cs:242-246`）。`PlayEntryDecision` は変えない。取得の操作の `playRevision`（`RunAsync` が `Select` で示す Play の revision）も同じ pin で選ぶ。理由: 「自分の base を使う」目的は、pin を置いた利用者が別の revision で Play に入らないことで満たされる。Warning だけでは、checkout B・pin B・install 済み A・B が未取得の時に A で Play に入る（横断計画レビュー P1-1）。拘束しても S4-3c の取得のきっかけ（判定が `NoVerifiedCandidate` の時だけ）と待ちの後の順は変わらない（S4-3c の §2.9）。以前の版（Warning だけで拒まない `PinNotes`）は O-4 が認められない時の形として §2.9 に書く。
- **D-5 取得元の revision の一覧と目的をまたぐ catalog:** 作らない。理由: 選ぶ規則は pin（revision を名指す）と head（1 件）で閉じ、一覧から選ぶ利用者の操作は目的に無い（入力を増やす）。catalog は索引の欄の上に後から作れる（program「S2-3 から移送した入力」）。
- **D-6 互換でない head の下の古い互換な revision へ進むか:** 進まない（今のまま `TargetUnusable` で止まる）。理由: 進むには一覧が要り（D-5）、古い base は checkout と時点がずれて要らない上書きを作る（現況の 7 行目）。古い revision が要る人は pin で名指す。program §3.1 の 10 は進むことを禁じていないが、要るのは pin で足りる。
- **D-7 索引:** `ContentPurposeIndex.Select` の製品の呼び手を足さず、上書きの base の選択に索引をつながない。理由: 本書の base は RunPurpose で目的が決まった後の revision の選択で、「どの目的 build が Scene X を含むか」（索引の問い）を問わない。「索引で選んだ build を install と登録の検証に通すこと」は、最初に `Select` を製品で呼ぶ行（S5 の「Play の入口で索引を使う提案」）の入力のまま残す。
- **D-8 作業中の変更から CI が作った「自分の base」の模擬:** この PC の別の checkout X に固定 patch（作業中の変更の代わり）を当てて batch で publish し、それを CI の build とみなす。手元の checkout Y に同じ patch を当て、pin でその revision を選ぶ。模擬できないもの: CI の machine の差（改行・`Library`。S4-3b・S4-3b-3）、作業中の変更を CI に渡す手順（S5）。この模擬が示すのは pin の受け渡しと上書きの計画の確かめで、異なる machine・改行・`Library` の互換の実証ではない（S4-3b-2・S4-3b-3 の証拠と区別する。横断計画レビュー P2 の 2 つ目）。
- **D-9 base より古い checkout:** 本書の答えは「pin を checkout と一緒に動かす」ことで、checkout の時点を検出しない。理由: 「開発者が触った差」と「checkout が base と違う時点にある差」は、VCS の時点を知らないと見分けられない（S5）。E 系列で、新しい base を pin すると触っていない差が上書きに入り、checkout と同じ時点の base を pin すると入らないことを記録する（§2.3 の S4）。
- **D-10 `NotInBase` の root がある時に Play の前に止めるか:** 止めない。今の入口のとおり、要求すると失敗する組として毎回示す。理由: S3-4b で owner が「作り直せない root があっても止めずに示し、黙らせる設定は作らない」と決め、`NotInBase` はその 3 つの組の 1 つである。code は変えない。
- **D-11 複数の Player から選ぶ UI:** 作らない。遊べる Player の入口は今のまま最新の Player を使い、pin を読まない。理由: Player の base は Player 自身の build に固定されている（S4-1・S4-2 の契約）ので、content の build を名指す pin は Player に当たらない。UI は入力を増やし、目的に要る場面がまだ無い。
- **D-12・D-13（分割）:** §2.5。

### 2.3 このスライスの問いと、進める最低条件

- このスライスが答える問い: 「自分の base」を checkout ごとの pin の規則で選び、pin を取得の要求と選んだ base の記録を通して Editor の Play の base まで運べるか。pin が無い・読めない・使えない時に、head や別の revision に黙って切り替えないと言えるか。

#### 不変条件（起きてはいけないこと）

| ID | 守る主張 | 主張を崩しうる既存の経路と、探索した境界 |
|---|---|---|
| N1 | pin がある取得（`Start` の中の設定の読みで pin を得た操作）の対象の組は pin の組だけで、head・申告・別の revision の物を結果にしない（pin の revision が取得元に無い・bytes が pin の digest と違う・到着点の同じ revision が違う digest の時も）。合流した `Start` が返すのは走っている操作の結果で、その操作の pin の扱いは N1a が決める | 調停は pin を先に見る（`ContentAcquisition.cs:85-99`、test あり）。崩れうるのは host の側: pin の読みの失敗を「pin なし」と読む経路（D-3）、取得の開始の経路のうち設定の読み（`ContentAcquireLauncher.LoadSettings`）を通らない物。base では開始は `Start()` → `DefaultPorts` → `LoadSettings` の 1 つだけ（`:126,270-284`）。S4-3c のきっかけ（境界の節で読んだ範囲）は `Start` を呼び、pin を自分で渡さない。S4-3b の案は `Start` を「同じ宣言・同じ cache root の要求は走っている操作の id を返す」（合流）に変え、S4-3c の Play の時の取得も合流する。比較に pin が無いと、pin の無い head の取得が走っている間に pin を置いて押した `Start` が head の操作に乗る（外部計画レビュー X-1）。この順は D-3a（N1a）で塞ぐ |
| N1a | 合流を判断するどの入口（`Start`、S4-3c の入口）も、その時に読んだ pin の読みの結果（pin なし、または revision と digest）と違う pin で始まった操作に合流しない（新しく始めるか、同じ pin の操作に合流するか、拒む） | 同上の合流（S4-3b の `Start`、S4-3c の入口の比較）。比較が pin を持たないと崩れる。D-3a で塞ぐ |
| N2 | pin の file が無い利用者と、他の contentSet の pin だけがある利用者の、取得・Play・選んだ base の記録は今と同じ | `ContentAcquireSettings` の constructor（test が位置引数で作る。`ContentAcquireLauncherTests.cs:51`）、`PlayEntryCandidates.Select` の Warning（入口の判定の test は回復の値を完全一致で見る。`PlayEntryDecisionTests.cs`）。pin の file の読みが例外を漏らすと、pin を使わない利用者の Play も壊れる |
| N3 | 読めない pin の取得（`Refused`。wrapper では `Failed`）は、cache root の下に何も作らず、選んだ base の記録を変えない | `RunAsync` は取得の呼び出しの引数の中で `new ContentCacheStore(...)` を作る（`:182`）。constructor は何も作らず、`control/` と `transaction.lock` は操作（`Inspect` などの transaction）の時に作られる（`ContentCacheStore.cs:66-74,98-136`）。拒否は `Start` の中（D-3a）で、取得の呼び出しの前に決める。記録は `Acquired`・`AlreadyInstalled` の時だけ書く（`:189`） |
| N3a | 使えない pin の取得（`NotFound`、manifest の digest が pin と違う時の `IntegrityFailure`）は、install を足さず・消さず、選んだ base の記録を変えない。`control/transaction.lock` はできうる（段 2 の `Inspect` が作る） | 調停の段 2 の `Inspect`（`ContentAcquisition.cs:125,231`）。段 3 は installer の前に manifest を読んで digest を照合し、違えば installer を呼ばない（`:153-168`）。installer（容量の確保で古い install を消しうる。13 章）を呼ぶのは、manifest が pin の digest と合い中の file が違う時だけで、その場合は 13 章のまま |
| N4 | pin がある時、Play は pin の組の install でだけ入り、他の install・head に黙って切り替えない。pin の読みは例外を漏らさない。pin が無い時の候補の並びと判定の規則（`PlayEntryDecision`）は変えない | `PlayEntryCandidates.Select` の並び（`:68-79`）、`PlayEntryDecision` の行と回復の値、`CollectFacts`（`:239-248`）。S4-3c の取得の後の再判定（取得した revision と今の pin が違う時。D-3a）。pin の読みの例外が漏れると、pin を使わない利用者の Play も壊れる（D-3 の読み口を共有） |
| N5 | 変更は SampleGame の Editor と test と検証の driver に限り、Framework（`unity/Assets/OneStarMaker/`）、遊べる Player の入口（`PlayerOverlay*.cs`・`PlayerCompatibility.cs`・`PlayablePlayerLocator.cs`）、上書きの計画（`PlayEntryOverlay.cs`）に差分が無い。製品の code は pin の file を書かない | 責務マップの外の file への波及。pin の file を書く関数を足すと、壊れた file の上書き（U11 の (x) と同じ性質）が生じる |

#### 成立条件（起きなければならないこと）

| ID | 条件 |
|---|---|
| S1 | pin を置くと、取得元の head が別の revision を指していても、取得は pin の組を `Pinned` で取り（対象を決めた取得元は空）、選んだ base の記録がその組になり、Play（経路 Built）がその revision を使う |
| S2 | X で作業中の変更（固定 patch）を当てて publish した revision を、同じ patch を当てた Y で pin すると、Y の経路 Built + local edits の Play は上書きに入れる root が 0 で build しない。同じ Y で pin を外すと head（X の後の publish）を取り、その変更が上書きに入る |
| S3 | pin と違う install しか無い時は、Play を押すと取得（S4-3c）が pin の組を取り、その revision で Play に入る。pin の組が取得元に無い時と pin の file が読めない時は、Play に入らず、record の拒否の理由に pin の revision か読めない理由と file の path が出る |
| S4 | base より古い checkout（patch の無い Y）で、patch つきの revision を pin すると触っていない差が上書きに入り、patch の無い revision を pin すると上書きに入れる root が 0 になる |

### 2.4 受け入れ条件

| AC | 検証する条件 | 内容（検証の方法） |
|---|---|---|
| AC1 | N1、S1 | 単体（`ContentAcquireLauncherTests`。temp の取得元と cache、実の `ContentAcquisition`）: rev-1 と rev-2 を publish し head が rev-2 の時、pin rev-1 の取得は `Acquired`・revision rev-1・`Pinned`・`targetOrigin` 空で、記録が rev-1/`Pinned`、`playRevision` が rev-1。失敗経路（N3a）: (a) pin の revision が取得元に無い → `NotFound`、cache に rev-2 が無い、install 済みの revision の receipt の集合が前後で同じ、記録は前のまま。(b) pin の digest が rev-1 の `transport.json` と違う → `IntegrityFailure`、cache に rev-1 が無い、receipt の集合が前後で同じ、記録は前のまま。どちらも `control/transaction.lock` の有無は問わない。不合格例: (a) で head の rev-2 を取る |
| AC10 | N1a、N4（D-3a） | 単体（`ContentAcquireLauncherTests`。pin の file は settings が持つ temp の path。取得の port は signal で終わりを止める偽）: pin なしで始めた取得が止まっている間に pin rev-1 を書いて internal の `Start(trigger)` → 走っている操作の id を持つ `Deferred`（合流しない）、public の `Start()` → 新しい番号の `Rejected`（他の取得が走っている）で走っている操作の番号を返さない。pin を変えずに `Start` → `Joined`。pin rev-1 で始めた取得の間に他の contentSet の entry だけを書き換えて `Start` → `Joined`（比べるのはその (contentSet, target) の読みの結果だけ）。pin rev-1 の取得の間に pin の file を壊して internal の `Start(trigger)` → `Refused`（番号を使わず直近の結果を変えない）、public の `Start()` → 新しい番号の `Failed`（`reason` に path）。`SameInputsAsNow` は pin を書き換えた後と pin の file を壊した後に偽（読めない pin の key は設定の読みの失敗として偽を返す。S4-3c の W-9 と同じ。5 巡目の V5-5 を採用）。設定の読みの port が投げる → internal は `Refused`、public はその番号の `Failed` の結果が `_last` に置かれ、例外を出さない。S4-3c の入口の単体（`PlayEntryAcquisitionTransactionTests` に case を足す）: (i) pin なしの取得が止まっている間に pin rev-1 で Play → 先行の待ち（`Deferred`）→ 終わった後に rev-1 の取得を自分で始め、rev-1 で Play。(ii) pin rev-1 の取得を Play が待つ間に pin を rev-2 にする → 取得の終わりの後に「設定が変わった」の `Blocked`、rev-1 で Play に入らない。(iii) 読めない pin で Play → `Refused` の `Blocked`（理由に path）。不合格例: pin を置いた後の `Start` が pin なしの操作の id を返す。(ii) で rev-1 の Play に入る |
| AC2 | N1、N3、D-3 | 単体: pin の file の読み口（`ContentPinFileTests`）: 無い → pin なし・理由なし。正しい entry → pin。他の contentSet だけ → pin なし。壊れた JSON・版が 1 でない・同じ key の 2 件・digest の形の違い・revision の形の違い → 理由つきで読めない（例外を漏らさない）。取得: 読めない pin → internal は `Refused`、wrapper は `Failed`（`reason` に path）、取得の port が 1 回も呼ばれない。cache は 2 つの初期状態で見る: (i) cache root が無い時は、拒否の後も cache root が無い。(ii) install 済みの revision を持つ cache の時は、拒否の前後で cache root の下の全 file の相対 path と SHA-256 の集合が同じ（`control/` の lock の file を含め、新しい file が無い）。選んだ base の記録は、無ければ無いまま、あれば前後の SHA-256 が同じ。合格例: 他の contentSet の entry だけが壊れている file → `Failed`（wrapper）。不合格例: 同じ file で head を取る |
| AC3 | N2 | S4-3a の `ContentAcquireLauncherTests`・`ContentBaseSelectionTests`・`PlayEntryCandidatesTests`・`PlayEntryDecisionTests` が期待を変えずに通る。加えて、他の contentSet の pin だけがある時の取得が head（`Declared`）を取る |
| AC4 | N4、S3 | 単体（`PlayEntryCandidatesTests`）: pin が候補と違う（install は rev-2 だけ、pin rev-1）→ 候補なし、`Failure` に pin の revision と file の path。pin と同じ install がある → その install が候補（選んだ base の記録が別の revision を指していても）。pin と同じ revision で digest が違う install → 候補なし。pin の file が読めない → 候補なし、`Failure` に理由と path。他の contentSet の pin だけ → pin なしと同じ。pin の file の読みが例外を投げる状況（読めない file）でも、`ContentPinFile` の読みは例外を漏らさず読めない理由を返し、`CollectFacts` と `Select` は例外を出さない（`ContentPinFileTests` と、読めない file を渡した `Select` で見る）。pin が無い時の候補・`Warnings`・`Failure` は今と同じ（AC3）。不合格例: pin rev-1 で rev-2 の install が候補になる |
| AC11 | S3、N4（D-4 の record への経路） | 単体: pin の行を足した `CandidateFailure` の facts を `PlayEntryDecision.Decide` に渡し、rule が `NoVerifiedCandidate` で拒否の理由に pin の行が出る（既存の `PlayEntryDecisionTests` の期待は変えず case を足す）。取得の結果の `playRevision` が pin の revision になる（`ContentAcquireLauncherTests`）。不合格例: 候補が無い時の拒否の理由が「候補が無い」だけで pin の行が無い |
| AC5 | N5 | Phase B の commit が変える file が §3 の責務マップの file だけで、`git diff --stat <base> <head> -- unity/Assets/OneStarMaker` が空（`<base>` は §4 の (1) で取り直して §0 に書き直した implementation base commit で、`3b79733b` ではない）、`PlayerOverlay*.cs`・`PlayerCompatibility.cs`・`PlayablePlayerLocator.cs`・`PlayEntryOverlay.cs` に差分が無い。`ContentPinFile` に file を書く関数が無い（grep で `File.Write`・`File.Replace`・`File.Move` が無い） |
| AC6 | S1、S2、S4、N1、N1a、N3、N4、S3 | 実 Editor の E 系列（§5 の検証経路）の観測が、X の publish の結果 file から導いた期待（§5 の照合の規則）と全て一致する |
| AC7 | 常時契約 | 全 EditMode 回帰: XML の failed 0 と root result `Passed`（既知の受容は §5） |
| AC8 | N5、基盤の境界 | 基盤の offline test（`tools/Harness/Tests/ScenarioDriver.Tests.ps1` を含む）が通り、走査の列に本書の driver が入る |
| AC9 | N1（開始の経路） | Phase B の base（S4-3b・S4-3c の merge の後）で、製品の code のうち `ContentAcquisitionRequest` を作る箇所と `ContentAcquisition.AcquireAsync` を呼ぶ箇所を `unity/Assets/SampleGame` と `unity/Assets/OneStarMaker/Scripts` で grep し、全てを HANDOFF §6 に列挙する。各箇所の要求が `ContentPinFile` の読み（`LoadSettings` を通す）から pin を受けることを、箇所ごとの単体 test（取得の始め方ごとに pin rev-1・head rev-2 で rev-1 を取る）で示す。合流を判断する箇所も列挙し、全てが D-3a の入口の関数を呼び、pin の読みを自分で持たないこと、合流の比較が `Admit` だけで `ContentAcquireKey` が pin の読みの結果を持つことを示す。例外: 遊べる Player の入口の install（S4-3d-2 が先に merge していれば）は pin の file を読まず、Player の identity と digest を pin として渡す（D-11・D-12）。この箇所は列挙に含め、pin の file を読まないことと Player の組を pin として渡すことを確かめる。合格例: S4-3c の Play を押した時の取得が `LoadSettings` を通り rev-1 を取る。不合格例: hook の入口が自分で要求を作り head を取る。列挙に pin を通せない箇所があり、通すのに新しい公開の入口か状態が要るなら Phase A へ戻す（§4） |

### 2.5 スライス分割の判断（A1 の終わり）

- **契機 1（独立した変更理由の混在）:** program の行に送られた入力には、5 つの変更理由がある。(i) 選ぶ規則と pin の経路（SampleGame の取得と Play の入口）、(ii) 取得元の revision の一覧と catalog、(iii) 上書きの計画の側（base より古い checkout、記録の無い base、`NotInBase`）、(iv) 遊べる Player の入口の欠陥 (1)(2)、(v) 複数の Player から選ぶ UI。
  - (ii)・(v) は「作らない」と決め（D-5・D-11）、code を持たない。(iii) のうち base より古い checkout は (i) の規則で答え（D-9）、`NotInBase` は止めないと決めた（D-10）。
  - **D-12: (iv) を S4-3d-2 に分ける。** S4-3d-2 には、S4-3c の案の O-2 が送る「遊べる Player の入口が base の install を代わりに行うこと」も受ける（外部計画レビュー X-6。S4-3c の O-2 と一緒に owner が裁定する）。S4-3d-2 は遊べる Player の入口の file と、install に使う既存の取得の口の呼び出しを触り、(i) の file（`ContentPinFile`・`ContentAcquireLauncher` の pin の member・`PlayEntryCandidates.Select`）を変えない。テストの方法（Player の build と S4-2 の driver の再実行）も (i) と違う。Player の入口の install は pin を読まない（D-11）ことを S4-3d-2 への入力にする。取得の口を使うなら、その時点の `ContentAcquireLauncher` の pin の読みを通さない呼び方（Player の identity と digest を pin として渡す等）を S4-3d-2 の A1 が決める。本書に残すと、Editor の中だけで閉じる (i) の判定に Player の build（高コスト証拠）が入り、最終証拠ラウンドと暫定 C' が要る。S4-3a の HANDOFF も「S4-3d より先に直す必要が出たら owner が単独の修正として切り出してよい」と書いている。S4-3d-2 は S4-3d と並行してよい。
  - **D-13: (iii) の「記録の無い base」の 2 件（既にある asset だけを指す root の宣言を手元で足した場合、記録に無い root の依存だけが手元に無い場合）と、記録の無い base の欠けた root を manifest の `index` から見分けることを S4-3d-3 に分ける。** 変えるのは Framework の Editor の計画（`ContentOverlayPlanner`）で、所有者・層・テストが (i) と違い、作り直せない理由の値を足すなら public の enum の変更（高リスクの例）になる。base の選び方（どの revision か）と、選んだ base の記録が無い時の計画（その revision をどう読むか）は独立に変わる。
  - (iv) と (iii) の 2 件は program の行の gate（「記録の無い base」「S4-2 の driver の再実行を含む」）にある項目なので、分けることは owner の裁定を待つ（§2.9）。
- **契機 2（別の問いの判定に使う受け入れ条件）:** S4（base より古い checkout の観測）は、pin の規則の帰結の確認で、計画の側の改善を判定しない。本書の問いの中に置く。
- **契機 3（高リスクの初回実機で独立して失敗しうる未知）:** 本書は risk `normal`。実機の未知は S2 の 1 つ（§5 の未知の経路）。

### 2.6 ここでは答えない問いと所有する後続

program §8 の「S4-3a から移送した入力」が S4-3d に振り分けた項目と、行の gate の項目の行き先。中身は元の箇所を正とする。

| 入力 | 行き先 |
|---|---|
| 「自分の base」を選ぶ規則、同じ目的の複数 revision から 1 つを選ぶ規則、pin を運ぶ経路、作業中の変更から CI が作った base（模擬）、base より古い checkout（規則で答え、検出はしない） | **本書** |
| 取得元が持つ revision の一覧、目的をまたぐ catalog、互換でない head の下の古い互換な物へ進むか | **本書**（作らない・進まないと決めた。D-5・D-6）。要る時は一覧から選ぶ利用者の操作を持つ行が改めて足す |
| `ContentPurposeIndex.Select` で選んだ build を install と登録の検証に通すこと、上書きの base の選択に索引を使う接続 | S5（「Play の入口で索引を使う提案」。最初の製品の呼び手の行）。本書は呼び手を足さない（D-7） |
| `NotInBase` の root がある時に Play の前に止めるか | **本書**（止めない。D-10） |
| 記録の無い base で root の宣言を手元で足した場合、記録に無い root の依存だけが手元に無い場合、記録の無い base の欠けた root を manifest の `index` から見分けること | S4-3d-3（案。owner の裁定待ち） |
| S4-2 の「行き先を決めていない入力」の (1)(2)、S4-2 の driver の再実行、遊べる Player の入口が base の install を代わりに行うこと（S4-3c の案の O-2 が送る） | S4-3d-2（案。owner の裁定待ち。install の項目は S4-3c の O-2 として 2026-11-30 に承認済み） |
| 複数の Player から選ぶ UI | **本書**（作らない。D-11） |
| base より古い checkout の検出、作業中の変更を CI に渡す手順、pin を checkout の操作で書くこと | S5（VCS の adapter）。hook から書く入口は S4-3c の公開入口の使い方として S5 が決める |
| CI が pin を書く仕組み | program の外（U9） |
| expected identity の無い要求での同名異内容の検出 | S4-3a の振り分けは S4-3d だったが、本書の問い（取得の対象の選び方）でなく、要求時解決の候補の採否の問いである。S4-4 の分け方の案（S4-4a は実測の spike、S4-4c は登録の寿命の spike、S4-4b が製品の行）での S4-4b へ送る案とし、分け方が owner に認められなければ元の S4-4 の行とする。owner の裁定を待つ（§2.9） |
| 選んだ base の記録の file が壊れている時の上書き（U11 の (x)） | 所有なしのまま（本書は記録の file の書き方を変えない） |
| pin を書く者が pin の更新を終えてから依頼（S4-3c の公開入口）を書く順 | S5（VCS の adapter。S4-3c も同じ順を S5 へ送った）。本書は依頼が処理の時点の pin を使うことだけを前提にする（§2.8） |

### 2.7 判定定義と停止規則

- GO: N1〜N5（N1a・N3a を含む）と S1〜S4 を AC1〜AC11 が全て満たす。
- NO-GO: AC のどれかが満たされない、または N のどれかを破る順序が示された。
- 停止規則: 進める最低条件を満たし、現在の問いに致命的な反証がなければ GO で終了する。最低条件未達のまま終了しない。
- A3 後の例外承認: なし。
- 決定記録: なし。

### 2.8 他の行との境界と前提

**前提にする他の行の契約:**

- S4-3a の差込口・調停・選んだ base の記録・Play の並び（13 章・18 章）。本書は調停と記録の書き方を変えない。
- S4-3b（merge 済み。PR #221）: pin は `ContentAcquisitionRequest.Pin` のまま、LAN（HTTP）の取得元も revision を指定した照会に答える。取得元の信頼の既定（申告を認める）は、pin がある時は使われない。`Start` は main thread で設定を 1 回読み、合流の key `ContentAcquireKey` と純粋な関数 `Admit` で合流を決める。本書は key に pin の読みの結果を足す（D-3a）。
- S4-3c（#223。2026-11-30 に A3 凍結。凍結版 `a0401187` の §2.1・§2.8・§2.9・D-1〜D-6 を読んだ）: 3 つのきっかけ（窓のボタン、Play を押した時、依頼）は全て launcher の `Start` を通り、pin を渡さない。internal の `Start(trigger)` が始まり方（`Started`・`Joined`・`Deferred`・`Refused`）を返し、`Refused` の枝（設定の読みの失敗）を作る。本書はその枝に読めない pin を足し、key に pin を足す（D-3・D-3a）。S4-3c は本書より先に merge する（§4 の (1)）。S4-3c の Play を押した時の取得は判定が `NoVerifiedCandidate` の時だけ始まるので、D-4 で pin と違う install を候補にしなければ、pin の組の取得がそこで始まる。依頼は処理の時点の設定（本書の後は pin を含む）で取得する通知で、書いた時点の revision を固定しない（S4-3c の D-6）。開始の経路の列挙と確かめ方は AC9。pin を通すのに新しい公開の入口か状態が要るなら Phase A へ戻す（§4）。
- 実機の検証の基盤（S4-V）。足す操作は無い。

**本書の後の行が使う契約（本書が決める）:**

- S4-3c・S5: pin の file の置き場所と形（D-2）。hook や VCS の adapter は、この file を書けば、取得の始め方に依らず pin が使われる。pin の file を書く入口を製品に足す時は、壊れた file を書き直して他の entry を失わない形を、足す行が決める。pin を書く者は pin の更新を終えてから依頼を書く（依頼は処理の時点の pin を使うので、順が逆だと古い pin で取る。順は S5 へ申し送る。§2.6）。
- S4-3d-2: 本書は遊べる Player の入口の file を変えない。Player の入口の install は pin の file を読まず、自分で要求を作る時は Player の identity と digest を pin に入れて head を取らない（D-11・D-12。AC9 の例外）。
- S4-3c: 合流の比較は `Admit` と key だけで、S4-3c は自分で比較を持たない（S4-3c の §2.9 と同じ内容）。読めない pin は internal の `Start(trigger)` の `Refused` で、`reason` の文字列で見分けない（D-3）。

**Phase B が変える file・member（共有の file は member で書く）:**

- `ContentPinFile.cs`（新規）: pin の file の形・読み口・読みの結果の型。
- `ContentAcquireLauncher.cs`（S4-3b・S4-3c と共有。S4-3c の merge の後の形に足す）: `ContentAcquireSettings`（pin の file の path（`SelectionPath` と同じく `LoadSettings` が既定の path を入れ、test は temp を渡す）、pin の読みの結果、constructor の末尾の任意の引数）、`LoadSettings`（pin の file を読む）、`ContentAcquireKey`（pin の読みの結果の欄を足し、等しさに含める）、S4-3c の internal の `Start(ContentAcquirePorts, string trigger)` の `Refused` の枝（読めない pin を足す）、`RunAsync`（渡された設定を使い、要求に pin を入れ、`PlayEntryCandidates.Select` に pin を渡す）、`ContentAcquireOutcome.state` の doc の文（D-3）。pin の読みと検査、key に入れる値と要求の `ContentPin` を作る関数は `ContentPinFile` に置き、launcher は呼ぶだけにする（§3 の行数）。`Admit` の形、public の `Start()`・internal の `Start(ContentAcquirePorts)` の wrapper の契約、`ContentAcquirePorts`・`RunAndStore`・`Cancel`・`Describe`・`LastResultJson`・始まり方の意味は変えない。
- `PlayEntryCandidates.cs`: `Select` に任意の pin の読みの結果の引数を足し、pin がある時は pin の組の install だけを候補にし、無い・読めない理由を `Failure` に足す（D-4）。`ResolvePlayerBase` は変えない。
- `PlayEntryInterceptor.cs`（S4-3b・S4-3c と共有）: `CollectFacts` の候補の段（`validateCandidate` の block。S4-3b が条件を足した後の block）で、pin の file を読んで `Select` に渡すことだけ。S4-3c が変える `Transaction` の port・static constructor・`IsEntryIdle`・`AbandonWait` には触れない。
- test: `ContentPinFileTests.cs`（新規）、`ContentAcquireLauncherTests.cs`、`PlayEntryCandidatesTests.cs`、`PlayEntryDecisionTests.cs`・`PlayEntryAcquisitionTransactionTests.cs`（S4-3c が作る。case の追加だけ）。
- 検証: `tools/s43d-base-selection.ps1`（新規）、`tools/Harness/Tests/ScenarioDriver.Tests.ps1` の走査の列（`:284-285`）。
- 変えない: 取得元の型（`ContentOrigin.cs`・`IndexedContentOrigin.cs`・`ContentOriginHead.cs`）、`ContentAcquisition*.cs`、`ContentOriginSettings.cs`、`ContentBaseSelection.cs`、`PlayEntryDecision.cs`・`PlayEntryTransaction.cs`・`PlayEntryOverlay.cs`、遊べる Player の入口の file。

**Phase B の順:** program の既定（S4-3b → S4-3c → S4-3d の直列）に従う。S4-3d-2 は触る file が重ならないので並行してよい。S4-3d-3 は上書きの計画だけを触るので、owner が置く時期に依る。

### 2.9 owner の裁定を待つ項目と、決定済みの項目

**owner の裁定を待つ項目:**

| ID | 何を決めるか | 推奨案 | 理由 | 認めない時にどうなるか |
|---|---|---|---|---|
| O-0 | 目的・利用者の文言の確認。この行は pin を受け取る側（置き場所・形・読む時点・読めない時の扱い）だけを持ち、pin を書く者（CI の publish、VCS の adapter、checkout hook）は後続（U9・S5・S4-3c）にした。それまでは人か外部の道具が `UserSettings/OSMContentPin.json` の JSON を手で書く | この文言のまま認める（pin が Play を拘束するかは O-4） | 「どの revision が自分の checkout に対応するか」を知るのは pin を書く者だけで、program の中に機械が導ける出所が無い（CI は program の外、VCS は S5）。受け取る側を先に決めれば、書く側は API なしで後から足せる | 書く側まで持つなら、CI の結果か VCS の時点を読む口が要り、U9 か S5 の完了を待つことになる。文言を変えると目的レビューをやり直す |
| O-1 | 行の gate の「S4-2 の driver の再実行を含む」と S4-2 から来た Player の入口の欠陥 (1)(2) を S4-3d-2 へ送り、S4-3c の O-2 が送る「遊べる Player の入口が base の install を代わりに行うこと」も S4-3d-2 が受けるか（S4-3c の O-2 は 2026-11-30 に承認済み） | 送る・受ける。S4-3d と並行してよい | 3 つとも遊べる Player の入口の file と Player の build で確かめる物で、本書の pin の file・member と重ならない。本書に残すと、Editor だけで閉じる判定に Player の build（高コスト証拠）と最終証拠ラウンドが加わる | 本書が持つ。Phase B と判定に Player の build と S4-2 の driver の再実行が加わり、暫定 C' と最終 C' の 2 段になる。install は S4-3c の側の行き先に従う |
| O-2 | 行の gate の「記録の無い base」のうち、上書きの計画の側の 2 件（手元で足した root、記録に無い root の依存の欠け）と manifest の `index` からの見分けを S4-3d-3 へ送るか | 送る。置く時期は owner が決める（閉包の記録の上限の扱いと一緒にするかを含む） | 変えるのは Framework の Editor の計画で、本書の「どの revision を選ぶか」とは独立に変わる。理由の値を足すなら public の enum の変更（高リスク）になる | 本書が持つ。risk が high になりうり、Framework の計画の test と、記録の無い base の fixture が加わる |
| O-3 | expected identity の無い要求での同名異内容の検出の行き先 | S4-4 の分け方の案での S4-4b（分け方が認められなければ元の S4-4） | 要求時解決の候補の採否の問いで、本書の問い（取得の対象の選び方）ではない。要求をまたぐ pin と revision の一貫を持つ行が同じ場所を触る | 本書が持つ。要求時解決の core（`Runtime/ContentResolution/`）の変更が加わり、risk と範囲が変わる |
| O-4 | pin が Play の自動の選択を拘束するか（横断計画レビュー P1-1。S4-3c は凍結済みで、どちらの答えでも S4-3c の入口と取得のきっかけは変わらない） | 拘束する（D-4）: pin がある時は pin の組の install だけで Play し、無ければ S4-3c の取得で取り、取れない時と読めない時は理由を示して止まる。明示の Play の設定（`NoVerifiedCandidate` より前の判定の行）は今のまま先に当たる | 目的の「自分の base を使う」は、pin を置いた利用者が別の revision で Play に入らないことで満たされる。Warning だけでは、pin B・install 済み A・B が未取得の時に A で Play に入る | 戻すのは D-4 の系列だけで、D-3・D-3a の本体（`Refused`、key の pin、`Deferred`）と E5 (a)(b)・E6 (a)・E7 は変えない（5 巡目の V5-2 を採用）。D-4・N4・S3・U3・§2.1 の pin の経路・AC4・AC11・§3 の `PlayEntryCandidates`・`PlayEntryInterceptor` の行・§4 の順の (4)・harvest の文は `67ba3237` の版（pin と違う候補でも Warning の `PinNotes` を出して Play を許す）に戻す。その版に無い期待は次にする: AC10 の (ii) と E6 (b) の 1 回目の Play は `EnteredPlay`・R1 で、Warning に pin R2 の行（D-3a の待ちの項は、この期待に書き直す）。E5 (c) は `EnteredPlay`・R2 で Warning に `r-missing` の行。E5 (d) は `EnteredPlay`・R2 で Warning に読めない理由と path |

**決定済みの項目（担当が決めた。理由は §2.2）:** D-1〜D-11。

### 2.10 その他の欄

- 本文へ転記した実装制約（AGENTS.md）:
  - 新規・編集する Unity 側の `.cs` は先頭に `#nullable enable` を置き、既存の file から外さない。`record` を使わない。
  - Editor の code を Runtime の asmdef に置かない（本書の code は全て `SampleGame.DependOnAll.Editor`）。
  - 公開 API の log の抽象は `ILogger<T>`（本書は public の API を足さない。Editor の通知は既存の `Debug.Log*`）。
  - 破棄されうる `UnityEngine.Object` は `== null` / `!= null` で判定する（本書の code は扱わない）。
  - test で `Task.Delay` / `Thread.Sleep` を使わない（待ちは `ContentAcquireLauncher.Running` の await）。
  - asmdef の参照の追加は設計判断（本書は足さない）。参照 0 を削除理由にしない。
  - path は `tools/path-budget.json` の予算（repo 相対 150 字）に従う。最長の新しい path は `unity/Assets/SampleGame/Tests/Editor/Build/ContentPinFileTests.cs`（64 字）。
  - 依存は Game → Framework の一方向（本書は SampleGame の中だけ）。
  - 検証の driver は `tools/Harness/Scenario.psm1` だけを import し、process・checkout・削除・Editor の接続の code を書かない。
- 未決事項: §2.9 の O-0〜O-4。

## 3. 責務マップ

| file | 責務（1 文） | 担う物 | 変更理由 | 所有者・寿命 | 依存 | 公開面 | テスト境界 | 配置の理由 | 行数（今 → 予想） |
|---|---|---|---|---|---|---|---|---|---|
| `SampleGame/DependOnAll/Editor/Build/ContentPinFile.cs`（新規） | checkout の pin の file を読み、宣言と target の pin 1 件か、読めない理由を返す | Policy（形・版・重複・値の検査）と Editor I/O（1 つの file の読み）。永続化の書き込みは無い | pin の file の形の変更 | 状態なし（呼ばれるたびに読む）。file の所有者は利用者と書く道具で、製品は書かない | `ContentPin`（Framework の public）、`JsonUtility`、`System.IO` | internal | EditMode test（temp の file）で全ての分岐を見る。Play・`AssetDatabase`・Editor の窓は要らない。Unity の外の .NET の test は無い（隣の `ContentBaseSelection`・`ContentOriginSettings` と同じ境界） | 取得元の場所の読み（`ContentOriginSettings`）と同じ host の設定の読みだが、「どこから」と「何を」は独立に変わり、`ContentOriginSettings` は S4-3b が変える。新しい file にする | 0 → 約 90 |
| `ContentAcquireLauncher.cs` | 1 回の取得を始め、結果と Play が使う revision を示す（今のまま） | orchestration と表示の文（今のまま） | pin を `Start` の設定の読みで読んで key と要求に入れ、読めない pin を `Refused` にする | 今のまま（static の操作と直近の結果。操作が始めに読んだ pin を持つ） | 足すのは `ContentPinFile` だけ | 変えない（public の `Start`・`Cancel`・`LastResultJson` などの契約は同じ） | 今の port の test に pin と合流の case を足す | 取得の開始と合流の判断の唯一の場所 | 286（S4-3b の merge で 476、S4-3c の後に約 510）→ 約 525 |
| `PlayEntryCandidates.cs` | installed cache から Play の候補を選んで検証する（今のまま） | Policy（並びと Warning）と cache の読み（今のまま） | pin がある時は pin の組の install だけを候補にし、無い・読めない理由を `Failure` に足す（pin が無い時は変えない） | 状態なし | `ContentPinFile` の読みの結果 | internal | temp の cache の test に pin の case を足す | 候補を選ぶ唯一の場所 | 209 → 約 225 |
| `PlayEntryInterceptor.cs` | Play ボタンの入口（今のまま） | orchestration（Editor の事実を集めて規則へ渡す） | pin の file を読んで `Select` に渡す | 今のまま | `ContentPinFile` | 変えない | 判定の規則は変えない。AC11 は既存の `CandidateFailure` の経路で見る | 入口の facts を集める唯一の場所 | 289 → 約 295 |
| `SampleGame/Tests/Editor/Build/ContentPinFileTests.cs`（新規） | pin の file の読みの全ての分岐 | test | 同上 | test | NUnit | — | EditMode | 隣の `ContentBaseSelectionTests` と同じ置き場 | 0 → 約 110 |
| `ContentAcquireLauncherTests.cs` | 取得の操作の test（今のまま） | test | pin と合流の case（AC1・AC2・AC3・AC9・AC10・AC11） | test | 今のまま | — | EditMode（temp の取得元と cache と pin の file） | 今の置き場 | 183 → 約 310（+69%。test の case の追加で、責務は増えない。分けない） |
| `PlayEntryDecisionTests.cs` | 入口の判定の test（今のまま） | test | AC11 の case（`CandidateFailure` に pin の行を持つ facts を直接作る） | test | 今のまま | — | EditMode | 今の置き場 | 578 → 約 610（既存の期待は変えない） |
| `PlayEntryCandidatesTests.cs` | 候補の test（今のまま） | test | pin の拘束の case（AC4） | test | 今のまま | — | EditMode | 今の置き場 | 325 → 約 380 |
| `tools/s43d-base-selection.ps1`（新規） | E 系列の case の列・fixture（publish の結果の写し）・保存する証拠（cache root の全 file の相対 path と SHA-256 の一覧を含む） | 検証の case | 本書の検証 | run ごと（基盤が持つ） | `Scenario.psm1` だけ | — | 基盤の offline test の走査 | 前例の `tools/s43a-local-origin.ps1` と同じ置き場と形 | 0 → 約 480 |
| `tools/Harness/Tests/ScenarioDriver.Tests.ps1` | 基盤の上の driver の offline test（今のまま） | test | 走査の列に本書の driver を足す | test | 今のまま | — | offline | 今の列 | 459 → 約 461 |

- `ContentPinFile` を形の検査（Policy）と file の読み（I/O）に分けない理由: 読む file は 1 つで path は呼び手が渡し、形が変わる時は読み方も同じ変更で変わる（同じ変更理由）。依存（`JsonUtility`）・寿命（状態なし）・テストの方法（temp の file の EditMode test）も同じで、分けると約 90 行のために型が 2 つになる。検査の関数を bytes か文字列から読む internal の関数として持ち、file の読みはその前の 1 段にする（test は両方を同じ file で見る）。

- 新しい公開 API: なし。asmdef の参照: なし。状態: なし（pin の file は利用者の file で、製品の状態ではない）。
- 500 行・3 責務・50% 増: `ContentAcquireLauncherTests.cs` が 50% を超えうるが、同じ型の case の追加で非分割が妥当。`ContentAcquireLauncher.cs` は S4-3c の後に約 510 行で、本書の後に約 525 行になる（500 行の警報）。本書が足すのは key の欄 1 つと `Refused` の枝の 1 条件と、要求と `Select` への pin の受け渡しで、pin の読みと検査と値の組み立ては `ContentPinFile` に置く。責務は増えない（取得の開始と合流の判断のまま）ので分けない。Phase B の base で数えて 550 行を超える時は、S4-3b の `ContentAcquireKey` と `Admit` を同じ asmdef の別 file に移す（意味を変えない移動。§3 の行に足す）。他は警報に当たらない。driver は E6・E7 を足して約 480 行の見込みで、前例（507 行）より小さい。

## 4. 実装計画

- 変更対象: §3 の表。
- 順序: (1) S4-3b・S4-3c の merge の後に `develop` で base を取り直し、その SHA を §0 の implementation base commit に書き直して §6 に記録する（AC5 の `<base>` はこの値）。§1 の現況の行と §3 の行数、S4-3c の開始の経路と S4-3b の合流（§2.8 の前提）を確かめる。(2) `ContentPinFile` と test。(3) 取得の操作（`ContentAcquireSettings`・`LoadSettings`・`ContentAcquireKey`・`Refused` の枝・`RunAsync`）と test（AC1〜AC3、AC10 の launcher の case）。(4) Play の候補の pin の拘束と test（AC4・AC11、AC10 の入口の case）。(5) driver と走査の列、`-DryRun` で基盤の操作を通す。(6) 起点 filter、全 EditMode 回帰。
- Phase B から Phase A へ差し戻す条件: Framework（`unity/Assets/OneStarMaker/`）の変更が要る。S4-3c の開始の経路に pin を通すのに新しい公開の入口・状態が要る。pin の組だけを候補にすると、S4-3c の凍結した判定の順（S4-3c の D-3）と食い違い、S4-3c の入口の file を変える必要が出る。pin の file を tracked にする必要が出た。§5 の未知の経路（S2）が、計画の側の理由（同じ bytes なのに編集が出る）で成り立たない（fixture の側の理由なら B の適応で patch の対象を替える）。
- 対象外を維持する方法: AC5 の差分の検査。遊べる Player の入口・上書きの計画・取得元の型・`ContentAcquisition` の file は開いても書かない。

## 5. テストとレビュー計画

- 単体テスト: AC1〜AC4・AC10・AC11 の case（`ContentPinFileTests`、`ContentAcquireLauncherTests`、`PlayEntryCandidatesTests`、`PlayEntryDecisionTests`、`PlayEntryAcquisitionTransactionTests`）。
- 差し戻し中の起点 `-Filter`: `SampleGame.Tests.Editor.Build.ContentPinFileTests|SampleGame.Tests.Editor.Build.ContentAcquireLauncherTests|SampleGame.Tests.Editor.Build.PlayEntryCandidatesTests|SampleGame.Tests.Editor.Build.PlayEntryDecisionTests|SampleGame.Tests.Editor.Build.PlayEntryAcquisitionTransactionTests|SampleGame.Tests.Editor.Build.ContentBaseSelectionTests|OneStarMaker.Tests.BuildContent.Distribution.ContentAcquisitionTests`。
- 判定必須テスト（GO 候補 head）: 上の起点 filter の全件、全 EditMode 回帰（AC7）、基盤の offline test（AC8。`pwsh -NoProfile -File tools/Harness/Tests/ScenarioDriver.Tests.ps1` ほか `tools/Harness/Tests/` の Scenario 系。引数は file の先頭の `param` のとおり）、E 系列（AC6）。
- 全 EditMode 回帰の書き方と既知の受容: 「XML の failed 0 と root result `Passed`」。受容する既知の事象: (1) content build の staging の `Directory.Move` の access denied（`<failure><message>` に `Directory.Move`・`Access to the path`・`is denied`。落ちる test は run ごとに変わる）、(2) `-nographics` の VFX の Inconclusive で `step.json` が `failed` になること、(3) XML の完成の後の Unity の終了 stall（[Harness README](../../tools/Harness/README.md) の停止規則）。判定の手順: 1 回目の XML が failed 0 かつ root `Passed` なら合格。1 回目の失敗が全て (1) の signature の時だけ未判定とし、同じ head で全件をもう 1 回走らせ、その XML が failed 0 かつ root `Passed` なら合格。(1) でない失敗が 1 件でもある、2 回目にも失敗がある、XML か root result を読めない時は AC7 不合格。(3) の終了 stall は XML の完成の後の別の事象で、合否に数えない。
- 全 EditMode 回帰の適用除外: なし。
- 統合・Unity テスト: E 系列（下）。
- 操作・実行時・目視条件の検証経路（AC6。目視の条件は無く、全て構造と値の観測）:
  - 担当: 判定 C の実行担当（Phase C）。E 系列は batch の content の build と Editor の中の上書きの build を含むので、動作確認では走らせない（動作確認は `対象なし`）。
  - 環境・初期状態: この PC 1 台。基盤が用意する検証用の checkout X と Y（同じ対象の commit、別の `Library`）。Y の `UserSettings/` に Variant profile の選択が無い（前例の driver と同じく、あれば何も書かずに止まる）。
  - 起動: `pwsh -NoProfile -File tools/s43d-base-selection.ps1 -RunId <id> -Commit <implementation head>`（止まった run は `-Only` で続ける）。
  - case の列（scenario `s43d`）:
    1. S0（Y）: 管理する file に、run の外部 root の cache（Delivery の設定）と、取得元の場所 = X の `artifacts/bs2b/transport` を書く。入口の RunPurpose を `spring-full` にする（前例と同じ setter の reflection）。Y の選んだ base の記録があれば証拠に写す。
    2. P1（X、固定 patch `PlayerOverlayEdits/ac01-title.patch`）: `SampleGameContentBatch.BuildAndPublish -osmPurpose spring-full`。`last-result.json` と head を証拠に保存し、`last-result.json` を run の外部 root（`Get-ScenarioDirectory -Purpose publish-p1`）にも写す（R1・D1）。
    3. P2（X、patch なし）: 同じ publish（R2・D2。head は R2 になる）。結果 file を `publish-p2` に写す。E 系列は R1・D1・R2・D2 をこの 2 つの写しからだけ読み、X の今の `last-result.json` は読まない。写しが無ければ case を止める（`-Only` で E 系列から続けた時も同じ。外部計画レビュー X-10）。
    4. E1（Y、patch ac01）: pin の file に (spring-full, StandaloneWindows64-Player, R1, D1) を書く。窓のある Editor で取得 → 結果を読む → `OutGameScene.unity` を開き、未保存の asset の確認に `cancel` を先置きし、経路 Built + local edits で Play → record と `Title` の load の記録を読む。
    5. E2（Y、patch ac01）: pin の file を `{"version":1,"pins":[]}` にする。E1 と同じ操作。
    6. E3（Y、patch なし）: pin を (R1, D1) にする。E1 と同じ操作。
    7. E4（Y、patch なし）: pin を (R2, D2) にする。E1 と同じ操作。
    8. E5（Y）: (a) pin の file を壊れた JSON にして取得 → 結果と、前後の cache の一覧と記録の bytes。(b) pin を (`r-missing`, D1) にして取得 → 同じ観測。`r-missing` は `ContentManifestValidation.Segment` を通る revision の形で（`ContentPin` が作れる）、driver は取得の前に X の取得元の root に `r-missing` の directory が無いことを確かめて証拠に残す（あれば case を止める）。(c) (b) の pin のまま空の Scene を開いて経路 Built で Play → record、`isPlaying`、取得の結果（きっかけ `PlayEntry`）。(d) pin の file を (a) の壊れた JSON に戻して同じ Play → record、`isPlaying`、前後の cache の一覧。
    9. E6（Y、patch なし。待ちの間の取消と pin の変更。横断計画レビュー P1-2・P2 の 3 つ目）: 管理する file の Delivery の設定を run の外部 root の新しい cache（`Get-ScenarioDirectory -Purpose cache-e6`）にし、pin を (R1, D1) にする。取得は S4-3c の E-C6 と同じ barrier（S4-3c の AC8。reflection で internal の `Start(ContentAcquirePorts, string trigger)` を、取得の関数だけを包んだ製品の既定の port と trigger `Manual` で呼ぶ。S4-3c の AC8 と同じ口）の上で始め、入ったの印を読んでから空の Scene で経路 Built の Play を押し、record が `Acquiring`（始まり方 `Joined`）になるまで読む。(a) 送る `eval` で `ContentAcquireLauncher.Cancel()` を呼んでから barrier を放す → record・`isPlaying`・取得の結果・cache の一覧を読む。(b) 同じ始め方の後、pin の file を (R2, D2) に書き換えてから barrier を放す → record・`isPlaying`・取得の結果を読む → もう一度 Play → record・取得の結果・load の記録を読む。
    10. E7（Y、patch なし。S4-3b・S4-3c・本書の通しの scenario。S4-3c の §2.8 が本書へ送った行）: Delivery の設定を新しい cache（`cache-e7`）にし、S4-3b の模擬の LAN の server（`tools/s43b-lan-server.ps1`。`Start-ScenarioHelper` で起動し、ready の file で port を受け取る。配る root は X の `artifacts/bs2b/transport` で head は R2）を起動し、取得元の場所の file を LAN の URL にする（S4-3b の driver と同じ書き方）。pin を (R1, D1) にする → `Invoke-ScenarioCommand` で Y の `pwsh tools/content-acquire-request.ps1`（S4-3c の依頼）→ 読む `eval` で、取得が走っている（`IsRunning` が真）か、`LastResultJson` がきっかけ `Request` の終わった結果になっているかのどちらかを見たら、経路 Built で Play を押し、どちらだったかを記録する → 取得の結果・record・load の記録・依頼の file の有無（2 つの名前）を読む → server を止める。
    11. Cleanup: Y の管理する file を戻し、LAN の server が止まったことを確かめ、run の外部 root を消す。
  - 観測の読み方（前例 `tools/s43a-local-origin.ps1` と同じ）: 取得の結果は `ContentAcquireLauncher.LastResultJson`（欄 `state`・`revision`・`manifestSha256`・`digestAuthority`・`targetOrigin`・`bytesOrigin`・`attempts[].stage`・`attempts[].outcome`）。Play の record は `SessionState` の `OSM.PlayEntry.Record.v1` の JSON（`PlayEntryRecord.cs`、445 行）で、欄は `record.state`、`record.revision`、`policy.warnings`、`policy.overlay.state`（`NotRequired`・`UnbuildableOnly`・`Reused`・`Built`）、`policy.overlay.overlayRoots`、`policy.overlay.buildSeconds`（行わなければ `not-run`）、`policy.overlay.identity`。`Title` の load の記録は前例の reflection（`SceneDirector.GetContentLoadRecord`）で読む revision・digest・由来・受け入れ根拠。欄が無い・読めない時は、その行を観測できなかったとして不合格にする（合格に読み替えない）。
  - 観測と合否（期待は X の結果 file だけから導く。製品の code から導かない）:

| case | 取得の結果（`LastResultJson`） | Play の観測 |
|---|---|---|
| E1 | `Acquired`、revision R1、digest D1、`Pinned`、`targetOrigin` 空、`bytesOrigin` `samplegame-local-publish`。記録の file の entry が R1/D1/`Pinned` | `record.state` `EnteredPlay`、`record.revision` R1、`policy.overlay.state` `NotRequired`、`overlayRoots` 0、`buildSeconds` `not-run`、`identity` 空。`Title` の load の記録が R1・D1・`ContentDirectory`・`VerifiedDigest` |
| E2 | `Acquired`、R2、D2、`Declared`、`targetOrigin` `samplegame-local-publish` | `EnteredPlay`、`record.revision` R2、`policy.overlay.state` `Built` か `Reused`、`overlayRoots` 1 以上、`identity` 空でない |
| E3 | `AlreadyInstalled`、R1、D1、`Pinned` | `EnteredPlay`、`record.revision` R1、`policy.overlay.state` `Built` か `Reused`、`overlayRoots` 1 以上（patch の無い Y の Title が R1 と違う） |
| E4 | `AlreadyInstalled`、R2、D2、`Pinned` | `EnteredPlay`、`record.revision` R2、`policy.overlay.state` `NotRequired`、`overlayRoots` 0、`buildSeconds` `not-run` |
| E5 (a) | `Failed`、`reason` に pin の file の path。前後の cache の全 file の相対 path と SHA-256 の集合と、記録の SHA-256 が同じ | — |
| E5 (b) | `NotFound`、`attempts` に `stage` が `Target` の物が無く、`Fetch` の試行の `outcome` が `NotFound`。前後の cache の全 file の相対 path と SHA-256 の集合が、`control/transaction.lock` を除いて同じ（N3a）。記録の SHA-256 が同じ | — |
| E5 (c) | `NotFound`（きっかけ `PlayEntry`、pin `r-missing`） | `Blocked`、rule `NoVerifiedCandidate`、拒否の理由に `r-missing`・pin の file の path・`NotFound`、`isPlaying` 偽（R2 が install 済みでも R2 で入らない） |
| E5 (d) | 直近の結果は (c) のまま（internal の `Refused` は番号を使わず直近の結果を変えない） | `Blocked`、拒否の理由に pin の file の path と読めない理由、`isPlaying` 偽。前後の cache の全 file の相対 path と SHA-256 の集合が同じ |
| E6 (a) | `Canceled`（きっかけ `Manual`） | record の取得の欄に始まり方 `Joined`、`Blocked`（理由に `Canceled`）、`isPlaying` 偽、cache に `installed/` の revision が無い |
| E6 (b) | 1 つ目: `Acquired`、R1、D1、`Pinned`（きっかけ `Manual`）。2 つ目: `Acquired`、R2、D2、`Pinned`（きっかけ `PlayEntry`） | 1 回目の Play: 取得の欄に `Joined`、`Blocked`（理由に「設定が変わった」）、`isPlaying` 偽。2 回目の Play: `EnteredPlay`、`record.revision` R2、`Title` の load の記録が R2・D2。R1 で Play に入った record が無い |
| E7 | `Acquired`、R1、D1、`Pinned`、きっかけ `Request`、`bytesOrigin` が LAN の取得元（期待の値は driver が書いた取得元の場所の file から導く。X の結果 file からは導かない） | `EnteredPlay`、`record.revision` R1、`Title` の load の記録が R1・D1。依頼の file が 2 つの名前とも無い。Play を押した時に取得が走っていて、取得の欄に始まり方 `Joined` があれば合流を観測した。終わった後に押した時は取得の欄が空で、合流は未観測と記録し、revision の項目だけで合否を持つ |

  - 保存する証拠: 各 case の `*-result.json`、記録の file の前後、cache root の下の全 file の相対 path と SHA-256 の一覧（前後。前例の `Get-CacheListing` の installed と staging の一覧に足す）、Play の record、load の記録、X の `last-result.json` と head、pin の file の写し、Editor の log、基盤の `driver.jsonl` と `base/`。判定 C と C' は run の root の写しを evidence bundle で読む。
- 未知の操作経路の疎通結果と、必要な検証支援・確認地点: S2（E1 の上書きに入れた root の数 0）は、X と Y の同じ patch の file の bytes が等しく、Y の Unity が import で Title と閉包の file を書き換えないことに依る。**未確認。初回確認は Phase C。** 理由: Unity の起動が要る。担当は判定 C の実行担当で、確認地点は E1。不成立の時は、E1 の証拠で上書きに入った root と編集の path を見て、Unity が書き換えた file なら fixture の側（B の適応で patch の対象を替える）、同じ bytes なのに編集が出るなら計画の側として Phase A へ戻す（§4）。他の操作（publish、取得、経路 Built + local edits の Play、load の記録の読み）は S4-3a の判定で通った経路である。
- §9.1 の利用者表の自分の行: 確かめ直し、program §9.1 の S4-3d の行を直した（S4-3a の行の操作で足り、基盤に足す操作は無い。複数の Player と S4-2 の driver の再実行は S4-3d-2 の行へ移す案）。
- 人間の判断が必要な条件: なし。
- 高コスト証拠: なし。E 系列は Player の build・実の R2・人の観察を使わず、この PC の検証用の checkout と run の外部 root の中だけで繰り返せる（不可逆の操作が無い）。差し戻しの head ごとに判定 C が同じ driver を走らせ直す（所要は batch の content の build 2 回と Editor の中の上書きの build 2 回、E6・E7 の取得 4 回）。
- 判定 C の照合 script の方式: 判定 C の offline 実行。判定 C の担当が、run の root の写しに対して script を書いて実行する（資格情報・network を使わない）。期待値の導出の規則: R1・D1・R2・D2 は P1・P2 の `last-result.json` の `identity` と `manifestSha256` から取り、上の表の各行を照合する。cache の前後の同一性は、cache root の下の全 file の相対 path と SHA-256 の集合で比べる（E5 (b) だけ `control/transaction.lock` を除く）。合成 fixture: 判定 C が上の表から、合格の写し 1 つと、E5 (b) の試行に `Target` の段の物がある写し（不合格）1 つを作り、script が後者を不合格と答えることを先に確かめる。
- 機械検査: `pwsh -NoProfile -File tools/docs-audit.ps1`、`pwsh -NoProfile -File tools/contract-audit.ps1`、AC5 の `git diff --stat`。
- A0/A1 主担当・モデル・ベンダー: Claude Code の subagent（Anthropic、Claude Opus 5.5）。行の境界と制約の決定・A3 の統合の確認は進行役の session（Anthropic、Claude Fable 5.2）。
- C' 用に予約した担当・モデル・ベンダー: OpenAI の Codex CLI の、Phase A に関与していない新しい session（使える時）。使えない時は Anthropic の Claude の、Phase A・B・C に関与していない新しい session（独立性制約あり）。xAI の Grok は 2026-12-05 以降は使えない（Cursor の契約の終了）ので予約しない（2026-11-30 に予約を改めた）。Google の系列は使えない。
- 独立性の強化条件を満たせない場合の理由: risk `normal` なので強化条件は当たらない。

### 5.1 A2 の独立レビューと A3 の採否

- A2 独立レビューごとの観点・担当・モデル・ベンダー（3 件とも OpenAI の Codex CLI の新しい session で、互いの指摘を見せていない）:
  - 目的レビュー（P）: model `gpt-5.6-luna`、effort `medium`、空の作業 directory。入力は §1 の目的と利用者の原文だけで、sha256 `73c8bcf00be601d721d625d363cc0df6435cb8168a6d5d0bfda27acef6a85f92`。
  - アーキテクチャゲート（G）: model `gpt-5.6-luna`、effort `medium`（risk `normal`）。
  - 不変条件・受け入れ条件・検証経路（V）: model `gpt-5.6-luna`、effort `medium`。
  - G と V の入力版: 固定 base `3b79733b5c43ac0a9ef71393d6df831b5c1fe415` の clean な detached checkout と、A1 の本書の固定 copy（sha256 `a798b1314904addc714c40e08921bc59512251bae8ff8ba4b5c716d2aba3ad68`）。G は base の一致を確かめたと答えた。
- A3 統合担当・モデル・採否: Claude Code の subagent（Anthropic、Claude Opus 5.5）が統合案を作り、進行役の session（Anthropic、Claude Fable 5.2）が確かめる。最終の採否は owner の凍結で決まる。

| 指摘 | 重さ（レビューの申告） | 要旨 | 採否 | 理由と反映 |
|---|---|---|---|---|
| P（問い 1） | — | 保証すべき物: pin で選ぶ、両経路で使える、受け取る側の形、書き手を後から足せる、黙って切り替えない、理由を示す、pin の無い利用者を変えない | 採用（反映済み） | 全て初稿の不変条件・成立条件にある（N1〜N4、S1〜S3、D-2）。初稿に無い保証は無かった |
| P（問い 2） | — | 作らない物: 黙った fallback、bytes から pin を推す機構、pin の無い利用者への新しい入力、pin の書き手、置き場所を都度指定する UI、Built と Built + local edits の外への拡大 | 採用（反映済み） | 初稿はどれも作らない（D-1〜D-3、対象外、UC の表）。初稿が作る要らない物は無かった |
| G-1 | 阻害 | `ContentPinFile` が `JsonUtility` と Editor の asmdef に依るので「Unity なしで test」にならない。Unity に依らない parser に分けよ | 不採用（文言は直した） | 計画の意図は「Play・`AssetDatabase`・窓なしの EditMode test」で、Unity の外の .NET の test 境界を求めていない。隣の `ContentBaseSelection`・`ContentOriginSettings` も同じ境界である。約 90 行のために Unity に依らない層と asmdef を足すのは要る分を超える。§3 のテスト境界の文を「EditMode test。Unity の外の test は無い」に直した |
| G-2 | 要修正 | file の読みと pin の policy が同じ型にある。分けるか、分けない理由を書け | 採用（分けない理由を §3 に足した） | 同じ変更理由・依存・寿命・テストの方法で、分けると型が増えるだけ。検査を bytes か文字列から読む internal の関数にし、file の読みをその前の 1 段にすると書いた |
| G-3 | 要修正 | 責務マップに Policy / orchestration / I/O / 永続化 / 表示の欄が無い | 採用 | §3 に「担う物」の列を足した |
| V-1 | 阻害 | S4-3c の開始の経路が未確認で、pin を通らない経路が残りうる | 採用（受け入れ条件にした） | S4-3c は並行して起草中で、今は読めない。Phase B の base で要求を作る全ての箇所を列挙し、箇所ごとに pin を通す単体 test を AC9 に足した。通せないなら Phase A へ戻す（§4 のまま） |
| V-2 | 阻害 | record と load の記録の欄の名前が未確認で、AC6 を実行できない | 採用 | `PlayEntryRecord.cs` を読み、欄の path（`record.state`・`record.revision`・`policy.warnings`・`policy.overlay.*`）と取得の結果の欄を §5 に書き、表をその欄で書き直した。欄が読めない時は不合格と書いた |
| V-3 | 要修正 | E 系列を高コスト証拠に分類せよ | 不採用 | 高コスト証拠は不可逆か高コストの証拠（Player の build、実の R2、人の観察）で、E 系列は 1 台の PC の検証用の checkout の中で繰り返せる。分類すると暫定 C' と最終証拠ラウンドが加わるが、判定の質は上がらない。理由を §5 の高コスト証拠の欄に足した |
| V-4 | 要修正 | 全 EditMode 回帰の既知の失敗の走らせ直しの規則が曖昧 | 採用 | 1 回目・2 回目の判定と、不合格になる場合（既知でない失敗、2 回目の失敗、XML を読めない）を §5 に書いた |
| V-5 | 要修正 | 拒否の時の「cache に何も作らない」が、空の cache と既存の cache で曖昧 | 採用 | AC2 と E5 の観測を、cache root が無い時と install 済みの時に分け、全 file の相対 path と SHA-256 の集合と記録の SHA-256 で比べる形にした |
| V-6 | 要修正 | `r-missing` が正しい revision の形であることと、取得元に無いことを事前条件にせよ | 採用 | E5 (b) に、形を満たすことと、driver が X の取得元に directory が無いことを確かめて証拠に残すこと、`attempts` の段の照合を書いた |

- 外部計画レビュー（1 件目）: 担当は Anthropic の Claude Opus 5.5 の新しい session（起草と同じ model の別 session なので独立性制約あり。OpenAI の Codex CLI が利用上限で実行できなかったため）。入力版は Draft PR #222 の commit `bf3d6505` の統合案、base `3b79733b` の checkout、S4-3b・S4-3c・S4-4a の HANDOFF の「他の行との境界と前提」の節。採否は全 11 件採用（統合: Claude Code の subagent（Anthropic、Claude Opus 5.5）、確認: 進行役の session）。

| 指摘 | 重さ | 要旨 | 採否 | 反映 |
|---|---|---|---|---|
| X-1 | 阻害 | S4-3b の合流で、pin を置いた後の `Start` が pin を読む前の head の操作に黙って乗る | 採用 | (a) を決定にした（D-3a。理由は `Start` の契約を 2 つの行で決めないため）。N1 の経路に合流を書き、N1a と AC10 を足した |
| X-2 | 要修正 | 候補が無い時 `Select` は Warning を捨て、pin の理由が Play に出ない | 採用 | D-4 に `PinNotes` の欄で返して record に足すことを書き、AC4 に候補の無い 2 つの場面を足した |
| X-3 | 要修正 | cache root が無い時、使えない pin の取得でも `transaction.lock` ができ、N3 と食い違う | 採用 | N3 を `Rejected`（何も作らない）と N3a（install を足さず消さない。lock はできうる）に分け、根拠の文を直した |
| X-4 | 要修正 | cache の比べ方が AC・表と、証拠・照合 script で食い違う | 採用 | 証拠・照合 script・driver の行を全 file の相対 path と SHA-256 にそろえ、E5 (b) だけ lock を除いた |
| X-5 | 要修正 | AC5 の `<base>` が取り直す前の base と読める | 採用 | §4 の (1) に §0 への書き直しを書き、AC5 の `<base>` を明記した |
| X-6 | 要修正 | S4-3c の O-2 が S4-3d-2 へ送る install を受けていない | 採用 | D-12・§2.6・O-1・program の S4-3d-2 の行に足し、S4-3c の O-2 と一緒に裁定すると書いた |
| X-7 | 要修正 | O-3 の S4-4 が 3 行に分かれる案と合わない | 採用 | §2.6・O-3 を S4-4b（分け方が認められなければ元の S4-4）にした |
| X-8 | 提案 | `PlayEntryInterceptor.cs` が共有の file と書かれていない | 採用 | §2.8 に共有と、触る block を書いた |
| X-9 | 提案 | `Rejected` が 2 つの意味を持つ | 採用 | D-3 に見分け方（`reason` の頭と `Start` の番号）と doc の文の改めを書き、§2.8 に S4-3c への入力を書いた |
| X-10 | 提案 | R1・D1 を後の case へ渡す方法が無い | 採用 | P1・P2 の結果 file を run の外部 root に写し、E 系列はそこからだけ読むと書いた |
| X-11 | 提案 | N3 の digest の但し書きが code の順と合わない | 採用 | N3a に「manifest が合い中の file が違う時だけ installer を呼ぶ」と書き、AC1 に receipt の集合の不変を足した |

- 外部計画レビュー 1 件目の後の再レビューの要否: X-1（N1a・AC10・D-3a）と X-2（D-4・AC4）は不変条件と受け入れ条件を足したので、V の観点（不変条件・受け入れ条件・検証経路）の再レビューの対象になる。担当の案は、X-1・X-2・X-3 の差分だけを V の観点で 1 回見る（N1a と N3a を破る順序が他にあるか）。G の観点は、新しい欄 `PinNotes` が internal で層を増やさないので不要。目的・利用者の 2 欄は変えていないので、目的レビューのやり直しは要らない。行うかは owner が凍結の時に決める。
- 外部計画レビュー（2 巡目）: 担当は Anthropic の Claude Opus 5.5 の新しい session（独立性制約あり。理由は 1 件目と同じ）。入力版は修正差分 `bf3d6505..70fa246f` と修正後の本書、S4-3b・S4-3c の HANDOFF の境界の節。範囲は修正差分。採否は 8 件とも採用（統合と確認の担当は 1 件目と同じ）。1 件目の X-1 で採った (a)（記録の前の読み直し）は Y-1 で (b)（合流の比較に pin）に改め、1 件目の表の X-1 の反映の文は記録として残す。

| 指摘 | 重さ | 要旨 | 採否 | 反映 |
|---|---|---|---|---|
| Y-1 | 阻害 | (a) の読み直しの後、走っていない状態になるまでの区間に合流が入れる | 採用 | D-3a を (b) に改めた。pin は `Start` で 1 回読み、合流の比較（S4-3b の `Start`、S4-3c の入口）に入れる。判断が `Start` の同期の区間で決まるので窓が無い。N1a・AC10・§2.8・§3 を書き直した |
| Y-2 | 要修正 | N1 の「pin がある取得」が未定義。D-3a の Play への効果の文が code と合わない | 採用 | N1 に定義を書いた。(a) の文は (b) に置き換えて消えた |
| Y-3 | 要修正 | 合流の比較に pin を足すかが S4-3c と逆 | 採用 | (b) で S4-3c の文と同じ向きになった。S4-3c の比較が本書の関数を呼ぶと §2.8 に書き、S4-3c の前提の行を読んだ範囲で書き直した。S4-3c の文の言い回しをそろえる依頼を §2.8 に残した |
| Y-4 | 要修正 | 「番号を返したか」では拒否を見分けられず、S4-3c の id の文と合わない | 採用 | D-3 を、`Start` の中の拒否は id を返さない（S4-3c の案）、pin の拒否は `reason` の頭で見分ける、に直した。`RunAsync` の `Rejected` は (b) で無くなった |
| Y-5 | 要修正 | `PinNotes` を record に載せる経路が code と合わず、候補が無い時の record を見る AC が無い | 採用 | D-4 に経路を決定として書き（候補があれば `CandidateWarnings`、無ければ `CandidateFailure` の後ろ。`PlayEntryDecision` は変えない。取得の結果にも足す）、AC4 を `PinNotes` にそろえ、AC11 を足し、§3 の行を直した |
| Y-6 | 要修正 | 読み直しの path が注入できず、test が実の file を書きうる | 採用 | `ContentAcquireSettings` に pin の file の path を足し、AC10 は temp の path を使うと書いた（(b) で読み直しは無くなったが、`Start` の読みに同じ注入が要る） |
| Y-7 | 要修正 | S4-3d-2 に許した取得の呼び方が AC9 の不合格例に当たる | 採用 | AC9 に遊べる Player の入口の install の例外を書き、§2.8 の S4-3d-2 への入力に Player の組を pin に入れることを書いた |
| Y-8 | 提案 | pin が違うの比べ方が未定 | 採用 | D-3a に「(contentSet, target) の読みの結果で比べる」と書き、AC10 に他の contentSet の entry だけを書き換えた case を足した |

- 2 巡目の後の再レビューの要否: Y-1 で合流の規則を (b) に変え、N1a・AC10・AC11 を書き直したので、V の観点で D-3a・N1a・AC9〜AC11 の差分を 1 回見る案（1 件目の後の案をこの差分に置き換える）。G の観点は、`ContentAcquireLauncher` に internal の比較の関数を 1 つ足すだけで層を増やさないので不要。目的・利用者の 2 欄は変えていない。行うかは owner が凍結の時に決める。
- 外部計画レビュー（3 巡目。最終の確かめ）: 担当は Anthropic の Claude Opus 5.5 の新しい session（起草とこれまでのレビューと別の session。同じ model なので独立性制約あり）。入力版は commit `70fa246f..ab6d1b55` の差分と、それが触れた節。結論は「指摘の解消の後に凍結」で、Y-1 は `Start` の窓が閉じ、Y-2〜Y-8 は解消とされた。採否は 4 件とも採用。

| 指摘 | 重さ | 要旨 | 採否 | 反映 |
|---|---|---|---|---|
| Z-1 | 要修正 | S4-3c の入口の合流に入れる pin の読みの出所が決まらず、N1a と AC がその入口を見ない | 採用 | D-3a に「合流を判断する入口は pin を自分で読まず、1 つの入口の関数が同じ同期の区間で読んで比べる」と書いた。N1a を全ての合流の入口に広げ、AC9・AC10 に S4-3c の入口の case を足した |
| Z-2 | 要修正 | 合流の比較が S4-3b の関数と本書の関数の 2 か所になりうる | 採用 | S4-3b の純粋な関数に pin の引数を足し、新しい比較の関数を並べないと D-3a・§2.8 に書き、AC9 に「pin の無い比較の関数が残らない」を足した |
| Z-3 | 要修正 | 設定の読みを `Start` へ移すと、例外が結果に残らない | 採用 | D-3a・§2.8 に例外を `Failed` の結果として `_last` に置くと書き、AC10 に case を足した |
| Z-4 | 提案 | §4 の順が `Start` と比較に追いついていない | 採用（1 行） | §4 の (3) を直した |

- この反映の後の確かめは未実施（3 巡目が最後の巡で、直した後の再レビューはしない）。
- 再レビューの要否（A2 の後）: G-3・V-2・V-4〜V-6 は書き方を具体にした変更で、設計と問いを変えない。AC9（V-1）は開始の経路を確かめる条件の追加で、N1 の主張を変えない。目的・利用者の 2 欄は変えていないので、目的レビューのやり直しは要らない。A2 の観点の再レビューを行うかは owner が凍結の時に決める（担当の案は不要）。

- 外部計画レビュー（4 巡目。owner が投稿した横断計画レビュー、対象 head `67ba3237`、2026-11-29。S4-3b・S4-3c・S4-4a と照合した静的なレビューで、実行の検証はしていない）: 判定は「pin の意味の owner の裁定と #223 との契約の整合の後に A3 凍結を推奨」。反映は 2026-11-30 で、その間に S4-3b が merge し（PR #221）、S4-3c が A3 で凍結した（`a0401187`）ので、整合は凍結版に対して行った。採否は 5 件とも採用。

| 指摘 | 重さ | 要旨 | 採否 | 反映 |
|---|---|---|---|---|
| P1-1 | 阻害 | pin と違う install でも Warning だけで Play に入るので、「自分の base を使う」を満たさない場面がある（pin B・install 済み A・B が未取得） | 採用（owner の裁定は O-4） | D-4 を「pin がある時は pin の組の install だけを候補にする」に改め、取れなければ S4-3c の取得が pin の組を取り、取れない・読めない時は理由で止まる。N4・S3・U3・AC4・AC11・E5 (c)(d) を直した。認めない時の形（前の版）を O-4 に書いた |
| P1-2 | 阻害 | 読めない pin を `reason` の頭で見分けさせるのは S4-3c の依頼の処理と食い違う。待ちの間に pin が変わった時の結果が書かれていない | 採用 | D-3: 読めない pin は S4-3c の始まり方の `Refused`。wrapper は今のまま `Rejected`。D-3a: pin の読みの結果を merge 済みの `ContentAcquireKey` に足し、`Admit` と S4-3c の `SameInputsAsNow` が同じ規則で見る。pin の違いは S4-3c の `Deferred`。待ちの間の pin の変更は「設定が変わった」の `Blocked` の後に pin の revision で Play する順を書いた。AC10 に launcher と入口の case、実経路に E6 |
| P2-1 | 提案 | pin の更新の後に依頼を書く順を S5 へ送り、依頼が処理の時点の状態を使うことを S4-3c と揃える | 採用 | §2.6 に S5 への行、§2.8 に順と依頼の意味（S4-3c の D-6） |
| P2-2 | 提案 | 同じ PC の別の checkout での CI の模擬は、機械の互換の実証ではない | 採用 | D-8 に示す範囲を限った |
| P2-3 | 提案 | S4-3b・S4-3c・S4-3d の通しの scenario を Phase C に置き、pin の変更・破損・取消を別 case で見る | 採用 | E7（LAN・pin・依頼・Play の通し。S4-3c の §2.8 が本書へ送った行）、E6（取消と待ちの間の pin の変更）、E5 (d)（破損した pin の Play） |

- 同じ巡で直した事実: S4-3c の O-2 の承認（2026-11-30）を O-1 と §2.6 に写した。C' の予約を改めた（xAI の Grok は 2026-12-05 以降は使えない）。`ContentAcquireLauncher.cs` の 500 行の警報への扱いを §3 に書いた（S4-3c の後に約 510 行）。§1 の現況の行と行番号は base `3b79733b` のままで、Phase B が取り直す。
- 再レビューの要否: P1-1 は Play の候補の規則（N4・S3）を変え、P1-2 は合流と拒否の形を S4-3c に揃え、E 系列に 2 つの case を足した。A2 の V の観点（不変条件・受け入れ条件・検証経路）に当たる。G の観点は、変える file と member が前の版と同じで（`PlayEntryInterceptor` の足し込みの関数が要らなくなった）、層を増やさないので不要。目的・利用者の 2 欄は変えていないが、P1-1 は「自分の base」の意味の裁定なので O-4 に置いた。V の観点の確かめを 1 巡、この巡の修正差分に対して行う（5 巡目。下）。

- 外部計画レビュー（5 巡目。4 巡目の修正の V の確かめ、2026-11-30）: 担当は Anthropic の Claude Opus 5.5 の新しい subagent（起草と同じ model の別 session で、独立性制約あり。OpenAI の Codex CLI は 2026-11-29 から利用上限で、回復を確かめていない）。入力版: 本書の commit `6ae54ef7` の固定 copy（sha256 `047316326bb5aab293a2a3cd35ea7fd136f46e0aa88907b9d2579228e86ff25e`）、4 巡目の修正差分（`67ba3237..6ae54ef7` の本書、sha256 `9217e97806c05457bd57a17ccc47a3822be1c7a59b91b935e218318724b61299`）、横断計画レビューの原文、S4-3c の凍結版（`a0401187` の HANDOFF）、`develop` `f0bad7c0` の code。計画の変更は実装済みと仮定し、code は既存の契約と行番号の照合にだけ使う枠で依頼した。E1〜E4 は新しい D-4 の下でも成り立ち、E6 (b) の順は S4-3c の D-3 から導けると確かめられた。結論は「阻害なし。V5-1〜V5-4 の後に凍結してよい」。
- 採否: 6 件中 6 件を採用（要修正 4、提案 2）。

| 指摘 | 重さ | 要旨 | 採否 | 反映 |
|---|---|---|---|---|
| V5-1 | 要修正 | S4-3c の `Refused` は設定の例外と読めない pin の 2 つを含み、wrapper が片方だけを `Rejected` にする見分けの手段が無い | 採用（案の (ii)） | 読めない pin も wrapper では今の設定の読みの失敗と同じ `Failed`（D-3・N3・AC2・AC10・E5 (a)）。wrapper の契約は変わらない |
| V5-2 | 要修正 | O-4 を認めない時の戻し先が、その版に無い期待と漏れた節を持つ | 採用 | 戻す範囲を D-4 の系列に限り、節を列挙し、その版に無い期待（AC10 の (ii)・E6 (b)・E5 (c)(d)）を書いた |
| V5-3 | 要修正 | E7 で依頼の取得が読みの前に終わると driver が待ち続ける。`bytesOrigin` の期待の出所が無い | 採用 | 「走っている」か「`Request` で終わっている」で Play を押し、どちらかを記録する。期待は driver が書いた取得元の場所の file から導く |
| V5-4 | 要修正 | §3 の `PlayEntryDecisionTests` の行に、要らなくなった足し込みの関数が残る | 採用 | facts を直接作る形に直した |
| V5-5 | 提案 | 待ちの項は B が install 済みでない時だけ成り立つ。読めない pin の `SameInputsAsNow` が未定義 | 採用 | 条件と、install 済みなら ③ で B の Play に入ることを書いた。AC10 に「壊した後も偽」 |
| V5-6 | 提案 | E6 の barrier の trigger が期待の `Manual` と揃わない。`Select` は例外の出所ではなくなった | 採用 | E6 は trigger `Manual` で呼ぶ。AC4 の例外の項を `ContentPinFile`・`CollectFacts` で見る形にした |

- 再レビューの要否: 5 巡目の修正は wrapper の結果の名前（`Rejected` → `Failed`）と期待・戻し先の文の補いで、新しい file・状態・利用者の操作を足していない。担当の結論に従い、新しい巡は行わない。V5-1 の直した文は、進行役が S4-3c の凍結版の wrapper の決め（AC4c。番号と直近の結果は今と同じ）と `develop` の `Start(ContentAcquirePorts)` の例外の扱い（`ContentAcquireLauncher.cs:241-250`）に照らして確かめた。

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

- 種別（発見 / 判定）:
- 使用したevidence bundle の取得案内・状態（§0と同じ案内）:
- 構造適合:
- 現在の問いを阻害する findings（違反する凍結済み条件 / 常時契約を併記）:
- 後続スライスへ移送する findings:
- 実行したテストコマンドと `-Filter`、対象を選んだ理由:
- テスト結果（XML 上の実行テスト名と件数）:
- 判定必須のうち未実行:
- 重い検証を発見段階で限定実行した場合の理由と範囲:
- 未確認事項:
- 担当・モデル（実行担当を判断担当と分けた場合は両方）:

## 8. Phase C'

- 担当方式（人間 / AI）:
- 種別と巡:
- 受け取った決定記録の版:
- 使用したblind audit bundle の取得案内・状態（§0と同じ案内）:
- 確認範囲・方法:
- 判定:
- 現在の問いを阻害する findings（違反する凍結済み条件 / 常時契約を併記）:
- 後続スライスへ移送する findings:
- 残存リスク:
- 監査できなかった範囲:
- 独立性:
- 発見 C / 判定 C 結論の事前閲覧・設計実装への関与:
- 担当・モデル:

## 9. Phase D

リポジトリルートの `.agents/skills/osm-workflow/references/review-evidence.md` の「Phase D の保存・引渡し確認」に従う。以下は公開可能な要約だけを記録し、内部台帳や機微なpathをこのtracked文書へ転記しない。実際の取得案内は次の担当が利用できる既存の引渡し先に残す。

- C / C' の突合:
- マージ判断:
- 必要なEvidenceの保存・取得・必須内容の閲覧確認（同一bundleの確認済み結果は再利用）:
- 取得案内の引渡し確認（削除予定worktreeだけに残さない）:
- harvest:
- 削除確認:
- 通常のtask終了・後始末の状態と未完了事項:
