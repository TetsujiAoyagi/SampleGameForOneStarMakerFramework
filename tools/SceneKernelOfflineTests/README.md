# SceneKernelOfflineTests

Scene の寿命の中核（`unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/Kernel/`）を、Unity を使わずに .NET 8 の上で検査する。中核の source と、既存の `SceneState.cs`・`SceneLifecycleManager.cs` を link して compile する（package は参照しない）。

製品の `SceneDirector` は、この中核を `SceneSystem/KernelHost/` の配線で動かす。この検査は、中核の規則の組が、完了の順の総当たり・契約の例・hook の中の await の地図の全部で期待どおりに振る舞うかを見る。配線が中核の答えのとおりに動くかは見ない（Unity の `Tests/Scene/KernelComparison/` が、同じ台本で両方を動かして比べる）。

## 走らせ方

```powershell
dotnet run -c Release --project tools/SceneKernelOfflineTests/SceneKernelOfflineTests.csproj
```

引数なしで、群 `k2a-wide` の外の全部を流す。`k2a-wide`（33 件）は所要が長いので、`--group k2a-wide` を付けた時だけ流れ、CI にも入らない（`--only` と合わせれば、複数の process に分けて流せる）。流すかどうかは、そのスライスの計画で決める。流す時は 1 件ずつ別の process で、並列にしない（1 件で 3 時間を超えた形が在り、最大の形は空きメモリ 12 GB 以上を要する）。`--only <検査の id>`（繰り返し可）で検査を選ぶ（原因を絞る時と、誤った実装の patch の run だけに使う）。`--group k1a|k1a-incremental|k1a-chain|k1a-grid|k2a|k2a-late|k2a-never|k2a-never-grid|k2a-wide|k3` で検査の群を選ぶ。`k1a` は `key:`・`case:`・`cost:`・`recheck:`・`hazard:`・`explore:`・`k1a-copy:`・`gen-` の検査で、そのうち `explore:incremental` は `k1a-incremental`、`explore:chain`・`explore:chain_plain` と `gen-sync` は `k1a-chain`、`explore:grid_*` は `k1a-grid` に分ける。`k2a` は見限りの検査（`abandon-case:`・`abandon-hazard:`）、`k2a-late` は `abandon-late:` のうち CI に収まる形、`k2a-never` は `abandon-never:` のうち CI に収まる形（`abandon-never:grid_*` は `k2a-never-grid`）、`k2a-wide` は `abandon-late:`・`abandon-never:` の残りの広い形である。`k3` は隔離を解く検査（`reopen:`）である。どの検査もちょうど 1 つの群に入り、群の決まっていない id は例外になる（`Program.cs` の `GroupOf`）。`--list` は選ばれる検査の id だけを出し、検査を流さない（`--group` と合わせて、群の和が引数なしの run と同じかを確かめる時に使う）。

CI は tracked の `tools/<Name>OfflineTests/<Name>OfflineTests.csproj` を自動発見する。SceneKernel は `tools/offline-test-matrix.json` の9群に分けて流す。全部を1つの job にすると遅い runner で30分の上限を越えるため、探索の予算を維持して分割している。`gen-sync` は `k1a-chain` に含まれる。検査を足す時は、その id が入る群を確認する。

実行範囲は PR では merge commit の第1親からの差分、統合先への push では `before` からの差分で決める。SceneKernel の入力はプロジェクト配下のコードとデータ、csproj が指定するリンク先（`Kernel/*.cs`、`SceneState.cs`、`SceneLifecycleManager.cs`、`KernelComparison/Core/*.cs`）、manifest の実行時入力。README などの Markdown は csproj または manifest が明示した場合に入力になる。`Kernel/` 直下の `.meta` や、リンクしない下位の C# だけの変更では SceneKernel を省略する。共通設定や選別器が変わった時と、差分を確認できない時は広く実行する。証拠には対象 SHA で該当 job が実際に流れた結果を使う。

新規プロジェクトは、実行時入力が未レビューの間は毎回流れる。絞り込みを有効にするときは、csproj に出ない読み込み・列挙・リポジトリルートの探索マーカーを `runtimeInputs` に追加する。実行時入力が無ければ空配列を宣言する。読み先や探索の変更は、ローカル C# とリンク先を調べる `tools/offline-test-scope.tests.ps1` の I/O 検査と、読み先だけを変えた選択ケースを更新してレビューする。SceneKernel の生成台本とルート探索の目印は既存の csproj 入力で覆う。

