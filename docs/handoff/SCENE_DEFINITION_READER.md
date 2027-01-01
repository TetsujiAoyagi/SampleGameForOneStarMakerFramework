# Scene の定義を読む処理を、寿命を扱う code から分ける（R2）

`SceneKernelHost` は、Scene の定義を読んで表を作る処理と、実行中の Scene の寿命を扱う処理を 1 つの file に持つ。定義を読む処理を別の型へ移す。受け入れる定義、拒む定義、例外、Scene の動きは変えない。

## 0. メタデータ

- type: `slice`
- status: `C`（判定 C 完了、GO。次は Phase D）
- branch: `claude/osm-refactor-r2-plan`
- 上位計画: [OSM のリファクタ計画](OSM_REFACTOR_PROGRAM.md) の §3（R2）と §6
- implementation base commit: `8408aa08f8984c2a7fcadfa0336bad1c91c95731`
- implementation head commit: `8338cf8895c9fbc351e013aef4c5eada213999f0`
- A3 凍結記録: 承認者 owner（root）、2027-01-01、対象 revision 2（レビュー対象 `0694e992bc386d00b7aa09499c90bd991b12bd77`）。根拠: PR #424 の 2 巡目のレビューが「修正差分に、凍結を妨げる指摘はありません」とした後、owner が主担当の会話で「コメントきてBlockerなし」「Develop進んだので取り込んで、それから凍結しよ」と指示した。§4 の、B で filter を T と H に 1 回ずつ流す事（経路と対象の集合）も含む
- risk: `normal`。公開 API、asmdef、所有者・寿命、並行処理、保存形式を変えない。最初の要求の中で同期に終わる読み取りを、同じ folder の internal な型へ移すだけである。表と中核を持つのは今と同じ `SceneKernelHost` で、作る時期も捨てる時期も変わらない。
- owner: root
- created: 2027-01-01
- expires: 2027-02-28 または置換 revision
- harvest to: Architecture [05 章](../../unity/Assets/Docs/Architecture/05-scene.md) §5.1 の file の一覧。本文の修正は Phase B で同時に行う（§3）。
- Phase A snapshot の取得案内・状態: 未生成（Git 外の入力は無い）
- Phase B result snapshot の取得案内・状態: 未生成
- evidence bundle の取得案内・状態: 判定 C の生の証拠は生成済み。保存と取得案内は Phase D が行う
- C' blind bundle の取得案内・状態: 対象なし（独立レビューと証拠の監査を省く。§5）
- 引継ぎ票: 次は Phase D。次の作業は、Evidence の保存と引渡し、日次清掃 job の状態を確かめ、恒久の知見と参照を移してこの HANDOFF を削除し、最終 head の CI の緑を確かめてマージすること。判定の証拠を取った commit は §6 の T と H（H はローカルの tag `evidence/osm-refactor-r2/1`）。停止規則は §2。引き渡さないものは無い。

## 1. 目的と対象外

- 目的: Scene の定義の読み方（妥当性の検査、番号、子の種類）を、実行中の寿命を扱う code に触れずに直せるようにする。受け入れる定義、拒む定義、拒まれた時に見える結果、読めた後の Scene の動きは今と変えない。
- 利用者: Scene の定義の読み方か、実行中の寿命の扱いを変える Framework の保守者。
- 対象外: 定義の規則そのものの変更。別の鎖に現れる同じ identity を禁じるか（Editor の Generate 側の検討に残す）。`Kernel/` の code。`SceneResourceMap` と `SceneResource`。`SceneDirector` の引数の検査。file の移動。
- UC ごとの利用者の入力: `なし`。操作も設定も増えない。

### 現況（base の code で確かめた事実）

[上位計画 §3](OSM_REFACTOR_PROGRAM.md) の現況、受理例、拒否例は base の code と一致した。`SceneSystem/` は上位計画の base から変わっていない。

- [SceneKernelHost](../../unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/KernelHost/SceneKernelHost.cs)（486 行）の `EnsureKernel`（385 行）から末尾までの約 100 行が、循環の検査、番号付け、子の種類の変換、中核の生成を持つ。
- 読んだ結果は、名前の索引 `_names` と資源の列 `_resources` の 2 つの欄に置く。番号は 2 つの表と中核の定義で同じ物を指す。`Add`、`Find`、`NodeOf` が使う。
- 読むのは最初の要求の時の 1 回だけ。循環で失敗したら何も置かず、次の要求が読み直す。
- 中核の constructor（`SceneKernel`・`KernelDefinitions`）は port を呼ばない。欄へ置く前に表が読まれる事は無い。
- 実行時に親の鎖をたどる所は他に `SceneContentBinding.FromResource` があるが、付随 asset の宣言を引くための物で、定義の妥当性を判定しない。触らない。
- 定義の規則の写しが、寿命の側に 1 つ在る。[SceneProjection](../../unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/KernelHost/SceneProjection.cs) の `ReportFailure`（201 行）は、親が自動で作った逐次の子の失敗だけを log に出すために、`LoadType` をもう一度読む。`LoadType` と種類の対応を変えると、ここだけが古くなる。読むのは失敗した時点の値なので、最初の要求の後に `LoadType` が書き換わると（Editor の Generate は既存の `SceneResource` を書き換える）、中核が持つ種類と違いうる。
- 循環の 5 つの形と直した後の再試行は、既存の [SceneDefinitionCycleTests](../../unity/Assets/OneStarMaker/Tests/Scene/SceneDefinitionCycleTests.cs) が見る。次は、見るテストが無い: 2 本の鎖が互いの identity を親に持つ定義、親の名前が登録に無い定義、登録に無い object だけで閉じる循環、例外の文の全体、親の一覧に無い `NecessaryAlways`・`IncrementalAlways` の子、登録の順で決まる兄弟の順、破棄済みの親、逐次の子の失敗の log が出ない条件。

