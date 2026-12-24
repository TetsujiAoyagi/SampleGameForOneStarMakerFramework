# Scene の寿命の観測を、今の Director と候補の配線の両方から出す

## 0. メタデータ

- type: `slice`
- status: `A`
- branch: `claude/scene-observation-shared-points`
- implementation base commit: `65c834b3f8b7f94c316153bd02a3961d61c2bee2`（`develop`、PR #305 のマージ）
- implementation head commit: 未固定
- A3 凍結記録: `未凍結`
- risk: `normal`（公開面に足すのは、観測の名前の enum の値 1 つと、payload の組立の method 1 つ。wire の欄・golden・asmdef・公開 API の署名は変えない。今の Director が出す行は変えない）
- owner: root（依頼者）
- created: 2026-12-24
- expires: 2027-01-31 または本スライスの完了時
- harvest to: [Telemetry v3](../../unity/Assets/Docs/Architecture/28-telemetry-contract-v3.md)、[12 章](../../unity/Assets/Docs/Architecture/12-telemetry.md)（Verbose の名前の一覧）、[DebugStudio CLI](../../tools/DebugStudio/src/DebugStudio.Cli/README.md)、[SCENE_SYSTEM_PROGRAM.md](SCENE_SYSTEM_PROGRAM.md) §9 の「次の作業」の 6
- Phase A snapshot / Phase B result / evidence bundle / C' blind bundle: 未生成
- 引継ぎ票:
  - 次の Phase・役割: Phase A の残り（外部の計画レビュー、owner の凍結判断）。凍結の後は Phase B の実装担当。
  - 次の作業: owner が本書を凍結するかを決める。凍結の後は §4 の順に実装する。
  - 引き継ぐ commit: 本書を含む commit（SHA は tree の外で渡す）。
  - 必要な権限: Phase B は Unity の EditMode の run まで（Editor の在る PC）。判定 C の実経路は Windows の PC と installed Built の revision。
  - 停止規則: 未凍結のまま Phase B へ進まない。§4 の「A に返す条件」に当たれば止める。実験の branch（`claude/scene-kernel-unverified-tests-probe`）へは commit しない。
  - 引き渡さないもの: なし。

## 1. 目的と対象外

- 目的: Scene の寿命の観測（段ごとの時間、Stable に着いた時刻、要求が決着するまでの時間）が、寿命を進める仕組みに依らず、同じ行として保存した記録に出るようにする。今の `SceneDirector` の手順でも、候補の中核の配線でも、である。これで、今と候補の到着の時間の比較（program §9 の「次の作業」の 6）を、S-9-4 で作った読み口のまま行える。
- 利用者: Scene の寿命管理の置き換えを判定する owner と、その材料を保存した記録から作る担当（人と AI）。
- 対象外:
  - 既存の `SceneLoad`・`SceneUnload` の行を候補から出す事。持ち主は本配線（K2c。program §9「K2b から K2c への入力」が、段の開始と終わりの効果から書くと決めている）。
  - 実験の配線の変更。本スライスは、実験の branch に 1 行も足さない前提で設計する。
  - 待ちを除いた判断の時間（次の作業 4 の「今の 2 倍以内」）。§2 の D3。
  - 次の作業 3 の 4 つの口（content のロードの内訳、活性化の gate、外された個体、frame の 2 欄）と、frame の行の時計。持ち主は、その口のスライス（計画は branch `claude/scene-load-probes`。未凍結）。
  - Director の閉鎖で途切れた段の行（今も出ない。変えない）。

### 目的の語の範囲

- 「同じ行」: 名前・欄・stage の値に加えて、区間の始まりと終わりの定義が同じである事。同じ code の同じ所から出す事で保つ（今と候補に、別々の出し方を持たせない）。
- 「仕組みに依らず」: 結果として両方から出る事を求める。共通の層を新しく作る事は求めない。出す所を、今も候補も必ず通る既存の物へ寄せる。
- 「到着の時間」: 要求の受理から、その要求の結果が待ち手へ公開されるまで（§2 の `SceneRequest` の行）。Stable の時刻は、別の行（`ScenePhase`）で読む。
- 「読み口のまま」: DebugStudio の保存と CLI の code を変えず、既存の `--name`・`--target`・`--session` で読める事。
- どちらの仕組みが出した行かは、行に載せない。切替は Director の構築の時に 1 回で、1 つの session に両方は混ざらない。run の記録に残す（次の作業 6 の Phase A への入力）。

### 現況（base `65c834b3` と、実験の branch の `76bc1805` の code で確かめた事）

**「6 が測れない」の中身。** 次の作業 6 は、同じ場面を今の Director と候補で流し、子の要求（`AddChild` と、名前だけの `Add`）から Ready までの時間と、Stable の時刻を比べる。候補の配線は、この比較に要る行を出さない。配線の code（`KernelWiring/` の 6 file と `SceneDirector.KernelWiring.cs`）に、telemetry と段の観測を呼ぶ行は 0 件である。

原因は、行を出す所が、今の Director の**手順**の中に在る事である。配線は、受理（`Admit`）・取り下げ（`Withdraw`）・撤去（`RemoveInstance`）の中で中核へ分かれ、その先の手順を通らない。