出力は検査ごとに 1 行で、先頭は `PASS`・`FAIL`・`INCOMPLETE`、次に検査の id。`FAIL` の行の次に、違反した検査の記号と反例の手順を出す。最後の行は `TOTAL`（件数と全体の所要の秒）。終了コードは全部が `PASS` の時だけ 0。

`--measure-cost` は、上限の規模（256 個体）の撤去の所要を、5 つの形ごとに暖機 5 回の後の 5 回の中央値と最大で出す。検査ではなく、CI で流さない（runner の速さで結果が変わるため）。

## 出入りの費用と、規模の上限

- 中核は、終わっていない個体だけを持つ。個体が終われば、中核の一覧からも親の子の一覧からも外れ、結果（終わりの理由と、部分木の解放の失敗）は個体の object に残る。だから、同じ Scene の出入りを何度繰り返しても、中核が持つ物と 1 往復で調べる数は増えない（`cost:roundtrip_<形>`）。
- 規模の上限は、**1 回の撤去で閉じる個体 256**（撤去する個体自身と、一緒に閉じる子孫）。1 回の `Remove` の呼び出しの中で全部終わるのは、次の 4 つが揃う時だけである（`cost:limit_<形>`）: 対象が全部 Ready、その `Remove` が保留されない（必須の子への `Remove` は、必須の鎖の上の親が Ready になるまでと、祖先の遅らせた `Remove` が効くまで保留する）、出口の段が全部同期に成功する、通知の受け手から API を呼び足さない。超えた規模は、同じ呼び出しの中で終わる事を保証しない。1 回の呼び出しは規則の適用 10,000 回で一度抜け、port の `ContinueLater` で続きを頼み、`Continue` で続ける（`case:over_limit_continues`）。
- 保証しない事が 2 つ在る。(1) 歩の上限は 1 回の pump 全体で数え、通知の受け手から再入した Add・Remove も同じ数に入る。1 回に閉じる個体が 1 つでも、受け手が出し入れを続ければ上限に達し、残りは続きへ回る。(2) 戻らない段が在れば、`Remove` は未決着の待ち手を返して戻る（Logic など。待たないのは `OnStabled` と、退場してよくなった個体の `ViewIn` だけ）。
- 個体を受ける API（`Remove`・`Abandon`・`AddChild`・`Complete`）と `Withdraw` は、別の中核の個体を `ArgumentException` で断る（`case:foreign_instance_rejected`）。
- 中核が見直すのは、pump の始めは全部の個体、その後は変わった個体と、それを待っていた個体だけである（`Kernel/KernelRecheck.cs`）。選ぶ個体と順は、毎周、全部の個体を見直した時と同じ（`recheck:diff`）。候補と待ち手は pump の間だけ持ち、pump を抜けると空になる（`recheck:clean`）。1 つの親と 255 の子の撤去で個体を見る回数は約 12 万で、毎周全員を見直す形の約 142 万の 9% である（`recheck:looks`）。事実を書く所を足す時は、書いた個体を `Changed` で伝える（伝え忘れると、その個体を待つ個体が同じ pump の中で進まない）。
- 中核の生成引数 `rescanAll`（internal）は、毎周、全部の個体を見直す形で動かす。比べる検査だけが使う。
- 調べた数は `Kernel/KernelScanProbe.cs` の `Look` で数える。中核の繰り返しの本体と、list・配列を端から探すか詰める呼び出しの前で呼ぶ。数えるのは記号 `OSM_KERNEL_SCAN_PROBE` を定義した build だけで、定義するのはこの project だけ（製品の build では呼び出しが消える）。中核に繰り返しを足す時は `Look` も足す。

## 退場の 2 つの規則

- **論理の段の出口（`OnPreUnLoaded`）は、`OnInitialize` が済めば要る。** `OnInitialize` の後に個体が閉じていて `OnLoaded` を始めなかった中断（`Interrupted`）でも走る。`OnInitialize`・`OnLoaded` が自分で例外を投げた失敗（`Failed`）では、個体が先に閉じていても走らない。`LoadCanceled` を書いた個体は、`PreUnloading`・`PreUnloaded` を書かずに `AfterUnloading` へ進む。
- **閉じた個体は、退場してよくなれば（閉鎖の根なら子が全部終わった、根でなければ子孫が全部静か）、`ViewIn` の戻りを待たずに切り離して `ViewOut` を始める。** 切り離した `ViewIn` の戻りは、失敗だけを 1 回記録する（個体が終わった後でも）。退場してよくなる前に戻れば、成功なら `ViewOut` を通り、失敗なら通らない。切り離すのは `ViewIn` だけで、`Logic` は待つ。