## 2. 意思決定と受け入れ境界

- このスライスが答える問い: 定義を読む処理を別の型へ移しても、今と同じ定義を受け入れ、同じ定義を同じ文で拒み、読めた Scene が同じ親子・同じ種類・同じ順で動くか。

### 進める最低条件

**不変条件（起きてはいけないこと）**

- **N1 壊れた定義で一部だけ動き出さない。** 1 本の親の鎖に同じ identity が 2 度出る定義が 1 つでもあれば、どの名前の Scene も作らない。process も落とさない。
  - 崩しうる経路: 表作りは登録済みの名前を飛ばすので、循環の検査を表作りの中に混ぜると、別の object を挟む循環を登録の順によって見落とす。object の同一性で比べても見落とす。始点の identity に戻った時だけを循環とすると、登録に無い object だけで閉じる循環を見落とし、表作りの再帰が止まらない事がある。
- **N2 今受け入れている定義を拒まない。** 別々の鎖に同じ identity が現れるだけの定義と、破棄済みの親を持つ定義を含む。
  - 崩しうる経路: 登録をまたいで名前だけで親をたどると、2 本の鎖がつながって循環に見える。親の名前が登録に無い事を誤りとすると、今は動く定義を拒む。破棄済みの親を `is null` で見ると、親が居る事になる。
- **N3 失敗した読み取りや、要求の前の問い合わせが、後の動きを変えない。** 途中の表を残さない。問い合わせは定義を読まない。
  - 崩しうる経路: 読み取りを「最初に使った時に読む」property にすると、`Find` が循環した定義で例外を投げる。例外を握っても、問い合わせの時点の定義で表が固まる。表を 1 つずつ欄へ置くと、途中の失敗で番号がずれる。
- 探索した境界: `SceneKernelHost` の全 member、`KernelDefinitions`、`SceneKernel` の constructor、`SceneDirector` の `Add`・`AddChild`・`Remove`・`Find`、`SceneResourceMap`、`SceneStageRunner` の `SceneResource` を使う所。未確認: 実行中に別の thread から map を書き換える場合（今も保証していない）。

**成立条件（起きなければならないこと）**

- **S1** 読めた定義から、今と同じ `SceneResource` の object、親子、子の種類、兄弟の順で Scene が動く。
- **S2** 循環を拒む時の例外の型と文は今と同じである。
- **S3** 定義を読む処理（妥当性の検査、番号、`LoadType` と子の種類の対応）は 1 つの型にだけある。寿命の側は、読んだ結果か、その型の答えだけを使う。

### 受け入れ条件

「拒む」は、`Add` が同期に `InvalidOperationException` を投げることを指す。文は、既存の 5 つの形では循環の並びを含む事を見て、新しい例では完全一致で照合する。`A′` と `B′` は、map に登録していない別の object で、`A′` の identity は `A`、`B′` の identity は `B` である。

**AC1（N1・S2）循環を今と同じ文で拒む。**

- 既存の 5 つの形で、循環に入らない `Solo` への `Add` も拒み、どの Scene も作らない。
- 登録が `Solo` と `X` だけで、鎖が `X → A → B → A′`（`A`・`B`・`A′` は登録に無い。`A′` に親は無い）なら、`X` と `Solo` のどちらへの `Add` も次の文で拒む。`X` は文に入らない。

  ```text
  The parents of the scene definitions form a cycle: A → B → A. No scene can be added until the parents are fixed.
  ```

- 循環が 2 つあれば（登録は `C`、`D`、`A`、`B` の順で、鎖は `C → D → C` と `A → B → A`）、先に登録された方の `C → D → C` だけを、同じ形の文で挙げる。

**AC2（N2・S1）別々の鎖に現れる同じ identity を受け入れる。** 登録した `A1`（identity `A`）の親が `B′`、登録した `B2`（identity `B`）の親が `A′` で、`B′` と `A′` に親が無い。登録順ごとに新しい Director で始め、親でない方を `Add` して Ready になった後に、次を見る。

| 登録順 | 根になる Scene と、その `SceneResource` | 子になる Scene と、その `SceneResource` |
|---|---|---|
| `A1` → `B2` | `B`。object は `B′` | `A`。object は `A1` |
| `B2` → `A1` | `A`。object は `A′` | `B`。object は `B2` |

- 登録が `C` だけで、親 `P` が登録に無くても受け入れる。`Add("C")` で、`C` が指す `P` の object が根になり、`C` がその子として Ready になる。
- `A1` と `B2` の例では、`Find` が両方の名前で、上の親子関係を持つ個体を返す。Scene は 2 つだけ作られる。

