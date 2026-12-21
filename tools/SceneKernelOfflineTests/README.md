# SceneKernelOfflineTests

Scene の寿命の中核（`unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/Kernel/`）を、Unity を使わずに .NET 8 の上で検査する。中核の source と、既存の `SceneState.cs`・`SceneLifecycleManager.cs` を link して compile する（package は参照しない）。

中核は製品からまだ呼ばれない。この検査は、中核の規則の組が、完了の順の総当たり・契約の例・hook の中の await の地図の全部で期待どおりに振る舞うかを見る。今の `SceneDirector` と同じ結果かは見ない。

## 走らせ方

```powershell
dotnet run -c Release --project tools/SceneKernelOfflineTests/SceneKernelOfflineTests.csproj
```

引数なしで全部を流す。`--only <検査の id>`（繰り返し可）で検査を選ぶ（原因を絞る時と、誤った実装の patch の run だけに使う）。`--group k1a|k1b` で検査の群を選ぶ。`k1a` は `key:`・`case:`・`hazard:`・`explore:` の検査、`k1b` はそれ以外（`k1a-copy:`・`explore-today:`・`gen-sync`・`gen-reach`・`row-delta1c`）で、どの検査もちょうど 1 つの群に入る（`Program.cs` の `GroupOf`）。`--list` は選ばれる検査の id だけを出し、検査を流さない（`--group` と合わせて、群の和が引数なしの run と同じかを確かめる時に使う）。

CI は `.github/workflows/offline-checks.yml` の `dotnet-offline-tests` の matrix で、群ごとに 2 つの job（`dotnet-offline-tests (SceneKernelOfflineTests, k1a)`・`(SceneKernelOfflineTests, k1b)`）に分けて流す。全部を 1 つの job で流すと、遅い runner で job の上限の 30 分を越えたためである（探索の予算は減らしていない）。2 つの群の所要はほぼ半分ずつで、`gen-sync` は同じ run の `explore-today` の探索の結果を使うので `k1b` に置く。検査を足す時は、その id の接頭辞がどちらの群に入るかを確かめる。

出力は検査ごとに 1 行で、先頭は `PASS`・`FAIL`・`INCOMPLETE`、次に検査の id。`FAIL` の行の次に、違反した検査の記号と反例の手順を出す。最後の行は `TOTAL`（件数と全体の所要の秒）。終了コードは全部が `PASS` の時だけ 0。

## 検査の一覧

| id | 中身 | file |
|---|---|---|
| `key:covers_all_fields` | 探索の鍵が、`SceneKernel`・`KernelInstance`・`KernelNameSlots` の全部の field を辿った | `Program.cs` |
| `key:budget_distinguishes` | 中核と port が同じで、探索の側の残りの予算だけが違う 2 つの状態の鍵が違う | `Program.cs` |
| `key:sync_completion_keeps_notice_choices` | 段が開始の中で同期に完了した歩でも、その後の通知の受け手に Remove・Add・`Dispose` の選択が出る | `Program.cs` |
| `case:<id>`（21 件） | 契約の例。入力列と、先に書いた期待（観測の語彙: API の呼び出し、段の完了と結果、port が受けた効果、`SceneState` の遷移、要求と Remove の結果）。1 件ごとに、個体を前から見る中核（生成引数を渡さない既定）と後ろから見る中核の両方で流し、両方が期待と合う時だけ `PASS`（`orders=2`）。方向ごとに違う期待を持つのは `reentry_follows_creation_order` だけ | `KernelContractCases.cs` |
| `hazard:<id>`（15 件） | hook がある Remove を出し、その完了を hook の中で待つ形。期待は「止まる」（L1 の違反が出る。利用者に禁じる待ち）か「止まらない」 | `KernelHazards.cs` |
| `explore:<id>`（57 件） | シナリオごとの状態の全探索。名前つきの 21 件と、3 個の名前の形の総当たり `grid_<形>_<A の種類>_<B の種類>_<予算>` の 36 件。行に状態の数・遷移の数・C1 で比べた遷移の数（`c1=`）・完了しうる段が無い状態の数・世代の上限で打ち切った枝の数・所要・到達の目標の達成（`goals=`）を出す | `KernelScenarios.cs` |
| `k1a-copy:<id>`（36 件） | K1b: 契約の例 21 件と await の地図 15 件を K1b の台本の語彙に写した物（`KernelComparison/Core/ComparisonCases.cs`）を、既定の中核の adapter で流し、写した期待（`Core/KernelCopyExpectations.cs`）を当てる。台本の写し損ねと adapter の誤りを見る | `Program.cs` |
| `explore-today:<id>`（57 件） | K1b: `explore:<id>` と同じシナリオを、契約の変更 Δ を全部外した変種（today）で探索する。外すのは下の「変種の除外」だけ | `KernelScenarios.cs` |
| `gen-sync` | K1b: 生成した台本の file（`KernelComparison/Core/GeneratedCases.cs`）が、今の today の探索から作り直した物と（改行を LF に揃えて）一致する | `KernelScriptGenerator.cs` |
| `gen-reach` | K1b: 生成した台本を today の中核の adapter で再生し、全部の歩を出せて、最後の歩の直前の中核の状態が探索の経路と同じで、最後の歩が狙った入力の種類と相手（`on=`）と行の記号に届く。狙いが同期の段の Complete なら、最後の歩の中で adapter が終えた同期の段が、狙いの個体・結果と同じ順で合う | `KernelScriptGenerator.cs` |
| `row-delta1c` | K1b: 行の記号 `Δ1.c` を、必須の子が親を待った時だけ記録する（根への 2 回の Remove では記録しない） | `KernelSelfChecks.cs` |

