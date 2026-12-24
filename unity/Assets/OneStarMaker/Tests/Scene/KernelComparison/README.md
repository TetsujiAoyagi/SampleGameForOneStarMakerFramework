# KernelComparison

Scene の寿命の中核（`Scripts/Runtime/SceneSystem/Kernel/`）と今の `SceneDirector` を、同じ台本で動かし、観測を突き合わせる道具（K1b）。中核は製品からまだ呼ばれない。K2 が、配線した Director と旧い Director を同じ台本で比べるのにも使う。

## 作り

| 場所 | 中身 |
|---|---|
| `Core/ComparisonScript.cs` | 台本の語彙（`Add`・`AddChild`・`Remove`・`Withdraw`・`Complete`・`Flow`・`Arm`・`Dispose`）と定義 |
| `Core/ComparisonTrace.cs` | 観測の写し（歩ごと・種類ごとの列）、比べる関数（種類ごとの最初の違い） |
| `Core/KernelDriver.cs` | 中核の adapter、比べる組、変種の組、行の記号の記録 |
| `Core/ComparisonCases.cs` | 写した K1a の契約の例 21 件と await の地図 15 件、K1b の台本、golden の表 |
| `Core/GeneratedCases.cs` | 生成した台本（.NET の program が書く。手で編集しない） |
| `Core/KernelCopyExpectations.cs` | 写した 36 件の期待（.NET の `k1a-copy:<id>` が当てる） |
| `Core/DiffInjection.cs`・`Core/KernelSelfChecks.cs` | 自己検査の材料 |
| `DirectorDriver.cs`・`Gated*.cs` | Director の adapter（`TestableSceneDirector` と、段を握る `SceneBase`・`UIView`・`IAssetManagement` の包み） |
| `KernelComparisonTests.cs`・`KernelComparisonSelfTests.cs` | Unity の test |

`Core/` は Unity・UniTask・NUnit に依らず、`tools/SceneKernelOfflineTests` が同じ source を link する。

## 走らせ方

```powershell
pwsh -NoProfile -File tools/Harness/watch-unity-run.ps1 -Filter 'OneStarMaker.Tests.SceneSystem.KernelComparison' -OutputRoot TestResults/<新しい置き場>
```

生成した台本を作り直す（変種か探索を変えた後。.NET の `gen-sync` が古さを知らせる）:

```powershell
dotnet run -c Release --project tools/SceneKernelOfflineTests/SceneKernelOfflineTests.csproj -- --write-generated
```

## 出力の読み方

XML の test の出力に次の行が出る。

- `K1B <台本> <組> <種類> MATCH`、`K1B <台本> <組> <種類> MISMATCH step=<歩> left=<…> right=<…>`、`K1B <台本> <組> <種類> UNVERIFIED reached=<左>/<右>`: 比べる組ごと・観測の種類ごとの答え。`MISMATCH` は失敗ではなく答えである。
- `K1B-COST <台本> frames=<数> ms=<所要>`: Director の adapter の所要。
- `K1B-DUMP <台本> director`・`K1B-DUMP <台本> today-left`・`K1B-DUMP <台本> default-left`: 比べた写しの全部（答えの行ではない）。
- `K1B-ROW <行> scripts=<数> <台本,…>`: today の変種が表の行を使い、Director と today の両方が到達点に届いた台本。`K1B-ROW <行> EFFECTIVE <台本>`: そのうち、行の Δ を入れた変種が today と違う観測を出した台本。
- `K1B-SELF <id> PASS|FAIL`: 自己検査。`FAIL` なら test も落ちる（道具の不成立）。
- `K1B-Q1 <台本> SAME|DIFF`: 静まりの `Q` を 1 にした時に観測が変わるか（合否に使わない）。

比べる組: `today`（契約の変更 Δ を全部外した変種 対 Director。主の比較）、`default`（既定の中核 対 Director。記録だけ）、`delta-<Δ>`（today にその Δ だけを入れた変種 対 today）。

観測の種類: `stage`・`cancel`・`transition`・`notice`・`lifecycle`・`pending`・`outcome`・`quarantine`・`script`。歩ごとの静まりの時点の写しで、種類ごとに別に比べる。