上位計画の表が書く番号 0 と 1 は、この観測で決まる。中核は、親の定義が先に無い表を受け付けず、番号が 1 つでもずれると別の名前か別の object の Scene ができる。

**AC3（S1）子の種類は、`LoadType` と、その子が指す親の一覧で決まる。** 親 `P` を `Add` し、子 `C` の実体のロードを止めた状態で見る。

| 子の `LoadType` | 親の一覧 | 結果 |
|---|---|---|
| `NecessaryAlways` | 在る | `C` が作られる。`C` のロードが終わるまで `P` は Ready にならない |
| `IncrementalAlways` | 在る | `C` が作られる。`P` は `C` を待たずに Ready になる |
| `OnDemand` | 在る | `C` は作られず、`P` は Ready になる |
| `NecessaryAlways` / `IncrementalAlways` / `OnDemand` | 無い | 同上 |
| `NecessaryAlways` | `C` と同じ identity の別の object だけが在る | 同上 |
| `NecessaryAlways` | 登録した `P` の一覧には無く、`C` が指す別の object `P′`（identity `P`）の一覧に在る。登録は `P` が先 | `C` が作られる。`C` のロードが終わるまで `P` は Ready にならない |

`C` が作られない 5 行では、`P` が Ready になった後に `C` のロードを通し、`Add("C")` する。`C` は、登録した `C` の `SceneResource` で、先に Ready になった同じ `P` の個体の子として Ready になる。作られない事だけを見ると、一覧に無い子を表から落とす実装も通る。

**AC4（S1・N2）番号は親が先、兄弟は登録の順。破棄済みの親は無い物とする。**

- `P` の一覧が `X`、`Y` の順（どちらも `NecessaryAlways`）、登録が `Y`、`P`、`X` の順なら、Scene は `P`、`Y`、`X` の順に作られる。
- `C` の親 `P` が破棄済みで、`P` の親の欄が `C` を指していても、`C` は親の無い Scene として Ready になる。`P` は作られない。

**AC5（N3）読む時期は変わらない。**

- 循環した定義で Director を作っても、最初の `Add` の前の `Find` は null を返し、名前での `Remove` は `None` で終わる。どちらも例外を投げない。
- 循環で拒まれた後に定義を直すと、同じ Director の次の `Add` が、求めた名前の Scene を Ready にする（既存の `EveryAddIsRefused_UntilTheParentsAreFixed`）。
- 循環していない定義で `Find` と名前での `Remove` を呼び、その後に定義を循環させると、最初の `Add` は拒む。問い合わせの時に読んでいない事を示す。
- 一度 Ready になった後に定義を循環させても、同じ Director の次の `Add` は受理され Ready になる。

**AC6（S3）責務が分かれている。** 差分を読んで次を確かめる。

- `SceneKernelHost` に、親の鎖をたどる処理、`LoadType` を読む処理、番号を付ける処理が無い。
- `SceneProjection` と、ほかの寿命の側の code は `LoadType` を直接比べない。`ReportFailure` は、`LoadType` と種類の対応を `SceneDefinitionReader` に聞く。`node.Add == null` の条件は残す。
- 逐次の子の失敗の log は、出る条件・文・種類・回数が今と同じである。

  | 場面（`I` は `P` の一覧に在る `IncrementalAlways` の子） | log |
  |---|---|
  | `Add("P")` が自動で作った `I` が失敗する | `Incremental load failed: I: …` が Error で 1 回 |
  | 何も無い Director に `Add("I")` し、`I` の PreLoad が失敗する | その例外が Exception で 1 回。`Incremental load failed` は出ない |
  | `Add("P")` が自動で作った `I` のロードを止め、`I` の `LoadType` を `OnDemand` に書き換えてから、ロードを失敗させる | 出ない |

  `node.Add == null` を落とすと、2 行目は `Incremental load failed` に置き換わる（同じ例外は 1 回しか log に出さないので、2 回にはならない）。中核が持つ種類で見ると、3 行目で今は出ない log が出る。
- `SceneKernelHost` は、読んだ結果を 1 つの object として持ち、中核の生成が済んだ後にだけ、結果と中核を欄へ置く。
- `SceneKernelHost` の `Add`・`Find`・`NodeOf` は、表の引き方だけが変わり、検査の順と例外は変わらない。
- `Kernel/` の file、公開 API、asmdef に差分が無い。`Kernel/` から `UnityEngine` と `SceneResource` を参照しない。
- Architecture 05 章の file の一覧に新しい file が在り、`SceneKernelHost` の説明が今の責務と合う。

**AC7（S1・S2）同じテストが、変更の前と後の両方で通る。** テストだけを足した commit（以下 T）と、実装の head（以下 H）で、§5 の filter が全部 `Passed` になる。T から H までの差分に、次の **照合対象** の file が無い（新しい file は `.meta` を含む）。

| 照合対象（`unity/Assets/OneStarMaker/Tests/` の下） | 理由 |
|---|---|
| `Scene/` の `SceneDefinitionCycleTests.cs`、`SceneDefinitionReadTests.cs`、`SceneDemandTests.cs`、`SceneInstanceContractTests.cs`、`SceneBoundChildTests.cs`、`SceneDirectorCloseTests.cs`、`SceneFailureReclaimTests.cs` | filter が選ぶ 7 class |
| `Scene/` の `SceneDirectorTestBase.cs`、`SceneOperationTestBase.cs`、`Helpers/`、`TestDoubles/`。`AssetManagement/` の `FakeAssetBackend.cs` | 7 class が使う基底、fixture、偽の実装 |
| `OneStarMaker.Tests.asmdef` | テストの assembly の参照と条件 |