| 行 | 今、出している所（base。`SceneSystem/` から） | 候補の配線 |
|---|---|---|
| `ScenePhase`（Stable の時刻の行を含む） | 観測を個体へ結ぶのが、生成の手順の中（`SceneDirector.Loading.cs` 1259 行。`LoadSceneBaseCore`） | 手順を通らないので、結ばれない。**全部の個体で出ない。** 状態の遷移そのものは、今と同じ `SceneLifecycleManager.TransitionTo` を通っている（`KernelWiringProjection.cs` 309 行） |
| 最後の段（`AfterUnloading`）の `ScenePhase` | 撤去と、取消の片付けの手順が、破棄の直後に段を閉じる（`SceneDirector.Unloading.cs` 498・718 行） | 破棄だけを行い、閉じない（`KernelWiringPort.cs` 249 行） |
| 新しい入口（`Scenes.Add`・`AddChild`）の `SceneLoad` | 世代の生成の手順（`SceneDirector.Loading.cs` 606 行） | 通らない。出ない |
| 新しい入口（`Scenes.Remove`）の `SceneUnload` | 撤去の手順（`SceneDirector.Instances.cs` 973・1353・1360 行） | 通らない。出ない |
| 旧い入口（`AddScene`・`UnloadScene`）の `SceneLoad`・`SceneUnload` | 旧い入口の手順（`SceneDirector.Loading.cs` 100・128・138 行、`SceneDirector.Unloading.cs` 78・157 行） | 旧い入口の手順は、分かれ目より外側なので候補でも通る。**出る** |

距離セルと、次の作業 6 の 2 つの形（`AddChild`・名前だけの `Add`）は、新しい入口である。

**候補でも今と同じに出る行。** 上の旧い入口の行のほかに、`StreamingStats`（Controller が、公開の口の外側で出す）と `FrameIntervalSummary`（Profiler が出す）。

**今と候補の両方が、必ず通る物。**

| 物 | 今 | 候補 |
|---|---|---|
| `ScenePair` の構築（`SceneDirector.cs` 93 行） | `SceneDirector.Loading.cs` 1290 行の 1 か所 | `KernelWiringProjection.cs` 267 行の 1 か所 |
| 状態の遷移（`SceneLifecycleManager.TransitionTo`） | 各手順 | `KernelWiringProjection.cs` 309 行（候補が状態を変える唯一の所） |
| 個体の破棄（`SceneBase.Dispose`） | 撤去（`SceneDirector.Unloading.cs` 497 行）、取消の片付け（同 717 行）、閉鎖（`SceneDirector.cs` 406 行）、factory の競合で未登録のまま捨てる所（`SceneDirector.Loading.cs` 1245 行） | 片付けの段（`KernelWiringPort.cs` 249 行）、閉鎖（`SceneDirector.KernelWiring.cs` 61 行）、factory の中の閉鎖（`KernelWiringProjection.cs` 263 行） |
| 要求の構築・確定・公開（`SceneRequest` の構築子・`Fix`・`Publish`。`SceneRequest.cs` 61・165・178 行） | 構築は `SceneDirector.Instances.cs` 315・360 行の 2 か所 | 構築は `KernelWiringProjection.cs` 449 行と `SceneDirector.KernelWiring.cs` 91 行の 2 か所。確定と公開は `KernelWiringProjection.cs` 497・504 行ほか |

### UC ごとの利用者の入力

なし。新しい設定を足さない。記録するかは既存の Level、読むのは既存の CLI の `--name`・`--target`・`--session` である。

## 2. 意思決定と受け入れ境界

**問い:** 実験の配線に 1 行も足さずに、(1) 段の行と Stable の時刻、(2) 最後の段の行、(3) 要求が決着するまでの時間を、今と候補から同じ行として出せるか。今の Director が出している行を変えずに。

### 決めた事

- **D1 行を出す所を、手順から、両方が通る物へ移す。** 3 か所である。
  1. 個体の観測を結ぶ所を、`LoadSceneBaseCore` から `ScenePair` の構築へ移す。
  2. 最後の段を閉じる所を、撤去の手順の 2 か所から `SceneBase.Dispose` へ移す。
  3. 要求の行（新しい名前 `SceneRequest`）を足す。`SceneRequest` の構築で始まりを取り、`Publish` で 1 行出す。
- **D2 「両側に span を足す」形のうち、実験の配線へ書き足す形は採らない。** 捨てる code に、製品の行の始まりと終わりを手で写す事になる。写した位置の違いは、比べたい差と区別できない。本配線は段の効果から書くと決まっていて、書き足した物は残らない。
- **D3 「telemetry に依らない計時の口を両側に足す」形は採らない。** 保存・CLI・個体との結び付け（S-9-4a・4b の読み口）を使えず、Player から値を取り出す別の記録器が要る（S-9 の規則 7 に反する）。本配線にも観測は要る（S-9-4c の Off の約束）ので、口は捨てる事になり、観測の作業はそのまま残る。
  - 例外は 1 つ。**待ちを除いた判断の時間**（次の作業 4 の「今の 2 倍以内」）は、観測の行でなく計時の口で測る。観測の行は壁時計で、待ちを含むのが定義だからである。次の作業 4 のスパイクが実験の branch に持つ口を使い、本スライスは触らない。