中核と Director では最初の `PreLoading` の通知時点で状態が違う（Director は遷移前の `None`、中核は遷移後の `PreLoading`）。ここで `notice` が `MISMATCH` になると、後続の違いは答えの行に出ない。各個体の通知の順・その場の状態は両者の `K1B-DUMP` の `notice` 列を歩ごとに比べる。`transition` は状態遷移の列で、通知の順が同じかは分からない。

## 静まり

- 中核: API の呼び出しが戻った時点。
- Director: 歩の後に `UniTask.Yield(Update)` で 1 frame ずつ進め、観測の写しが続けて `Q` frame（既定 3）変わらなければ静まった。600 frame で静まらなければ `UNSETTLED` で test を落とす。

## 段ではない物

- UI を付けない台本の `ViewIn`・`ViewOut`: Director は UIView が無ければ呼ばない。中核の adapter は開始の中で同期に成功させ、記録しない。
- `ScopeRelease`: Director では同期の呼び出し。両方の系で開始の中で同期に終える（既定は成功、`Arm(ScopeRelease の開始, 同期に ReleaseFailed)` が在れば解放の失敗）。`stage` に記録し、`pending` に入れない。台本の `Complete` の対象にしない。
- 実体をロードしていない世代への Director の unload の呼び出し: Director の adapter は握らずにその場で完了させ、`stage` に `PhysicalUnload(空)` と記録する。中核にこの段は無いので、違いとして答えに出る。

## 生成した台本

.NET の program が、today の変種で再入の無い 4 シナリオ（`single_plain`・`ondemand_exit_plain`・`required_plain`・`chain_plain`）を探索し、遷移の種類（入力の種類、相手の `SceneState` と処理待ちの段、その遷移で使った行の記号）ごとに、写せる候補で最短（次に入力の列の辞書順）の列を 1 本選ぶ。候補は探索の幅優先の木の経路である。台本は UI を付けるので、同期の段は `ScopeRelease` だけで、その `Complete` は開始の歩の直後の時だけ削り、解放の失敗は開始の前の `Arm` に写す。写せる候補の無い種類は `GeneratedCases.NotCompared` に理由つきで残る（比べていない）。

`GeneratedTarget` は `シナリオ|入力の種類 相手の段|行の記号|state=<hash>|on=<相手>` で、`state` は最後の歩の直前の中核の状態（`KernelSnapshot`）の hash である。.NET の `gen-reach` は、台本を today の中核の adapter で再生し、全部の歩を出せる事、最後の歩の直前の状態がこの hash と同じ事（写しが入力の順を変えていない）、最後の歩が狙った入力の種類で、その相手（`on=`。`Add` は名前、`AddChild` は `親>名前`、他は世代つきの個体。探索の入力から台本の写しとは別に作る）が同じで、狙った行の記号を使う事を確かめる。狙いが同期の段（`ScopeRelease`）の Complete なら、`GeneratedTarget` の末尾に `|sync=<個体 段.結果 の列>` が付き、最後の歩の中で adapter が終えた同期の段（`KernelDriver.SyncCompleted`）がそれと同じ順で合う事も確かめる（台本では Complete を削り、解放の失敗は `Arm` で与えるため、状態の hash と行の記号だけでは失敗と成功を分けられない）。`gen-sync` は file が今の探索から作り直した物と（改行を LF に揃えて）一致する事を確かめる。

## 比べない物

- log（片付けの例外の記録、閉じた後の hook の例外の記録）。test は `LogAssert.ignoreFailingMessages` を test の中で真にし、TearDown で戻す。
- 同じ歩の中の別の個体の事象どうしの前後。`TraceRecorder.Render` は個体ごとに並べるので、`K1B-DUMP` でもこの前後は復元できない。歩をまたぐ待ちは各歩の `pending` で比べる。
- Add の拒否の理由（中核に理由が無い）。

## 言える事と言えない事

- 言える事: 台本の入力の列と、静まりの時点の観測の種類ごとに、2 つの系が同じか、最初にどこで違うか。
- 言えない事: 台本の外の完了の順（手で書いた台本と生成した台本の外）。生成は再入の無い 4 シナリオの探索からだけで、`Arm` を持つ形は手で書いた台本に限る。静まりの判定で見えない、観測を変えずに何 frame も進む連鎖。log の違い。