- 不合格の例: H で文か順が変わり、テストの期待値を H に合わせて直した。T では赤になるので、変更しないことの証拠にならない。
- レビューでテストを直した時は、移す前の製品 code に直した後のテストを載せた commit を新しい T とし、T と H の run を取り直す。`develop` の取り込みで照合対象が変わった時も同じにする。照合対象の外のテストが変わっただけなら、取り直さない。

### 判定と停止

- 判定定義: AC1〜AC7 を全部満たせば GO。1 つでも満たさなければ NO-GO。
- 停止規則: 最低条件を満たし、問いに致命的な反証が無ければ終わる。最低条件が未達のまま終わらない。
- ここでは答えない問い: 同じ identity の別の object を Generate の時に拒むか（[Scene System 計画](SCENE_SYSTEM_PROGRAM.md) の SS-5「後続の入力」）、読み込んだ Scene の表現の管理（上位計画の R3）。
- スライス分割の判断: 分けない。変更の理由は「定義の読み方を寿命から分ける」の 1 つで、別の問いの判定に使う条件は無い。
- A3 後の例外承認: なし
- 決定記録: なし
- 未決事項: なし

### 本文へ転記した実装制約

- 新しい型は `internal`。公開 API と asmdef の参照を変えない。Unity の参照を読むのは `KernelHost/` までで、`Kernel/` へ持ち込まない。
- `SceneResource` は破棄されうる `UnityEngine.Object` なので、`== null` / `!= null` で判定し、`?.`・`??`・`is null`・`ReferenceEquals` を使わない。
- 新規・編集する `.cs` は先頭に `#nullable enable` を置く。Unity 側の C# で `record` を使わない。
- `SceneState` の値と順序、`SceneLifecycleManager` が状態を変える責務に触れない。
- テストで `Task.Delay` / `Thread.Sleep` を使わない。path は repo の予算（`tools/path-budget.json`）に従う。

## 3. 責務マップ

`H` = `unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/KernelHost`、`T` = `unity/Assets/OneStarMaker/Tests/Scene`。

| file | 責務と変更理由 | 所有・依存・テスト境界 | 行数（今 → 予想） |
|---|---|---|---|
| `H/SceneDefinitionReader.cs`（新規） | 登録された定義を検査し、名前の索引・資源の列・中核の定義を一組で返す。定義の読み方を変える時だけ直す | static で状態を持たない。`SceneResourceMap`・`SceneResource`・`KernelDefinitions` に依存し、中核の実行・段・通知を知らない。同じ file に、返す値の型 `SceneDefinitions`（作った後は変わらない）を置く。`LoadType` と種類の対応は 1 つの static な関数にし、表作りと `SceneProjection` の両方が呼ぶ。定義の規則（Policy）で、Unity の参照を読める境界なので Host と同じ folder・namespace に置く | 0 → 150 |
| `H/SceneKernelHost.cs` | 公開の要求と中核の橋渡し、中核の生成と保持 | `SceneDefinitions` と中核を持つ。寿命は今と同じで、Director と一緒に捨てられる | 486 → 390 |
| `H/SceneProjection.cs` | 効果を公開の事実へ写す。失敗の log の条件のうち、`LoadType` の比較だけを、上の関数の答えの比較に替える | 同じ folder の型を 1 つ参照する。読む時点は今と同じ | 495 → 495。500 行に近いが、責務も行数も増えないので分けない |
| `T/SceneDefinitionCycleTests.cs` | AC1・AC2・AC5。何を循環とするか | 偽の factory と偽の実体の供給元。Unity の Scene は読まない | 132 → 270 |
| `T/SceneDefinitionReadTests.cs`（新規） | AC3・AC4 と、AC6 の log。読めた定義がどう動くか | 同上。`SceneOperationTestBase` の待ちを使う | 0 → 290 |
| `unity/Assets/Docs/Architecture/05-scene.md` | §5.1 の file の一覧に 1 行足し、`SceneKernelHost` の行を直す | — | 2 行 |
| [Scene System 計画](SCENE_SYSTEM_PROGRAM.md) の SS-5「後続の入力」 | 分ける判断とこの計画への参照。Phase A で記入済み。Phase D でこの file を消す時に、参照を結果へ替える | — | 1 行 |

