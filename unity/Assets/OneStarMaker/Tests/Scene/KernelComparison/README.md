# KernelComparison

Scene の寿命の中核（`Scripts/Runtime/SceneSystem/Kernel/`）へ配線した `SceneDirector` と、中核だけの駆動を、同じ台本で動かして観測を突き合わせる検査。見つけるのは、配線（`SceneSystem/KernelHost/`）が中核の答えを取り違える・落とす・遅らせる誤りである。中核を正解にするので、中核の規則の誤りは見えない。それは `tools/SceneKernelOfflineTests` の契約の例と探索、公開の結果を見る Scene の test が見る。

## 作り

| 場所 | 中身 |
|---|---|
| `Core/ComparisonScript.cs` | 台本の語彙（`Add`・`AddChild`・`Remove`・`Withdraw`・`Complete`・`Flow`・`Arm`・`Dispose`）と定義 |
| `Core/ComparisonTrace.cs` | 観測の写し（歩ごと・種類ごとの列）、比べる関数（種類ごとの最初の違い） |
| `Core/ScriptAgreement.cs` | 一致の判定、台本の数、最後の歩まで出せない台本の名指しの一覧 |
| `Core/KernelDriver.cs` | 中核の adapter |
| `Core/ComparisonCases.cs` | 手で書いた台本（71 本。写した契約の例 21 本・await の地図 15 本と、足した 35 本）、golden の表 |
| `Core/GeneratedCases.cs` | 生成した台本（330 本。.NET の program が書く。手で編集しない） |
| `Core/KernelCopyExpectations.cs` | 写した 36 件の期待（.NET の `k1a-copy:<id>` が当てる） |
| `Core/DiffInjection.cs` | 自己検査の材料 |
| `DirectorDriver.cs`・`Gated*.cs` | Director の adapter（`TestableSceneDirector` と、段を握る `SceneBase`・`UIView`・`IAssetManagement` の包み） |
| `KernelComparisonTests.cs`・`KernelComparisonSelfTests.cs` | Unity の test |

`Core/` は Unity・UniTask・NUnit に依らず、`tools/SceneKernelOfflineTests` が同じ source を link する。

## 走らせ方

```powershell
pwsh -NoProfile -File tools/Harness/watch-unity-run.ps1 -Filter 'OneStarMaker.Tests.SceneSystem.KernelComparison' -OutputRoot TestResults/<新しい置き場>
```

中核の規則か探索を変えたら、生成した台本を作り直す（.NET の `gen-sync` が古さを知らせる）。本数が変わったら `ScriptAgreement.GeneratedCount` も直す。

```powershell
dotnet run -c Release --project tools/SceneKernelOfflineTests/SceneKernelOfflineTests.csproj -- --write-generated
```

## 合格の条件

- 観測の 9 種（`stage`・`cancel`・`transition`・`notice`・`lifecycle`・`pending`・`outcome`・`quarantine`・`script`）が、全部の歩で一致する。種類を比べから外す設定は無い。拒否は、理由と相手の名前まで比べる。
- 最後の歩まで出せない台本は `ScriptAgreement.Unfinished` と過不足なく一致する。一覧に無い台本が途中で止まれば、両方の系が同じ所で止まっても不合格である。
- Error のログは、台本が失敗させた段ごとに 1 行で、ほかに無い。閉鎖の後の失敗はログしない。

比べない物: 例外の中身、別の個体の間の順、`Priority`・`Context`・進捗。これらは公開の結果を見る test が見る。

落ちた時は、最初に違った歩の `left`（中核）と `right`（Director）と、両方の写しの全部が test の message に出る。

## 静まり

- 中核: API の呼び出しが戻った時点。
- Director: 歩の後に `UniTask.Yield(Update)` で 1 frame ずつ進め、観測の写しが続けて `Q` frame（既定 3）変わらなければ静まった。600 frame で静まらなければ `UNSETTLED` で test を落とす。

## 段ではない物

- UI を付けない台本の `ViewIn`・`ViewOut`: Director は UIView が無ければ呼ばない。中核の adapter は開始の中で同期に成功させ、記録しない。
- `ScopeCreate`: 台本は factory の失敗を持たない。両方の系で同期に成功し、`lifecycle` に `scope` と記録する。
- `ScopeRelease`: 両方の系で開始の中で同期に終える（既定は成功、`Arm(ScopeRelease の開始, 同期に ReleaseFailed)` が在れば解放の失敗）。`stage` に記録し、`pending` に入れない。台本の `Complete` の対象にしない。

## 生成した台本

.NET の program が、再入の無い 4 シナリオ（`single_plain`・`ondemand_exit_plain`・`required_plain`・`chain_plain`）を探索し、遷移の種類（入力の種類、相手の `SceneState` と処理待ちの段）ごとに、写せる候補で最短（次に入力の列の辞書順）の列を 1 本選ぶ。候補は探索の幅優先の木の経路である。台本は UI を付けるので、写しで削るのは `ScopeRelease` の `Complete` だけで、開始の歩の直後の時だけ削り、解放の失敗は開始の前の `Arm` に写す。写せる候補の無い種類は `GeneratedCases.NotCompared` に理由つきで残る（比べていない）。

`GeneratedTarget` は `シナリオ|入力の種類 相手の段|state=<hash>|on=<相手>` で、`state` は最後の歩の直前の中核の状態（`KernelSnapshot`）の hash である。.NET の `gen-reach` は、台本を中核の adapter で再生し、全部の歩を出せる事、最後の歩の直前の状態がこの hash と同じ事（写しが入力の順を変えていない）、最後の歩が狙った入力の種類で、その相手（`on=`。`Add` は名前、`AddChild` は `親>名前`、他は世代つきの個体）が同じ事を確かめる。狙いが `ScopeRelease` の `Complete` なら、末尾に `|sync=<個体 段.結果 の列>` が付き、最後の歩の中で adapter が終えた同期の段がそれと同じ順で合う事も確かめる。`gen-sync` は file が今の探索から作り直した物と一致する事を確かめる。

## 言えない事

- 台本の外の完了の順。生成は再入の無い 4 シナリオの探索からだけで、`Arm` を持つ形は手で書いた台本に限る。
- 同じ歩の中の、別の個体の事象どうしの前後（`TraceRecorder.Render` は個体ごとに並べる）。歩をまたぐ待ちは `pending` で比べる。
- 静まりの判定で見えない、観測を変えずに何 frame も進む連鎖。
