# Scene のロードと frame の測る口（SCENE_SYSTEM_PROGRAM §9 の次の作業の 3）

## 0. メタデータ

- type: `slice`
- status: `C`（動作確認と修正差分レビュー完了、判定 C と証拠の監査完了、全回帰ゲート実行中）
- branch: `claude/scene-load-probes`
- task: `scene-load-probes`
- implementation base commit: `3e4334aa57af809cb94cedfc8d94297ba461b911`（`develop`、PR #361 のマージ）。凍結時の base は `086608e5009052c99a1595fd391d6ed7b3101ae9`
- implementation head commit: `933d85a7a14293312e98565da76ae5b646c5cd02`
- A3 凍結記録: 2026-12-26、owner（root）が、会話で新着コメントを確認・対応した後に凍結するよう指示した。外部レビュー 2 巡目の対象 `f8a0624c075957d9542a54c0270d18017ab65fd4` に §5.1 の採用事項を反映し、本書を含む commit の revision 1 を凍結する。
- risk: `high`（共有の Telemetry wire と公開 payload 型の追加、個体の寿命の印と Scene のロードの直列化の区間に観測を足す）
- owner: root（依頼者）
- created: 2026-12-24
- expires: 2027-02-28 または本スライスの完了時
- harvest to: [Telemetry v3](../../unity/Assets/Docs/Architecture/28-telemetry-contract-v3.md)、[DebugStudio CLI](../../tools/DebugStudio/src/DebugStudio.Cli/README.md)、[STREAMING_S9_PROGRAM.md](STREAMING_S9_PROGRAM.md) §9、[SCENE_SYSTEM_PROGRAM.md](SCENE_SYSTEM_PROGRAM.md) §9
- Phase A snapshot: 未生成（今回の環境では Artifact Storage を利用できないことを owner が受容。A3 の本文は Git の固定 commit で渡す。判定 C と証拠の監査への snapshot の保存・取得案内は未完了）
- Phase B result / evidence bundle / C' blind bundle: B 結果は本節末尾に記録。Artifact Storage は store-not-migrated のため証拠 bundle 未保存。raw 保全・取得案内は後続 C 実測で行う。
- 引継ぎ票:
  - 次の Phase・役割: 全回帰ゲートの実行と Phase D の最終確認。
  - 次の作業: 固定実装 head で描画あり空 filter の全 EditMode 回帰を照合し、保存・引渡し確認、harvest と develop へのマージへ進む。
  - 引き継ぐ commit: 本票を含む commit（実 SHA は tree の外で通知）。
  - 必要な権限: 原記録の閲覧、同一 Windows ユーザーでの非仮想化実行、Unity Editor の起動と操作。Unity バッチテストおよび判定 C の AC7 は後段担当。
  - 停止規則: HEAD・凍結記録・PR の状態ブロックが起動指示と一致しない時や、§4 の「A に返す条件」に当たる時は止める。
  - 引き渡さないもの: なし。

## 1. 目的と対象外

- 目的: Scene の出し入れが、遊んでいる人の 1 frame と、Scene が使えるようになるまでの待ちに、どこでどれだけ効いているかを、保存した記録だけから数で言えるようにする。同じ記録を、Scene の寿命管理を作り直した候補でも取り、今との差を比べられるようにする。
- 利用者: Scene の寿命管理の置き換えと、ロードの並列の幅を決める owner と、その材料を保存した記録から作る担当（人と AI）。
- 対象外: 参照フライトの駆動（S-9-5）。Player の基準値の取得（S-9-6）。ロードの幅を 2 にする切替の実装（S-9-5 の A1 で決める）。Director・gate・ロードの直列化の振る舞いの変更。Addressables 経路の Scene のロード（gate を通らない）。asset のロードの内訳。中核だけの費用（次の作業の 2）。専用の記録器・表の生成器・UI。

### 現況（base `a86baf9` の code で確かめた事）

- **frame。** `FrameIntervalSummary` の桶は <25000・<41667・<58333・それ以上（µs）の 4 つで、16.7 ms と 33.3 ms を超えた数は読めない。Quality の全 level で `vSyncCount` は 0、`targetFrameRate` の設定は無いので、Player の frame は上限なしで回る。
- **content の Scene のロード。** `AssetManagement.LoadContentSceneAsync` が `SemaphoreSlim(1,1)` で直列にする。`SceneLoad` と `ScenePhase` の時間は、順番待ちと native の所要を分けない。gate を持ったまま `ContentDirectorySession.LoadSceneAsync` が層の追加の終わりを待つ事が在るので、「gate を持っていた時間」は native の所要ではない。
- **Update の活性化の gate。** 遷移の途中の Scene が 1 つでも在れば、全部の新しい Element の活性化を止める。活性化の要求の印は、host の生成の時に初めから立っていて、`RegisterElement` の成功、`SceneEvent.Added`（Stable に着いた時）、Director の接続でも立つ。**飛行の間に Element を登録する製品の code は無い**（登録元は起動時の入力・VFX・profiler・保持の採取と、OutGame の HP gauge だけで、`UpdateBehaviourAdapter` を継ぐ製品の型は無い）。登録だけを起点に測ると、飛行の行は 0 件になる。
- **ロード中に外された個体。** 撤去が効いた時は `SceneInstance.IsClosing` が初めて true になる時で、直接の Remove、締切の前の取消、締切の後の保留、祖先の撤去はそこを通る（失敗の始末も同じ印を立てる）。締切の後に要求の token だけが取り消された個体は、予約（`Reserved`）になり、Ready の後まで印が立たない。今の行からは一部しか分からない。親に閉じられた子には要求の行が無く、`ScenePhase` は Verbose だけで、撤去が効いた時刻を単調時計で持つ行は無い。個体の観測（`IScenePhaseObserver`）が最初に受ける知らせは PreLoad の段の**終わり**で、始めの知らせは無い。
- Release の既定の Level は Summary。距離セルの `SceneLoad`・`SceneUnload` は Verbose を指定しているので、Summary では出ない。

### UC ごとの利用者の入力

| 操作 | 利用者が選ぶもの（いつ） | 機械が決めるもの |
|---|---|---|
| 記録する | 既存の Level・保存・`telemetry:profiler:enabled` の設定（起動の前）。新しい設定は無い | Level が Off の時は 4 つの口を出さない。`FrameIntervalSummary` は profiler の登録と窓の完了も必要 |
| 読む | 既存の CLI の `--input`・`--session`・`--name`（読む時） | 値の意味と欠測の区別は行が持つ |

新しい入力を足さない。対象の Scene や区間の事前の宣言は、飛行のどこで詰まるかを探す目的に反する。

### 最初の実測までの段取り

実測が進まない理由は、値を取る run の前に、口・飛行・Player の経路の 3 つが要り、どれも Unity の在る PC の時間を使う事である。口を 1 回の wire の変更にまとめ、PC の時間を使わない作業を先に並行で進める。

| 段 | 出る物 | Unity の在る PC | 待つ物 |
|---|---|---|---|
| 1. 本スライスの B | 4 つの口。.NET 側は Editor の無い環境で作って test できる | compile の確認だけ | A3 の凍結 |
| 2. 本スライスの判定 C | **最初の実測値。** Title から InGame へ入る 1 回の Built Play（Editor）で、ロードの待ちと native の内訳、gate の待ち | 限定 run、patch の run、Built Play 1 回 | 段 1 |
| 3. S-9-5・S-9-6 の Phase A | 飛行の駆動と幅の切替、Player の経路の HANDOFF | 使わない | 本書の凍結（行の名前と意味が決まる）。段 1・2 と並行 |
| 4. S-9-5 | Editor の飛行。Summary で幅 1 と 2 の比較経路を確かめる。別の Verbose 1 本で要求・発行・個体を結ぶ | Editor の飛行 | 段 2・3 |
| 5. S-9-6 | **Player の基準値**（今の Director、幅 1）と、同じ飛行での幅 2 の対照 | 測定用 Player build と飛行 | 段 4 |