- **読み取りと Host を分ける理由:** 変更の理由（定義の規則か、寿命の橋渡しか）、依存（map だけか、中核・段・写しか）、失敗の仕方（要求を例外で拒むか、個体の結果になるか）が違う。
- **`SceneDefinitions` を 1 つの object にする理由:** 番号は 3 つの表で同じ物を指す。別々に渡すと、片方だけを置く誤りが書ける。口は「名前から番号」「番号から `SceneResource`」「中核の定義」の 3 つだけにする。
- **循環の検査と表作りを同じ型に置く理由:** 表作りは親へ再帰するので、検査が先に済んでいる事に依る。分けると、検査を飛ばして表を作る呼び方ができる。公開する入口は 1 つにし、中で検査を先に呼ぶ。
- **log の条件を中核の種類に替えない理由:** 中核の種類は最初の要求の時の値で、今の log は失敗した時点の値を見る。替えると log の出方が変わり、リファクタの範囲を出る。対応だけを共有すれば、今の挙動のまま、対応を直す所が 1 つになる。
- **interface を作らない理由:** 実装は 1 つで、差し替える利用者が居ない。
- **読み取りだけの単体テストを足さない理由:** 新しい型は internal で、テストから直接呼べる。ただし T の時点には無いので、直接呼ぶテストは変更の前後の比較に使えない。AC1〜AC5 は、偽の実体だけで全部を `Add` から通す。同じ規則を 2 か所に書くと、片方だけが古くなる。

## 4. 実装計画

1. **テストを先に足す（commit T）。** §5 の表の新しいテストを足す。製品の code は触らない。§5 の filter を流し、全部通ることを確かめる。
2. **分ける（commit H）。** `SceneDefinitionReader` を足し、Host と `SceneProjection` を替え、05 章を直す。テストは変えない。同じ filter を流す。
3. T と H の SHA を §6 に書く。`pwsh tools/contract-audit.ps1` と `pwsh tools/docs-audit.ps1` を通し、PR へ push する。T と H は 2 つの commit のまま公開する（AC7 の照合に使う）。

テストの作り方:

- 定義は `SceneTestHelper` で作る。親の一覧に載せない子は `CreateSceneResource` に親だけを渡し、載せる子は `AddChild` も呼ぶ。`AddChild` は子の親の欄も書き換えるので、一覧にだけ別の object を載せる行では、載せた後に子の親の欄を確かめる。
- どの object が使われたかは、factory が受け取った `SceneResource` を `Is.SameAs` で見る。作られた順は `FakeSceneFactory.OnCreated` で記録する。
- `C` の実体のロードは `SceneLoadGates` で止める。`P` が Ready にならない事は、`C` のロードが始まったのを待ってから、`HoldAsync` で見る。gate を開けた後に `P` が Ready になる事も見る。
- `LoadType` の書き換えは、`SceneAssetDescription` の欄 `_loadType` を、テストの中の reflection で書く（`SceneTestHelper` が作る時と同じ方法）。ロードの失敗は、止めた gate を例外で終わらせて作る。予期しない Error と Exception の log はテストを落とすので、「出ない」はそのまま検査になる。片付けの終わりまで待ってから終える。
- 破棄済みの親は、map を作った後、最初の `Add` の前に `Object.DestroyImmediate` で破棄する。破棄しなければ循環として拒まれる事も、同じ定義で示す。
- 新しいテストは、H で足す型を使わない（使うと T で compile できない）。新しい `.meta` は T に入れる。

Phase A へ戻す条件:

- T の時点で、AC1〜AC5 と AC6 の log の期待と今の挙動が違う。期待を黙って直さず、差を記録して戻す。
- 公開 API、asmdef、`Kernel/` の変更か、計画に無い型が要る。
- 分けることで、例外の型・文・順序か、Scene の作られる順を保てない。

## 5. テストとレビュー計画

- 起点 `-Filter`（T1 と判定 C で共通）:

  ```text
  OneStarMaker\.Tests\.SceneSystem\.(SceneDefinitionCycleTests|SceneDefinitionReadTests|SceneDemandTests|SceneInstanceContractTests|SceneBoundChildTests|SceneDirectorCloseTests|SceneFailureReclaimTests)\.
  ```

  `SceneFailureReclaimTests` は、逐次の子の失敗の log が出る 2 件を含む。その前の 4 class は、Host の変わる member（`Add`・`AddChild`・`Find`・`Remove`・閉鎖）と 3 つの `LoadType` を、普通の定義で通す。

- 判定必須テスト: 判定の担当が、T と H のそれぞれで上の filter を 1 回ずつ流す（計画の回数は 2 回）。実装の担当が §4 で流す 1 回ずつは、判定の証拠にしない。XML で 7 つの class が全部 1 件以上あること、T と H のテストの完全名の集合が同じこと、全部 `Passed` であることを見る。