- **D4 既存の `SceneLoad`・`SceneUnload` は動かさない。** 旧い入口の戻り方（`AlreadyActive`・`Joined`）と memory の前後を含む行で、出す所を移すと今の行が変わる。次の作業 6 の到着の時間は、`SceneRequest` の行で比べる。
- **D5 `SceneRequest` の Level は Verbose に固定する。** セルごとの要求の行を Verbose に置く既存の決定（H-3）に合わせる。要求ごとの Level を運ぶ形にすると、運び方が今と候補で分かれ、Summary の run で片側だけ行が出る危険が在る。到着の時間の場面は、frame の費用を取る run ではない。
- **D6 `SceneRequest` の行の組立は、個体が在れば、その持ち主の Director の組立（`TelemetryBuilders`）を通す。個体が無ければ、static の既定を通す。** 既存の行と同じく、test が組立を差し替えて数えられる。個体の無い要求は、どの Director の物かを行から特定できない（定義。文書に書く）。
- **D7 `SceneBase.Dispose` は、閉鎖の token を入口で読み、game の `Dispose(bool)` の後（投げても）で段を閉じる。** 入口で閉鎖済みなら閉じない。base は、破棄が戻れば無条件に閉じ、閉鎖の破棄では閉じない。入口で読めば、破棄の途中で Director が閉じた時も base と同じ 1 行になる。
- **D8 置き場は、「今の配線を変えない」という条件で決まった席である。** `ScenePair` と `SceneRequest` は、観測の持ち主として選んだのではなく、両方が通る既存の物として選んだ。本配線（K2c）が段の効果から行を書く時に、この 3 つの席を残すか、効果の側へ寄せるかを見直す。

### 行の定義

`ScenePhase` の中身は変えない（出る条件だけが、仕組みに依らなくなる）。足す行は 1 つである。

| 項目 | `SceneRequest` |
|---|---|
| 1 行の単位 | 公開された `SceneRequest` 1 つ。旧い入口の要求も、合流した要求も、拒否された要求も含む |
| 区間 | 構築（受理の時点）→ `Publish` が待ち手を起こす直前 |
| kind・Level | `span`・Verbose。始まりと終わりの両方で Level が Verbose の時だけ出す |
| stage | `Ready`、`Withdrawn`、`NotReady.<終わりの理由>`（`Removed`・`ParentRemoved`・`Withdrawn`・`Failed`・`DirectorClosed`・`ReleaseFailed`）、`Rejected.<拒否の理由>`（`ParentLeaving`・`ParentEnded`・`DirectorClosed`・`ReleaseFailed`）。表に無い値と、終わりを持たない NotReady は `NotReady.Unknown`・`Rejected.Unknown`（行を黙って落とさない）。固定の文字列を表から引く（組み立てない）。確定した結果（`Fix` した値）から決め、公開の `Status` では分けない |
| 対象 | Scene の identity |
| `instanceSequence` | 要求が結ばれた個体の連番。個体の無い要求（拒否と、定義の無い名前の要求）は欠測 |
| `directorObservationId` | 個体の持ち主の Director の値。個体の無い要求は欠測 |
| `observationMicroseconds` | 区間の終わり。既存の行と同じ単調時計の整数 µs |
| `elapsedMs` | 区間の全体。同じ時計の µs の差から作る（始まりは、終わりから引いて戻せる） |
| `isSuccess` | `Ready` の時だけ true |

- payload の shape は `Lifecycle` を使い、`ForStableBoundary` と同じ 2 欄（`directorObservationId`・`observationMicroseconds`）に載せる。wire の欄は足さない。名前は wire の上で文字列で、enum の名前から引く。kind は既定で `span` である。足すのは enum の値 1 つで、DTO と golden は変わらない。
- **2 つの欄を持つ行は、2 種類になる**（`ScenePhase` の Stable の行と、`SceneRequest` の行）。読む時は名前で絞る。
- 旧い入口が待たずに戻る形（`AlreadyActive`）は、`SceneRequest` を作らないので行が無い。今も候補も同じ分岐を通る（`SceneDirector.Loading.cs` 91〜109 行）。
- **到着の時間の読み方。** 子の要求の `SceneRequest/Ready` の `elapsedMs` が、次の作業 6 の「子の要求から Ready まで」である。Stable の時刻は、同じ `instanceSequence` と `directorObservationId` の `ScenePhase/Initializing`（`observationMicroseconds` を持つ行）から取る。Δ1 の下で Ready に着かない要求は、`NotReady.Removed` の行として数に出る（標本から黙って抜けない）。
- **同じ個体に行が複数在る時。** 合流した要求、Ready の後に来た要求（その場で決着し、`elapsedMs` はほぼ 0）、旧い入口の要求も、同じ `instanceSequence` の `Ready` の行を出す。個体を作った要求は、始まり（終わり − `elapsedMs`）が最も早い行である。
- **行の欠け。** `SceneRequest` だけの連番は足さない。比較の run では、要求を出した側が数えた件数と、行の件数を突き合わせる（次の作業 6 の Phase A への入力）。