## 検査の一覧

| id | 中身 | file |
|---|---|---|
| `key:covers_all_fields` | 探索の鍵が、`SceneKernel`・`KernelInstance`・`KernelNameSlots` の全部の field を辿った | `Program.cs` |
| `key:budget_distinguishes` | 中核と port が同じで、探索の側の残りの予算だけが違う 2 つの状態の鍵が違う | `Program.cs` |
| `key:sync_completion_keeps_notice_choices` | 段が開始の中で同期に完了した歩でも、その後の通知の受け手に Remove・Add・`Dispose` の選択が出る | `Program.cs` |
| `case:<id>`（58 件） | 契約の例。入力列と、先に書いた期待（観測の語彙: API の呼び出し、段の完了と結果、port が受けた効果、`SceneState` の遷移、要求と Remove の結果）。52 件は、1 件ごとに、個体を前から見る中核（生成引数を渡さない既定）と後ろから見る中核の両方で流し、両方が期待と合う時だけ `PASS`（`orders=2`）。残りの 6 件（`foreign_instance_rejected`・`tag_marks_what_the_add_created`・`closed_facts_stop_everything`・`over_limit_continues`・`port_exception_does_not_restart`・`dispose_inside_scope_create`）は、入力列で書けない形を既定の順の中核で 1 回流す。方向ごとに違う期待を持つのは `reentry_follows_creation_order` だけ | `KernelContractCases.cs`、`KernelBoundaryCases.cs` |
| `cost:roundtrip_<形>`（6 件） | 出入りを 1,025 回繰り返しても、中核（と中核の型の static）から辿れる object の数・list と配列の要素の数（2 回目と 1,024 回目の後）と、1 往復で調べた数（2 回目と 1,025 回目）が同じで、生きている個体だけを持つ | `KernelCostChecks.cs` |
| `cost:limit_<形>`（5 件） | 256 個体の親を 1 回の `Remove` で外すと、例外が出ず、戻った時に全部の個体が終わっている | `KernelCostChecks.cs` |
| `recheck:diff` | 乱数の操作の列（API、段の完了、port の中からの再入。木 2 つ × 種 200 × 見る順の 2 方向、1 本 200 操作）を、「変わった個体だけを見直す」中核と「毎周全員を見直す」中核に流し、port が受けた効果の列と終わりの状態が同じ。違えば、木・種・方向と最初の差を出す。列の中で、同じ名前の閉じていない兄弟・遅らせた `Remove` が効く・隔離と見限りの後ろの待ち手・再入の `Add` と `Remove`・切り離した `ViewIn`・解放に失敗した子を待つ親が、どれも 1 回以上起きている | `KernelRecheckChecks.cs` |
| `recheck:clean` | 同じ列で、最外の API を抜けるたびに、見直しの候補・待ち手・仲間の控えが空で、個体に足した欄（`Recheck*`）が既定値。再入の API が戻った時点では見ない。個体は、作られた全部（終わった物を含む）を見る | `KernelRecheckChecks.cs` |
| `recheck:looks` | 1 つの親と 255 の子の撤去で、個体を見た回数が 142,000 以下（後から遅くなった時に落とす） | `KernelRecheckChecks.cs` |
| `hazard:<id>`（15 件） | hook がある Remove を出し、その完了を hook の中で待つ形。期待は「止まる」（L1 の違反が出る。利用者に禁じる待ち）か「止まらない」 | `KernelHazards.cs` |
| `explore:<id>`（57 件） | シナリオごとの状態の全探索。名前つきの 21 件と、3 個の名前の形の総当たり `grid_<形>_<A の種類>_<B の種類>_<予算>` の 36 件。行に状態の数・遷移の数・C1 で比べた遷移の数（`c1=`）・完了しうる段が無い状態の数・世代の上限で打ち切った枝の数・所要・到達の目標の達成（`goals=`）を出す | `KernelScenarios.cs` |
| `k1a-copy:<id>`（36 件） | 契約の例 21 件と await の地図 15 件を台本の語彙に写した物（`KernelComparison/Core/ComparisonCases.cs`）を、中核の adapter で流し、写した期待（`Core/KernelCopyExpectations.cs`）を当てる。台本の写し損ねと adapter の誤りを見る | `Program.cs` |
| `gen-sync` | `KernelComparison/Core/GeneratedCases.cs` が、今の探索から作り直した物と（改行を LF に揃えて）一致する | `KernelScriptGenerator.cs` |
| `gen-reach` | 生成した台本を中核の adapter で再生し、最後の歩が、生成の時に狙った状態・入力・相手に着く | `KernelScriptGenerator.cs` |
| `gen-unfinished` | 台本の数が決めた数と同じで、最後の歩まで出せない台本が名指しの一覧と過不足なく一致する | `KernelComparison/Core/ScriptAgreement.cs` |
| `abandon-case:<id>`（18 件） | 見限りの契約の例。流し方は `case:` と同じ | `KernelAbandonCases.cs` |
| `abandon-hazard:<id>`（15 件） | `hazard:<id>` と同じ形・予算に、見限り 1 回を足す。待っている hook の個体を見限れば、止まる形も含めて全部が流れる | `KernelAbandonCases.cs` |
| `abandon-late:<id>`（CI 14 件、広い形 15 件） | `explore:<id>` と同じ予算に、見限り 1 回を足す。段は必ず戻るので、最後は見限りの無い時と同じ条件（L1）を全部満たす | `KernelAbandonCases.cs` |
| `abandon-never:<id>`（CI 11 件、広い形 18 件） | さらに、1 つの段（`OnStabled` を含む）が永久に戻らない。その個体を見限れば待ち手が 1 つも残らず、残る個体は見限られた個体か Ready の個体だけになる | `KernelAbandonCases.cs` |

