# SceneKernelOfflineTests

Scene の寿命の中核（`unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/Kernel/`）を、Unity を使わずに .NET 8 の上で検査する。中核の source と、既存の `SceneState.cs`・`SceneLifecycleManager.cs` を link して compile する（package は参照しない）。

中核は製品からまだ呼ばれない。この検査は、中核の規則の組が、完了の順の総当たり・契約の例・hook の中の await の地図の全部で期待どおりに振る舞うかを見る。今の `SceneDirector` と同じ結果かは見ない。

## 走らせ方

```powershell
dotnet run -c Release --project tools/SceneKernelOfflineTests/SceneKernelOfflineTests.csproj
```

引数なしで全部を流す。`--only <検査の id>`（繰り返し可）で検査を選ぶ（原因を絞る時と、誤った実装の patch の run だけに使う）。CI は `.github/workflows/offline-checks.yml` の `dotnet-offline-tests` の matrix で流す。

出力は検査ごとに 1 行で、先頭は `PASS`・`FAIL`・`INCOMPLETE`、次に検査の id。`FAIL` の行の次に、違反した検査の記号と反例の手順を出す。最後の行は `TOTAL`（件数と全体の所要の秒）。終了コードは全部が `PASS` の時だけ 0。

## 検査の一覧

| id | 中身 | file |
|---|---|---|
| `key:covers_all_fields` | 探索の鍵が、`SceneKernel`・`KernelInstance`・`KernelNameSlots` の全部の field を辿った | `Program.cs` |
| `key:budget_distinguishes` | 中核と port が同じで、探索の側の残りの予算だけが違う 2 つの状態の鍵が違う | `Program.cs` |
| `case:<id>`（15 件） | 契約の例。入力列と、先に書いた期待（観測の語彙: API の呼び出し、段の完了と結果、port が受けた効果、`SceneState` の遷移、要求と Remove の結果） | `KernelContractCases.cs` |
| `hazard:<id>`（15 件） | hook がある Remove を出し、その完了を hook の中で待つ形。期待は「止まる」（L1 の違反が出る。利用者に禁じる待ち）か「止まらない」 | `KernelHazards.cs` |
| `explore:<id>`（17 件） | シナリオごとの状態の全探索。行に状態の数・遷移の数・完了しうる段が無い状態の数・世代の上限で打ち切った枝の数・所要・到達の目標の達成（`goals=`）を出す | `KernelScenarios.cs` |

状態の検査（どの到達状態・遷移でも見る）は `KernelInvariants.cs` の S1〜S23 と L1、`KernelExplorer.cs` の C1（個体を見る順を前からと後ろからにした 2 つの中核の比較）と E7（同じ入力列を 2 回再生して、同じ鍵と同じ効果の列に着く）、中核の pump の歩の上限（L2、10,000 歩）である。判定は偽の port の記録（port が受けた効果と、port が行った段の結果）から行い、中核の内部の値で判定しない（C1 だけは `KernelSnapshot` で中核の状態を比べる）。

## 探索器の作り

- 状態は入力の列の再生で作る（中核を複製しない）。各状態を展開する時に、発見の時の鍵と効果の列の hash に再生が着く事を確かめる（E7）。
- 重複を除く鍵は、中核と偽の port の object を、全部の field について reflection で決まった順に辿って作る（128 bit の hash）。欄を選んで書かない。辿れない型（`List<T>` と配列の他の collection、delegate）が在れば例外で止まる。鍵から除く物は次の名指しの一覧だけ（`KernelExplorer.ExcludedOutputFields`）:
  1. `SceneLifecycleManager`: その時の `State` だけを写し、計測の値（`Stopwatch`・経過時間）を入れない。
  2. 偽の port の、出力だけに使う記録: `PortInstance.History`・`StartedStages`・`States`・`AllRequests`・`AllRemovals`・`SlotTakenAt`・`EndedAt`、`FakeKernelPort.Violations`・`Goals`・`EffectsHash`・`Sequence`。
- 検査の判定に使う port の状態（処理待ちの段、実体の数、隔離、出口の要る段、`PreUnloading`・`LoadCanceled` を書いたか等）と、探索の側の残りの予算（`FakeKernelPort.Budget`）は鍵に入る。
- 探索は幅優先で、1 段ずつ展開を並列に流し、結果は決まった順に合わせる（状態の数と反例は並列の数に依らない）。
- 再入の探索（`single`・`ondemand_exit`・`required`・`chain`）: 段の開始の中で同期に完了させる（成功・失敗）、`Added` と `SceneState` の効果を受けた時に同期に Remove（受けた個体か、その親）か Add を呼ぶ、の選択を、選択の点（個体, 点の種類, 段か状態）ごとに分けて全部流す。受け手から同期の API を出した歩は C1 を比べない（入力の事実が pump の途中の時点に依って入るので、見る順で結果が違ってよい）。
- 到達の目標（`goals=`）: シナリオが宣言した観測（根の個体の Ready、外された終わり、予算に応じて失敗・隔離・`ReleaseFailed`・取り下げ・閉鎖の決着、子の Ready、シナリオ固有の物）に届かなければ `FAIL`。await の地図は「hook が待ちを出した」と、止まらない物では「待った hook が戻った」を目標にする。初期状態しか見ない探索、鍵が状態を取りこぼす探索、中核の無い状態の探索が `PASS` にならないため。
- 状態の数の上限は 12,000,000。超えたら `INCOMPLETE`。

## 言える事と言えない事

- 言える事: 各シナリオの予算（Add・Remove・取り下げ・前進の失敗・解放の失敗・Dispose の回数）と世代の上限の中で、どの完了の順でも上の状態の検査が成り立つ。契約の例の入力列で、期待した観測が出る。
- 言えない事: 予算と世代の上限の外。今の `SceneDirector` と同じ結果か（K1b）。Unity の上の振る舞い（同じ frame の完了の順、unload の失敗の形）。鍵は hash なので、違う状態が同じ鍵になる確率は 0 ではない（128 bit。数千万の状態で無視できる大きさ）。
- 契約の例 `ondemand_child_starts_at_parent_active`・`addchild_starts_at_parent_active` は、今の製品と違う事を意図した例（契約の変更 Δ6・Δ7 の印）である。