### 進める最低条件

**不変条件**

- **I1 今の Director が出している行は変わらない。** 名前・stage・件数・順・Level ごとの出方が、base と同じである。崩しうる経路: 観測を結ぶ時点が遷移より後へずれる、最後の段を 2 回閉じる、Director の閉鎖の破棄で行が増える、行の総数を数える既存の言明。探索した境界: `ScenePair` の構築は base で 1 か所（1290 行）で、1259 行との間に遷移は無い。`CloseCurrentPhase` は 2 回目を無視する（`SceneLifecycleManager.cs` 91〜96 行）。`SceneBase.Dispose` の呼び手は base で 4 か所（§1 の表）で、「閉鎖でないのに、破棄だけして段を閉じない所」は無い。隔離した個体は破棄されず、閉鎖で破棄される。
- **I2 観測は寿命を変えない。** sink と組立の例外が、状態の遷移・要求の決着・個体の破棄・待ち手の再開を止めない。待ち手が起きる順も変わらない。崩しうる経路: `Publish` の中の組立の例外（sink の例外は `AppTelemetry` が握るので、ここまで届かない）、`Dispose` の中の段の閉じ。
- **I3 Off と Summary では、足した行のための時計と組立に触れない。**
- **I4 行を出す所は、手順の中に無い。** 個体へ観測を結ぶ呼び出しは `ScenePair` の構築の 1 か所、最後の段を閉じる呼び出しは `SceneBase.Dispose` の 1 か所だけに在り、`SceneDirector.Loading.cs`・`SceneDirector.Unloading.cs`・`SceneDirector.Instances.cs` には無い。`SceneRequest` の行は `SceneRequest` の中だけから出る。

**成立条件**

- **E1** `SceneRequest` の行が、Unity → wire → DebugStudio の保存 → CLI で、名前と対象を指定して読める。同じ個体の `StreamingStats` の `AddBound` と `ScenePhase` の Stable の行に、`instanceSequence` と `directorObservationId` で結べる。

### 受け入れ条件

| 条件 | 観測するもの |
|---|---|
| AC1（I1）既存の行 | 既存の観測の test が通る。変えてよい言明は 1 つだけ: `StableMarkerBindsExactInstanceBeforeReady` の最後の数え（`SceneDirectorTelemetryTests.cs` 543 行。`DirectorObservationId` を持つ行を 1 件と数える）を、`ScenePhase` に絞る。今の言明の意味（Stable の行は 1 件）は保つ。ほかの言明は変えない: `SceneDirectorTelemetryTests`・`SceneTelemetryOffTests`・`SceneDirectorCancellationTests`・`SceneEventIdentityTests`・`SceneStreamingBackendTests`・`StreamingObservationTests`・`StreamingIntegrationTests`。golden の bytes の test は変更なしで通る |
| AC2（I4）段の行の結び目 | 生成した個体の `ScenePhase` の行が、base と同じ件数と順で出る。`StableMarkerBindsExactInstanceBeforeReady` が通る。観測を結ぶ呼び出しが `ScenePair` の構築の 1 か所である事を、既存の位置の検査（`SceneTelemetryAssemblyBoundaryTests`）の表で固定する |
| AC3（I1・I4）最後の段 | 通常の撤去と、取消の片付けの後に、その個体の `ScenePhase/AfterUnloading` が 1 行だけ出る。`Dispose` を 2 回呼んでも増えない。取消の片付けの最後の行は、既存の `UnloadCancellation_RecordsSeparateFailedJoinAndCancelRequest` が見ている。Director の閉鎖で破棄した個体（ロードの途中、`OnAfterUnLoaded` の待ちの途中）は、base と同じく行を出さない。撤去の破棄の中（game の `Dispose(bool)`）で Director が閉じた時は、base と同じく 1 行出る。段を閉じる呼び出しが `SceneBase.Dispose` の 1 か所である事を、位置の検査で固定する |
| AC4（E1）要求の行 | 実の Director で次を通し、stage・`instanceSequence`・件数を見る。(a) Add が Ready → `Ready` 1 行。(b) 同じ個体へ合流した 2 つ目の要求 → 同じ `instanceSequence` の行がもう 1 行で、始まりは 1 つ目より遅い。Ready の後に来た要求 → その場で 1 行。(c) token の取消 → `Withdrawn`。(d) 締切の前（PreLoad の段）の Remove → `NotReady.Removed`。締切の後の Remove は、今の契約のとおり `Ready`（個体は Ready の後に外れる）。(e) 親の撤去で決着した子の要求 → `NotReady.ParentRemoved`。(f) PreLoad の失敗 → `NotReady.Failed`。(g) 閉じ始めた親の下の要求 → `Rejected.ParentLeaving`（`instanceSequence` は欠測）。(h) 閉鎖の後の要求 → `Rejected.DirectorClosed`。(i) 旧い入口の `AlreadyActive` → 行なし。(j) 表に無い理由の結果 → `NotReady.Unknown` の行（落とさない）。同じ時計の上で、要求の始まり ≤ その個体の Stable の行 ≤ 要求の終わり、が成り立つ |
| AC5（I3）Level | AC4 の経路を Off と Summary で流すと、`SceneRequest` の行が 0 件で、差し替えた組立が 1 回も呼ばれない（`SceneTelemetryOffTests` の数え方に足す）。Off か Summary で受理した要求は、決着の前に Verbose へ上げても行を出さない。構築子の時計の読みが Level の確認の内側に在る事は、位置の検査の表で固定する |
| AC6（I2）例外 | `SceneRequest` の行の組立を、投げる物に差し替えて AC4 の (a)(b)(d) を流しても、要求の結果と、待ち手が起きる順が base と同じである。段の観測が投げても撤去と破棄が終わる事は、既存の見方（`SceneLifecycleManager` が握る）のまま AC3 の経路で見る |
| AC7（E1）実経路 | installed Built の Editor Play を Verbose で 1 回（S-9-4a の実経路の run と同じ駆動）。CLI の出力に、`Spring_Cell_0_3` の `SceneRequest/Ready` が在り、同じ個体の `AddBound`・`ScenePhase` の Stable の行と 2 つの値で結べる。時刻は `AddIssued` ≤ 要求の始まり ≤ Stable ≤ 要求の終わり ≤ `AddEnded` の順である |