| 受け入れ条件 | テスト | これで落ちる誤り |
|---|---|---|
| AC1 | `SceneDefinitionCycleTests.EveryAddIsRefused_UntilTheParentsAreFixed`（既存の 5 つの形）、`…Message_ListsOnlyTheCycle`、`…Message_NamesTheFirstRegisteredCycle` | object で比べる。始点に戻った時だけ循環とする。検査を表作りに混ぜる。鎖の全部を文に出す。循環の終わりの名前を落とす |
| AC2 | `…SameIdentityInDifferentChains_IsAccepted`（2 つの登録順）、`…UnregisteredParent_BecomesTheRoot`、既存の `…AnotherObjectWithTheSameIdentity_WithoutACycle_IsNotRefused` | 登録をまたいで名前で親をたどる。登録に無い親を拒むか捨てる。登録済みの object を親の object より優先する。索引と資源の列がずれる |
| AC3 | `SceneDefinitionReadTests.ChildKind_FollowsTheLoadTypeAndTheParentsList`（8 行） | 一覧に無い子を表から落とす。一覧を見ずに `LoadType` だけで決める。identity で一覧を探す。子が指す親でなく、登録された親の一覧を見る |
| AC4 | `…Siblings_AreCreatedInRegistrationOrder`、`…DestroyedParent_IsTreatedAsNone` | 一覧の順で番号を付ける。子を親より先に並べる。破棄済みを `is null` で見る |
| AC5 | `SceneDefinitionCycleTests.QueriesBeforeTheFirstAdd_DoNotReadTheDefinitions`、`…DefinitionsAreNotReadAgain_AfterTheFirstSuccess`、AC1 の既存のテスト | 読み取りを問い合わせから呼ぶ（例外を握る物も含む）。毎回読み直す。失敗を覚える |
| AC6 | 差分のレビュー、`contract-audit`、`docs-audit`。log は、1 行目が既存の `SceneFailureReclaimTests.IncrementalChildFault_DoesNotFailParent`・`…IncrementalChildPreLoadFault_DoesNotFailParent`、2 行目が `SceneDefinitionReadTests.RequestedIncrementalChildFailure_LogsTheExceptionOnly`、3 行目が `…IncrementalChildChangedToOnDemandWhileLoading_FailsWithoutTheLog` | 寿命の側に読み取りの一部を残す。`node.Add == null` を落とす。log の条件を中核が持つ種類で見る |
| AC7 | T と H の限定 run の XML の照合と、T から H までの差分に AC7 の照合対象が無いこと | 期待値を新しい挙動に合わせる |

- 誤った実装の patch: 使わない。移す処理は約 100 行で、同じテストを移す前の code でも通す。表の誤りは、どれも観測する値（文、object、作られた順、Ready の有無）が直接変わる。
- offline .NET の証拠の出所: なし。`Kernel/` を変えないので、中核の探索（`tools/SceneKernelOfflineTests`）は流さない。
- 15 分以上の実行: なし。Unity の限定 run は、実装と判定の合計で 4 回になる。1 回は数分と見込む（未測定）。実装の 2 回で、4 回の合計が 15 分以上になると分かったら、判定の担当が見込みを記録し、上の 2 回の範囲で流す。
- 全回帰ゲート: `流さない`
- Player・Play の確認: 行わない。読む時期も、読んだ後に通る経路も変わらない。
- 操作・実行時・目視条件の検証経路: 対象なし。動作確認も対象なし。
- 人間の判断が必要な条件: なし
- 高コスト証拠: なし
- 判定 C の照合 script の方式: なし
- 機械検査: `contract-audit`、`docs-audit`、PR の CI
- A0/A1 主担当・モデル・ベンダー: Claude Opus 5.6（Anthropic）
- 独立レビュー・証拠の監査: `省略`（`risk: normal`）。発見 C と判定 C は、実装と別の session が行う。

### 5.1 A2 の独立レビューと A3 の採否

`risk: normal` の規則どおり 2 件を、互いの指摘を渡さずに行った。どちらも主担当と同じ系列のモデル（Claude Opus 5.6、Anthropic）の別の文脈なので、共通の盲点がありうる。

- **構造と実行可能性**（入力: base `edfa28adf136ffc4d3981fa5009de27129f27c8d` の clean な checkout と、初稿の sha256 `9f039987f6aa758f403fccb059d760158c6a84a39d9513b5f2a2179b0b1f72bc`）: 阻害の指摘は無い。AC1〜AC5 の期待は今の code と全部一致した（読んで確かめた。テストは流していない）。
- **目的**（入力: §1 の目的と利用者の原文だけ。sha256 `1ae89bbded4c371ae882a24b64ee3fd1d263d2f6c37b3f808d2683b24d35c761`）: 初稿に無い保証が 2 つあった。作らない物の一覧は初稿と食い違わない。

| 指摘 | 採否 | 反映 |
|---|---|---|
| 始点に戻った時だけ循環とする実装が、全部のテストを通る | 採用 | N1、AC1 の登録に無い object で閉じる形 |
| 親の名前が登録に無い定義を拒む実装が、全部のテストを通る | 採用 | N2、AC2 |
| 問い合わせで読み、例外を握る実装が、全部のテストを通る | 採用 | N3、AC5 |
| 上位計画が求める SS-5 への記録が責務マップに無い | 採用 | §3。記録はこの統合案で行った |
| 「文は完全一致」が既存のテストと合わない / 「見るテストが無い」が言い過ぎ / 新しい file の種別と置き場所の理由が無い | 採用 | §2、§1、§3。既存のテストは書き換えない |
| 不備が複数ある時に、どれが出るか（目的） | 採用 | AC1 の循環が 2 つの例 |
| 寿命の側に、同じ規則の写しや再解釈を残さない（目的） | 採用 | `SceneProjection` が `LoadType` を読み直していた。S3、AC6、§3 |
| 読み方を、Scene を動かさずに単独で確かめられる（目的） | 不採用 | 新しい型はテストから直接呼べる形になる。直接呼ぶテストは、変更の前後の比較に使えないので足さない（§3） |