| `reopen:<id>`（4 件と、再入の無い `*_plain` の 4 件） | 小さい木（1 個体、親と必須の子、親と必要時の子、次の世代が待つ形）で、`SceneKernel.Reopen` を、効果を渡している途中も含む全部の時点に入れる | `KernelReopenCases.cs` |

状態の検査（どの到達状態・遷移でも見る）は `KernelInvariants.cs` の S1〜S35 と L1・L3、`KernelExplorer.cs` の C1（個体を見る順を前からと後ろからにした 2 つの中核の比較）と E7（同じ入力列を 2 回再生して、同じ鍵と同じ効果の列に着く）、L2（中核が `ContinueLater` を呼ばない。探索と契約の例の規模で 1 回の上限の 10,000 回に達するのは、規則の組が回り続けている時だけである。上限を越える事を名指しで見る例だけが、これを許す）である。判定は偽の port の記録（port が受けた効果と、port が行った段の結果）から行い、中核の内部の値で判定しない（C1 は `KernelSnapshot` で中核の状態を比べ、S29 は中核の一覧を、S30 は個体の object の結果を見る）。失敗の元の個体と段は、port が自分で返した失敗の記録と照らす（S32）。S28 は「退場してよい個体が `ViewIn` の戻りを待っていない」、S29 は「中核の一覧が、終わっていない個体を作った順に並べた物と同じ」、S30 は「個体が終わって決着した `Remove` の結果が、個体に残る結果と同じ（何回 `Remove` しても変わらない。閉鎖で終わった個体も）」、S31 は「scope を残して終わった個体（隔離・閉鎖）にだけ、残した知らせ `ScopeLeftBehind` が 1 回届く」、S32 は「失敗で閉じた効果に、最初に失敗を返した個体と段が付き、ほかの閉じに付かない」、S33 は「閉鎖の呼び出しが、残る個体の終わりと、要求・撤去の決着を全部渡してから戻る」、S34 は「閉鎖では、残った scope の知らせが全部、ほかの効果より先に届く」、S35 は「子が全部終わるまで、個体の後始末（`PreLoadExit`）を始めない」。偽の port は終わった個体の参照も持ち、写しと鍵にはそこから入れる。

## 見限り

`SceneKernel.Abandon(個体)` は、hook が戻らない時に、その個体の結果を待つ側を先に解放する。片付けは変えない。