- AC3 の合格例: 撤去した個体に `ScenePhase/AfterUnloading` が 1 行。不合格例: 0 行、2 行、または閉鎖の破棄で `ScenePhase/Loading` が出る。
- AC4 の不合格例: 合流した要求に行が無い、`NotReady` の理由が stage に無い、Stable の行より前に `Ready` の行が終わる。

### 候補の側で確かめる事（本スライスの合否に入れない）

実験の branch は別の担当が Phase B の途中で、本スライスからは触らない。下は、その branch が `develop` を取り込んだ後に、次の作業 6 の Phase A の対照として流す物である。本スライスは、base と `76bc1805` の静読で、3 つとも配線の変更なしに成り立つと読んでいる（§1 の表）。

1. 候補で `StableMarkerBindsExactInstanceBeforeReady` の telemetry の言明が通る（今は、配線が観測を結ばないので落ちる）。
2. 候補で AC4 の (a)(b)(d)(g) の行が出る。Δ1 の下では、(d) の締切の後の形が、今の `Ready` でなく `NotReady.Removed` になる。これは契約の差で、行の誤りではない。
3. 候補で、撤去した個体に `ScenePhase/AfterUnloading` が 1 行出る。

### 分割・後続・判定

- **分割しない。** 3 つの移動は同じ理由（出す所が手順の中に在る）で、同じ検査（位置の表）と同じ読み口を変える。分けると、位置の表と Unity の判定が 3 回要る。
- **次の作業 3 の口のスライスとの関係。** その計画は、個体の観測を `SceneDirector.Loading.cs` の 1 行で結ぶ（同計画 §3）。その行は候補が通らない手順の中なので、`SceneLoadPeriod` も候補から出ない。本スライスの結び目（`ScenePair` の構築）に載せれば出る。本スライスを先にするのがよい（小さく、wire を変えない）。逆の順でも成り立ち、その時は口の 1 行ごと移す。着手の時期は owner が決める（program §12 の O-3）。
- **後続:** 次の作業 6 の Phase A（上の 3 つの対照、形ごとの場面、run の記録に仕組みを残す事、要求の件数の突き合わせ）。K2c（新しい入口の `SceneLoad`・`SceneUnload` を段の効果から書く事と、D8 の席の見直し。`FrameIntervalCapture` は `SceneLoad/Completed` を合図にするので、新しい入口で出した Scene を対象にする時は、それまで候補では始まらない）。
- **判定:** AC1〜AC7 が揃い、不変条件に反証が無ければ GO。それ以外は NO-GO。GO の後に行を足さない。
- A3 後の例外承認 / 決定記録 / 未決事項: なし。

## 3. 責務マップ

path は、断りが無ければ `unity/Assets/OneStarMaker/` から。asmdef の参照は足さない。新しい `.cs` は先頭に `#nullable enable` を置き、`.meta` を含める。