状態の検査（どの到達状態・遷移でも見る）は `KernelInvariants.cs` の S1〜S23 と L1、`KernelExplorer.cs` の C1（個体を見る順を前からと後ろからにした 2 つの中核の比較）と E7（同じ入力列を 2 回再生して、同じ鍵と同じ効果の列に着く）、中核の pump の 1 回の中の規則の適用の回数の上限（L2、閉じる規則の周と進める規則の歩の和で 10,000 回）である。判定は偽の port の記録（port が受けた効果と、port が行った段の結果）から行い、中核の内部の値で判定しない（C1 だけは `KernelSnapshot` で中核の状態を比べる）。

## 探索器の作り

- 状態は入力の列の再生で作る（中核を複製しない）。各状態を展開する時に、発見の時の鍵と効果の列の hash に再生が着く事を確かめる（E7）。
- 重複を除く鍵は、中核と偽の port の object を、全部の field について reflection で決まった順に辿って作る（128 bit の hash）。欄を選んで書かない。辿れない型（`List<T>` と配列の他の collection、delegate）が在れば例外で止まる。鍵から除く物は次の名指しの一覧だけ（`KernelExplorer.ExcludedOutputFields`）:
  1. `SceneLifecycleManager`: その時の `State` だけを写し、計測の値（`Stopwatch`・経過時間）を入れない。
  2. 偽の port の、出力だけに使う記録: `PortInstance.History`・`StartedStages`・`States`・`AllRequests`・`AllRemovals`・`SlotTakenAt`・`EndedAt`、`FakeKernelPort.Violations`・`Goals`・`EffectsHash`・`Sequence`。
- 検査の判定に使う port の状態（処理待ちの段、実体の数、隔離、出口の要る段、`PreUnloading`・`LoadCanceled` を書いたか等）と、探索の側の残りの予算（`FakeKernelPort.Budget`）は鍵に入る。
- 探索は幅優先で、1 段ずつ展開を並列に流し、結果は決まった順に合わせる（状態の数と反例は並列の数に依らない）。
- 再入の探索（`single`・`ondemand_exit`・`required`・`chain`）: 段の開始の中で同期に完了させる（成功・失敗）、`Added` と `SceneState` の効果を受けた時に同期に Remove（受けた個体か、その親）か Add か `Dispose` を呼ぶ、の選択を、選択の点（個体, 点の種類, 段か状態）ごとに分けて全部流す。受け手からの同期の API は 1 歩に 1 回まで（段の同期の完了は、この回数に数えない）。
- 閉じた後に戻った前進の hook の失敗（Δ1）は、どの到達状態でも、記録の効果がちょうど 1 回出る事を見る。撤去は `OnStabled` の戻りを待たないので、個体が終わった後に戻った失敗も含む。閉鎖の後の完了は捨てるので数えない。
- C1 を比べる歩: 再入（受け手からの同期の API、段の開始の中の同期の完了）の在る歩と、それを経路に含む状態からの歩は比べない。事実が pump の途中の時点で入り、結果が個体を見る順（作った順）で決まるためで、そこでは順そのものが規則である（契約の例 `reentry_follows_creation_order`）。再入のシナリオでは、再入の無い経路も、同じ状態に再入の経路が先に着くと比べない（鍵は再入の有無を含まない）。そのため、同じ定義と予算で再入を持たない `*_plain` の 4 件を別に流す。再入を持たないシナリオ（53 件）は全部の遷移で比べ、`c1=` が `transitions=` と違えば `FAIL` になる。
- 閉鎖（`Dispose`）で終わる個体は、出口を走らせず、子と走っている段を待たずにその場で終わる。S2 の前半・S21・始めた段の完了を待つ検査は当てず、閉鎖の後は S12 の「持ち主の居ない実体が無い」と L1 を当てない。`Dispose` を呼んだ時点から、段の開始・取消の依頼・scope の生成・`SceneState` の遷移・`Added` が渡れば S10 の違反で、決着と記録の効果は呼んだ歩の中でだけ渡ってよい。
- 到達の目標（`goals=`）: シナリオが宣言した観測（根の個体の Ready、外された終わり、予算に応じて失敗・隔離・`ReleaseFailed`・取り下げ・閉鎖の決着、子の Ready、シナリオ固有の物）に届かなければ `FAIL`。await の地図は「hook が待ちを出した」と、止まらない物では「待った hook が戻った」を目標にする。初期状態しか見ない探索、鍵が状態を取りこぼす探索、中核の無い状態の探索が `PASS` にならないため。
- 状態の数の上限は 12,000,000。超えたら `INCOMPLETE`。

