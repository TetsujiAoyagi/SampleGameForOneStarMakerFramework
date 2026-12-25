# Scene の寿命の観測を、今の Director と候補の配線の両方から出す

## 0. メタデータ

- type: `slice`
- status: `D`（判定 C は GO、全回帰ゲートは通過。owner は 2026-12-26 にマージまでの引き継ぎを指示）
- branch: `claude/scene-observation-shared-points`
- implementation base commit: `65c834b3f8b7f94c316153bd02a3961d61c2bee2`（`develop`、PR #305 のマージ）
- implementation head commit: `34f26541b9d05bb3d555086e3282e908e4c5295e`
- A3 凍結記録: 2026-12-24、owner（root）が revision 3（`f7065ba7bed7fff82844b16f72c8cd2d2b29f1df`）の凍結を承認。会話で「コメントを確認し対応後に凍結」と指示を受け、外部レビュー 2 件を反映し差分を照合した。
- risk: `normal`（公開面に足すのは、観測の名前の enum の値 1 つと、payload の組立の method 1 つ。wire の欄・golden・asmdef・公開 API の署名は変えない。今の Director が出す行は変えない）
- owner: root（依頼者）
- created: 2026-12-24
- expires: 2027-01-31 または本スライスの完了時
- harvest to: [Telemetry v3](../../unity/Assets/Docs/Architecture/28-telemetry-contract-v3.md)、[12 章](../../unity/Assets/Docs/Architecture/12-telemetry.md)（Verbose の名前の一覧）、[DebugStudio CLI](../../tools/DebugStudio/src/DebugStudio.Cli/README.md)、[SCENE_SYSTEM_PROGRAM.md](SCENE_SYSTEM_PROGRAM.md) §9 の「次の作業」の 6
- Phase A snapshot の取得案内・状態: 不要（Git 外の補助 file・期待値・照合 script は無い。計画の固定入力は implementation base とこの凍結 commit）。
- Phase B result snapshot の取得案内・状態: 未保存（§6 の T0・T1・動作確認の原記録をローカル担当が保持。Artifact Storage は `store-not-migrated` を返した）。
- evidence bundle / C' blind bundle: 発見 C の固定差分と判定 C の実行記録はローカル担当が保持し、Artifact Storage への保存は未完了。C' は省略。
- 引継ぎ票:
  - 次の Phase・役割: Phase D の担当。
  - 次の作業: 証拠の保存、恒久知見の反映、HANDOFF の削除、マージ、後始末。
  - 停止規則: PR の新着の指摘と CI の失敗があれば、解消してからマージする。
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
| 最後の段（`AfterUnloading`）の `ScenePhase` | 撤去と取消の片付けが、`RunCleanupSync` から戻った直後に段を閉じる（`SceneDirector.Unloading.cs` 498・718 行） | `ScopeRelease` が同じ `RunCleanupSync` を呼ぶが、呼び出し側に段を閉じる処理が無い（`KernelWiringPort.cs` 247〜250 行） |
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
| 同期の片付け（`RunCleanupSync`） | 通常撤去、取消の片付け | `ScopeRelease` |
| 個体の破棄（`SceneBase.Dispose`） | 撤去（`SceneDirector.Unloading.cs` 497 行）、取消の片付け（同 717 行）、閉鎖（`SceneDirector.cs` 406 行）、factory の競合で未登録のまま捨てる所（`SceneDirector.Loading.cs` 1245 行） | 片付けの段（`KernelWiringPort.cs` 249 行）、閉鎖（`SceneDirector.KernelWiring.cs` 61 行）、factory の中の閉鎖（`KernelWiringProjection.cs` 263 行） |
| 要求の構築・確定・公開（`SceneRequest` の構築子・`Fix`・`Publish`。`SceneRequest.cs` 61・165・178 行） | 構築は `SceneDirector.Instances.cs` 315・360 行の 2 か所 | 構築は `KernelWiringProjection.cs` 449 行と `SceneDirector.KernelWiring.cs` 91 行の 2 か所。確定と公開は `KernelWiringProjection.cs` 497・504 行ほか |

### UC ごとの利用者の入力

なし。新しい設定を足さない。記録するかは既存の Level、読むのは既存の CLI の `--name`・`--target`・`--session` である。

## 2. 意思決定と受け入れ境界

**問い:** 実験の配線に 1 行も足さずに、(1) 段の行と Stable の時刻、(2) 最後の段の行、(3) 要求が決着するまでの時間を、今と候補から同じ行として出せるか。今の Director が出している行を変えずに。

### 決めた事

- **D1 行を出す所を、手順から、両方が通る物へ移す。** 3 か所である。
  1. 個体の観測を結ぶ所を、`LoadSceneBaseCore` から `ScenePair` の構築へ移す。
  2. 最後の段を閉じる所を、撤去の手順の 2 か所から、両方の配線が使う `RunCleanupSync` へ移す。
  3. 要求の行（新しい名前 `SceneRequest`）を足す。`SceneRequest` の構築で始まりを取り、`Publish` で 1 行出す。
- **D2 「両側に span を足す」形のうち、実験の配線へ書き足す形は採らない。** 捨てる code に、製品の行の始まりと終わりを手で写す事になる。写した位置の違いは、比べたい差と区別できない。本配線は段の効果から書くと決まっていて、書き足した物は残らない。
- **D3 「telemetry に依らない計時の口を両側に足す」形は採らない。** 保存・CLI・個体との結び付け（S-9-4a・4b の読み口）を使えず、Player から値を取り出す別の記録器が要る（S-9 の規則 7 に反する）。本配線にも観測は要る（S-9-4c の Off の約束）ので、口は捨てる事になり、観測の作業はそのまま残る。
  - 例外は 1 つ。**待ちを除いた判断の時間**（次の作業 4 の「今の 2 倍以内」）は、観測の行でなく計時の口で測る。観測の行は壁時計で、待ちを含むのが定義だからである。次の作業 4 のスパイクが実験の branch に持つ口を使い、本スライスは触らない。