段 2・4 の Editor の値は経路と読み方の確認に使う。幅を広げるかの owner 判断には、段 5 の Player の値を使う。

## 2. 意思決定と受け入れ境界

**問い:** 1 回の Play の保存記録だけから、(1) 16.7 ms・33.3 ms を超えた frame の数、(2) content の Scene ごとの順番待ちと native の所要、(3) 活性化の gate が閉じていた待ち、(4) ロード中に外された個体の数とその時間、を欠測と 0 を取り違えずに読めるか。

### 口の定義

名前を 3 つ足し、`FrameIntervalSummary` に 3 欄を足す。3 つの名前は kind `span`、Level は Summary で、新しい shape `LoadProbe` を使う。時刻と時間は、既存の `observationMicroseconds` と同じ単調時計の整数 µs。`elapsedMs` は区間の全体で、`observationMicroseconds` は区間の終わりである。

| 口 | 1 行の単位 | 区間 | stage | 欄 |
|---|---|---|---|---|
| `FrameIntervalSummary`（追加だけ） | 今の 120 slot の窓 | 今のまま | 今のまま | `framesAtLeast16667`、`framesAtLeast33334`。4 つの桶とは別の、累積の数（33334 以上の frame は両方に入る）。`observationMicroseconds` は窓を閉じた観測の tick を、他の 3 つの行と同じ時計の原点・単位で換算する |
| `ContentSceneLoad` | gate の待ちに入った `LoadContentSceneAsync` の呼び出し | 待ちの始め → 呼び出しの終わり（gate を取った後は返す直前、待ちの間の取消は取消を受けた時） | `Completed`・`AlreadyLoaded`・`Canceled`・`Failed` | `queueMicroseconds`（待ちの始め → gate の取得を観測した時）、`nativeStartMicroseconds`（native を呼ぶ直前の時刻）、`nativeMicroseconds`（そこから native の終わりを観測した時まで。成功も失敗も） |
| `UpdateActivationGate` | 開いた gate 1 回 | 前に開いた後の最初の要求 → 開いて活性化を終えた時 | 最初の要求の種類: `SceneAdded`・`ElementRegistered` | `gateClosedUpdates`（始めの後、要求が在るのに開かなかった driver の Update の数）、`activatedCount`（活性化が投げた時は欠測） |
| `SceneLoadPeriod` | ロードの段を始めた個体 1 つ | PreLoad の段へ入った時 → Stable へ入った時、またはロードをやめて片付けの段へ移った時 | `Stable`・`RemovedStable`・`RemovedStopped`・`Failed` | `loadingAfterRemovalMicroseconds`（撤去が効いた時 → 区間の終わり。`Removed*` だけ）、`instanceSequence`、`directorObservationId` |