- **構造の再確認**（入力: 同じ checkout と、上の採用を反映した版の sha256 `717c12e52e82410388701a99ef77c6f6e3a8ab5bda64f6b5293b0e8a53a01912`。同じ担当が修正差分だけを読んだ）: `SceneNode` と `SceneProjection` の変更は初稿に無かったので行った。7 件は解消し、阻害の指摘は無い。`node.Add == null` を残すと明記する事と、「必ず一致する」の条件を書く事の 2 件を採用した（§1、AC6、§3）。この版の `SceneNode` に種類を持たせる案は、下の外部計画レビューで取りやめた。
- A3 統合担当: 主担当。目的と利用者の文は変えていないので、目的レビューのやり直しは要らない。
- **外部計画レビュー 1 巡目**（[PR #424](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/424#pullrequestreview-6581076644)、読んだ head は `696f7d1588dce6e1692b933acb2f0a0a0f722b9e`）: 3 件とも code で確かめて採用し、revision 2 に反映した。

| 指摘 | 採否 | 反映 |
|---|---|---|
| ロード中に `LoadType` が書き換わると、計画の実装は今は出ない log を出す。今の log を保つか、仕様変更として承認するかを決める | 採用。今の log を保つ | 中核の種類を使う案をやめ、`LoadType` と種類の対応だけを共有する（S3、AC6、§3）。log の例を足した |
| `C` が作られない事だけを見ると、一覧に無い子を表から落とす実装が通る | 採用 | AC3 に、その後の `Add("C")` を足した |
| 名前で `Add` した逐次の子の失敗を見ていない。「2 回」という説明も違う | 採用 | AC6 の log の表とテスト。説明は「置き換わる」に直した |

- 構造の再レビューはしない。1 件目の反映は、初稿に無かった `SceneNode` の変更を取り消して、関数の呼び出し 1 つに置き換えるもので、所有者・寿命・公開面は変わらない。修正差分は外部計画レビューの 2 巡目が読む。
- **外部計画レビュー 2 巡目**（[PR #424](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/424#pullrequestreview-6581091158)、読んだ head は `0694e992bc386d00b7aa09499c90bd991b12bd77`）: 1 巡目の 3 件は解消し、凍結を妨げる指摘は無い。
- **凍結の前の `develop` の取り込み**（`b817595b7fedf7899c94f7b1d9ff2dd908625cfa`、DebugStudio の DS-R3）: 変わったのは `tools/DebugStudio/` と `docs/` だけで、§3 の対象 file と AC7 の照合対象は変わっていない。A0〜A2 で `edfa28adf136ffc4d3981fa5009de27129f27c8d` を読んで確かめた事実はそのまま使える。implementation base は取り込んだ commit に改めた。計画の中身は変えていない。

## 6. Phase B 実装結果

- 実装: 循環の検査、番号付け、`LoadType` と子の種類の対応を `SceneDefinitionReader` へ移した。読んだ結果は `SceneDefinitions` の 1 つの object で、`SceneKernelHost` はそれと中核の生成・保持だけを持つ。`SceneProjection` の失敗の log は、対応を `SceneDefinitionReader.KindOfLoadType` に聞く。見るのは今までどおり失敗した時点の値で、`node.Add == null` の条件は残した。05 章の file の一覧を合わせた。公開 API、asmdef、`Kernel/` は変えていない。
- T（テストだけの commit）: `f1b408872dfbc6ad042ef9ba0f86a91b35b9ac4a`
- 分ける commit: `3ffb82541ba962d6caf6f047853f8d42c0826cc8`
- H（implementation head。分ける commit に `develop` を取り込んだ commit）: `8338cf8895c9fbc351e013aef4c5eada213999f0`
- T から H までの差分に、AC7 の照合対象の file は無い。

| run（§5 の filter、描画なし） | 結果 |
|---|---|
| T | 103 件が Passed。step は `passed`、exit 0。自然終了。約 1 分 20 秒 |
| 分ける commit | 103 件が Passed。step は `passed`、exit 0。自然終了。約 1 分 25 秒 |
| H | 103 件が Passed。step は `passed`、exit 0。自然終了 |

- 7 つの class の件数は 3 つの run で同じ（`SceneDefinitionCycleTests` 14、`SceneDefinitionReadTests` 13、`SceneDemandTests` 20、`SceneInstanceContractTests` 11、`SceneBoundChildTests` 7、`SceneDirectorCloseTests` 4、`SceneFailureReclaimTests` 34）。完全名の集合も同じ。
- 分ける commit の run は `2c7b6948a8776e311778cfa020f626ade151f2e7` で流した。その後に `docs/README.md` の 1 行だけを同じ commit に足したので、run の版との差はこの 1 file だけで、テストの入力ではない。
- **`develop` の取り込み（Phase C の前。owner の指示）:** `8408aa08f8984c2a7fcadfa0336bad1c91c95731` まで取り込み、implementation base もその commit に改めた（前は `b817595b7fedf7899c94f7b1d9ff2dd908625cfa`）。入ったのは UI のスパイク（PR #425）と CI の Harness の範囲（PR #423）で、衝突は無い。§3 の製品の code・テスト・05 章は取り込みの前と同じ内容で、AC7 の照合対象も変わっていないので、T は作り直さない。統合した版で通る事を確かめるため、H で filter をもう 1 回流した。計画の「実装と判定の合計で 4 回」は 5 回になるが、判定の 2 回は変わらない。
- **外部実装レビュー:** 取り込みの前の head `bafdb2da7178545b0dc4cff50401022ec1b95306` を読み、修正を要する指摘は無い（2027-01-01T05:11:35Z）。Unity のテストの再実行と XML の照合はしていないと書かれている。
- T の期待は、足したテストの全部で今の挙動と一致した。期待を直した物は無い。
- 移した処理は、引数と戻り値の形、`LoadType` の変換を関数に出した所を除いて、元の本文と同じである。
- 行数: `SceneDefinitionReader.cs` 137、`SceneKernelHost.cs` 486 → 394、`SceneProjection.cs` 495 → 494、`SceneDefinitionCycleTests.cs` 132 → 292、`SceneDefinitionReadTests.cs` 268。
- HANDOFF との差（B 適応。条件も責務の配置も変えない）: `docs/README.md` の「実装は未着手」を外した。事実でなくなるため。
- 機械検査: `contract-audit` は違反なし。`docs-audit` はエラー 0 件、警告 7 件、取り込みの後は 8 件（どれも他の作業文書）。
- 未実行: 判定 C の run、全回帰（流さない計画）、Player・Play（行わない計画）。
- Phase B 担当・モデル・ベンダー: 新しい session、Claude Opus 5.6（Anthropic）。A の主担当と同じ系列なので、共通の盲点がありうる。

### 動作確認

対象なし（§5）。

## 7. Phase C

### 発見 C（2027-01-01）

- 読んだ物: implementation base から H までの完全な差分、T、`SceneDirector` などの呼び手の必要な範囲。Unity は起動していない。
- 現在の問いを阻害する指摘: なし。後続スライスの入力: なし。
- 契約との照合: N1〜N3、S1〜S3、AC1〜AC6、常時契約に適合。AC7 は差分の部分（T から H までに照合対象の file が無い）だけを確かめた。§5 の「これで落ちる誤り」は、どれも観測する assert が在ると code で読めた。
- 移す前後の突き合わせ: base の Host の該当部分と Reader を機械で比べた。違いは、`_map` を引数にした、static にした、結果を `SceneDefinitions` に包んだ、`LoadType` の変換を関数に出した、`<exception>` の comment を移した、の 5 点だけで、検査の順、例外、偽 null の判定は変わらない。
- 構造適合: §3 の責務マップと一致。行数は §6 のとおり。50% 以上増えた既存の file は `SceneDefinitionCycleTests.cs` だけで、「何を循環とするか」の 1 つの理由にまとまるので非分割が妥当。
- 機械検査: `contract-audit` は違反なし、`docs-audit` はエラー 0 件・警告 8 件（他の作業文書）。
- 未確認: compile とテストの合否（判定 C で見る）。filter が選ぶ既存の 5 class の全文。
- 担当・モデル: 計画にも実装にも関わっていない新しい文脈、Claude Opus 5.6（Anthropic）。同じ系列なので、共通の盲点がありうる。読む範囲の外の §5.1 と PR の本文が目に入ったが、発見 C・判定 C の所見は含まれていない。

### 判定 C（2027-01-01）: GO

- AC1〜AC7、N1〜N3、S1〜S3 を全部満たす。現在の問いを阻害する指摘は無い。後続スライスの入力も無い。
- コマンド: `watch-unity-run.ps1` に §5 の filter（描画なし）。同じ checkout で T → H の順に 1 回ずつ。落ちた run も流し直しも無い。

| | T | H |
|---|---|---|
| step | `passed`、exitCode 0 | `passed`、exitCode 0 |
| XML | root `Passed`、103 件中 103 件 Passed | 同じ |
| 終了 | 自然終了 | 自然終了 |
| 所要 | 76 秒 | 76 秒 |

- 7 class の件数は T と H で同じ（§6 の値と一致）。完全名の集合の差は 0。§5 の表で名指しした 15 のテストは全部 XML に在り Passed。
- 対象の版: run の前後の HEAD が T と H に一致した。どちらの run でも Runtime の assembly が作り直され、`SceneDefinitionReader` は T の版に無く、H の版に在る。
- AC6: 差分と H の code を読んで、各箇条を満たす事を確かめた。
- AC7: T から H までの差分に `unity/Assets/OneStarMaker/Tests/` の file は無い。base と T で `unity/Assets/OneStarMaker/Scripts` は同じなので、T は移す前の製品 code で走った。T から H までには、取り込んだ `develop` の SampleGame の差分も在る。
- 機械検査: `contract-audit` は違反なし、`docs-audit` はエラー 0 件・警告 9 件。
- 受容した失敗: なし。判定必須のうち未実行: なし。検証の後に head が変わった場合の再利用: なし。
- 未確認: 全回帰と Player・Play（計画が行わない範囲）。
- 担当・モデル: 計画・実装・発見 C に関わっていない新しい文脈が、実行と判断を兼ねた。Claude Opus 5.6（Anthropic）。同じ系列なので、共通の盲点がありうる。発見 C の所見は読んだが、判定は自分の run と差分の読みに基づく。

### 全回帰ゲート

- 状態: 流さない

## 8. Phase C'

独立レビュー、証拠の監査とも `省略（risk: normal）`。

## 9. Phase D

未着手