| ファイル | 責務と変更の理由・持ち主 | 今 → 増分 |
|---|---|---|
| `Scripts/Runtime/SceneSystem/SceneDirector.cs` | `ScenePair` の構築（93 行）が、個体の観測を `SceneBase.Lifecycle` へ結ぶ。持ち主の Director の組立と観測の ID は、個体の `Owner` から取る（`Owner` は `object` 型なので型を確かめて読む。先例は `SceneDirectorStreamingBackend.cs` 83 行）。結ぶ事だけを行い、行は出さない。500 行を超えているが、足すのは既存の構築子の中の数行で、`ScenePair` を別 file へ出す分割は本スライスの理由（出す所の移動）と関係が無いので行わない | 526 → +6 |
| `Scripts/Runtime/SceneSystem/SceneDirector.Loading.cs` | 1259 行の結び付けを消す（責務を `ScenePair` へ渡す） | 1757 → -1 |
| `Scripts/Runtime/SceneSystem/SceneDirector.Unloading.cs` | 498・718 行の `CloseCurrentPhase` を消す（責務を `SceneBase.Dispose` へ渡す） | 774 → -2 |
| `Scripts/Runtime/SceneSystem/SceneBase.cs` | `Dispose`（447 行。virtual でなく、finalizer は無い）が、D7 のとおりに今の段を 1 回閉じる。判定は、既に個体へ渡している閉鎖の token（`BindDirectorClosed`）で行い、新しい状態を持たない | 453 → +8 |
| `Scripts/Runtime/SceneSystem/SceneRequest.cs` | 構築子が、Level が Verbose の時だけ始まりの時刻を取る。`Publish` が、待ち手を起こす前に 1 回だけ行を出す（例外は握る）。分類（stage）はしない。確定した結果の値を渡すだけ。足す状態は始まりの時刻 1 つ（要求の寿命。出した後は 0 に戻し、2 回目を出さない）。足す依存は、同じ assembly・同じ namespace の `SceneTelemetry` と、既に using している `AppTelemetry` の Level だけ。構築子の署名は変えない（候補の 2 か所がそのまま呼ぶ） | 405 → +25 |
| `Scripts/Runtime/SceneSystem/Diagnostics/SceneTelemetry.cs` | `SceneRequest` の行の組立（`Build` で始まる method。stage の表、時計、payload、record）。既存の「観測の primitive は組立だけに置く」規則のまま | 218 → +45 |
| `Scripts/Foundation/Telemetry/TelemetryEnums.cs`、`TelemetryPayload.cs` | 名前 `SceneRequest` を enum の末尾（15）に足す。payload の組立を 1 つ足す（`Lifecycle` の shape と既存の 2 欄）。既存の値・署名は保つ | 169 → +3、423 → +10 |
| `Tests/Scene/SceneRequestTelemetryTests.cs`（新規） | AC4・AC5・AC6 | 0 → 260 |
| `Tests/Scene/` の既存: `SceneDirectorTelemetryTests.cs`・`SceneTelemetryOffTests.cs`・`SceneTelemetryAssemblyBoundaryTests.cs`・`SceneTelemetryAssemblyScanner.cs` | AC1・AC2・AC3・AC5。位置の検査は、走査の根に `SceneBase` と `SceneRequest` を足し、見る呼び出しに、観測を結ぶ所・段を閉じる所・新しい payload の組立を足す。表に、`SceneRequest` の始まりの時計を足す。`SceneDirectorTelemetryTests.cs` は 543 行の 1 か所と、AC3 の新しい 2 本 | 各 +10〜60 |
| `Tests/` の、変更なしで通る事を見る物: `Scene/SceneDirectorCancellationTests.cs`・`Scene/SceneEventIdentityTests.cs`・`Streaming/StreamingObservationTests.cs`・`Streaming/SceneStreamingBackendTests.cs` | AC1。後ろの 2 つは `SceneRequest` を直接作って確定・公開するので、Verbose では新しい行が出る。読み手は名前で絞っている | 0 |
| Telemetry v3、12 章、CLI README | `SceneRequest` の定義と、到着の時間の読み方（§2）。2 つの欄を持つ行が 2 種類になるので名前で絞る事。個体の無い要求の行は Director を特定できない事 | 各 +5〜25 |

## 4. 実装計画

1. 名前と payload の組立、`SceneTelemetry` の組立（.NET だけで読める所から）。
2. `SceneRequest` の行（AC4〜AC6）。
3. 結び目の移動（AC2）、最後の段の移動（AC3）。既存の test を全部流して AC1 を見る。
4. 位置の表と文書。

守る事:

- 3 つの移動は、今の Director の出力を 1 行も変えない事を先に確かめてから次へ進む（移動ごとに、既存の観測の test を流す）。
- `Publish` の送出は、結果の確定（`Fix`）の後、待ち手の再開の前に置く。送出のために `Fix` と `Publish` の順や回数を変えない。区間の終わりを `Fix` に置かない（今だけ、Ready の通知の購読者の時間が抜けて、候補と揃わなくなる）。
- 始まりの時計は `SceneTelemetry.ObservationMicroseconds` で読む。`TelemetryClock.Current` を読まない（読む回数を固定している既存の言明が在る）。
- `SceneState` を足さない。`SceneLifecycleManager` の遷移の表を変えない。
- 実験の branch と、他の PR の branch へ commit しない。

A に返す条件:

1. 今の Director が出す既存の行（件数・順・stage）が、言明を緩めないと保てない。
2. `SceneBase.Dispose` で段を閉じると、Director の閉鎖の時の行が base と変わる事を避けられない。
3. `SceneRequest` の行に、wire の欄の追加か、公開 API の署名の変更が要る。

## 5. テストとレビュー計画

- 起点の `-Filter`: `SceneRequestTelemetryTests|SceneDirectorTelemetryTests|SceneTelemetry|SceneLifecycleManagerTests|SceneDirectorCancellationTests|SceneEventIdentityTests|SceneStreamingBackendTests|StreamingObservationTests|StreamingIntegrationTests`。
- 時刻の言明は、値でなく順で書く（同じ時計の上の前後）。`Task.Delay` と `Thread.Sleep` は使わない。待ちは手で完了させる UniTask にする。
- 判定必須テスト（`pwsh tools/run-tests.ps1 -WithGraphics -Filter <下の完全名を | で結んだ物>`）:

| 条件 | 完全名 |
|---|---|
| AC1 | `OneStarMaker.Tests.SceneSystem.SceneDirectorTelemetryTests` の全部、`OneStarMaker.Tests.SceneSystem.SceneTelemetryOffTests.OffSkipsObservationAcrossOutcomes`、`OneStarMaker.Tests.SceneSystem.SceneDirectorCancellationTests.UnloadCancellation_RecordsSeparateFailedJoinAndCancelRequest`、`SceneEventIdentityTests`・`SceneStreamingBackendTests`・`StreamingObservationTests` の全部（namespace は Phase B が完全名で埋める）、`OneStarMaker.Tests.Foundation.ProtocolGoldenCrossContractTests` の全部 |
| AC2 | `OneStarMaker.Tests.SceneSystem.SceneDirectorTelemetryTests.StableMarkerBindsExactInstanceBeforeReady`、`OneStarMaker.Tests.SceneSystem.SceneTelemetryAssemblyBoundaryTests.AssemblyIsInsideGuardedBuilders` |
| AC3 | `OneStarMaker.Tests.SceneSystem.SceneDirectorTelemetryTests.LastPhaseClosesOncePerInstance`（新規。破棄の中で Director が閉じる場合を含む）、同 `DirectorCloseEmitsNoCutPhase`（新規）、`OneStarMaker.Tests.SceneSystem.SceneDirectorCancellationTests.UnloadCancellation_RecordsSeparateFailedJoinAndCancelRequest`、`OneStarMaker.Tests.SceneSystem.SceneTelemetryAssemblyBoundaryTests.AssemblyIsInsideGuardedBuilders` |
| AC4 | `OneStarMaker.Tests.SceneSystem.SceneRequestTelemetryTests.EveryOutcomeWritesOneRow`、同 `JoinedRequestsShareTheInstance`、同 `RequestBracketsItsStableMarker` |
| AC5 | `OneStarMaker.Tests.SceneSystem.SceneRequestTelemetryTests.OffAndSummaryAreSilent`、同 `RaisedLevelDoesNotBackfill`、`OneStarMaker.Tests.SceneSystem.SceneTelemetryOffTests.OffSkipsObservationAcrossOutcomes` |
| AC6 | `OneStarMaker.Tests.SceneSystem.SceneRequestTelemetryTests.ThrowingBuilderDoesNotChangeOutcomes` |
| AC7 | 下の実経路の 1 回 |

- 誤った実装の patch（1 つずつ、名指しの test だけを流す）:

| 言明 | 条件 / 赤になる test |
|---|---|
| 観測を、最初の遷移（`PreLoading`）の後に結ぶ | AC2 / `LifecycleTelemetry_ReportsPhasesAndOutcomes`（段の行の並びを見る既存の test） |
| `Dispose` が、Director の閉鎖の破棄でも段を閉じる | AC3 / `DirectorCloseEmitsNoCutPhase` |
| `Dispose` が、閉鎖の token を `Dispose(bool)` の後で読む | AC3 / `LastPhaseClosesOncePerInstance` |
| `Publish` が、行の組立の例外を握らない | AC6 / `ThrowingBuilderDoesNotChangeOutcomes` |
| 合流した要求が行を出さない | AC4 / `JoinedRequestsShareTheInstance` |
| `SceneRequest` の行を、待ち手の再開の後に出す | AC4 / `RequestBracketsItsStableMarker`（待ち手が同期で出す行との前後を見る） |

- 全回帰ゲートの適用除外: なし。最後の head で、空の filter の `pwsh tools/run-tests.ps1 -WithGraphics` を 1 回。
- T0: `pwsh tools/docs-audit.ps1`、`pwsh tools/contract-audit.ps1 -BaseRef origin/develop`、`pwsh tools/protocol-codegen/generate.ps1 --check`（生成物が変わらない事）、DebugStudio の test。

### 実経路の検証（AC7）

- 担当: 動作確認は B と別の実行担当、判定 C の run は判定の実行担当。どちらも Windows の PC。Editor は ProjectVersion の版。
- 初期状態: installed の `StandaloneWindows64-Player` の Built の revision が在る（S-9-4a と同じ fixture）。無ければ不成立とし、別の成果物で置き換えない。
- 操作: S-9-4a の実経路の run（`tools/Harness/s94a-streaming-stats.ps1`。Level は Verbose）を 1 回流す。driver は変えない。保存した rolling file を、CLI で `--name SceneRequest --name ScenePhase --name StreamingStats --target Spring_Cell_0_3 --session <ID>` を指定して読む。
- 観測と合否: AC7。rolling file、CLI の stdout・stderr・終了コード、driver の記録を同じ evidence bundle に置く。動作確認は生の出力だけを残し、合否を書かない。
- 未知の経路: 既存の driver の検査が、新しい名前の行で落ちないかは未確認（名前で絞って読む所は読んだが、全体は読んでいない）。初回の確認は動作確認の担当。driver の不成立は、実装の欠陥と分けて直す。
- 高コスト証拠 / 人間が判断する見た目 / 判定 C の照合 script: なし。
- 独立レビュー・証拠の監査: 省略（`risk: normal`）。判定 C は、設計・実装・A2 に関わっていない別の文脈で行う。