- **行の共通。** 対象は `ContentSceneLoad` と `SceneLoadPeriod` が Scene の identity、gate は無し（欠測）。`isSuccess` は `Completed`・`AlreadyLoaded`・`Stable`・`RemovedStable` と、活性化が投げなかった gate が true、他は false。`observationMicroseconds` と `directorObservationId` は既存の `StreamingStatsFields` の置き場を使い、新しい値だけを `LoadProbeFields` に置く。新しい 3 種の span は区間の両端で UTC と Unity frame を観測し、取得できない frame は欠測のまま残す。`SceneRequest` と同じく、送出時に現在の `sessionId` と `producerSequence` を設定して `AppTelemetry.WriteRecord` に渡し、観測済みの値と欠測を保存する。区間の長さは単調時計で求める。
- **`probeSequence`。** 3 つの名前が共有する連番で、送出のたびに 1 増える。session ごとに 1 から始める（Editor は domain reload をしないので、session の id が変わった時に戻す）。前の session で始まった区間は送らない。欠けた行を見つけるためだけに使う。
- **native の欄の在る無し。** native を呼んだ → `nativeStartMicroseconds` が在る。その終わりを見た → `nativeMicroseconds` が在る。native を呼ぶ前の失敗と、`AlreadyLoaded` には 2 つとも無い。native の途中の取消は始めだけが在る（native はその後も走る）。待ちの間の取消には `queueMicroseconds` も無い。
- **native の値の中身。** Unity に渡した後の経過時間で、Unity 内部での順番待ち、読み込みと有効化、完了が main thread の player loop へ戻るまでを含みうる。内部の待ちと読み込みの配分はこの欄から分からない。[Unity の AsyncOperation の説明](https://docs.unity.com/en-us/engine/6000.6/script-reference/unityengine/asyncoperation/allowsceneactivation)
- **順番待ちと native の外の時間。** 2 つの native の欄が在る行だけで、`elapsedMs` から順番待ちと native を引いた残りは、層の追加の待ちと台帳への登録である。別の欄にしない。
- **「使える」の終点。** Scene の側は Stable へ入った時（`SceneLoadPeriod` の終わり）、Update の側は gate が開いて活性化を終えた時（`UpdateActivationGate` の終わり）。候補でも同じ 2 点を使う。`OnStabled` と Ready は含まない。`SceneLoadPeriod` の起点は PreLoad なので、セルが必要になってから Add の発行枠が空くまで、再入で先の Remove が終わるまで、要求から PreLoad までの待ちは含まない。
- **gate の起点。** Director の接続の前の要求と、接続が立てる印は、始めにしない。接続と繋ぎ直しは、それまでの待ちを捨てる。待ちの状態は活性化を呼ぶ前に取り外し、例外が次の行に混ざらないようにする。活性化が投げた時も行は出し、例外は今と同じに伝わる。
- **`SceneLoadPeriod` の分類は、外から見える 4 つの事実だけで書く。** 段の始まり、個体が初めて閉じた時、それが失敗の始末だったか、Stable に着いたか。
  - 閉じずに Stable → `Stable`。
  - 撤去・取り下げ・祖先の撤去で閉じた → Stable に着けば `RemovedStable`、着かなければ `RemovedStopped`。後で失敗しても変えない。
  - 失敗の始末で閉じた、または閉じずに Stable に着かなかった → `Failed`。失敗の始末は、自分・自分の群・**祖先**の生成の失敗を全部含む。誰の手順が閉じたかで分けない。
  - 今の Director での判定は、初めて閉じた時に自分から親へたどり、群の失敗か、決めた原因の `Failed` が在るかを見る。候補は同じ事実を自分の状態から出す。Director の群や原因の型を定義に使わない。
- **数えない個体と、取り違えやすい個体。** ロードの段を始める前に終わった個体と、Director の閉鎖で途切れた個体は行が無い。Stable の後に外された個体と、予約のまま載り切った個体は `Stable` に入る（距離セルは token ではなく Remove で外すので、飛行のセルには予約が出ない）。段の始めより先に閉じていた個体は、撤去の時刻を段の始めとして数える（区間の全体を超えない）。
- **Level を Summary にする。** これは S-9 の規則 2（常時は低頻度の件数と度数、全件は capture）と、距離セルの要求の行を Verbose に下げた決定に対する**例外**で、非 debug の build でも Scene のロードごとの行が常に出る。理由は、frame の費用を取る run で Verbose を選ぶと、`ScenePhase` と `StreamingStats` の詳細が測る frame に乗り、同じ run で内訳を取れない事である。量は frame ではなくロードの数に比例し、個体 1 つに `SceneLoadPeriod` が 1 行、content の実体を持つ個体に `ContentSceneLoad` が 1 行、gate の行は Stable に着いた数と登録の数の和を超えない。
- **gate を最初の要求から測る理由。** 登録が無い飛行でも、「いま Stable に着いた Scene に Element が在れば、これだけ待つ」が `SceneAdded` の行で読める。実際に待った Element が在ったかは `activatedCount` で分かる。

### 進める最低条件

**不変条件**

- **I1 測る口は、測る相手を変えない。** Scene の遷移・撤去・終わりの順、ロードの直列化、活性化の順と時機、例外の伝わり方が、口の有無と Level で変わらない。崩しうる経路: 個体の閉じ始めの同期の区間（外部の code を呼ばない）での観測、gate を持ったままの送出、sink と観測の例外、`TryConsumeActivationRequest` と活性化の間への割り込み。探索した境界: `SceneLifetime` の 5 つの閉じ方、`LoadContentSceneAsync` の全部の出口、`UpdaterDriver.Update`。未確認: 測る口そのものが frame に足す費用の実測（行の数で抑え、値は取らない）。
- **I2 測れなかった事が 0 に見えない。** 値が無ければ欄を出さない。実測の 0 は 0 と出る。崩しうる経路: wire と file sink の変換、native を始めずに終わった呼び出しと失敗・取消、Level を途中で変えた区間、行の喪失、閉じていない待ち。
- **I3 値は名前どおりの区間だけを指す。** 順番待ちに native や層の追加の待ちが混ざらず、撤去の後の時間に撤去の前が混ざらない。崩しうる経路: gate の取得の後の `EnsureAccepting`・層の待ち、合流と既に読まれた Scene、2 度目以降の閉じ、祖先の失敗、要求の印の立て直し、活性化の例外、Director の接続の前の待ち。
- **I4 Off では何も作らない。** 時計・payload・record・連番に触れない。

**成立条件**

- **E1** 4 つの口の値が、Unity → wire → DebugStudio の保存 → CLI で、名前と対象を指定して読める。Level は Summary。

### 受け入れ条件

| 条件 | 観測するもの |
|---|---|
| AC1（E1・I2・I3）frame | 16666 はどちらにも入らず、16667 と 33333 は前者だけ、33334 は両方に入る。欠測の slot は入らない。4 つの桶と最大値は今と同じ。規定の末尾と、末尾を飛び越して閉じた窓の両方で、その窓を閉じた観測の tick から `observationMicroseconds` を得る。capture の行には足さない |
| AC2（I1・I2・I3）content のロード | 違う identity の 2 件を続けて求め、時計を進めながら 1 件目の native を後で終える。2 件目の `queue` は 1 件目が gate を返すまで、`nativeStart` は 1 件目の `observation` 以後、`native` は自分の native の分だけ。層の追加を待った時間は `queue` にも `native` にも入らない。呼び出しごとに 1 行で、終わり方と欄の在る無しは次のとおり: 成功（全部在る）、既に読まれている（native の 2 欄なし）、待ちの間の取消（3 欄なし）、native の途中の取消（`nativeStart` だけ）、native の失敗（全部在る）、native の前の失敗（native の 2 欄なし）。待ちに入る前に断った呼び出しは行を出さない。送出が投げても、戻り値・例外・次の呼び出しの取得は変わらない |
| AC3（I1・I2・I3）gate | 要求 → 閉じた読み取り 2 回 → 2 つ目の要求 → 開く、の列で 1 行。始めは 1 つ目の要求、`gateClosedUpdates` は 2、`activatedCount` は活性化した数。実際の `AppTelemetry.WriteRecord` を通した行で、異なる開始・終了 frame と UTC がそれぞれの観測値になり、開始 frame が取得できなかったケースでは送出時の frame が分かっても欠測のままになる。`SceneAdded` だけで登録が無い時も行が出て `activatedCount` は 0。閉じている間は行が出ない。Director の接続の前の要求と、接続だけの印は行を出さない。活性化が投げた時は、例外が今と同じに伝わり、次の行に前の待ちが入らない。活性化の順は今と同じ |
| AC4（I1・I3）外された個体 | 実の Director で次の経路を通し、stage と `elapsedMs` と `loadingAfterRemoval` の値を見る。(a) 撤去なし → `Stable`。(b) 群の根を締切の前に Remove → `RemovedStopped`。(c) 群の根を締切の後に Remove → `RemovedStable`。(d) 親を Remove した時の、別の群の子（OnDemand）: d1 締切の前 → `RemovedStopped`、d2 締切の後で ViewIn なし → `RemovedStable`、d3 締切の後で ViewIn が待つ → `RemovedStopped`。(e) 撤去なしの PreLoad の失敗と Unity のロードの失敗 → `Failed`。(f) Stable の後の Remove → `Stable`。(g) 祖先の失敗で閉じた、要求の対象と、同じ祖先の下の別の要求の兄弟 → 両方 `Failed`。`Removed*` 以外に `loadingAfterRemoval` は無い。値は最初の閉じからの時間で、2 度目の Remove で短くならない。個体ごとに高々 1 行 |
| AC5（I2・E1）wire と保存 | 新しい欄の 0 と欠測が、MessagePack の往復、file sink の JSON、DebugStudio の export、CLI の出力で区別できる。frame 窓の時刻は既存の `ObservationMicroseconds` wire Key を使う。既存の golden を今の bytes に合わせ、旧い bytes を読むと新しい欄は null。同じ identity の行の重複の判定に、新しい欄の違いが効く |
| AC6（I4・E1）Level | AC2〜AC4 の経路を Off で流すと、時計の読み・新しい組立・連番・行が 0 件。Summary で流すと新しい行が出て、`ScenePhase` は 0 行。Verbose での既存の行の数と既存の欄は今と同じ |
| AC7（E1・I2）実経路 | installed Built の Editor Play を **Summary** で 1 回、Title → InGame。CLI の出力に、超過数 2 欄と `observationMicroseconds` を持つ `FrameIntervalSummary`、native の値を持つ `ContentSceneLoad/Completed` が違う identity で 2 行以上、`Spring_Cell_0_3` の `SceneLoadPeriod/Stable`、単調時計でその後の `UpdateActivationGate` と、さらに後に閉じた frame 窓が在る。違う identity の native の区間は重ならない（今の幅は 1）。保存に在る最初の行から最後の行まで `probeSequence` に欠けが無い（接続の前の行は保存に無くてよい） |

- AC4 の合格例: 締切の後の Remove の 40 ms 後に Stable に着いた個体が `RemovedStable`・40000。不合格例: 同じ個体が `Stable` になる、または要求からの全部の時間が出る。
- AC7 で外された個体が 0 件でも合格（入場の経路には撤去が無い）。経路ごとの正しさは AC4 が持つ。

### 保存した行の読み方

1. `--session` と、3 つの名前と `FrameIntervalSummary` を指定して、run の全部の rolling file を読む。Level が run の間で変わっていない事を確かめる。
2. 3 つの名前の `probeSequence` を並べ、欠けが在れば、その前後の件数と合計は「少なくとも」と書く。最初が 1 でなければ、始めの行（保存の接続の前を含む）が欠けている。対象を絞った出力では、欠けを判定しない。末尾の喪失は連番では分からないので、飛行の終わりを過ぎた時刻の行が在る事を確かめる。
3. **「外された個体は 0」と言う条件:** 欠けが無く、飛行の区間に `SceneLoadPeriod` の行が在り、区間の終わりに全部のロードが済んでいる事。行が 1 つも無い時は、0 ではなく不明である。
4. **gate の待ちが閉じていない時は行が無い。** 最後の `SceneLoadPeriod` の `Stable`・`RemovedStable` より後に `UpdateActivationGate` が無ければ、閉じていない待ちが在ると書く。飛行が続く間は遷移が絶えず、最も長い待ちほど開くのが遅い。飛行の終わりに、出入りの止まった時間を置く。この待ちには他の Scene の撤去の時間も入るので、「ロードを待った時間」と読まない。
5. **Unity に渡したロードが同時に未決着だったか**は、native の 2 欄が在る行（失敗を含む）の `[nativeStart, nativeStart + native)` を比べ、正の長さの交差で判定する。幅 2 で違う identity の区間が重なれば切替の成立を確認できる。Unity 内部の I/O の並列性はこの観測から判定できない。同じ identity の区間が重なれば重複である。`nativeStart` だけの行が在れば、その終わりが分からない範囲は判定から外す。幅の効果は、同じ飛行の対応する標本で `ContentSceneLoad.elapsedMs`（gate の待ちから呼び出しの終わりまで）と `SceneLoadPeriod.elapsedMs`（PreLoad から終わりまで）を比べる。終わり方と件数を添え、`queueMicroseconds` と `nativeMicroseconds` はその差の内訳として読む。
6. `ContentSceneLoad` を個体に結ぶ時は、同じ identity の `SceneLoadPeriod` の区間に含まれる物を取る（同じ identity の寿命は重ならない）。
7. `queue` が他の行の区間で説明できない時、持ち主は行を出さない 2 つ（Editor の預かり Scene と close）か、gate を返してから取得を観測するまでの遅れ（高々 1 frame）である。
8. frame の超過は、飛行の時間あたりの数で比べる。連続する窓の `observationMicroseconds` の差を使い、前の窓の終わりから今回の窓の終わりまでを、同じ run のロード・gate の区間と照合する。欠けた窓、前の端点が無い窓、時刻を持たない旧い行は、時間あたりの数や区間照合から外し、欠測を記す。UTC・frame 番号・到着順で時刻を補わない。今と候補の Summary run では、事前に定めた閾値以上の `maxIntervalMicroseconds` を持つ窓の数を、有効な窓が覆う飛行時間あたりで比べる。窓の百分位は使わず、最大値・端点・slot の欠測を含む窓は除き、集計できた時間を添える。frame の行が 0 件なら、超過数も最大値も不明とする。
9. 垂直同期の在る表示では、1 frame は 16.7 ms の前後に揺れるので、`framesAtLeast33334` を読む。寿命判断の 0.5 ms と 8.3 ms の線の判定には、[PR #342](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/342) の測り方と、評価を直した後に同じ測り方で取った [PR #348](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/348) の値を使う。
10. `ContentSceneLoad` が 0 行の run は、Addressables 経路か喪失である。「順番待ちが無い」と読まない。
11. S-9-5 の Verbose の内訳は、同一 session の `StreamingStats` の `AddIssued` と `AddBound` を `spanId` / `parentSpanId` で結び、`AddBound` と `SceneLoadPeriod` を `directorObservationId` / `instanceSequence` で結ぶ。`RemoveIssued` からの再入は、同じセルの発行と終端を [Telemetry v3](../../unity/Assets/Docs/Architecture/28-telemetry-contract-v3.md) の規則で追う。政策の需要の初出が取れた時は発行までの待ちも読める。`SceneRequest` は受理から決着までの補助とし、同じ個体に合流した要求を一意に結べなければ欠測とする。内訳の時刻は単調時計を使い、Verbose の frame は費用比較から外す。

### 分割・後続・判定

- **分割しない。** 変わる理由は口ごとに違うが、wire・golden・生成物・DebugStudio の保存は 1 つで、分けると同じ file を 4 回変え、Unity の判定と全回帰も 4 回要る。急ぐのは最初の実測である。ただし §4 の「A に返す条件」の 1 に当たった時は、`SceneLoadPeriod` だけを切り離して残りを先に出す案を付けて返す。
- **後続:** S-9-5（飛行、幅の切替、Editor の経路確認と Verbose の内訳）、S-9-6（Player の基準値と幅 2 の対照）、[SCENE_SYSTEM_PROGRAM.md](SCENE_SYSTEM_PROGRAM.md) §9 の 6（候補の配線から同じ行を出す事と比較）、S-9-7（判断）。
- **判定:** AC1〜AC7 が揃い、不変条件に反証が無ければ GO。それ以外は NO-GO。GO の後に測定を足さない。値の大小は合否にしない。
- A3 後の例外承認 / 決定記録 / 未決事項: なし。

## 3. 責務マップ

path は、断りが無ければ `unity/Assets/OneStarMaker/` から。新しい `.cs` は既存の asmdef の中に置き、asmdef の参照は足さない。新しい `.cs` は先頭に `#nullable enable` を置き、`.meta` を含める。

| ファイル | 責務と変更の理由・持ち主 | 今 → 増分 |
|---|---|---|
| `Scripts/Runtime/Telemetry/LoadProbeTelemetry.cs`（新規） | 3 つの名前の行の組立と送出、session ごとの `probeSequence`、単調時計の µs への換算（`SceneTelemetry.ObservationMicroseconds` はここへ委ねる）。既存の相関 Context から session と producerSequence を取り、区間の両端で観測した UTC・nullable frame とともに record へ載せる。Level の確認と、例外を外へ出さない事もここ。static の状態は連番だけ。AssetManagement・UpdateSystem・SceneSystem から使い、どれも参照しない。両端の観測は下の 3 つの probe に引数で渡し、テストから時刻と frame を注入できる形にする（static の差し替え口を作らない） | 0 → 115 |
| `Scripts/Runtime/AssetManagement/Internal/ContentSceneLoadProbe.cs`（新規）、`AssetManagement/AssetManagement.ContentDirectory.cs` | 前者は 1 回の呼び出しの時刻と終わり方を持つ（呼び出しの寿命。Off では作らない）。後者は待ちの前・取得の後・終わりで知らせ、gate を返した後に送出する | 0 → 80、181 → +25 |
| `Scripts/Runtime/AssetManagement/Internal/IContentDirectoryBackend.cs`、`Scripts/Runtime/BuildContent/ContentDirectorySession.cs` | internal の port に、probe を受ける `LoadSceneAsync` の overload を**既定実装つき**で足す（既定は今の method を呼ぶだけ。既存の署名と test の fake は変えない。`CaptureRetention`・`BeginStop` と同じ形）。session は native を呼ぶ直前と、終わりを観測した時（失敗を含む）に probe へ書く。返す token には載せない（失敗と取消の行で消えるため）。大きい型だが、native を呼ぶ所はここだけなので分けない | 74 → +6、783 → +15 |
| `Scripts/Runtime/UpdateSystem/Hosting/ActivationGateProbe.cs`（新規）、`UpdateSystemHost.cs`、`UpdaterDriver.cs` | 最初の要求の時刻・種類・閉じた回数を持つ（host の寿命）。host は「印を消費し、開けば活性化し、知らせる」を 1 つの internal の method にし、driver と test の両方がそれを呼ぶ。`TryConsumeActivationRequest` の判定は変えない | 0 → 70、132 → +35、57 → -2 |
| `Scripts/Runtime/SceneSystem/SceneLifetime.cs` | `IsClosing` を立てる 5 か所を 1 つの private の method に寄せ、初めて true になった時だけ観測の口を 1 回呼ぶ。例外はこの method の中で握る。分類はしない（事実を渡すだけ）。印の意味と順は変えない | 480 → +18 |
| `Scripts/Runtime/SceneSystem/SceneLifecycleManager.cs` | `IScenePhaseObserver` に「最初の段に入った」の知らせを既定実装つきで足し、`None` から出た時に 1 回呼ぶ。例外は今の知らせと同じに握る。`ScenePhase` の行は増えない。遷移の通知より前なので、購読者が同期で外しても始めが先になる | 146 → +12 |
| `Scripts/Runtime/SceneSystem/Diagnostics/SceneLoadPeriodProbe.cs`（新規）、`SceneTelemetry.cs`、`SceneDirector.cs` | 前者は「始めた」「閉じた（失敗の始末か）」「終わった（Stable か）」の 3 つの入力から 1 行を決める小さな型で、Director の型を参照しない（個体の寿命。候補も同じ型を使える）。`SceneTelemetry` は中継と、失敗の始末かの読み取り（自分から親へ）だけ。今の Verbose の guard より前に置く。組立と時計は `Builders` に足す。既存の段の知らせに加え、閉じた知らせを `ScenePair` の構築で個体へ結ぶ（下の「PR #344 との関係」）。500 行を超える `SceneDirector.cs` は構築子の数行なので分けない | 0 → 80、301 → +35、531 → +8 |
| `Scripts/Debug/Profiler/FrameIntervalObservation.cs`、`Scripts/Foundation/Telemetry/FrameIntervalFields.cs` | 累積の 2 つの数と窓を閉じた時刻。既存の `Observe` に届く Stopwatch の tick と周波数を使い、絶対 tick を同じ単調時計の整数 µs に換算する。追加の時計読みと asmdef 参照は不要。時刻は summary の値だけに入れる。既存の constructor の署名を維持する | 190 → +15、51 → +9 |
| `Scripts/Foundation/Telemetry/LoadProbeFields.cs`（新規）、`TelemetryEnums.cs`、`TelemetryPayload.cs`、`JsonFileTelemetrySink.cs` | 名前と shape を末尾に足す。公開の型は payload の値の入れ物だけ。既存の値・署名・列の意味は保つ | 0 → 45、172 → +8、432 → +20、233 → +20 |
| `protocol/debugsocket/envelopes/debug_telemetry_payload_v1.yaml` と生成物 2 つ | Key 77 から optional の欄を足す: `FramesAtLeast16667`・`FramesAtLeast33334`・`ProbeSequence`・`QueueMicroseconds`・`NativeStartMicroseconds`・`NativeMicroseconds`・`GateClosedUpdates`・`ActivatedCount`・`LoadingAfterRemovalMicroseconds`。生成物は `tools/protocol-codegen` で作り、手で直さない | 89 → +9、生成物は生成器が決める |
| `protocol/debugsocket/fixtures/proto00/` の streaming_stats の 3 本と `README.md` | 今の serializer が出す末尾の nil と長さ。意図した更新の記録 | 各 1 行の置換、+3 |
| `Scripts/Foundation/DebugSocket/DebugTelemetryPayloadV1.Mapping.cs`、`tools/DebugStudio/src/` の `TelemetryStore.cs`・`TelemetryRecordExportMapper.cs`・`TelemetryExportPayload.cs`・`ElasticTelemetryIndexTemplateDefinition.cs` | 新しい欄を通す。frame 窓の時刻は `FrameInterval` shape から既存の `ObservationMicroseconds` へ写し、file sink でも既存の時刻の列を共用する。DebugStudio は既存の時刻の欄で通す | 162・347・247・131・238 に各 +10〜20 |
| `Tests/` の新規: `Scene/SceneLoadPeriodTests.cs`、`Editor/Build/ContentDirectorySessionTests.SceneLoadProbe.cs` | AC4、AC2（どちらも AC6 の Off と Summary を含む） | 0 → 300、0 → 260 |
| `Tests/` の既存: `Profiler/FrameIntervalObservationTests.cs`、`Scene/` の `SceneUpdateActivationGateTests.cs`・`SceneTelemetryAssemblyBoundaryTests.cs`・`SceneTelemetryAssemblyScanner.cs`・`SceneTelemetryOffTests.cs`・`SceneDirectorTelemetryTests.cs`、`Foundation/` の 3 本 | AC1・AC3・AC5・AC6。走査の対象に新しい 4 つの型（`LoadProbeTelemetry` と 3 つの probe）を足し、手書きの primitive の表と位置の表を更新する。`SceneUpdateActivationGateTests` の driver の写しは host の method の呼び出しに替える。`SceneDirectorTelemetryTests` の `StableMarkerBindsExactInstanceBeforeReady` は `directorObservationId` を持つ行を 1 件と数えるので、`ScenePhase` に絞って今の言明を保ち、`SceneLoadPeriod` が 1 件である事を足す。行の総数を数える他の言明も、新しい名前を含む数か除いた数かを明示して直す（緩めない） | 各 +10〜80 |
| `tools/DebugStudio/tests/` の Contracts・App・Cli・Export | AC5 の .NET 側 | 新規 1 本 +90、既存 +10〜50 |
| `tools/Harness/s94a-streaming-stats.ps1`、`tools/Harness/scene-load-probes.ps1`（新規） | 共通の driver に `-LoadProbes` を足す（既存の 2 つの mode とは排他）。Level を Summary にし（今は設定と実効値の確認の 2 か所が Verbose を求める）、profiler を有効にし、InGame の到達の後に CLI の出力を保存する。listener・rolling・CLI・Scenario の関数は共有する。764 行だが、process の扱いを二重に持たないため分けない | 764 → +45、0 → 13 |
| Telemetry v3・CLI README | §2 の定義と読み方 | 各 +20〜40 |

**PR #344 との関係**（[Scene の寿命の観測を、今の Director と候補の配線の両方から出す](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/344)。`055dd383` で `develop` にマージ済み）。

- 持ち物は重ならない。#344 は既存の `ScenePhase` と、要求の決着までの時間の行。本書は 4 つの口。
- #344 が段の観測を `ScenePair` の構築で結んでいる。本スライスはそこで閉じた知らせも結ぶ。
- 候補の配線は、状態の遷移に `SceneLifecycleManager.TransitionTo`、閉じる時に `SceneInstance.MarkClosing` を通る。外部レビューの静読では、`SceneKernel.CloseBatch` が祖先の失敗の効果を子孫より先に出し、`KernelWiringProjection.ApplyClosed` が理由を決めてから閉じる。候補からの出力と分類は [SCENE_SYSTEM_PROGRAM.md](SCENE_SYSTEM_PROGRAM.md) §9 の 6 で確かめる。

## 4. 実装計画

1. YAML・生成物・公開の値の型・変換・DebugStudio・golden（wire を先に閉じる。.NET だけで確かめられる）。
2. `LoadProbeTelemetry` と frame の超過数 2 欄・窓の時刻。
3. `ContentSceneLoad`、`UpdateActivationGate`、`SceneLoadPeriod` の順（互いに依らない）。
4. driver の mode と文書。

守る事:

- 送出は、gate を返した後、閉じ始めの同期の区間の外、活性化の後に置く。撤去が効いた時は時刻を取るだけで、送出しない。
- 閉じた事を知らせる口は、時刻と事実を写すだけにする。分類は区間の終わりで決める。
- 始めの時刻が無い区間（Off の間に始まった物）は行を出さない。
- `SceneState` を足さない。公開の API は payload の値の型だけにする。

A に返す条件:

1. `SceneLoadPeriod` のために、撤去・終わりの順や `IsClosing` の立つ時機を変える必要が出た。
2. `IContentDirectoryBackend` の既存の署名か公開の API の署名、または asmdef の参照を変える必要が出た（既定実装つきの internal の overload を足す事は含まない）。
3. AC の区間が、挙動を変えずには測れない。

## 5. テストとレビュー計画

- 起点の `-Filter`: `SceneLoadPeriodTests|SceneUpdateActivationGateTests|ContentDirectorySessionTests|FrameIntervalObservationTests|SceneTelemetry|SceneDirectorTelemetryTests|SceneLifecycleManagerTests`。
- 時刻は注入し、待ちは手で完了させる UniTask にする。gate の返却から次の取得の観測までは frame が進むので、その間は注入した時計を止める。`Task.Delay` と `Thread.Sleep` は使わない。
- 判定必須テスト（`pwsh tools/run-tests.ps1 -WithGraphics -Filter <下の完全名を末尾まで一致させて | で結んだ物>`）:

| 条件 | 完全名 |
|---|---|
| AC1 | `OneStarMaker.Tests.Profiler.FrameIntervalObservationTests.WindowCountsBudgetOverruns`、同 `WindowCountsSlotsAndEdges`、同 `WindowTimestampUsesClosingObservation` |
| AC2 | `OneStarMaker.Tests.Editor.Build.ContentDirectorySessionTests.SceneLoadProbeSeparatesQueueAppendAndNative`、同 `SceneLoadProbeReportsEachEndOnce`（6 つの終わりと欄の在る無し）、同 `SceneLoadProbeFailureDoesNotHoldTheGate` |
| AC3 | `OneStarMaker.Tests.SceneSystem.SceneUpdateActivationGateTests.GateProbeMeasuresFromFirstRequest`、同 `GateProbeReportsAddedWithoutElements`、同 `GateProbeIgnoresBindAndSurvivesActivationFailure` |
| AC4 | `OneStarMaker.Tests.SceneSystem.SceneLoadPeriodTests.ClassifiesEveryClosingRoute`、同 `RemovalTimeStartsAtFirstClosing`、同 `AncestorFailureIsFailedForEveryDescendant` |
| AC5 | `OneStarMaker.Tests.Foundation.TelemetryEnvelopeRoundtripTests.LoadProbeOptionalFieldsRoundtrip`、`OneStarMaker.Tests.Foundation.AppLoggerFactoryJsonTests.LoadProbeFixedColumnsPreserveNullAndZero`、`OneStarMaker.Tests.Foundation.ProtocolGoldenCrossContractTests` の `DebugTelemetryPayloadV1_Serialize_MatchesGoldenBytes`・`DebugTelemetryEnvelopeV1_Serialize_MatchesGoldenBytes`・`DebugTelemetryEnvelopeV1_Deserialize_GoldenBytes_PreservesNestedPayload`・`DebugSocketEnvelopeV1_FramedTelemetry_MatchesGoldenBytes` |
| AC5（.NET） | DebugStudio の Contracts・App・Cli・Export の test の全部 |
| AC6 | `OneStarMaker.Tests.SceneSystem.SceneTelemetryOffTests.OffSkipsObservationAcrossOutcomes`、`OneStarMaker.Tests.SceneSystem.SceneTelemetryAssemblyBoundaryTests.AssemblyIsInsideGuardedBuilders`、`OneStarMaker.Tests.SceneSystem.SceneDirectorTelemetryTests.StableMarkerBindsExactInstanceBeforeReady`、`SceneLoadPeriodTests.OffIsSilentAndSummaryNeedsNoVerbose`、`SceneUpdateActivationGateTests.GateProbeOffIsSilentAndSummaryNeedsNoVerbose`、`ContentDirectorySessionTests.SceneLoadProbeOffIsSilentAndSummaryNeedsNoVerbose`（後の 3 つの namespace は AC4・AC3・AC2 と同じ） |
| AC7 | 下の実経路の 1 回 |

- 誤った実装の patch（1 つずつ、名指しの test だけを流す）:

| 言明 | 条件 / 赤になる test |
|---|---|
| 33334 以上の frame を `framesAtLeast16667` に入れない | AC1 / `WindowCountsBudgetOverruns` |
| frame 窓を閉じる時に、閉じた観測の tick の代わりに直前の観測の tick を使う | AC1 / `WindowTimestampUsesClosingObservation` |
| `queueMicroseconds` の終わりを、gate の取得ではなく native を呼ぶ直前にする | AC2 / `SceneLoadProbeSeparatesQueueAppendAndNative` |
| 要求のたびに gate の待ちの始めを上書きする | AC3 / `GateProbeMeasuresFromFirstRequest` |
| 新しい span を現在の session・producerSequence なしで送出し、開始 frame の欠測が送出時の frame で埋まる | AC3 / `GateProbeMeasuresFromFirstRequest`（送出時の frame は既知の条件） |
| 祖先の撤去で閉じた時（d2 の経路）に、閉じた事を観測へ知らせない | AC4 / `ClassifiesEveryClosingRoute`（stage と `loadingAfterRemoval` の値の両方を見る） |
| Unity の wire の変換（payload → DTO）で、実測の 0 を null にする | AC5 / `LoadProbeOptionalFieldsRoundtrip`（DTO だけの往復ではなく、payload からの変換を通す） |

- 全回帰ゲートの適用除外: なし。最後の head で、空の filter の `pwsh tools/run-tests.ps1 -WithGraphics` を 1 回。
- T0: `pwsh tools/docs-audit.ps1`、`pwsh tools/contract-audit.ps1 -BaseRef origin/develop`、`pwsh tools/protocol-codegen/generate.ps1 --check`、DebugStudio の test、`tools/Harness/tests/S94aListeners.Tests.ps1`、`tools/Harness/tests/S94cFrameTelemetry.Tests.ps1`。

### 実経路の検証（AC7）

- 担当: 動作確認は B と別の実行担当、判定 C の run は判定の実行担当。どちらも Windows の PC。Editor は ProjectVersion の版、他の Unity は動いていない事。
- 初期状態: installed の `StandaloneWindows64-Player` の Built の revision が在る（S-9-4a・4c・4d と同じ fixture）。無ければ不成立とし、別の成果物で置き換えない。
- 操作: `pwsh tools/Harness/scene-load-probes.ps1 -Commit <対象の SHA> -RunId <固有の ID>`。driver が Level を Summary にし、telemetry の送信と `telemetry:profiler:enabled` を有効にして Editor を起動する。実効値を記録し、Title → InGame へ進めて `InGameSession` と `Spring_Cell_0_3` の Stable を待つ。その後、gate が開いて次の frame の窓が閉じるまで待ち、CLI で 4 つの名前を読む。
- 観測と合否: AC7。rolling file、CLI の stdout・stderr・終了コード、Level・profiler の実効値と session の記録、driver の記録を同じ evidence bundle に置く。動作確認は生の出力だけを残し、合否を書かない。
- 未知の経路: Summary での driver の待ち合わせは未確認（既存の mode は Verbose を要求する）。`osm.scenes` は Level に依らないので、待ちはそれを使う。初回の確認は動作確認の担当。driver の不成立は、実装の欠陥と分けて直す。
- 高コスト証拠 / 人間が判断する見た目 / 判定 C の照合 script: なし。
- A0/A1 の担当: Claude（Anthropic）。判定 C と証拠の監査は、設計・実装・A2 に関わっていない別の文脈で行う。

### Phase B 実装結果

- AC1〜AC6 の実装と frozen test の追加を行った。AC2 は既存 Editor test asmdef の参照境界を維持し、`ContentDirectorySessionTests.SceneLoadProbe.cs` を既存の `OneStarMaker.Tests.Editor.Build` namespace に置いた。実際の `AssetManagement.LoadContentSceneAsync` と同一中核を通る internal clock 注入 overload、`ContentDirectorySession` の append wait、`IContentNativeDirectory` seam を使い、named tests は NUnit 互換の `Task` 形式にした。
- AC4 の frozen `SceneLoadPeriodTests.ClassifiesEveryClosingRoute` は Director の実経路を await し a〜g を実行する。d2 は OnDemand 子の native load gate 中に祖先を撤去してから gate を解放し、`RemovedStable` と `loadingAfterRemovalMicroseconds` を確認する。d1/d3/c/e/g も named test 内で実際の Director route と injected clock を使う。`SceneTelemetry.Builders.LoadProbeCapture` は instance delegate で、static clock swap や公開 API の変更を行わない。
- AC5 追加テストは `TelemetryEnvelopeRoundtripTests.LoadProbeOptionalFieldsRoundtrip` と `AppLoggerFactoryJsonTests.LoadProbeFixedColumnsPreserveNullAndZero`。Unity payload → DTO 変換で null と 0 を区別する。
- driver の `scene-load-probes.ps1` は `-Commit` と `-RunId` だけを必須とする。mode 内で ProjectVersion を読み、明示 `-UnityExe` / `-UnityRoot`、既定 `D:\UnityEditor`、同版 Unity Hub の順で選び、`unity-resolution.json` に要求版・exe path・fileVersion を記録する。現 PC の実 exe は `C:\Program Files\Unity\Hub\Editor\6000.6.9f1\Editor\Unity.exe`、fileVersion `6000.6.9.9192743`。
- 凍結コマンドの DryRun は path 解決を通過した。既定の Scenario checkout `osm-v/scene-load-probes-E` が未準備のため、その既存 harness guard で停止した。built-play の実測は行っていない。
- 検査: protocol codegen `--check` は 56 generated files 一致。contract-audit は base `origin/develop` で errors 0 / warnings 0、checks 1–7・9 pass（check 8 は `-HarnessTask` 無指定のため not-applicable）。docs-audit は errors 0 / warnings 6（他 HANDOFF の既存 warning）。Harness S94a / S94c tests、PowerShell parser check と `git diff --check` pass。DebugStudio .NET 8 restore と tests pass（569 passed、0 failed、2 analyzer warnings と既存 nullable warning）。Unity Editor 6000.6.9f1 の compile-only 確認は pass、最新の compile log に現行差分の compiler diagnostic はない。最終 commit 後の監査は別途行う。
- Unity batch tests、Build、AC7 実測、判定照合 script は未実施で後続担当。Artifact Storage は store-not-migrated、証拠 bundle は未保存。実測時に raw stdout/stderr/exit code、rolling file、effective settings と driver logs を一緒に保全し、取得案内状態を記録する。
- Editor は B が起動した PID 13956 を標準の安全終了手順で閉じた。PID 9244 も同じ手順で閉じた。別 PID には操作していない。

### 5.1 A2 の独立レビューと A3 の採否

入力は base `a86baf9939a25b1cd687520935520d5cb72b3f24` の detached の checkout と、初稿の写し（sha256 `e0b9d737609e9b9490a63869e7c479b0200d5b15f00152ca5c7d69d70da15c90`）。レビュー担当 4 名は起草と別の文脈で、互いの所見を見ていない。全員が Claude（Anthropic）で、起草と同じ系列なので、同じ見落としを共有する危険が残る。どれも静的な読みで、build と Unity は動かしていない。C' の担当は、この 4 名の外から選ぶ。

- **目的レビュー**（入力は §1 の目的と利用者の原文だけ。sha256 `eeb3dbd8f2d5a24dca7ae523f1e682cfeec6d4001dabb451ba9a40ded3e1a99b`）。担当の申告: AGENTS.md が起動の時に自動で文脈に入っていた。回答の根拠には使っていない。
- **アーキテクチャゲート**: 骨格（共有の組立、共通の shape、非分割、依存の向き）は妥当。阻害 4。
- **代替の構成**（A0 だけを読む）: 初稿を見ずに、ほぼ同じ 4 つの行に着いた。違いは下の表。
- **契約と実現性**: 阻害 4。初めの 3 つはアーキテクチャゲートと同じ所に独立に着いた（段の始め、gate の起点、native の時刻）。

目的と利用者の文は変えていないので、目的レビューはやり直さない。

| 所見 | 採否と理由 |
|---|---|
| 目的: 「使える」の終点が未定義 | 採用。§2 に Scene の側と Update の側の 2 点を決めた。目的の文は変えない |
| 目的: 出す側も測る | 不採用（本スライス）。出す側の影響は frame の数と gate の待ちに出る。撤去の所要の内訳は program の口に無く、既存の `SceneUnload` と `ScenePhase` が Verbose で持つ |
| 目的: 測定条件（build・機種・幅）を記録に残す | 送る。幅と飛行の条件は S-9-5、Player の条件は S-9-6 の A1 の入力にした |
| 目的: 繰り返しとばらつき、測る口の影響の量 | 送る（S-9-5・S-9-6）。本スライスは値の取り方までで、行の数の上限だけを示す |
| native の時刻が失敗と取消の行で消える（2 名） | 採用。既定実装つきの internal の overload で probe を渡す。欄の在る無しを §2 と AC2 に書いた |
| gate の起点に、初めから立つ印と Director の接続が無い。例外で前の待ちが残る（2 名） | 採用。接続の前と接続の印は対象外、状態は活性化の前に取り外す。`DirectorBound` は足さない（起動の時間を gate の待ちと読ませるだけになる） |
| PreLoad の段の始めを受け取れない（2 名） | 採用。`SceneLifecycleManager` に始めの知らせを足す。終わりからの逆算は、Off の間に始まった区間を見分けられないので退けた |
| 祖先の失敗の stage が、閉じた手順で変わる（2 名） | 採用。祖先の失敗は全部 `Failed` に揃え、AC4 の (g) を足した。`Removed*` に揃えると、失敗が「外された無駄」に混ざる |
| AC4 (d) は締切の後では偽 | 採用。d1〜d3 に分けた。(b)(e) の前提も書いた |
| 連番が Play をまたぐ | 採用。session ごとに 1 から |
| 新しい folder が要らない。時計の換算の重複と static の差し替え | 採用。`Runtime/Telemetry` に置き、時計は引数で渡す |
| 分類を独立した型にする | 採用。候補の配線で使い回す単位になる |
| Summary が既存の決定の例外である事を書く | 採用。§2 に書いた。owner は凍結の時にこれを含めて判断する |
| 既存の test の漏れ、AC6 の走査の対象、Summary の自動 test、driver の写し、patch 4・5 の組み方 | 採用（§3・§5） |
| 予約の個体は `IsClosing` を通らない（2 名） | 採用（現況と読み方）。別の stage は足さない。飛行のセルでは出ない |
| gate が閉じたままの時に `Blocked` の行を出す | 不採用。飛行の終わりに静かな時間を置けば、最も長い待ちも 1 行に出る。途中の行を足すと、1 つの待ちが 2 行になる。終わりの条件を S-9-5 の入力にした |
| 層の追加の待ちを別の欄にする | 不採用。残りとして読める。4 つの口に無い |
| 窓に間隔の合計の欄を足す | 不採用。時間あたりの超過は、行の時刻の差で読める。読み方 8 に書いた |
| `kind` を `event` にする | 不採用。時間を持つ区間で、`span` が v3 の意味に合う |
| 外された個体の口を別のスライスにする | 不採用。wire と Unity の判定と全回帰が 2 回になり、最初の実測が遅れる。実装の順は最後に置き、閉じ始めの順に触る必要が出たら切り離す（§4 の A に返す条件の 1） |
| 預かり Scene と close が gate を持つ、上限なしの frame で割合が薄まる、最初の行の喪失 | 採用（読み方 2・7・8） |
| A3 の初回統合後、PR #344 の指摘: 観測を生成の手順で結ぶと、候補から `SceneLoadPeriod` が出ない | 採用。source で確かめ、#344 が `ScenePair` の構築に移した結び目を使う（§3） |

**外部の計画レビュー 1 巡目**（対象 `3787dbee`、[PR #345 の所見](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/345#issuecomment-8079107352)）。反映担当は Codex（OpenAI）。再読は変更箇所と既存契約の自己点検。

| 所見 | 採否と理由 |
|---|---|
| 幅 1・2 の比較を Player にも置く | 採用。S-9-5 は測り方の確認、S-9-6 は対になった Player の値で owner 判断を支える。Editor のコード最適化を記録する |
| frame の時刻と最大値 | 採用。既存の単調時計と wire の Key を使い、窓を閉じた時刻を保存する。既存の窓ごとの最大値の分布も読む。寿命判断の費用の線は #342・#348 の値で扱う |
| PreLoad より前の待ち | 採用。起点を明記し、S-9-5 の Verbose 1 本で既存の要求・発行・個体の行を結ぶ。frame の費用は Summary から読む |
| develop の取り込みと #344 | 採用。§0 の base へ更新し、program の最新の引継ぎ票を基にリンクを足した。#344 のマージ済みの結び目を使う |

**外部の計画レビュー 2 巡目**（対象 `f8a0624c`、[PR #345 の所見](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/345#pullrequestreview-6512945118)）。1 巡目の解消と責務配置が確認され、凍結を止める指摘は 0 件。推奨 5 件を採用した。

| 所見 | 採否と理由 |
|---|---|
| native 区間の重なりと I/O の並列性 | 採用。切替は Unity に渡した区間の重なりで確かめ、効果は 2 種の `elapsedMs` で比べる。Unity 内部の待ちは内訳から分離できない |
| 窓ごとの最大値の百分位が frame rate に依存 | 採用。事前に決めた値以上の窓を、観測できた飛行時間あたりで比べる |
| span の開始 frame が送出時の frame で補完されうる | 採用。#344 の相関の扱いを再利用し、AC3 と誤実装 patch に言明を追加した |
| frame 窓には Profiler の設定が必要 | 採用。UC、欠測の読み方、S-9-5・S-9-6 の run の記録に反映した |
| run 順と cache の偏り | 採用。S-9-6 は記録を取りながら暖機後の幅 1→2 と 2→1 の組を同数で比べる。初回の暖機は別扱いにする |

保留: なし。目的・利用者は原文のまま。既存の窓・時計・wire Key・共有の結び目に加え、両端の時刻と frame の相関も #344 の既存経路で成立することを確認した。責務・依存・wire の追加変更が無いため、外部レビューの指摘を反映した差分を自己点検し、A2 は追加していない。幅の切替と Verbose の経路の実現性レビューは S-9-5・S-9-6 の A2 が持つ。

## 6. 動作確認

- 2026-12-26、Phase B の実装に関与していない進行役が、固定実装 head `a3f5587a09c2d3ee565e8e4a9a525386f799ef4b` で実施した。
- `pwsh tools/Harness/scene-load-probes.ps1 -Commit a3f5587a09c2d3ee565e8e4a9a525386f799ef4b -RunId pr345-operation-r1`。Unity 6000.6.9f1。開始時の Unity プロセスは 0 件。
- Editor は ready。 `editor_play` は `Entered play mode` を返したが、PID を照合した `EditorApplication.isPlaying` の読み取りは期限まで `waiting`。driver は「状態が期限までに条件を満たしませんでした」で exit 1。Editor と DebugStudio は終了を確認し、共に exit 0、強制停止なし。
- 期待との差は Play 開始を観測できなかったこと。Title → InGame の到達、Level と profiler の実効値、CLI の 4 種の行は未確認。capture-offsets の telemetry と hostLogs はともに空だった。
- 差し戻しの切り分けでは、Built 入口が `spring-planner-whitebox` / `StandaloneWindows64-Player` を要求し、`NoVerifiedCandidate` → 取得 `NotFound` → `NoCompatibleCandidate` で停止したことを確認した。元の 6 ファイルの SHA-256 は受け手で一致した。同一 PC の既定 cache から参照できたのは `spring-full` で、凍結 §5 が指定する S-9-4a・4c・4d の fixture は標準経路で取得できなかった。再開には、その既存 revision を標準経路で利用できる環境が必要である。
- 初回の原記録 `pr345-operation-r1` は同一 PC に保全した。当時は `store-not-migrated` のため未保存。発見 C 前の差し戻し 1 件。判定用の実測、Unity バッチテスト、全回帰ゲートは未実施。
- 引継ぎ時に非仮想化の Windows プロセスから既定キャッシュを読み、指定の目的・対象・receipt・manifest を持つ既存 Built revision 2 件を確認した。正規の Built 入口での検証と選択は再開した動作確認で記録する。
- `develop` の #359 を取り込んだ。Scene のロードでは gate 取得直後の観測と寿命世代の確認を維持し、native の完了後に失効した token を返す。取り消された native ロードの後処理は #359 の Play 停止境界を通す。凍結済み受け入れ条件は維持する。
- driver は標準の Built 選択結果を Play 時の記録と照合し、実効 Profiler 設定を保存する。対象 Cell の Stable、後続の活性化 gate、さらに後のフレーム窓の保存を待つ。Harness の既存 2 suite と、gate より前の窓を受け付けないオフライン照合が通過した。
- 発見 C の指摘を受け、ロード終端の観測と gate 解放の順、活性化例外での件数欠測、最初の閉鎖理由と片付け開始時点、Director 終了時の無出力を修正した。凍結済みのテスト名を維持し、実際のロード、活性化、祖先の失敗を通す検証へ補強した。DebugStudio の 4 project に計測値と欠測の検査を追加し、全 573 テストが通過した。
- 独立レビューの指摘に対応した。相関済みレコードは送出時にフレームを再取得せず、ロードの終点時刻を semaphore 内で固定してからフレームを観測する。連番予約の同期区間を抜けてから sink に送る。先行した動作確認と判定 C の実行 head はそれぞれの原記録に残す。

- 再開した動作確認 pr345-operation-r2 は実装 e31e3b13a9ed1e79216aef9b98f7dbaebd323c21 で自然終了した。標準の Built 選択が既存 spring-planner-whitebox / StandaloneWindows64-Player の Whole revision 20261130T223045764Z-fc79f0bd6a964398b7a6350da3dacdea を採用した。Title、InGameSession、Spring_Cell_0_3 が Stable。Unity 6000.6.9f1、Direct3D11、Summary、profiler 有効。CLI exit 0、stderr 空。ContentSceneLoad 12、SceneLoadPeriod 17、UpdateActivationGate 2、FrameIntervalSummary 3。Editor と DebugStudio は自然終了、checkout は復元済み。取得案内は task scene-load-probes の operation-r2-e31e3b13.json。判定 C は修正後の head で正式に実測する。

## 7. Phase C

- 発見 C の阻害指摘は修正差分 6ddc7a11 で解消を確認した。最初の要請と閉鎖理由、欠測の保存、ロード境界、同期区間の callback、凍結テストを再確認した。
- 判定 C の初回は 6ddc7a11 で描画あり 24 leaf、17 Passed、7 Failed、0 Inconclusive。Unity は終了コード 2 で自然終了。NUnit の配列件数制約、旧 ScenePhase 行の絞り込み、IL 走査の既存 primitive 許可表をテストだけで修正した。修正後に 24 leaf を同じ filter で取り直し、検知 patch 7 件と正式 Built Play を実行する。
- 判定 C: 933d85a7a14293312e98565da76ae5b646c5cd02 で AC1〜AC7 GO。描画あり EditMode 限定 24/24 Passed、失敗・欠測・skip 0、自然終了。P1〜P7 は各 run の指定 leaf 1 件だけが意図した assertion で Failed、Unity は終了コード 2 で自然終了。DebugStudio 573 Passed。
- 正式 Built Play pr345-ac7-933d-r1 では、既存 spring-planner-whitebox の Whole revision を使用。Direct3D11 / Summary / profiler 有効。CLI の 35 行を rolling file と照合し、異なる native interval 12 件の交差は 0、保存した probeSequence は 2〜33 で連続。対象 Cell の Stable 77,156,292 µs → activation gate 77,486,501 µs → frame 窓 79,104,479 µs。Editor / DebugStudio / CLI は exit 0、強制終了なし。
- 証拠案内は task scene-load-probes の judgment-raw-933d85a7.json と dotnet-933d85a7.json。固定 evidence tag は evidence/scene-load-probes/1。外部実装レビューは依頼文からの所見未着を確認し、owner の待機指定は無い。
- 全回帰ゲート: 描画あり空 filter の EditMode を同 head で実行中。

## 8. Phase C'

- 独立実装レビュー: 完了。別の Codex セッションで同一 PC の blind 入力を取得して初見レビューと再レビューを行った。最終 6ddc7a11 で阻害指摘の閉鎖を確認した。同じモデル系列のため共通の見落としはありうる。
- 証拠の監査: 完了・PASS。別 Codex セッションがローカル固定した 111 file bundle と .NET 生ログを独立期待 hash で取得し、凍結版・全 leaf・反例の適用前後・個体と時刻・自然終了を原記録と照合した。監査は全回帰を入力に含めない。同じモデル系列。