- **D4 既存の `SceneLoad`・`SceneUnload` は動かさない。** 旧い入口の戻り方（`AlreadyActive`・`Joined`）と memory の前後を含む行で、出す所を移すと今の行が変わる。次の作業 6 の到着の時間は、`SceneRequest` の行で比べる。
- **D5 `SceneRequest` の Level は Verbose に固定する。** セルごとの要求の行を Verbose に置く既存の決定（H-3）に合わせる。要求ごとの Level を運ぶ形にすると、運び方が今と候補で分かれ、Summary の run で片側だけ行が出る危険が在る。到着の時間の場面は、frame の費用を取る run ではない。
- **D6 `SceneRequest` の行の組立は、個体が在れば、その持ち主の Director の組立（`TelemetryBuilders`）を通す。個体が無ければ、static の既定を通す。** 既存の行と同じく、test が組立を差し替えて数えられる。個体の無い要求は、どの Director の物かを行から特定できない（定義。文書に書く）。
- **D7 両方の配線から使う `RunCleanupSync` が、従来の例外処理の後で最後の段を閉じる。** 入口で `Action body` の `Target` が `SceneBase` で、`Lifecycle.State == SceneState.AfterUnloading` の時に、その lifecycle を保持する。現行の 2 か所と候補の `ScopeRelease` は、どれもその個体の `Dispose` を直接 method group で渡す。署名と直接の渡し方を保つ。既存の `catch (Exception ex) when (!_closed)` を経て正常に戻る時だけ、保持した lifecycle を閉じる。`ReleaseScene` または `Dispose(bool)` の中で Director が閉じて正常に戻っても、辞書を通らず同じ個体の段を 1 行出す。閉鎖した後に投げた場合は `catch` を通らず、base と同じく行は出ない。開いたまま投げた場合は、既存のログの後で 1 行を出す。Director の閉鎖や未登録の個体で直接呼ばれる `SceneBase.Dispose` は変更しない。
- **D8 共通の置き場は、現行と実験の配線で同じ意味の観測を出すための接点である。** 本配線（K2c）が段の効果から行を書く時に、この 3 か所を残すか、効果の側へ寄せるかを見直す。

### 行の定義

`ScenePhase` の中身は変えない（出る条件だけが、仕組みに依らなくなる）。足す行は 1 つである。

| 項目 | `SceneRequest` |
|---|---|
| 1 行の単位 | 公開された `SceneRequest` 1 つ。旧い入口の要求も、合流した要求も、拒否された要求も含む |
| 区間 | 構築（受理の時点）→ `Publish` が待ち手を起こす直前 |
| kind・Level | `span`・Verbose。始まりと終わりの両方で Level が Verbose の時だけ出す |
| stage | `Ready`、`Withdrawn`、`NotReady.<終わりの理由>`（`Removed`・`ParentRemoved`・`Withdrawn`・`Failed`・`DirectorClosed`・`ReleaseFailed`）、`Rejected.<拒否の理由>`（`ParentLeaving`・`ParentEnded`・`DirectorClosed`・`ReleaseFailed`）。表に無い値と、終わりを持たない NotReady は `NotReady.Unknown`・`Rejected.Unknown`（行を黙って落とさない）。固定の文字列を表から引く（組み立てない）。確定した結果（`Fix` した値）から決め、公開の `Status` では分けない |
| 対象 | Scene の identity |
| `instanceSequence` | `InstanceCore` の連番。`InstanceCore == null` の要求は欠測 |
| `directorObservationId` | `InstanceCore` の持ち主の Director の値。`InstanceCore == null` の要求は欠測 |
| `observationMicroseconds` | 区間の終わり。既存の行と同じ単調時計の整数 µs |
| `elapsedMs` | 区間の全体。同じ時計の µs の差を 1,000 で割る。開始時刻は終点の µs から Round(elapsedMs × 1,000) を引いて戻す |
| `isSuccess` | `Ready` の時だけ true |

- payload の shape は `Lifecycle` を使い、`ForStableBoundary` と同じ 2 欄（`directorObservationId`・`observationMicroseconds`）に載せる。wire の欄は足さない。名前は wire の上で文字列で、enum の名前から引く。kind は既定で `span` である。足すのは enum の値 1 つで、DTO と golden は変わらない。
- **未定義名の例。** Director が開いていて同名の世代が無い場合、新入口の `Add` は `Admit` 前に `ArgumentException` を投げ、要求行は無い。現行の旧入口 `AddScene` は個体を採番して受理し、リソース取得で失敗する。よって `NotReady.Failed` の 1 行に両 ID が付く。候補の旧入口は `InstanceCore == null` の失敗要求を公開するので、`NotReady.Failed` の 1 行の両 ID は欠測である。
- **2 つの欄を持つ行は、2 種類になる**（`ScenePhase` の Stable の行と、`SceneRequest` の行）。読む時は名前で絞る。
- 旧い入口が待たずに戻る形（`AlreadyActive`）は、`SceneRequest` を作らないので行が無い。今も候補も同じ分岐を通る（`SceneDirector.Loading.cs` 91〜109 行）。
- **到着の時間の読み方。** 子の要求の `SceneRequest/Ready` の `elapsedMs` が、次の作業 6 の「子の要求から Ready まで」である。Stable の時刻は、同じ `instanceSequence` と `directorObservationId` の `ScenePhase/Initializing`（`observationMicroseconds` を持つ行）から取る。Δ1 の下で Ready に着かない要求は、`NotReady.Removed` の行として数に出る（標本から黙って抜けない）。
- **同じ個体に行が複数在る時。** 合流や Ready 後の要求も同じ個体に結び付く。到着を比較する時は、台本で発行した要求と件数を照合し、対象個体を作った要求を選ぶ。開始時刻の最小値は照合に使える。同じ µs に複数の要求が収まる場合は時刻だけで発行元を確定できないため、台本で一意に対応付けられない標本を欠測として報告する。
- **行の欠け。** `SceneRequest` だけの連番は足さない。比較の run では、要求を出した側が数えた件数と、行の件数を突き合わせる（次の作業 6 の Phase A への入力）。

### 進める最低条件

**不変条件**

