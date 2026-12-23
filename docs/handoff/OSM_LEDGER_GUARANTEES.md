# OSM の現在地を「台帳 × 保証」で測る

**結論。** [GOALS](../GOALS_AND_STRENGTHS.md) の中心の主張「複雑なゲームを載せても、基盤が一緒に複雑化しない」は、必要条件「ゲームがどう振る舞っても、基盤の台帳は正しいまま」に言い直せば、複雑なゲームの完成を待たずに今の code で測れる。測ると、台帳は 2 つに分かれる。利用者の悪い振る舞いを入れた検査を既に持つ側（Scene 個体、Content Directory、content の cache、Telemetry の sink）と、持たない側（資産、Update、UI、終了処理）である。持たない側のうち、スパイクを当てた資産と Update は両方破れ、UI と終了処理は静読で破れが読めた。検査を持つ側には今回スパイクを当てていないので、破れが無いとは言っていない。先に作るのは Update の 3 点（例外の隔離、Start の失敗の出口、層の新設の反映点）、次が「資産の解放を取得 1 回に結ぶ」で、直しと同じスライスでその台帳の検査を足す。

## 0. この文書の位置

- type: research
- owner: root（依頼者）
- created: 2026-12-24
- expires: 2027-02-28、または §3 の行をスライスの A0 へ取り込んだ時
- harvest to: §3 の行ごとに、そのスライスの A0。恒久の結論は、実装したスライスが Architecture と `docs/updater/` へ移す
- status: 評価と提案。owner 未採否。**実装指示ではない。** マージは着手の指示ではない
- 評価対象: `develop` の `4bfbe8e6`。Update だけ [PR #265](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/265) の head（`dcf53376`）も測った
- 同じお題（OSM の現在地と改善の優先順位）への別の答えが [PR #327](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/327) に在る。所見 A〜F を先に出したのは #327 で、この文書は同じ所見を別の物差しで並べ直す。両方はマージしない
- 証拠の種類: **スパイク**（repo の source を .NET 8 の project に link して実行。Unity は起動していない）、**静読**（code を読んだだけ）、**既存の検査**（test の名前と中身を読んだ。今回は流していない）、**文書**（repo の文書の記述）。スパイクの source と出力は、この文書を足した PR のコメントに在る
- code の path は `unity/Assets/OneStarMaker/Scripts/` から、test の path は `unity/Assets/OneStarMaker/Tests/` からの相対で書く

## 1. 中心の主張の言い直しと、その確かさ

GOALS §3 は「複雑なゲームロジックを載せた侵食防止の実証」をまだ主張できないと書いている。実証を複雑なゲームの完成まで待つと、それまで現在地を測る物差しが無い。そこで主張を、今測れる必要条件へ言い直す。

> ゲームの側がどう振る舞っても（呼ぶ順の違い、二重の呼び出し、例外、実行の中からの登録）、基盤の台帳（何が生きていて、誰が持ち、次に何が走るか）は正しいまま。

台帳が利用者の振る舞いで壊れるなら、ゲームを書く人は基盤の内側の順序を覚えて避ける事になり、複雑さがゲームの側へ漏れる。逆は言えない。台帳が堅くても、契約が複雑なゲームに足りるかは別の問いである。

| 問い | 確かさ | 根拠 |
|---|---|---|
| この必要条件を今の code で測れるか | 確か | §4。乱数で作った操作の列と小さい model だけで、#327 が名指しの筋書きで再現した台帳の破れ（A・B・C）の形を全部と、#327 に無い形を 2 つ見つけた |
| 依存の向き（境界）は守られているか | 確か | asmdef 20、内部の参照 60、循環 0、Framework から Game への参照 0（`develop` で数え直した） |
| 寿命の木を、葉の資源（資産の取得 1 回）まで強制できるか | 不確か | 素描（約 90 行）は全部の組で違反 0 なので、model は満たせる。製品の設計と費用（取得ごとの記録）は測っていない |
| 複雑なゲームを複数人で作っても足りるか | 今は測れない | GOALS §4 の 3（InGame 縦糸で侵食防止を実証する）が要る。「基盤が一緒に複雑化しない」事を測った外部の資料は、探した範囲では見つからなかった |

## 2. 現在地 — 台帳 × 保証

保証を 3 つに分ける。

- **G1 ちょうど 1 回返す。** 取得・登録は、0 回でも 2 回でもなく 1 回だけ返る。
- **G2 失敗を隔てる。** 1 人の例外・取消が、他人の実行と後始末を止めない。
- **G3 反映点を固定する。** 実行の中から頼まれた変更は、決まった反映点でだけ効く。

| 台帳 | G1 | G2 | G3 | 利用者の悪い振る舞いを入れた検査 |
|---|---|---|---|---|
| Scene 個体（`SceneDirector`） | 検査あり | 検査あり | 未分類 | `SceneRemovalFailureTests`（後始末の失敗、隔離）。中核（Kernel）は操作の順の総当たりの検査を持つが、製品からまだ呼ばれない（`tools/SceneKernelOfflineTests/README.md`） |
| Content Directory の session | 検査あり | 検査あり | — | `ContentDirectorySessionTests`（取消・失敗・同時の caller を、完了を保留できる fake で） |
| content の cache・取得・公開 | 検査あり | 検査あり | 検査あり | `Tests/BuildContent/Distribution/` と `Tests/Editor/Build/`（切断点ごとの失敗、別 process の保持、掃除の段の失敗、公開の lease） |
| Telemetry の sink | — | 検査あり | — | 投げる sink（`StreamingObservationTests`） |
| **資産**（`AssetRegistry`） | **破れ**（盗み。§4.1） | 破れ（静読） | — | 無い |
| **Update**（`UpdateCoordinator` と Driver） | **破れ**（残る。§4.2） | **破れ**（止まる。§4.2） | **破れ**（層の新設。§4.2） | 無い。既存の test は「Update・LateUpdate の例外は frame を中断して伝播する」（`UpdateCoordinatorTests` L360・L382）と「Start の例外は伝播する」（L338）を固定している |
| UI（`UICommon`） | 破れ（静読） | 破れ（静読） | — | 無い |
| 終了処理（`ReleaseAll`） | — | 破れ（静読） | — | 無い |

「検査あり」は検査が在るという意味で、保証が成り立つという意味ではない。「検査あり」のうち PR ごとの CI で走るのは、Scene の中核の総当たり（群 k1a・k1b・k2a。`k2a-wide` は入らない）と `ContentResolutionOfflineTests` だけである。他は Unity の test（判定は `tools/run-tests.ps1`）と `tools/Artifacts/tests/`（手元）に在る。

静読の欄の中身:

- **資産 G1（残る側）。** content の経路は await の後に台帳へ入れ、その後で GameObject の破棄の回収を付けるが、owner の GameObject が既に破棄されていると何もせずに戻る（`Runtime/AssetManagement/AssetManagement.ContentDirectory.cs` L108–109、`AssetManagement.cs` L455–460）。破棄済みの GameObject が持つ取得は自動では返らず、呼び手が handle を明示で返さなければ `ReleaseAll` まで残る。旧経路も、await の後に owner の生存を見ずに台帳へ入れる（`AssetManagement.cs` L134–138）。共有した load を待つ 2 人目は、自分の取消も見ない（L437–439）。
- **資産 G2。** 旧経路の共有 load は、最初の caller の取消の token で走る（`AssetManagement.cs` L443）。最初の caller が取り消すと、取り消していない 2 人目も取消の例外を受ける。
- **UI。** `RemoveUIView` は `await view.ViewOut()` の後で Blocker を破棄し、一覧から外す（`Runtime/UISystem/UICommon.cs` L226–236。UI Toolkit の経路の L398–406 も同じ形）。`ViewOut` が投げると、一覧の項目が残り、Modal〜Loading の層では Blocker も残る。
- **終了処理。** `ReleaseAll` は先頭で `_cts?.Cancel()` を呼ぶ（`Runtime/Bootstrap/AbstractApplicationInitializer.cs` L1139）。登録された callback が投げると、その回は後段（service の Dispose、`SceneDirector` の Dispose、資産の `ReleaseAll`、Telemetry の Shutdown）に届かない。Player の終了ではそのまま終わる。Domain Reload を切った Editor では、次の起動の `ReleaseAll`（L187）で後段へ進む。同じ repo の `SceneDirector.Release` は、閉鎖の通知の例外を記録して解体を続ける（`Runtime/SceneSystem/SceneDirector.cs` L368–382。同じ関数の後段の `SceneBase.Dispose()` は包んでいない）。

### 2.1 Build 側（主目的）の位置

Build 側（content の build・公開・取得・cache、Artifact Storage）は、この物差しでは進んでいる側に入る。今回は test の名前と文書を読んだだけで、流していない。読めた事は 3 つ。

- **検査は厚い。** 切断点ごとの失敗（`AC6_FailureAtEachCut_LeavesNoReservation`）、掃除の段の失敗（`FailedSweepStage_DoesNotStopTheLaterStages`）、別 process の保持（`HeldByAnotherProcess_IsReportedAndCountedThenSwept`）、build の間の source の変更（`SourceChangedDuringUnityBuild_FailsEvenWithoutOverlay_LeavesNoContent_AndCannotBePublished`）が test に在る。
- **保証しないと決めた所が在る。** cache は操作ごとの巻き戻しを作らず、掃除が収束させる（[CONTENT_CACHE_STRATEGY](CONTENT_CACHE_STRATEGY.md) の原則 3）。script の差と Player に無い型では、止めも知らせもしない（owner の決定。[PLAY_CONTENT_RESOLUTION_PROGRAM](PLAY_CONTENT_RESOLUTION_PROGRAM.md)）。台帳が正しくても、古い中身は届きうる。
- **runtime の受け口は資産の台帳である。** content の asset も同じ `AssetRegistry` に入り（`AssetManagement.ContentDirectory.cs` L89–108）、同じ `Release` で出る。session は自分の token を正しく数えていても、上の台帳が数え間違えると、正しい手続きで早すぎる返却が届く（cache が在る時は cache へ移り、追い出しの時に token が解放される。`AssetManagement.cs` L406–417、`Runtime/AssetManagement/Cache/AssetResidentCache.cs` L74–106、静読）。§3 の 2 が Build 側に効くのはここである。

薄い所は program の保留 list と未着手の問いに既に在る（異常終了で残る `.staging` の回収、再 build の決定性など）。この文書では足さない。

## 3. 行き先と、先に作る物

行き先は 1 つの形である。**どの台帳にも、その台帳の「行儀の悪い利用者」の検査が在り、全部の組で違反 0。** 直しと検査は同じスライスで入れる。検査の基盤は作らない。§4 の器は使い捨てで、探索と縮めの駆動が約 180 行、台帳ごとの筋書き（生成・model・検査）が資産で約 420 行、Update で約 530 行である。置き場所と形はスライスの計画が決め、[VERIFICATION_LAYERS_PROGRAM](VERIFICATION_LAYERS_PROGRAM.md) の層が決まればそれに従う。

| 順 | 作る物 | 閉じる欄 | 先にする理由 | 今の距離 |
|---|---|---|---|---|
| 1 | **Update。** (a) Update・LateUpdate の例外を要素ごとに隔てる。(b) Start の失敗でその frame の Update を飛ばさず、失敗した要素を登録表から外せるようにする。(c) 実行の中からの層の新設で、走査の並びを変えない | Update の G1・G2・G3 | 契約が既に在る（[AGENTS.md](../../AGENTS.md)「1つの `UpdateSystem` の例外で、他のシステムの `Tick` を止めない」）のに、code と既存の test は逆を固定している。毎 frame、全部の system に届く。Camera（順 50）・VFX（55）・Profiler の計測（90）は仕事を LateUpdate でするので、前の層の 1 要素が LateUpdate で投げた frame は 3 つとも止まる（静読） | (a) は PR #265 が実装済みで、スパイクでその組を 0 にした。(b)(c) は未着手 |
| 2 | **資産。** 解放を「key と owner の値」でなく「取得 1 回」に結ぶ。scope の終了は、その scope がまだ持つ取得だけを返す | 資産の G1（盗み） | 根が 1 つで、#327 の A とその変種の 6 つの形を閉じる。content の受け口である（§2.1）。製品で `Release(handle)` を呼ぶのは 1 箇所だけ（`unity/Assets/SampleGame/DependOnAll/PlayerContentSmoke.cs` L71）で、公開の署名は handle を受け取る形のままで済む見込み。呼び出し元が増える前が最も安い | 素描で model を満たせる事だけ確かめた。1 行の直し（owner の一覧に居なければ減らさない）では足りない（§4.1） |
| 3 | **後始末を「失敗しても続ける」形にする。** `UICommon.RemoveUIView`、`ReleaseAll` | UI と終了処理の G2 | 小さい。同じ repo に、通知の例外を記録して解体を続ける形が在る（`SceneDirector.Release`） | 静読だけ。再現は Unity が要る |
| 4 | **資産。** 終わった scope へ取得を付けない。旧経路の共有 load で他人の取消を受けない | 資産の G1（残る側）・G2 | 2 と同じ台帳で、2 で scope が「終わり」を持てば書ける | 静読だけ。生成の組に入れていない |
| 5 | その後で InGame 縦糸（GOALS §4 の 3） | §1 の「今は測れない」 | 台帳の検査が緑なら、縦糸で見えた侵食をゲームの側の物と読める。赤のままでは区別できない | — |

この順に入れない小さい物: `StreamingPolicySettings` は NaN と、unload 半径の無限大を受理する（`<=` の比較だけ。`Runtime/Streaming/StreamingPolicySettings.cs` L22–37）。#327 が挙げた公開文書のずれ 3 件と合わせて、台帳の保証とは別にいつでも直せる。

**1 の (b) の形。** Start で投げた要素は「登録表から外して知らせる」を推奨する。今は登録表に残り、`UnregisterElement` では外せず、Update も受けない。残して次の活性化で再試行する形は、投げ続ける要素が活性化のたびに失敗を繰り返すので推奨しない。

## 4. スパイク — 行儀の悪い利用者を機械で作る

**問い。** 利用者の振る舞いの組ごとに、乱数で作った操作の列と小さい model だけで、台帳の違反を見つけて最小の列まで縮められるか。

**読み方。** 操作 1 つごとに台帳を model と比べ、食い違えば違反とする。違反した列は、違反の種類を保ったまま 1 手ずつ削る。違反が 1 本以上で最小の列を手で追えれば「その組でその保証は破れている」と読む。0 本は「この生成器では見つからなかった」と読み、保証が成り立つとは読まない。「行儀よく」の組は全部 0 本で、model が正しい使い方を違反に数えていない事の確かめになる。

### 4.1 資産の台帳

検査は「手ごとに、key ごとの参照数 = model の生きている取得の数」。数は 20,000 本の列のうち違反した本数で、種類は全部「盗み」（返していない取得の分まで参照数が減る）である。

| 台帳の実装 | 行儀よく | + scope 所有の取得を先に明示で解放 | + 返却済みの取得をもう一度解放 | + 両方 |
|---|---|---|---|---|
| 今の実装（repo の `AssetRegistry` そのもの） | 0 | 592 | 3041 | 2879 |
| 1 行の直し（owner の一覧に居なければ減らさない） | 0 | 0 | 459 | 553 |
| 取得に結ぶ素描 | 0 | 0 | 0 | 0 |

- **2 列目は、既存の test が確かめている使い方である。** scope 所有の handle を明示で解放すると owner が外れる事を、test が固定している（`AssetOwnerLookupTests` の `ReleaseHandle_NonManualOwner_RemovesThatOwner`）。interface の comment は「Manual owner で取得したハンドルを明示解放する」（`Runtime/AssetManagement/IAssetManagement.cs` L54）で、どちらが契約かは書かれていない。
- **最小の列（今の実装、2 列目）。** `取得#0(K1, GameObject) → 解放#0 → 取得#1(K1, Manual) → GameObject の破棄`。#1 が生きているのに参照数が 0 になる。明示の解放は scope の逆引きから key を消さないので、scope の終了がもう一度 `Release` を呼び、後から来た別人の分を減らす（`Runtime/AssetManagement/Internal/AssetRegistry.cs` L102–103、L114–153）。#327 の形（先に居た App の分が消える）も同じ組に出る。後から来た取得が消える形は #327 に無い。
- **1 行の直しでは足りない。** 最小の列は `取得#0(K1, Manual) → 解放#0 → 取得#1(K1, Manual) → もう一度解放#0`。直しの後に残った最小の列（3 列目 84 種類、4 列目 260 種類）は全部、再解放した取得と同じ key・同じ owner の値を持つ生きた取得が在る形である。`Manual` と `App` は全員が共有する 1 つの値で、Scene は名前なので、値では取得を区別できない。
- **素描**は、取得 1 回を object にし、解放を冪等にし、scope の終了が自分の持つ取得だけを返す約 90 行で、model を満たせる事だけを示す。製品の設計の提案ではない。

### 4.2 Update の登録と実行

検査は「frame ごとに、開始済みで投げない要素は Update・LateUpdate をちょうど 1 回。最後に全要素を解除して反映すると登録表が空」。数は 10,000 本の列のうち違反した本数。種類は、**二重**（1 frame に同じ要素の同じ段が 2 回）、**止まる**（開始済みで投げない要素が、その frame の Update か LateUpdate を受けない）、**残る**（解除して反映した後も、登録表に handle が残る）。

| backend と Driver | 行儀よく | + 実行の中から、既に在る層へ登録 | + 実行の中から、新しい層へ登録 | + Update・LateUpdate で投げる | + Start で投げる | + 全部 |
|---|---|---|---|---|---|---|
| 今の実装 | 0 | 0 | 2680（二重） | 2860（止まる） | 5446（止まる 1219、残る 4227） | 4993（二重 1209、止まる 2332、残る 1452） |
| PR #265 の head | 0 | 0 | 2680（二重） | 0 | 5446（同じ内訳） | 3421（二重 1506、止まる 324、残る 1591） |

- **層の新設。** 最小の列 312 種類のうち、180 種類は新しい層の順が小さい形、132 種類は**順が同じで、新しい層の id が序数で前**の形である（後者は #327 に無い。違反の frame で最後に作られた層で分けた数で、8 種類は両方の形の層を含む）。`GetOrCreateLayer` は実行の中でもその場で並べ直し（`Foundation/UpdateSystem/World/UpdateCoordinator.cs` L81–82）、走査は添字で進む（L331、L346）ので、今の層が 1 つ後ろへずれてもう一度走る。[UPDATER_CURRENT_SPEC](../updater/UPDATER_CURRENT_SPEC.md) は実行中の登録変更を「即時反映せず」「実行中の列挙を壊さずに」確定すると書くが、層の新設はその外に在る。既に在る層への登録は 0 本だった。層を消す code は無いので、届くのは「新しい層の id が初めて現れる時に、それより後ろに並ぶ層の実行の中から登録した」場合だけである（静読）。
- **PR #265 が閉じる範囲。** 「Update・LateUpdate で投げる」の組をちょうど 0 にする。Start の例外と層の新設は変えない。#265 の spec は Start の例外は伝播すると明記していて、範囲の外と宣言済みである。#265 の後に残る「止まる」の最小の列 125 種類は全部、Start の例外で Driver の `Update()` が `RunUpdate` の前に抜ける形だった。
- **残る。** Start で投げた要素は登録表に残り、`UnregisterElement` は false を返す（`UpdateCoordinator.cs` L237–262）。
- **名指しの確認（表を見た後に足した 1 本の筋書き）。** LateUpdate で毎 frame 投げる要素が居ると、今の実装では後ろの層の LateUpdate が毎 frame 止まり、Driver が反映点に届かないので、その要素を `RequestUnregister` しても外れない（3 frame の後も handle が残る）。#265 の head では後ろの層は走り続け、要求の次の frame の反映点で外れる。

### 4.3 読める範囲

- 本数は生成の重みで変わる。読むのは 0 か 1 以上かだけである。0 は証明ではない。小さい台帳なら、Scene の中核と同じ総当たりにもできる。
- 縮めは 1 手ずつの貪欲で、最小は「これ以上 1 手削ると違反が消える」の意味である。
- 1 本の列は、最初に見つかった違反 1 種類で数える（二重、止まる、最後に残るの順）。種類別の本数は互いに隠し合う。「全部」の組で #265 の二重と残るが今の実装より多いのは、止まるが減って隠れていた分が見えたためで、悪化ではない。
- Update の生成の組が実行の中から試すのは登録だけである。実行の中からの解除・並べ替え、native の pipeline、pause は入れていない。資産の生成の組は、終わった scope へ取得が付く形（§2 の資産 G1 の残る側）を入れていない。
- 資産の筋書きは GameObject が 1 個で、破棄の後も同じ id で取得し直す。照合で数え直した範囲では、その形を除いても、どの欄も 0 か 1 以上かは変わらない。
- Unity を起動していない（.NET 8、seed 固定、流し直すと出力が一致する）。`UpdaterDriver` は MonoBehaviour なので、呼ぶ順を手で写した。写しは毎 frame 活性化を呼ぶので、活性化の要求の取りこぼしは見えない。VERIFICATION_LAYERS_PROGRAM §3.4 の読みでは T0 で、合否の証拠ではない。
- 問い・読み方・違反の定義（model）は最初の run の前に code に書いたが、別の文書として固定してはいない。二重の最小の列の分類と名指しの確認は、結果を見た後に足した。
- model は担当の契約の読みである。二重の解放を無視するか例外にするかは決めていない（どちらでも他人の分は減らない、を違反の定義にした）。

## 5. 外部の事例が支える事、支えない事

| 主張 | 支える事例 | 支えない事・言えない事 |
|---|---|---|
| 解放は取得 1 回に結ぶ | YooAsset: handle は取得ごとの object で provider の集合に入り、2 度目の `Release` は警告だけで何もせず、集合に無い handle は例外になる（[HandleBase](https://github.com/tuyoogame/YooAsset/blob/8cb910de899050d95b01644e7a3bd7a643f226c0/Assets/YooAsset/Runtime/ResourceManager/Handles/HandleBase.cs#L28-L39)、[ProviderBase](https://github.com/tuyoogame/YooAsset/blob/8cb910de899050d95b01644e7a3bd7a643f226c0/Assets/YooAsset/Runtime/ResourceManager/Providers/ProviderBase.cs#L285-L309)） | Addressables の handle は version を持つが、同じ asset の load は 1 つの operation を共有して参照数を足し（[ResourceManager](https://github.com/needle-mirror/com.unity.addressables/blob/5.0.0/Runtime/ResourceManager/ResourceManager.cs#L350-L352)）、version が進むのは参照数が 0 になった時だけである（[AsyncOperationBase](https://github.com/needle-mirror/com.unity.addressables/blob/5.0.0/Runtime/ResourceManager/AsyncOperations/AsyncOperationBase.cs#L226-L252)）。`Addressables.Release(handle)` は handle の値の写しを解放するので（[ResourceManager L593–595](https://github.com/needle-mirror/com.unity.addressables/blob/5.0.0/Runtime/ResourceManager/ResourceManager.cs#L593-L595)）、他の取得が生きている間に同じ handle を 2 回渡しても例外にならず、1 つ多く減る（source の静読。実行していない。同じ変数に `handle.Release()` を 2 回呼んだ時は、1 回目が中身を消すので例外になる）。version を持たせるだけでは足りない |
| 失敗した system の扱いを 1 箇所で決める | Bevy: 失敗の届け先は差し替えられる 1 つの handler である（[handler.rs](https://github.com/bevyengine/bevy/blob/v0.20.1/crates/bevy_ecs/src/error/handler.rs#L104-L125)） | 既定は「止める」である（重大度を付けない error は panic。[bevy_error.rs](https://github.com/bevyengine/bevy/blob/v0.20.1/crates/bevy_ecs/src/error/bevy_error.rs#L22)）。「隔離が標準」とは言えない。OSM は AGENTS.md で隔離と決めているので、方向の根拠は外部に要らない。Unity の MonoBehaviour の扱いは一次資料で確かめられなかった |
| 後始末は失敗しても続け、最後にまとめて知らせる | .NET の DI の scope の Dispose: 逆順に回し、例外を溜めて最後に投げる（[ServiceProviderEngineScope](https://github.com/dotnet/runtime/blob/68aaa766495917dbbc0d050fee81fcedcc26b143/src/libraries/Microsoft.Extensions.DependencyInjection/src/ServiceLookup/ServiceProviderEngineScope.cs#L125-L160)） | 実装の読みで、文書の契約ではない |
| 操作の列を機械で作り、手ごとに不変条件を見て、最小の列へ縮める | 状態を持つ property-based testing（QuickCheck、Hypothesis）、決定的な simulation と障害の注入（FoundationDB、TigerBeetle） | どれも探索で、証明ではない。寿命の台帳に「行儀の悪い利用者」を当てた例は、探した範囲では見つからなかった（この組み合わせは担当の推論） |

## 6. 見ていない事

- VFX、Sound、Input、DebugSocket、Camera の内側の台帳。
- Build 側は test の名前と文書を読んだだけで、流していない。Player build は読んでいない。
- UI と終了処理は静読だけである。
- 費用。要素ごとに例外を隔てる費用と、取得ごとに記録を持つ費用は測っていない。Update は毎 frame の経路なので、包む単位は計画で実測して選ぶ。