- 閉じていなければ「失敗」で閉じ、未決着の要求と `Remove` をその場で「見限り」で決着させる。**見限りは「終わった」ではない。** 実体と資源はまだ残りうる。`Remove` の結果は終わりの理由を持たず（`None`）、解放の失敗の欄は、真なら確定、偽なら「まだ分からない」を表す。後で片付けが終われば `InstanceEnded` が普通に出る。
- その個体を待っている、閉じた祖先と撤去の仲間にも及ぶ（`KernelGuards.AbandonmentReaches`）。開いている祖先には及ばず、後で閉じた時に及ぶ。子孫へは及ばない。止まっている個体を指すのは呼び手の仕事である。
- 名前は、見限られた個体が終わるまで受理を拒み、列の後ろで待つ個体を失敗にする。終われば元へ戻る（解放に失敗すれば、今までどおり隔離）。
- 走っている段の完了を待つ事も、片付けの待ちの条件も、見限りの有無で同じである。閉じた祖先は、子が全部終わるまで後始末（`OnAfterUnLoaded` と scope の返却）を始めない。だから、走っている子の `OnAfterUnLoaded` は祖先の資源を使える（見限りが在っても同じ。S35）。
- 足した状態の検査: S24（見限られた個体は閉じている）、S25（見限られた個体に未決着の待ち手は居ない）、S26（印が付くのは、直接見限った個体と、伝播の条件が指す個体だけで、その全部）、S27（受理と拒否の食い違いを両方向で見る。中核からの呼び出しの中で出した要求には当てない）、L3（見限った後も hook の待ちが解けない）。見限りの結果だけは、個体の終わりより前に渡ってよい（S11・S17 の例外）。S25 と、直接見限った個体の S26 は、見限った歩の中で終わる個体を逃さないよう、終わる直前にも見る。
- 静止の時の合否: `abandon-never`・`abandon-hazard` は、止まっている個体（戻らない段か、決着していない待ちを持つ）をまだ見限っていない状態だけを除く。見限ったかどうかは、偽の port が呼び出しの時に記録する（中核の効果で数えると、何もしない `Abandon` が除外に入って通る）。
- hook の待ちは、`abandon-*` では「その hook が出した `Remove` の決着を受けた時」、他の探索では「相手の個体が終わった時」に解ける。前者は待ち手への参照が鍵に入り、状態を細かく分けるので、見限りの探索だけが持つ。

## 隔離を解く

`SceneKernel.Reopen(名前)` は、残った実体が消えたと外が確かめた時に、隔離した名前を空きに戻す。偽の port は、実体が消えたかを見ずに、どの時点でも呼ぶ（中核は実体を知らないので、消えたかを確かめるのは呼び手の仕事である）。

- R1: 空いたかどうかが、port の記録から求めた期待と同じ。空くのは、隔離中で、解放に失敗した個体が終わっていて、閉鎖の前の時だけ。
- R2: 断った呼び出しは、中核の状態も効果も変えない。
- 空いた後の Add が Ready に達しうる事は、到達の目標（`ReadyAfterReopen`）で見る。空けた時に起こす相手が居ない事は、静止の検査 L1（止まったままの個体が無い）が見る。

## 探索器の作り

- 状態は入力の列の再生で作る（中核を複製しない）。各状態を展開する時に、発見の時の鍵と効果の列の hash に再生が着く事を確かめる（E7）。
- 重複を除く鍵は、中核と偽の port の object を、全部の field について reflection で決まった順に辿って作る（128 bit の hash）。欄を選んで書かない。辿れない型（`List<T>` と配列の他の collection、delegate）が在れば例外で止まる。鍵から除く物は次の名指しの一覧だけ（`KernelExplorer.ExcludedOutputFields`）:
  1. `SceneLifecycleManager`: その時の `State` だけを写し、計測の値（`Stopwatch`・経過時間）を入れない。
  2. 偽の port の、出力だけに使う記録: `PortInstance.History`・`StartedStages`・`States`・`AllRequests`・`AllRemovals`・`SlotTakenAt`・`EndedAt`・`AbandonedAt`、`FakeKernelPort.Violations`・`Goals`・`EffectsHash`・`Sequence`・`EffectCount`・`ReactionAbandonWritten`。