- **I1 今の Director が出している行は変わらない。** 名前・stage・件数・順・Level ごとの出方が base と同じ。観測を結ぶ位置が最初の遷移を越える、閉鎖や未登録の個体で段を閉じる、片付けが閉鎖後の例外で中断したのに段を閉じる、旧世代の片付けを新世代に付ける経路を防ぐ。base の `ScenePair` 構築の前後に状態遷移は無く、通常撤去と取消の片付けは `AfterUnloading` 到達後に `RunCleanupSync` を呼ぶ。
- **I2 観測は寿命を変えない。** sink と組立の例外が、状態の遷移・要求の決着・個体の破棄・待ち手の再開を止めない。待ち手が起きる順も変わらない。崩しうる経路: `Publish` の中の組立の例外（sink の例外は `AppTelemetry` が握るので、ここまで届かない）、同期の片付けで段を閉じる時の observer の例外。
- **I3 Off と Summary では、足した行のための時計と組立に触れない。** 開始時の Level ガードで時計を保護し、終点のガードで時計と組立を保護する。
- **I4 両方の配線が共通の箇所から行を出す。** 観測を結ぶ呼び出しは `ScenePair` の構築の 1 か所、最後の段を閉じる呼び出しは共通の `RunCleanupSync` の 1 か所、`SceneRequest` の行は `SceneRequest.Publish` からの 1 経路とする。

**成立条件**

- **E1** `SceneRequest` の行が、Unity → wire → DebugStudio の保存 → CLI で、名前と対象を指定して読める。同じ個体の `StreamingStats` の `AddBound` と `ScenePhase` の Stable の行に、`instanceSequence` と `directorObservationId` で結べる。

### 受け入れ条件

| 条件 | 観測するもの |
|---|---|
| AC1（I1）既存の行 | 既存の観測の test が通る。変えてよい言明は 1 つだけ: `StableMarkerBindsExactInstanceBeforeReady` の最後の数え（`SceneDirectorTelemetryTests.cs` 543 行。`DirectorObservationId` を持つ行を 1 件と数える）を、`ScenePhase` に絞る。今の言明の意味（Stable の行は 1 件）は保つ。ほかの言明は変えない: `SceneDirectorTelemetryTests`・`SceneTelemetryOffTests`・`SceneDirectorCancellationTests`・`SceneEventIdentityTests`・`SceneStreamingBackendTests`・`StreamingObservationTests`・`StreamingIntegrationTests`。golden の bytes の test は変更なしで通る |
| AC2（I4）段の行の結び目 | 生成した個体の `ScenePhase` の行が、base と同じ件数と順で出る。`StableMarkerBindsExactInstanceBeforeReady` が通る。観測を結ぶ呼び出しが `ScenePair` の構築の 1 か所である事を、既存の位置の検査（`SceneTelemetryAssemblyBoundaryTests`）の表で固定する |
| AC3（I1・I4）最後の段 | 通常の撤去と取消の片付けの後、同じ個体の `ScenePhase/AfterUnloading` が 1 行。PreLoad 中の取消では、片付けの完了後、`LoadCanceled` と同じ対象・`instanceSequence` の `ScenePhase/AfterUnloading` がちょうど 1 件。`Dispose` の再呼び出しで増えない。ロード中・`OnAfterUnLoaded` 待ちの閉鎖では 0 行。撤去の `ReleaseScene` が閉鎖して正常に戻り、その後の破棄も正常に戻れば 1 行。`ReleaseScene` が投げる場合は 0 行（開いていれば隔離）。`Dispose(bool)` が閉鎖して正常に戻れば 1 行、閉鎖後に投げれば 0 行、開いたまま投げれば既存のログの後に 1 行。既存の取消テストと位置の検査でも固定する。 |
| AC4（E1）要求の行 | (a)〜(i)、(k)、(l) は実の Director を通し、stage・個体の ID・件数を見る。(a) Add が Ready → `Ready` 1 行。(b) 同じ個体へ合流した 2 つ目の要求 → 同じ `instanceSequence` の行がもう 1 行で、始まりは 1 つ目以降（同じ µs を許す）。Ready の後に来た要求 → その場で 1 行。(c) token の取消 → `Withdrawn`。(d) 締切の前（PreLoad の段）の Remove → `NotReady.Removed`。締切の後の Remove は、今の契約のとおり `Ready`（個体は Ready の後に外れる）。(e) 親の撤去で決着した子の要求 → `NotReady.ParentRemoved`。(f) PreLoad の失敗 → `NotReady.Failed`。(g) 閉じ始めた親の下の要求 → `Rejected.ParentLeaving`（`instanceSequence` は欠測）。(h) 閉鎖の後の要求 → `Rejected.DirectorClosed`。(i) 旧い入口の `AlreadyActive` → 行なし。(j) テスト用の確定値で表に無い理由を公開した結果 → `NotReady.Unknown` の行（落とさない）。(k) 開いた現行 Director に同名の世代が無い時、未定義名の `AddScene` は従来の例外を返し、`NotReady.Failed` が 1 行。採番された `instanceSequence` とその Director の `directorObservationId` が付く。(l) 同条件で未定義名の `Add` は受理前に `ArgumentException` を投げ、要求行は 0 件。個体を作って Ready に達する要求では始まり ≤ Stable ≤ 終わり。Ready 後の要求では Stable ≤ 始まり ≤ 終わり。Ready 前の合流は Stable の前後どちらでも起きうるため、同一個体への対応と、行がその要求の待ち手の再開より先である事を確かめる |
| AC5（I3）Level | AC4 の経路を Off と Summary で流すと、`SceneRequest` の行が 0 件で、差し替えた組立が 1 回も呼ばれない（`SceneTelemetryOffTests` の数え方に足す）。Off か Summary で受理した要求は、決着の前に Verbose へ上げても行を出さない。Verbose で受理し、公開前に Off または Summary へ下げた要求も出さない。時計の位置と回数を既存の IL の表で固定し、Level ガード内にある事は発見 C で差分を確認する |
| AC6（I2）例外 | `SceneRequest` の行の組立を、投げる物に差し替えて AC4 の (a)(b)(d) を流しても、要求の結果と、待ち手が起きる順が base と同じである。段の観測が投げても撤去と破棄が終わる事は、既存の見方（`SceneLifecycleManager` が握る）のまま AC3 の経路で見る |
| AC7（E1）実経路 | installed Built の Editor Play を Verbose で 1 回（S-9-4a の実経路の run と同じ駆動）。CLI の出力に、`Spring_Cell_0_3` の `SceneRequest/Ready` が在り、同じ個体の `AddBound`・`ScenePhase` の Stable の行と 2 つの値で結べる。時刻は `AddIssued` ≤ 要求の始まり ≤ Stable ≤ 要求の終わり ≤ `AddEnded` の順である |