## 言える事と言えない事

- 言える事: 各シナリオの予算（Add・Remove・取り下げ・前進の失敗・解放の失敗・Dispose の回数）と世代の上限の中で、どの完了の順でも上の状態の検査が成り立つ。契約の例の入力列で、期待した観測が出る。
- 言えない事: 予算と世代の上限の外。4 個以上の名前の形（契約の例の入力列を除く）。今の `SceneDirector` と同じ結果か（K1b）。Unity の上の振る舞い（同じ frame の完了の順、unload の失敗の形）。鍵は hash なので、違う状態が同じ鍵になる確率は 0 ではない（128 bit。数千万の状態で無視できる大きさ）。
- 契約の例 `ondemand_child_starts_at_parent_active`・`addchild_starts_at_parent_active` は、今の製品と違う事を意図した例（契約の変更 Δ6・Δ7 の印）である。

## K1b の変種と生成

- 変種（`KernelContractVariant`）: `SceneKernel` の `internal` の生成引数で、Δ1・Δ4・Δ5・Δ6・Δ7 を 1 つずつ外す bool と、行の記号の記録の受け手を持つ。既定は全部入り（K1a と同じ）。`explore-today` と生成は全部を外した today で流す（`KernelComparison/Core/KernelDriver.cs` の `Variants.Today()`）。鍵は記録の受け手（`KernelContractVariant.RowRecorder`、`FakeKernelPort.Rows`）を辿らない。
- 変種の除外（today だけ。`KernelInvariants.cs`）: S13 の需要の検査は、群の根が実体のロードを始めた後に需要が 0 になった個体に当てない（Δ1 の (d)。Ready を固定する歩で需要を数える）。需要が 0 になった時点は、偽の port が中核からの呼び出しのたびに port の記録で数えた需要の、在から無への変化で取り、その時点の締切を個体ごとに記録する（`KernelInvariants.TrackDemandLoss`）。Ready の時点の締切では読まない（S13 が当たる個体は自分が群の根で、Ready の時は必ず締切を越えているので、S13 を全部外す事になる）。S5 の後半は、閉じた個体の下の閉じていない子が、締切を越えた群に居て、閉じた個体の部分木に締切を越えた群の Active の前の個体が残る間の前進と滞在に当てない（Δ5 の drain）。他の検査は全部当てる。
- 生成（`KernelScriptGenerator.cs`）: `explore-today` の `single_plain`・`ondemand_exit_plain`・`required_plain`・`chain_plain` の探索で、遷移ごとに種類（入力の種類、相手の `SceneState` と処理待ちの段、その遷移で使った行の記号）を作り、種類ごとに写せる候補で最短、次に入力の列（`Ev.Describe` の列）の辞書順で最小の経路を残す。候補は幅優先の木の経路で、同じ状態に後から着いた経路は含まない。写せる候補: `ScopeRelease` の開始の歩の直後の歩がその `Complete` である（別の入力が挟まらない）経路。台本は UI を付けるので、写しで削るのは `ScopeRelease` の `Complete` だけで、解放の失敗は開始の歩の前の `Arm` にする。作り直しは `--write-generated`。所要は 4 シナリオの探索の分（`explore-today` の行と共用）。
- 調べる時の引数: `--dump-kernel <台本> [default|today|delta-<Δ>]`（台本を中核の adapter で流した写しと、使った行の記号）、`--rows`（台本ごとに today が使った行の記号）。検査ではない。