- 検査の判定に使う port の状態（処理待ちの段、実体の数、隔離、出口の要る段、`PreUnloading`・`LoadCanceled` を書いたか等）と、探索の側の残りの予算（`FakeKernelPort.Budget`）は鍵に入る。
- 探索は幅優先で、1 段ずつ展開を並列に流し、結果は決まった順に合わせる（状態の数と反例は並列の数に依らない）。
- 再入の探索（`single`・`ondemand_exit`・`required`・`chain`）: 段の開始の中で同期に完了させる（成功・失敗）、`Added` と `SceneState` の効果を受けた時に同期に Remove（受けた個体か、その親）か Add か `Dispose` を呼ぶ、の選択を、選択の点（個体, 点の種類, 段か状態）ごとに分けて全部流す。受け手からの同期の API は 1 歩に 1 回まで（段の同期の完了は、この回数に数えない）。
- 閉じた後に戻った前進の hook の失敗（Δ1）は、どの到達状態でも、記録の効果がちょうど 1 回出る事を見る。撤去は `OnStabled` の戻りを待たないので、個体が終わった後に戻った失敗も含む。閉鎖の後の完了は捨てるので数えない。
- C1 を比べる歩: 再入（受け手からの同期の API、段の開始の中の同期の完了）の在る歩と、それを経路に含む状態からの歩は比べない。事実が pump の途中の時点で入り、結果が個体を見る順（作った順）で決まるためで、そこでは順そのものが規則である（契約の例 `reentry_follows_creation_order`）。再入のシナリオでは、再入の無い経路も、同じ状態に再入の経路が先に着くと比べない（鍵は再入の有無を含まない）。そのため、同じ定義と予算で再入を持たない `*_plain` の 4 件を別に流す。再入を持たないシナリオ（53 件）は全部の遷移で比べ、`c1=` が `transitions=` と違えば `FAIL` になる。
- 閉鎖（`Dispose`）で終わる個体は、出口を走らせず、子と走っている段を待たずにその場で終わる。S2 の前半・S21・始めた段の完了を待つ検査は当てず、閉鎖の後は S12 の「持ち主の居ない実体が無い」と L1 を当てない。`Dispose` を呼んだ時点から、段の開始・取消の依頼・scope の生成・`SceneState` の遷移・`Added` が渡れば S10 の違反で、決着と記録の効果は呼んだ歩の中でだけ渡ってよい。
- 到達の目標（`goals=`）: シナリオが宣言した観測（根の個体の Ready、外された終わり、予算に応じて失敗・隔離・`ReleaseFailed`・取り下げ・閉鎖の決着、子の Ready、シナリオ固有の物）に届かなければ `FAIL`。await の地図は「hook が待ちを出した」と、止まらない物では「待った hook が戻った」を目標にする。初期状態しか見ない探索、鍵が状態を取りこぼす探索、中核の無い状態の探索が `PASS` にならないため。
- 行の `effects=` は、全部の遷移について、根からその遷移までの効果の列の hash を足した値（順に依らない）。待ち手の番号と決着の値を含む。中核の作りだけを変える時に、振る舞いが変わらない事を前の版と比べるために出す。
- 状態の数の上限は 60,000,000（`k2a-wide` の最大の形が約 4,600 万。CI の群の形は 12,000,000 に収まる）。超えたら `INCOMPLETE`。

## 言える事と言えない事

- 言える事: 各シナリオの予算（Add・Remove・取り下げ・前進の失敗・解放の失敗・Dispose・見限り・戻らない段の回数）と世代の上限の中で、どの完了の順でも上の状態の検査が成り立つ。契約の例の入力列で、期待した観測が出る。
- 言えない事: 予算と世代の上限の外（見限りの探索では、2 回の見限り、2 つ以上の戻らない段、再入との組み合わせも外。契約の例の入力列を除く）。4 個以上の名前の形（契約の例の入力列を除く）。配線した `SceneDirector` が中核の答えのとおりに動くか（Unity の `KernelComparison`）。Unity の上の振る舞い（同じ frame の完了の順、unload の失敗の形）。鍵は hash なので、違う状態が同じ鍵になる確率は 0 ではない（128 bit。数千万の状態で無視できる大きさ）。

## 台本の生成

- 生成（`KernelScriptGenerator.cs`）: `single_plain`・`ondemand_exit_plain`・`required_plain`・`chain_plain` の探索で、遷移ごとに種類（入力の種類、相手の `SceneState` と処理待ちの段）を作り、種類ごとに写せる候補で最短、次に入力の列（`Ev.Describe` の列）の辞書順で最小の経路を残す。候補は幅優先の木の経路で、同じ状態に後から着いた経路は含まない。写せる候補: `ScopeRelease` の開始の歩の直後の歩がその `Complete` である（別の入力が挟まらない）経路。台本は UI を付けるので、写しで削るのは `ScopeRelease` の `Complete` だけで、解放の失敗は開始の歩の前の `Arm` にする。作り直しは `--write-generated`。
- 調べる時の引数: `--dump-kernel <台本>`（台本を中核の adapter で流した写し）。検査ではない。