- AC3 の合格例: 撤去した個体に `ScenePhase/AfterUnloading` が 1 行。不合格例: 0 行、2 行、または閉鎖の破棄で `ScenePhase/Loading` が出る。
- AC4 の不合格例: 合流した要求に行が無い、`NotReady` の理由が stage に無い、Stable の行より前に `Ready` の行が終わる。

### 候補の側で確かめる事（本スライスの合否に入れない）

実験の branch は別の担当が持ち、本スライスからは触らない。下は、その branch が `develop` を取り込んだ後に、次の作業 6 の Phase A の対照として流す物である。本スライスは、base と `76bc1805` の静読で、3 つとも配線の変更なしに成り立つと読んでいる（§1 の表）。

1. 候補で `StableMarkerBindsExactInstanceBeforeReady` の telemetry の言明が通る（今は、配線が観測を結ばないので落ちる）。
2. 候補で AC4 の (a)(b)(d)(g) の行が出る。Δ1 の下では、(d) の締切の後の形が、今の `Ready` でなく `NotReady.Removed` になる。これは契約の差で、行の誤りではない。
3. 候補で、撤去した個体に `ScenePhase/AfterUnloading` が 1 行出る。

### 分割・後続・判定

- **分割しない。** 3 つの移動は同じ理由（出す所が手順の中に在る）で、同じ検査（位置の表）と同じ読み口を変える。分けると、位置の表と Unity の判定が 3 回要る。
- **次の作業 3 の口のスライスとの関係。** [PR #345](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/345) は `SceneLoadPeriod` の結び付けを `ScenePair` へ移した。両方を実装する場合は、この PR を先に入れ、#345 で同じ結び目を再利用する。逆順なら既に移った結び目を使う。後から入る側は `ScenePair` と `TelemetryStartType` の末尾を最新の base で照合し、既存値と新しい値の一意性を保つ。
- **着手順の提案（2026-12-24）:** A3 の計画レビューは今進められる。実装の順は、次の作業 4 の [PR #342](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/342) の W5b と program §9 の中間判定を先に置く。W5 の 256 個体の撤去が対照の 10.9 倍で 2 倍の線を外れ、候補との比較を続けるかの判断に関わる。比較を続ける場合は #344 を #345 の `SceneLoadPeriod` より先に入れる。#345 の現行 Director の基準値は、候補の採否に依らず program §9 の作業 3 が持つ。
- **後続:** 次の作業 6 の Phase A（上の 3 つの対照、形ごとの場面、run の記録に仕組みを残す事、要求の件数の突き合わせ）。K2c（新しい入口の `SceneLoad`・`SceneUnload` を段の効果から書く事と、D8 の席の見直し。`FrameIntervalCapture` は `SceneLoad/Completed` を合図にするので、新しい入口で出した Scene を対象にする時は、それまで候補では始まらない）。
- **判定:** AC1〜AC7 が揃い、不変条件に反証が無ければ GO。それ以外は NO-GO。GO の後に行を足さない。
- A3 後の例外承認 / 決定記録 / 未決事項: なし。

## 3. 責務マップ

path は、断りが無ければ `unity/Assets/OneStarMaker/` から。asmdef の参照は足さない。新しい `.cs` は先頭に `#nullable enable` を置き、`.meta` を含める。

| ファイル | 責務と変更の理由・持ち主 | 今 → 増分 |
|---|---|---|
| `Scripts/Runtime/SceneSystem/SceneDirector.cs` | `ScenePair` の構築（93 行）が、個体の観測を `SceneBase.Lifecycle` へ結ぶ。持ち主の Director の組立と観測の ID は、個体の `Owner` から取る（`Owner` は `object` 型なので型を確かめて読む。先例は `SceneDirectorStreamingBackend.cs` 83 行）。結ぶ事だけを行い、行は出さない。500 行を超えているが、足すのは既存の構築子の中の数行で、`ScenePair` を別 file へ出す分割は本スライスの理由（出す所の移動）と関係が無いので行わない | 526 → +6 |
| `Scripts/Runtime/SceneSystem/SceneDirector.Loading.cs` | 1259 行の結び付けを消す（責務を `ScenePair` へ渡す） | 1757 → -1 |
| `Scripts/Runtime/SceneSystem/SceneDirector.Unloading.cs` | 498・718 行の `CloseCurrentPhase` を消す（責務を `RunCleanupSync` へ渡す） | 774 → -2 |
| `Scripts/Runtime/SceneSystem/SceneDirector.TreeClosure.cs` | 既存の同期片付け `RunCleanupSync` が、D7 に従って同一個体の段を閉じる。直接渡された `Dispose` の対象から、同じ呼び出しの間だけ lifecycle を保持する。閉鎖の破棄と未登録の破棄は `SceneBase.Dispose` のまま | 約 +10 行 |
| `Scripts/Runtime/SceneSystem/SceneRequest.cs` | 構築子が、Level が Verbose の時だけ始まりの時刻を取る。`Publish` が、待ち手を起こす前に 1 回だけ行を出す（例外は握る）。分類（stage）はしない。確定した結果の値を渡すだけ。足す状態は nullable の開始時刻 1 つ。開始記録が無い場合は欠測とし、値 0 を有効な時刻として扱う。固定済みの結果を初めて公開する際、組立の前に開始時刻を消費し、行の試行を 1 回に限る。足す依存は、同じ assembly・同じ namespace の `SceneTelemetry` と、既に using している `AppTelemetry` の Level だけ。構築子の署名は変えない（候補の 2 か所がそのまま呼ぶ） | 405 → +25 |
| `Scripts/Runtime/SceneSystem/Diagnostics/SceneTelemetry.cs` | `SceneRequest` の行の組立（`Build` で始まる method。stage の表、時計、payload、record）。既存の「観測の primitive は組立だけに置く」規則のまま | 218 → +45 |
| `Scripts/Foundation/Telemetry/TelemetryEnums.cs`、`TelemetryPayload.cs` | 名前 `SceneRequest` を enum の末尾に足す（この base では 15）。payload の組立を 1 つ足す（`Lifecycle` の shape と既存の 2 欄）。既存の値・署名は保つ | 169 → +3、423 → +10 |
| `Tests/Scene/SceneRequestTelemetryTests.cs`（新規） | AC4・AC5・AC6 | 0 → 260 |
| `Tests/Scene/` の既存: `SceneDirectorTelemetryTests.cs`・`SceneTelemetryOffTests.cs`・`SceneTelemetryAssemblyBoundaryTests.cs`・`SceneTelemetryAssemblyScanner.cs` | AC1・AC2・AC3・AC5。位置の検査は、走査の根に `SceneRequest` を足し、観測の結び目・段を閉じる呼び出し・新しい payload の組立と時計の位置・回数を固定する。`SceneBase.Dispose` から段を閉じない事も検査対象にする。`SceneDirectorTelemetryTests.cs` は 543 行の 1 か所と、AC3 の新しい 4 本 | 各 +10〜60 |
| `Tests/` の、変更なしで通る事を見る物: `Scene/SceneDirectorCancellationTests.cs`・`Scene/SceneEventIdentityTests.cs`・`Streaming/StreamingObservationTests.cs`・`Streaming/SceneStreamingBackendTests.cs` | AC1。後ろの 2 つは `SceneRequest` を直接作って確定・公開するので、Verbose では新しい行が出る。読み手は名前で絞っている | 0 |
| Telemetry v3、12 章、CLI README | `SceneRequest` の定義と、到着の時間の読み方（§2）。2 つの欄を持つ行が 2 種類になるので名前で絞る事。個体の無い要求の行は Director を特定できない事 | 各 +5〜25 |

## 4. 実装計画

1. 名前と payload の組立、`SceneTelemetry` の組立（.NET だけで読める所から）。
2. `SceneRequest` の行（AC4〜AC6）。
3. 結び目の移動（AC2）、最後の段の移動（AC3）。AC1 のテストは §5 の filter に従う。
4. 位置の表と文書。

守る事:

- 既存の出力への影響は変更ごとに起点 filter で見る。T1 は A3 で固定した起点の範囲で流し、判定 C と全回帰は §5 に従う。
- `Publish` の送出は、結果の確定（`Fix`）の後、待ち手の再開の前に置く。送出のために `Fix` と `Publish` の順や回数を変えない。区間の終わりを `Fix` に置かない（今だけ、Ready の通知の購読者の時間が抜けて、候補と揃わなくなる）。
- 始まりの時計は `SceneTelemetry.ObservationMicroseconds` で読む。`TelemetryClock.Current` を読まない（読む回数を固定している既存の言明が在る）。
- `SceneState` を足さない。`SceneLifecycleManager` の遷移の表を変えない。
- 実験の branch と、他の PR の branch へ commit しない。

A に返す条件:

1. 今の Director が出す既存の行（件数・順・stage）が、言明を緩めないと保てない。
2. 共通の `RunCleanupSync` で D7 の戻り方と記録順を保てない、または候補の撤去で `AfterUnloading` に到達してからこの口へ入る順を確認できない事が、静読または実行で判明した。
3. `SceneRequest` の行に、wire の欄の追加か、公開 API の署名の変更が要る。

## 5. テストとレビュー計画

- 起点の `-Filter`: `SceneRequestTelemetryTests|SceneDirectorTelemetryTests|SceneTelemetry|SceneLifecycleManagerTests|SceneDirectorCancellationTests|SceneEventIdentityTests|SceneStreamingBackendTests|StreamingObservationTests|StreamingIntegrationTests`。
- 時刻の言明は、値でなく順で書く（同じ時計の上の前後）。`Task.Delay` と `Thread.Sleep` は使わない。待ちは手で完了させる UniTask にする。
- 判定必須テスト（`pwsh tools/run-tests.ps1 -WithGraphics -Filter <下の完全名を | で結んだ物>`）:

| 条件 | 完全名 |
|---|---|
| AC1 | `OneStarMaker.Tests.SceneSystem.SceneDirectorTelemetryTests` の全部、`OneStarMaker.Tests.SceneSystem.SceneTelemetryOffTests.OffSkipsObservationAcrossOutcomes`、`OneStarMaker.Tests.SceneSystem.SceneDirectorCancellationTests.UnloadCancellation_RecordsSeparateFailedJoinAndCancelRequest`、`OneStarMaker.Tests.SceneSystem.SceneEventIdentityTests`・`OneStarMaker.Tests.Streaming.SceneStreamingBackendTests`・`OneStarMaker.Tests.Streaming.StreamingObservationTests`・`OneStarMaker.Tests.Streaming.StreamingIntegrationTests`・`OneStarMaker.Tests.Foundation.ProtocolGoldenCrossContractTests` の全部 |
| AC2 | `OneStarMaker.Tests.SceneSystem.SceneDirectorTelemetryTests.StableMarkerBindsExactInstanceBeforeReady`、`OneStarMaker.Tests.SceneSystem.SceneTelemetryAssemblyBoundaryTests.AssemblyIsInsideGuardedBuilders` |
| AC3 | `OneStarMaker.Tests.SceneSystem.SceneDirectorTelemetryTests.LastPhaseClosesOncePerInstance`（正常な撤去、PreLoad 中の取消と同一個体の最終段の件数、`ReleaseScene` からの閉鎖後の正常復帰、`Dispose(bool)` からの閉鎖後の正常復帰）、同 `DirectorCloseEmitsNoCutPhase`（ロード中・片付け待ち・閉鎖後に投げる場合）、同 `ThrowingDisposePreservesPhaseBoundary`（開いたまま投げる場合）、同 `ReleaseSceneFailureEmitsNoFinalPhase`（開いている時と閉鎖後の asset 解放例外）、`OneStarMaker.Tests.SceneSystem.SceneDirectorCancellationTests.UnloadCancellation_RecordsSeparateFailedJoinAndCancelRequest`、`OneStarMaker.Tests.SceneSystem.SceneTelemetryAssemblyBoundaryTests.AssemblyIsInsideGuardedBuilders` |
| AC4 | `OneStarMaker.Tests.SceneSystem.SceneRequestTelemetryTests.EveryOutcomeWritesOneRow`、同 `JoinedRequestsShareTheInstance`、同 `RequestBracketsItsStableMarker`、同 `UndefinedIdentityUsesExistingAdmission`（(k)(l)） |
| AC5 | `OneStarMaker.Tests.SceneSystem.SceneRequestTelemetryTests.OffAndSummaryAreSilent`、同 `RaisedLevelDoesNotBackfill`、同 `LoweredLevelSuppressesPublish`、`OneStarMaker.Tests.SceneSystem.SceneTelemetryOffTests.OffSkipsObservationAcrossOutcomes` |
| AC6 | `OneStarMaker.Tests.SceneSystem.SceneRequestTelemetryTests.ThrowingBuilderDoesNotChangeOutcomes` |
| AC7 | 下の実経路の 1 回 |

- 誤った実装の patch（1 つずつ、名指しの test だけを流す）:

| 言明 | 条件 / 赤になる test |
|---|---|
| 観測を、最初の遷移（`PreLoading`）の後に結ぶ | AC2 / `LifecycleTelemetry_ReportsPhasesAndOutcomes`（段の行の並びを見る既存の test） |
| `RunCleanupSync` が例外経路でも `finally` で段を閉じる | AC3 / `DirectorCloseEmitsNoCutPhase`（破棄が閉鎖してから投げる場合） |
| `RunCleanupSync` が `body.Target` を使わず、入口で `_currentScenes` を名前で引く | AC3 / `LastPhaseClosesOncePerInstance`（`ReleaseScene` が閉鎖して正常復帰する場合） |
| PreLoad 中の取消の最終段を、同じ対象の別個体の連番で出す | AC3 / `LastPhaseClosesOncePerInstance`（取消のケース） |
| 現行の旧入口の未定義名の失敗で、`InstanceCore` が在るのに両 ID を落とす | AC4 / `UndefinedIdentityUsesExistingAdmission` |
| `Publish` が、行の組立の例外を握らない | AC6 / `ThrowingBuilderDoesNotChangeOutcomes` |
| 合流した要求が行を出さない | AC4 / `JoinedRequestsShareTheInstance` |
| `SceneRequest` の行を、待ち手の再開の後に出す | AC4 / `RequestBracketsItsStableMarker`（待ち手が同期で出す行との前後を見る） |

- 全回帰ゲートの適用除外: なし。最後の head で、空の filter の `pwsh tools/run-tests.ps1 -WithGraphics` を 1 回。
- T0: `pwsh tools/docs-audit.ps1`、`pwsh tools/contract-audit.ps1 -BaseRef origin/develop`、`pwsh tools/protocol-codegen/generate.ps1 --check`（生成物が変わらない事）、DebugStudio の test。

### 実経路の検証（AC7）

- 担当: 動作確認は B と別の実行担当、判定 C の run は判定の実行担当。どちらも Windows の PC。Editor は ProjectVersion の版。
- 初期状態: installed の `StandaloneWindows64-Player` の Built の revision が在る（S-9-4a と同じ fixture）。無ければ不成立とし、別の成果物で置き換えない。
- 操作: `pwsh tools/Harness/s94a-streaming-stats.ps1 -Commit <対象SHA> -RunId <一意のID>` を 1 回流す。driver の `play-entry.json` で `Built`・採用 revision、`capture-offsets.json` で全 rolling tail を特定する。driver と同じ checkout の CLI へ `telemetry` と、tail ごとの `--input <file>`、`--name SceneRequest --name ScenePhase --name StreamingStats --target Spring_Cell_0_3 --session <ID>` を渡す。session は `play-session.txt` の 2 欄目を使う。
- 観測と合否: AC7。`AddIssued.spanId` と `AddBound`・`AddEnded` の `parentSpanId` で 1 回の要求を選び、`AddBound` と Stable・`SceneRequest/Ready` を同一 session、対象、`directorObservationId`、`instanceSequence` で照合する。CLI の exit 0、各必須行の存在、対応が一意であること、AC7 の時刻順を確認する。rolling tail、CLI の stdout・stderr・終了コード、driver の生の記録を Evidence として判定 C の担当へ渡す。
- 検証経路の確認: driver 全体と CLI の引数パーサーを静読した。driver は rolling tail を名前で絞る前に保存し、標準の後処理は `StreamingStats`・`ScenePhase` のみを読む。CLI は `--name` の繰り返しを受け付ける。実機の fixture、起動、追加行の取得は未確認。動作確認で既存経路の生の出力を取り、判定 C が対象 head で初めて AC7 を判定する。fixture や接続が不成立なら基盤の問題として止め、AC7 を未完了とする。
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

保留: なし。この時点では統合後の本文の独立レビューは未実施だった。後続の外部計画レビューを下に記す。レビューが確かめられなかった事: 実験の branch へ取り込む時の衝突（`SceneRequest.Publish` の直前の行を、実験の branch も変えている）、位置の検査の根に 2 つの型を足した時の走査の出方、R3 の通知が購読者の例外を呼び手へ投げるか。どれも Phase B と、実験の branch の担当が確かめる。

#### 外部計画レビュー第 1 巡（2026-12-24）

入力: PR #344 の公開 head `24f084944acf610fa96257fe537d1a06d86dacd3`、implementation base `65c834b3`、実験の配線 `76bc1805`。起草と別系列の Codex が全体と関係するコードを静読した。Unity・Build は未実行。

| 所見 | A3 の採否 |
|---|---|
| P1 / AC3・I1: game の破棄が Director を閉じてから投げると、base の `RunCleanupSync` は例外を返し、その後の段の終了へ進まない。旧 D7 の `Dispose` の終了処理はその場合にも行を出す。 | 採用。候補の `ScopeRelease` も呼ぶ `RunCleanupSync` で、既存の例外処理を通過した場合だけ段を閉じる。閉鎖で辞書が消える正常復帰と、閉鎖後に投げる場合を分けて AC3 と patch で見る。 |
| P1 / AC4: 既に Ready の個体に合流する `Admit` は既存の Stable より後に要求を構築するため、全 Ready で始まり ≤ Stable は成立しない。 | 採用。生成要求と Ready 済みの個体への要求の順序を分ける。Ready 前の合流についても、同一個体である事と公開前に行が出る事を直接見る。 |
| AC1・AC7: Unity の必須 filter に名前空間の空欄と一覧漏れがあり、driver が保存した rolling tail と新しい名前の CLI 照会のつなぎ方が曖昧。 | 採用。対象テスト群を完全名で固定し、単一の capture と要求の照合、fixture 不成立時の扱いを §5 に記載した。 |
| 次の作業 3・4 との順序: #345 は既に結び目を変更し、#342 は性能の線を外れる結果を報告した。 | 採用。計画レビューを先に進め、実装の優先順位は §2 の順序を推奨する。#342 の追加計測、配線への取り込み、次の作業 6 の対照を本 PR に含める案は保留し、既存の担当へ送る。 |

目的・利用者の文は維持した。片付けの責務配置と AC3・AC4 が変わったため、独立の第 2 巡でアーキテクチャ、契約・実現性の観点から修正差分と P1 の解消を再確認した。位置の走査と実機の成立は §5 の担当が確認する。

#### 独立再レビュー第 2 巡（2026-12-24）

第 1 巡を担当した Codex と別のセッションが、固定 base と revision 2 の修正差分を静読した。同じモデル系列なので共通の見落としがありうる。初回入力はローカル commit `61d9f621` の本文。修正後は D7、AC3、対応する patch を確認した。

| 所見 | A3 の採否 |
|---|---|
| I1・AC3: `ReleaseScene` 内で閉鎖し正常復帰すると、同期片付けへ入る前に辞書が空になる。辞書から対象を取得する案では、現行が出す最後の 1 行を失う。 | 採用。2 つの現行呼び出しと候補の `ScopeRelease` が直接渡す `SceneBase.Dispose` の対象を使う。名前による検索へ戻す patch と、解放中の閉鎖から正常復帰する AC3 の試験を対にした。 |
| I1・AC3: asset 解放の例外と `Dispose(bool)` の例外では、現行の同期片付けへの到達が異なる。 | 採用。asset 解放の例外では同期片付けに到達せず 0 行。破棄の例外は従来のフィルターとログの後にだけ閉じる。AC3 と判定必須テストを明記した。 |

AC4 の要求の時刻順と AC7 の現行経路の照合も再確認した。第 2 巡は静読のみで、Unity・Build と fixture の疎通は §5 の担当が行う。

#### 外部計画レビューの追記（revision 3）

[レビューコメント](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/344#issuecomment-8032747746) は revision 2 の公開 head `83951168` を対象とした。D7 に前回の P1 の再発は無いとの所見。追加の 2 件を採用した。

| 所見 | A3 の採否 |
|---|---|
| P2 / AC4: 未定義名の `instanceSequence`・`directorObservationId` の有無は入口と配線で異なる。 | 採用。現行の `Add` の受理前例外、現行の `AddScene` の採番と失敗、候補の `AddScene` の `InstanceCore == null` をソースで照合した。行の定義と AC4 (k)(l)、対応する判定必須テストと誤実装の patch を固定した。 |
| P2 / AC3: 既存の取消テストは最終段の重複や個体の取り違えを検出できない。 | 採用。既存テストはそのまま保持する。新規の `LastPhaseClosesOncePerInstance` に PreLoad 中の取消を加え、対象と連番で結んだ最終段がちょうど 1 件になることを必須にした。 |

revision 2 から目的・利用者・責務配置は維持した。いずれも現行コードの挙動または既に要求した AC3 の具体化なので、設計・目的の A2 を再実施する必要は無い。追加した条件、判定必須テスト、対応する patch を静読で照合した。


## 6. Phase B 実装結果

- 実装: `ScenePair` が個体の段の観測を結び、`RunCleanupSync` が同じ個体の最後の段を閉じる。`SceneRequest` は Verbose で受理した要求を初めて公開する時、引き続き Verbose なら、確定した結果から 1 行を送る。組立が失敗しても既存の公開を続ける。
- テスト: AC3〜AC6 の既定ケースと位置の検査を実装した。未定義名、PreLoad 中の取消、アセット解放中・破棄中の閉鎖と例外を含む。4 本の AC3 テストで使う asset 解放の差し込みは既存の `IAssetManagement` を委譲する test 内の実装で、製品に差し込み口を追加していない。
- HANDOFF との差: 受け入れ条件、責務の配置、wire と asmdef は凍結どおり。owner の着手指示により本スライスの実装を先に行った。候補への取り込みと対照は program §9 の後続に残す。
- T0: `contract-audit -BaseRef origin/develop` はエラー 0、`docs-audit` はエラー 0（既存警告 6）。protocol codegen は 56 生成物一致。DebugStudio は .NET 8 で 569 件通過。
- T1: Unity 6000.6.9f1、描画あり、§5 の起点 filter。レビュー修正を含む実装でコンパイルエラー 0、実行 97・Passed 97・Failed 0・Skipped 0・Inconclusive 0。Unity は自然終了し、runner の `step.json` は `passed`、終了コード 0。要求の両端・合流・例外、片付けと既存の位置・Off の検査が XML に存在し、すべて通過した。
- Phase B の範囲は実装、機械検査、限定 EditMode。動作確認は以下に、判定 C は §7 に記録した。候補配線での実機対照は program §9 の後続。
- 外部実装レビュー（対象 `86bcc999`）の指摘 4 件を反映した。開始と終了の UTC・frame をそれぞれ保存し、欠測 frame は補わない。経過は引き続き単調時計で計算する。開始値は凍結済みの SceneRequest の nullable な観測値としてまとめ、既存の telemetry record の時刻契約を満たすための B 適応とした。
- 合流した各待ち手が同期に再開する時点で同一個体の観測行数を検査する。AC6 は frame 単位の上限で待ち手の未完了をテスト失敗として残す。CLI 文書は見出しを直し、要求行を一意に照合できる場合を記載した。
- implementation head commit: §0 に記載。
- Phase B 担当: Codex（OpenAI）。既存テストへの影響は別セッションが静読し、実装担当が呼び出しとテストを再確認した。

### 動作確認

- 対象 head: `34f26541b9d05bb3d555086e3282e908e4c5295e`。動作確認担当は Codex の別セッション。
- Windows、Unity 6000.6.9f1、対象 head の detached checkout、同じ checkout の DebugStudio Release。最初の試行は既定の D: が無く Editor 起動前に止まった。既存の UnityExe 指定でインストール済みの同版 Editor を使い、driver を変更せずに再試行した。
- Built と `spring-planner-whitebox` を選んだ後、Play Entry の `NoVerifiedCandidate` で停止した。検証済みの `StandaloneWindows64-Player` 向け installed revision が存在せず、取得元は `NotFound` を返した。#319 の revision は同 PC に無く、既存 LAN 配布元の照会は期限切れ。Play、session、rolling tail、CLI の観測は未実施。
- driver は Play 待機の期限で exit 1。Editor と DebugStudio は exit 0 で自然終了し、検証用 checkout を復元した。原記録はローカル担当が保持。Artifact Storage の `store-not-migrated` により取得案内は未発行。

## 7. Phase C

- 発見 C: 固定 head `34f26541b9d05bb3d555086e3282e908e4c5295e` の base からの全差分、T0・T1、外部レビューへの対応を確認。三つの結び目、開始・終了の Verbose ガード、既存の状態遷移と例外経路、依存・wire の差分は凍結条件に適合。既存の責務内の追加で、テストは要求と片付けに分けた。B への差し戻しはなし。
- 誤実装 patch の静読: AC2 は最初の `PreLoading` の終了まで観測を結ばないと、最初の行の順序検査で検出される。AC3 は閉鎖後の例外、資源解放からの閉鎖後の正常復帰、取消で行が別の連番になる経路を確認した。AC4 と AC6 は未定義名の ID、両待ち手の再開順と行数、期限内の完了を観測する。
- 判定 C の限定 run: Unity 6000.6.9f1、`-WithGraphics`、§5 の必須テストと要求の時刻回帰。XML の対象集合と一致し 67 件通過。失敗・skip・Inconclusive・コンパイルエラー各 0。Unity と runner は自然終了した。
- 誤実装 patch の判定: §5 の順で 8/8。対象 head の detached checkout に 1 件ずつ適用し、描画ありで名指しの 1 件だけが失敗したことを XML と終了記録で確認した。検出点は順に、最初の `PreLoading` の行、閉鎖後に投げた時の行数、資源解放から閉鎖した個体の行数、取消時の同じ個体の行数、未定義名の個体連番、待ち手の frame 期限、合流した待ち手が見た行数、公開時点の行数。毎回 Unity と runner が自然終了し、差分を復元した。
- 検証用 wrapper の一次集計が XML の `Failed(Child)` を受け付けなかった。元の XML、runner の終了結果、checkout 復元を判定担当が直接照合し、上記の検出と終了を確認した。原記録に手を加えていない。
- AC7: 成立（2026-12-26、installed の fixture がある別の PC、対象 `34f26541`）。`s94a-streaming-stats.ps1` を 1 回流し、driver は exit 0、Editor と DebugStudio は自然終了、checkout は復元済み。Play は `BuiltRoute` で revision `20261130T223045764Z-fc79f0bd6a964398b7a6350da3dacdea` を採用し、Level は Verbose、描画は Direct3D11。同じ checkout の CLI を rolling tail 1 本と §5 の引数で流し、exit 0。
  - `Spring_Cell_0_3` の `AddIssued` と `SceneRequest/Ready` は各 1 行。`AddBound`・`ScenePhase/Initializing`（Stable）・`SceneRequest/Ready` は `instanceSequence` 13 と `directorObservationId` 806426651 が一致し、`AddBound`・`AddEnded` の `parentSpanId` は `AddIssued` の `spanId`（806426995）。
  - 時刻（µs）: `AddIssued` 580195141 ≤ 要求の始まり 580195774（580380493 − 184719）≤ Stable 580380213 ≤ 要求の終わり 580380493 ≤ `AddEnded` 580382184。
- 判定 C: **GO**。AC1〜AC6 は上の限定 run と誤実装 patch の記録、AC7 は今回の run による。AC7 の担当は設計・実装・A2 に関わっていない新しい session（Claude Opus 5.6）。AC1〜AC6 の判定の原記録は元の PC にあり、今回の担当は開いていない。名指しの test が全て `Passed` である事は、下の全回帰の XML でも確かめた。
- 全回帰ゲート: `通過（ec0a8de77b3354ca70d3d0d33a3f4f6fd84195f4）`。`watch-unity-run.ps1` 越しに空 filter・`-WithGraphics` で 1 回。step は `status=passed`・`exitCode=0`・failure なし、XML の root は Passed、total 5,957 / passed 5,893 / failed 0 / skipped 64（すべて Explicit）/ inconclusive 0、compile error 0。試験の時間は 3,031 秒、順番待ちは 0.4 秒。
  - XML の完成の後に既知の終了 stall が出たので、見張りが自分の run の Unity だけを止めた（`stopConfirmed`・`runnerExitedAfterStop` は真。`stall-note.json` と summary を同じ証拠に置いた）。自然終了ではなく、全回帰ゲートに限る終了 stall の例外で通過とした。
  - branch に `develop`（`387214c8`）は取り込んでいない。触る file の重なりは 0 で、`git merge-tree` に衝突は無い。統合した結果では流していない。
- 独立レビューと証拠の監査: 省略（`risk: normal`）。