### 5.1 A2 の独立レビューと A3 の採否

入力は base `65c834b3f8b7f94c316153bd02a3961d61c2bee2` と、初稿の写し（sha256 `92be3d094dfcae004bcf109019f765fe347f706eb17b099cb1dd9d191e2d4e97`）。レビュー担当 2 名は起草と別の文脈で、互いの所見を見ていない。どちらも起草と同じ系列の AI なので、同じ見落としを共有する危険が残る（別系列のレビューは、外部の計画レビューで補う）。どれも静的な読みで、Unity・build・test は動かしていない。

- **目的レビュー**（入力は §1 の目的と利用者の原文だけ。sha256 `25111d0e3dd35f195bf7079a20cdba9a057ca3e4cc673ce4e8e0cea7e0ad357a`）。
- **アーキテクチャゲートと、契約・実現性**（base と実験の branch の code を読む）: 3 つの移動は code に対して成り立つ。阻害 2（どちらも計画の文面）、重要 5、軽微 5、事実の誤り 6。

目的と利用者の文は変えていないので、目的レビューはやり直さない。

| 所見 | 採否と理由 |
|---|---|
| 目的: 「同じ行」「依らず」「到着の時間」「読み口のまま」の意味が割れる | 採用。§1「目的の語の範囲」に決めた。目的の文は変えない |
| 目的: どちらの仕組みの行かを区別できない | 採用（読み方）。行には載せず、run の記録に残す。1 つの session に両方は混ざらない |
| 目的: 失敗・取消の要求が記録から消える、欠測が分からない | 採用。全部の決着が行を出す（AC4）。表に無い値も `Unknown` で出す。欠けは件数の突き合わせで見る（6 への入力） |
| 目的: 比較の条件（場面・機材・回数）と、判定の基準が無い | 送る（次の作業 6 の Phase A）。本スライスは、行が出る所まで |
| 目的: 到着の 1 指標だけを先に揃える小さい道 | 一部採用。足す行は 1 つだけにした（D4）。段の行は足さず、既に在る行の出る条件だけを直すので、内訳は諦めずに済む |
| 目的: 候補の側にだけ、同じ行の発行を足す道 | 不採用（D2）。意味の同じさを人手で保つ事になる |
| 阻害: `StableMarkerBindsExactInstanceBeforeReady` の最後の数えは、名前でなく欄で数えるので、`SceneRequest` の行で 3 になる | 採用。AC1 に、変えてよい唯一の言明として書いた。§2 と文書に、名前で絞る事を書いた |
| 阻害: 組立の例外の失敗経路に、赤になる AC が無い（sink の例外は `Publish` まで届かない）。Off の数え方が、どの組立を通るか未定 | 採用。D6 で経路を決め、AC6 を「投げる組立」に、AC5 を「差し替えた組立が呼ばれない」と位置の表に替えた。誤った実装の patch を 1 つ足した |
| 重要: 取消の片付けの最後の段を固定する唯一の test が、一覧に無い | 採用。AC1・AC3・filter に足した |
| 重要: test が `SceneRequest` を直接作る。表に無い値（範囲外の理由、終わりの無い NotReady）が来る | 採用。`Unknown` の受け皿（AC4 の (j)）と、変更なしで通る事を見る file を §3 に足した |
| 重要: 閉鎖の token を読む時点で、base と行が変わる経路が在る | 採用。D7（入口で読み、後で閉じる）。AC3 に 1 case、patch を 1 つ足した |
| 重要: 同じ個体に行が複数在る時の読み方が無い | 採用。§2 の読み方と、AC4 の (b) |
| 重要: 責務マップに、足す状態・依存・500 行の警報・席の見直しが無い | 採用。§3 と D8 |
| 軽微: 確定した値から作る、時計の読み方、`Owner` の型、位置の検査の根、12 章 | 採用（§2・§3・§4・harvest） |
| 事実: 旧い入口の `SceneLoad`・`SceneUnload` は、候補でも出る | 採用。§1 の表と「6 が測れない」の文を直した。初稿の「1 つも出さない」は誤りだった。D4 の結論は変わらない |
| 事実: method の名前、破棄の呼び手の一覧、文字列の表は無い、個体の無い要求は拒否に限らない、点の行の所 | 採用（§1・§2・§3） |

保留: なし。A3 の統合の後の本文は、独立のレビューを受けていない。外部の計画レビューで見る。レビューが確かめられなかった事: 実験の branch へ取り込む時の衝突（`SceneRequest.Publish` の直前の行を、実験の branch も変えている）、位置の検査の根に 2 つの型を足した時の走査の出方、R3 の通知が購読者の例外を呼び手へ投げるか。どれも Phase B と、実験の branch の担当が確かめる。
