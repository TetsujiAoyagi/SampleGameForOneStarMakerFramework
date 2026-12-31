# Update の活性化: 開始待ちの所属と、Start の失敗の後始末（F03・F04）

## 0. メタデータ

- type: `slice`
- status: `A`
- branch: `plan/update-activation-ownership`
- implementation base commit: `513d7fe248f9`（develop。着手時に最新の develop との差を §3 の file で確かめる）
- implementation head commit: 未固定
- A3 凍結記録: 未凍結
- risk: `high`（登録・開始・解除の契約と、例外の伝播の順を変える）
- owner: リポジトリ所有者
- created: 2026-12-31
- expires: 2027-03-31
- harvest to: `docs/updater/UPDATER_CURRENT_SPEC.md`
- 親の計画: `docs/handoff/OSM_CONTRACT_FIX_PROGRAM.md` の F03・F04（採用済み）。閉じる課題は [#332](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/issues/332) と [#333](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/issues/333)
- Phase A snapshot / Phase B result / evidence bundle / C' blind bundle の取得案内・状態: 未生成
- 引継ぎ票: 次は owner の凍結の判断。凍結の後は Phase B の実装担当。必要な権限は repo の編集と、判定 C での Unity テストの実行。停止規則は §2

## 1. 目的と対象外

### 目的

Update に参加する要素の「開始」が、登録・解除・失敗のどの順でも、登録 1 つにつき 1 つの実行権だけを持つようにする。1 つの要素の開始の失敗が、他の要素の開始と更新を奪わず、失敗した要素の登録も残さないようにする。失敗は、今と同じく呼び出し元と開発者に見える。

### 利用者

OSM を使うゲームの開発者。`OnElementStart` の中から他の要素を登録・解除する code と、`OnElementStart` が投げる code を書く人。画面の操作は無い。

### 対象外

- Update / LateUpdate の例外の隔離（実装済み）と、その記録の形式
- native pipeline・main-thread apply・構造変更の適用が投げた時の扱い（伝播のまま）。`ExecutionConfigurationDispatcher` が途中で投げた時に、同じ回の残りの command が失われる事も含む
- 活性化の gate（Scene の遷移中は止める、全体で 1 つ）の変更
- 失敗した要素の自動再試行、失敗を購読する新しい API
- `UpdateSystemRuntime.Coordinator` へ直接登録した要素が、活性化の要求を立てない事（現状仕様どおり）
- offline .NET の検査 project の新設

### 現況（base `513d7fe248f9`）

次は、`Foundation/UpdateSystem/**` を .NET 8 で compile し（Unity の型は代替。`JobSystemUpdateProcessorBackend` を除く）、使い捨ての console で実行して観測した。Unity では未実行。Host と Driver の行は code の読み取りである。

| # | 操作 | 今の結果 |
|---|---|---|
| E1 | A.Start の中で、同じ層の未開始の B を再登録 | `true`。B の Start は 2 回、2 frame 目から B の Update は 1 frame に 2 回 |
| E2 | A.Start の中で、未開始の B を解除 | `false`。B は開始し、更新される |
| E3 | A.Start の中で、未開始の B を解除してから再登録 | E1 と同じ二重の行 |
| E4 | A.Start が投げる | A の handle が登録表に残る。`UnregisterElement(A)` は `false` を返して片付けず、A を別の層へ登録すると「登録済み」の例外になる。消せるのは `RequestUnregister(handle)` か、同じ層への登録し直しの後の解除だけ |
| E5 | X が開始済み。A（順序 10）の Start が自分を解除し、順序 −1 で再登録してから投げる | X の行が消え、失敗した A が更新される |
| E6 | A.Start が自分を解除してから投げる。解除の予約が適用される前に A を登録し直す | 登録は `true` を返すが、A は開始されない（解除の予約が残っている） |
| E7 | A.Start が自分を解除し、`ApplyStructuralChanges` を呼んでから投げる | 他に動いている要素があれば、その末尾の行が消える。無ければ末尾削除が範囲外を指し、元の例外が `ArgumentOutOfRangeException` に置き換わる |
| E8 | A.Start が投げた frame（code の読み取り） | `UpdaterDriver.Update` が `RunUpdate` に届かず、動いている全要素の Update が 1 frame 飛ぶ |
| E9 | A.Start が投げた後、追加の登録も Scene の追加も無い（code の読み取り） | Host は要求の印を先に消しているので、残りの B は次の印が立つまで開始されない |

原因は 2 つに集まる。

1. **開始待ちの行が、開始の前に所属を失う。** `UpdateLayer.ActivatePendingRegistrations` は全行を配列へ写して `_pendingRegistrations` を空にする。`Contains`・`Unregister`・`TryReorder` は処理中の配列を見ない（E1〜E3）。
2. **失敗の後始末が、位置と成功を仮定している。** 末尾を消し（E5・E7）、解除の予約と登録表を片付けず（E4・E6）、Host と Driver は成功した時だけ正しい順で書かれている（E8・E9）。

製品 code には、`OnElementStart` の中で同じ層の未開始の要素を操作する箇所は見つからなかった（検索の範囲は `OneStarMaker/Scripts` と `SampleGame` の `OnElementStart` の実装 10 個）。今のゲームで E1〜E3 が起きているという主張はしない。E4・E8・E9 は、どれか 1 つの Start が投げれば起きる。

- UC ごとの利用者の入力: `なし`

## 2. 意思決定と受け入れ境界

- このスライスが答える問い: 開始待ちの行を、自分の番が来るまで所属の表に残し、失敗の後始末を handle で行えば、F03 と F04 を同じ 1 つの形で閉じられるか。

### 決めた形

**行は、自分の番が来るまで `_pendingRegistrations` に居続ける。** 配列への写しを持たない。開始の直前に 1 行だけ取り出し、そのまま active へ移す。処理の途中かどうかに関わらず、登録・解除・順序変更・所属の検査は同じ表を見るので、処理中の行のための分岐は 1 つも要らない。

**1 回の活性化が扱う範囲は、登録の通し番号の区間で決める。** 始めた時点の最後の番号を上限とし、Start の中で新しく登録された行（上限より大きい番号）は次の回へ送る。入れ子の活性化は、外側の上限より大きい番号だけを扱う。外側の行を内側が奪わず、内側の終わりで外側の上限へ戻す。この範囲は今の動作と同じである。

**失敗したら、その行だけを片付けて、そこで止めて投げる。** 残りの行は表に居るままなので、戻す処理は要らない。

```csharp
// UpdateLayer（形を示す。変数名と補助 method の切り方は実装で決めてよい）
if (_pendingRegistrations.Count == 0) return 0;   // 今と同じ早期 return を残す。毎 frame 呼ぶ経路がある
// 今と同じく、開始待ちを並び順に並べる
var after = _activationUpTo;          // 外側が扱う上限。外側が無ければ 0
var upTo = _nextSequenceNumber;
_activationUpTo = upTo;
try
{
    while (TryTakeNextPending(after, upTo, out var pending))   // 並び順で最初の、区間に入る行を 1 つ外す
    {
        if (!_elementRegistry.TryGetElement(pending.Handle, out var element)) continue;
        _activeRegistrations.Add(new ActiveElementRegistration(...));
        try { element.OnElementStart(); }
        catch
        {
            RemoveActive(pending.Handle);              // 位置でも通し番号でもなく handle で外す
            _pendingRemovals.Remove(pending.Handle);
            _onStartFailed?.Invoke(pending.Handle);    // Coordinator の RemoveElementIfDetached
            throw;
        }
        activatedCount++;
    }
}
finally
{
    _activationUpTo = after;
    // active を並べ直す（成功・失敗とも）
}
```

- **登録表は Coordinator が片付ける。** Layer は「この handle の Start が失敗した」とだけ知らせる。渡し方は、`ManagedElementFailureLog` と同じく internal の constructor の引数とする。Coordinator は既存の `RemoveElementIfDetached` を渡す。他の層と native が使っていれば残る。`UnregisterElement` は native も外すので使わない。
- **行は handle で探す。** `_activeRegistrations` に同じ handle は 1 行だけある。通し番号は順序変更で付け直されるので使わない。
  - 既知の限界: A.Start が、自分の解除、native への登録、構造変更の適用、再登録、入れ子の活性化の順に行ってから投げると、native が handle を残すので、入れ子で成功した A の行も外れる。managed だけなら適用で handle が変わるので起きない。native を登録する製品 code は無く、このために行の id を足す事はしない。
- **解除を適用した後の再登録は、別の登録である。** A.Start が `UnregisterElement`・`ApplyStructuralChanges`・再登録の後に投げると、新しい登録は残り、次の回で開始される。毎回同じ事をして投げる code は、安定した frame ごとに繰り返す。適用の前の再登録は解除の取り消しで、同じ登録なので、失敗で消える。
- **Host は、活性化が投げたら、印が `None` の時だけ `Reevaluate` を立ててから投げ直す。** Start の中の登録が立てた `Explicit` と、その計測の始点は残す。gate はそのまま効くので、次に開始されるのは「次の安定した frame」である。
- **1 frame の Update 段は Host が持つ。** `internal bool RunUpdateFrame(float deltaTime, float unscaledDeltaTime)` を `UpdateSystemHost` に置き、`UpdaterDriver.Update` と test の `RunDriverFrame` は同じ物を呼ぶ。中身は `try { return ActivatePendingRegistrations(); } finally { Coordinator.RunUpdate(deltaTime, unscaledDeltaTime); }` である。戻り値（gate が開いたか）は Driver は使わず、既存の test が見る。

### 例外を知らせる場所

**同じ frame の `RunUpdate` の後に、元の例外が `UpdaterDriver.Update` から出る。** `finally` で走らせるだけなので、捕まえも包みもせず、object と stack は元のままである。Unity が今と同じく Console と Player.log に 1 件出す。`Coordinator.ActivatePendingRegistrations` を直接呼ぶ側には、今と同じくその場で投げる。

- 飲み込んで記録だけにする案は採らない。`VfxRuntimeHost`、`AppInitializer` の 2 か所、`ReferenceFlightInstaller` は Coordinator を直接呼び、投げられた例外で起動を失敗にしている。飲み込むと、開始できなかった Service を持ったまま起動が成功する。
- `ManagedElementFailureLog` にも出す案は採らない。1 つの失敗が Console に 2 件出る。Start の失敗が `ILogger` に出ないのは今と同じである。
- `RunUpdate` も投げると、後の例外だけが出て、活性化の例外は消える。managed の例外は要素の中に留まるので、起きるのは native と batch の誤りだけで、native を登録する製品 code は今は無い。両方を残す仕組みは、native を製品で使う時に決める。

### 選ばなかった形

- **失敗しても同じ回で残りを開始し、最後に投げる。** 残りの要素の開始が遅れない。代替構成のレビューはこちらを勧めた。採らない理由は 2 つある。1 回で複数の失敗が出るので、2 件目からを届ける別の口（`AggregateException` か、Start 用の失敗の記録）が要る。また、採用済みの program の合格条件は「次の安定フレームで B が一度開始」で、止める形はそれを足す物なしで満たす。
  - 選んだ形の代償: 1 回に 1 件の失敗で止まるので、k 個の要素が失敗すると、後ろの要素の開始は最大で k 回分の安定した frame だけ遅れる。その間に Scene の遷移が始まれば、遷移の終わりまで待つ。遅れた要素の待ちは、計測の行には出ない。多数の失敗が並ぶ使い方が実際に出たら、この選択を見直す。
- **処理中の配列を別に持ち、所属の検査をそこにも広げる。** `Contains`・`Unregister`・`TryReorder`・失敗時の復元・入れ子の全部に、処理中の行の分岐が要る。表を 1 つにすれば全部消える。
- **全部の開始を次の frame へ送る。** 後ろの層への登録が同じ回で開始される現状仕様を壊す（program が除外）。

### 進める最低条件

**不変条件**

| # | 起きてはいけないこと | 崩しうる経路 | 探索した境界 |
|---|---|---|---|
| I1 | 1 つの登録に 2 つの行ができる。Start が 2 回、または 1 frame の更新が 2 回呼ばれる | `Register` が処理中の行を見ない。入れ子が外側の行も扱う | 同じ層・入れ子・解除後の再登録。別の層への登録は `_layerIdsByHandle` が今も拒む |
| I2 | 解除が成功した未開始の行が開始される | `Unregister` が処理中の行を見ない | 直接の解除と、キュー経由の解除を入れ子の `ApplyStructuralChanges` で適用した時 |
| I3 | 失敗の後始末が、失敗していない要素の行を消す。失敗した要素が更新される | 末尾削除。Start の中の並べ替え・解除・構造変更の適用・入れ子の活性化 | E5・E7 と、入れ子で成功した行 |
| I4 | 失敗した要素の、managed だけで使う handle か、解除の予約が残る。登録し直しても開始されない | 登録表と `_pendingRemovals` の片付け漏れ | E4・E6。native が使う handle は残し、その時も解除の予約は残さない |
| I5 | 1 つの Start の失敗で、動いている要素の Update が飛ぶ | Driver の順 | Host の入口から。LateUpdate は別の callback なので今も走る |
| I6 | 失敗の後、残りの要素に次の開始の機会が来ない | Host が印を先に消す | 同じ層と後ろの層の残り。Start の中の登録が立てた印 |
| I7 | 失敗が誰にも見えない、別の例外に置き換わる | 投げ直しの漏れ。後始末の中の例外 | Host 経由と Coordinator 直接の両方。同じ frame の `RunUpdate` も投げた時は除く（「例外を知らせる場所」） |

未確認: Unity の Mono での動作の全部。Driver の `Update` は薄い呼び出しなので test から直接は呼ばず、code の照合で見る。

**成立条件**

- S1: 今の活性化の範囲と順序が変わらない。未処理の層への登録は同じ回、処理済みの層と同じ層への登録は次の回。入れ子の後も外側の位置は独立。
- S2: 失敗した登録は自動では再試行されない。登録し直せば普通に開始される。
- S3: Start の中で未開始の要素の順序を変えて適用すると、同じ回の残りはその順で開始する。

### 受け入れ条件

| # | 条件（合格例） | 不合格例 |
|---|---|---|
| AC1（I1） | A.Start で未開始の B を再登録すると `false`。活性化を 2 回しても B の Start は通算 1 回、Update と LateUpdate は 1 frame に 1 回 | `true` を返す。B の更新が 2 回 |
| AC2（I2） | A.Start で未開始の B を解除すると `true`。B は開始も更新もされず、handle が消える。解除の後に再登録した B は、次の回で 1 回だけ開始する。キュー経由の解除を A.Start の中で適用しても同じ | 解除が `false`。B がその回で開始する |
| AC3（I1・S1） | A.Start が N を同じ層へ登録して入れ子で活性化すると、内側は N だけを開始し（戻り値 1）、外側は続けて B を 1 回だけ開始する。1 つの Start の中で入れ子を 2 回呼んでも、2 回目は B を開始しない。内側で N が投げ、A がそれを捕まえても、外側は B を開始する | 内側が B も開始する。外側が B を飛ばす |
| AC4（I3・I7・S2） | E5 の操作の後、同じ frame で更新されるのは X だけ。E7 の操作の後も X は更新され、他に要素が無くても元の例外が投げられる。E7 で投げる前に再登録していれば、その登録は次の回で開始する。A.Start が入れ子で開始した N（順序は A の後ろ）は、A が投げた後も更新される | X か N が更新されない。A が更新される。`ArgumentOutOfRangeException` になる |
| AC5（I4） | 失敗した A の handle が取れなくなる。A を別の層へ登録し直せて、次の回で開始し、更新される。E6 の操作の後も同じ。native にも登録した A の handle は残り、native の実行は続く。A.Start が自分を managed から解除して native へ登録してから投げても、後で managed に登録し直せば開始する | handle が残る。登録は `true` だが開始されない。native の登録まで消える |
| AC6（I5・I7） | Host の入口で、A が投げた frame に、動いている R の Update がちょうど 1 回走り、その後に A の例外と同じ object が投げられる。A の Update は 0 回 | R の Update が 0 回。例外が出ない |
| AC7（I6） | A が投げた回では、同じ層の後ろの B も、後ろの層の C も開始しない。登録も Scene の追加もせずに次の frame を流すと、同じ層の B と、後ろの層の C が 1 回ずつ開始する。A の Start は増えない。その間に Scene が遷移を始めたら、遷移が終わるまで開始しない | B か C が次の frame で開始しない。遷移中に開始する |
| AC8（I6） | A.Start が D を `UpdateSystemRuntime.RegisterElement` で登録してから投げ、次の frame の前に別の E も登録する。次の frame で D と E が開始し、出る計測の行の始点は D の登録の時点である | 始点が E の登録の時点にずれる |
| AC9（I6） | キューに積んだ解除の適用が投げても、待っていた B は次の frame で開始する（破棄済みの native registry を使う。2 frame 目も `RunUpdate` が投げるので、B の開始の回数だけを見る） | B が開始しない |
| AC10（S1） | `UpdateCoordinatorLayerScanTests`・`UpdateCoordinatorTests`・`UpdateElementFailureTests` の既存の test が、期待を変えずに通る | 既存の期待を書き換えないと通らない |
| AC11（S3） | 開始待ちが A・B・C の順の時、A.Start で B を C の後ろへ動かして適用すると、A・C・B の順に、同じ回で開始する | A・B・C の順に開始する |

- ここでは答えない問い: 解除の command を適用する途中で投げた時に、残りの command が失われる事（code の読み取り。native だけの経路で、製品の利用は無い）。所有する後続は無い。もう 1 つは、Coordinator を直接呼ぶ起動が、他の要素の Start の失敗を受け取った時の片付け。`AppInitializer` は `_cameraUpdateElement` の代入が活性化の後なので、Camera の要素の登録を外せない。`ReferenceFlightInstaller` は捕まえない。自分の Start の失敗なら、このスライスで登録は消える。どちらも `OSM_CONTRACT_FIX_PROGRAM.md` に観測として残す。
- スライス分割の判断: 分けない。F03 の「行を表に残す」が、F04 の「残りを戻す」をそのまま不要にする。F03 だけを先に入れると、失敗時の復元を新しい表に合わせて書いてから捨てる事になる。commit は Layer・Coordinator と、Host・Driver に分ける。
- 判定定義: AC1〜AC11 が GO 候補の head で全部成立し、§5 の patch が名指しの test を赤くすれば GO。1 つでも欠ければ NO-GO。
- 停止規則: 進める最低条件を満たし、現在の問いに致命的な反証が無ければ GO で終了する。未達のまま終了しない。
- A3 後の例外承認: `なし`
- 決定記録: `なし`
- 本文へ転記した実装制約: 1 フレームの順序（`ActivatePendingRegistrations` → `RunUpdate` → `RunLateUpdate` → `ApplyMainThreadChanges` → `ApplyStructuralChanges`）を変えない。Foundation に Unity の依存を足さない。編集する `.cs` の先頭に `#nullable enable` を保つ。test で `Task.Delay`・`Thread.Sleep` を使わない。
- 未決事項: `なし`。凍結の承認は、現状仕様の「Start が投げると、その frame の `RunUpdate` は走らない」を「走らせてから投げる」へ書き換える事を含む（方向は program で採用済み）。

## 3. 責務マップ

| file | 責務と、この変更で変わる理由 | 所有・寿命・依存 | 行数（今 → 予想） |
|---|---|---|---|
| `Foundation/UpdateSystem/Layers/UpdateLayer.cs` | 層の中の登録の行と順序。開始待ちの所属、1 回の範囲、失敗した行の片付け | 状態は `_activationUpTo` の 1 つを足す。活性化の呼び出しの間だけ意味を持つ。Coordinator を知らず、渡された `Action<UpdateHandle>` だけを呼ぶ。公開 API は変えない | 384 → 約 410 |
| `Foundation/UpdateSystem/World/UpdateCoordinator.cs` | 層・native・登録表をまたぐ所属の判定。層を作る時に既存の `_removeElementIfDetached` を渡す | 既存の依存だけ | 529 → 529 |
| `Runtime/UpdateSystem/Hosting/UpdateSystemHost.cs` | 活性化の要求の印と gate。失敗の後に印を戻す。1 frame の Update 段 | 既存の状態だけ。internal の method を 1 つ足す | 179 → 約 215 |
| `Runtime/UpdateSystem/Hosting/UpdaterDriver.cs` | PlayerLoop の callback を Host へ渡す | 変わらず | 50 → 約 48 |
| `Tests/UpdateSystem/Core/UpdateActivationOwnershipTests.cs`（新規） | AC1〜AC5・AC11。Coordinator だけで確かめる | `UpdateCoordinatorTests` は 1225 行あり、変更理由も別なので分ける | 0 → 約 380 |
| `Tests/Scene/SceneUpdateActivationGateTests.cs` | AC6〜AC9。`RunDriverFrame` は `RunUpdateFrame` を呼ぶだけにする | Scene の Director の test 用の土台が要るので同じ class に置く | 608 → 約 740 |
| `docs/updater/UPDATER_CURRENT_SPEC.md` | 例外の扱い、登録フロー、Host の役割 | — | 約 10 行 |

- `UpdateCoordinator.cs`（529 行）と `SceneUpdateActivationGateTests.cs`（608 行）は 500 行の警報に当たる。前者は行が増えず、後者は同じ gate の契約を同じ土台で見るので、どちらも分けない。
- `RunUpdateFrame` を Host に置く理由: 要求の印と gate を持つのは Host で、「失敗しても Update を走らせる」はその続きの判断である。Driver に置くと、MonoBehaviour の callback は EditMode の test から素直に呼べず、test が順を写す今の形が残る。
- asmdef の参照、公開 API、フォルダは増えない。

## 4. 実装計画

- 順序:
  1. AC1〜AC5・AC11 の test を書き、`UpdateLayer` と `UpdateCoordinator` を直す。
  2. AC6〜AC9 の test を書き、`UpdateSystemHost` と `UpdaterDriver` を直す。`RunDriverFrame` を製品の処理の呼び出しへ替える。
  3. `UPDATER_CURRENT_SPEC.md` を直す。書き換えるのは次の 3 か所。
     - 例外の扱い: Start が投げると同じ回の残りの活性化は止まり、残りは次の安定した frame に開始する。その frame の `RunUpdate` は走り、例外はその後に投げられる。失敗した要素の登録は外れる。
     - 登録フロー: Start の中から、同じ層の未開始の要素を登録・解除・並べ替えした時の結果。解除の適用の前と後の再登録の違い。
     - `UpdateSystemHost`: 要求の印が、活性化の失敗でも立つ事。失敗で遅れた要素の待ちは計測の行に出ない事。
- 計算量: 1 行ずつ表の先頭側から外すので、1 層の行数の 2 乗に比例する移動が出る。.NET 8 の試作（40 回の最小値）では、1000 行で 0.55 ms（今は 0.43 ms）、4000 行で 2.4 ms（今は 0.19 ms）。4000 行の登録そのものが約 7 ms かかる（重複の検査が線形）ので、今は直さない。Mono では測っていない。
- Phase B から Phase A へ差し戻す条件: 既存の test の期待を変えないと通らない。行の状態を表す新しい型か、Layer から Coordinator への参照が要る。`Coordinator.ActivatePendingRegistrations` の戻り値か例外の契約を変える必要が出る。
- 対象外を維持する方法: §3 に無い製品の file を触らない。

## 5. テストとレビュー計画

- 単体テスト: §3 の 2 file。Unity の描画は要らない。
- 差し戻し中の起点 `-Filter`: `OneStarMaker.Tests.UpdateSystem.UpdateActivationOwnershipTests;OneStarMaker.Tests.SceneSystem.SceneUpdateActivationGateTests`

### 判定必須テスト

filter: `OneStarMaker.Tests.UpdateSystem.UpdateActivationOwnershipTests;OneStarMaker.Tests.UpdateSystem.UpdateCoordinatorTests;OneStarMaker.Tests.UpdateSystem.UpdateCoordinatorLayerScanTests;OneStarMaker.Tests.UpdateSystem.UpdateElementFailureTests;OneStarMaker.Tests.UpdateSystem.UpdateSystemHostTests;OneStarMaker.Tests.SceneSystem.SceneUpdateActivationGateTests;OneStarMaker.Tests.Rendering.Vfx.VfxRuntimeHostTests;OneStarMaker.Tests.CameraSystem.CameraSystemUpdateElementTests;OneStarMaker.Tests.ScriptSystem.ScriptUpdateElementTests;OneStarMaker.Tests.InputSystem.InputManagerTests;OneStarMaker.Tests.AssetManagement.AssetRetentionTests;OneStarMaker.Tests.Bootstrap.BeforeSceneLoadServiceStagingTests;SampleGame.Tests.Editor.OutGame.HpGaugeScriptViewTests`

後ろの 7 class は、活性化を直接呼ぶ既存の test である。`ScriptUpdateElementTests` は、待ちが空の活性化が確保をしない事を見る。`SampleGame.Tests.Rendering.Vfx.VfxGraphBackendPlayTests` も直接呼ぶが、PlayMode なので入れない。

`UpdateActivationOwnershipTests` は `UAO`、`SceneUpdateActivationGateTests` は `SAG` と略す。namespace は上の filter のとおり。XML では class ごとの件数が 0 でない事も見る。

| 条件 | test の名前 |
|---|---|
| AC1 | `UAO.ReregisteringUnstartedElementFromStart_IsRejected` |
| AC2 | `UAO.UnregisteringUnstartedElementFromStart_NeverStartsIt`、`UAO.ReregisteringAfterUnregisterFromStart_StartsOnceInNextPass`、`UAO.QueuedUnregisterAppliedInsideStart_NeverStartsIt` |
| AC3 | `UAO.NestedActivation_StartsOnlyItsOwnRows`、`UAO.SecondNestedActivation_LeavesOuterRowsToOuter`、`UAO.CaughtNestedFailure_LeavesOuterRowsToOuter` |
| AC4 | `UAO.FailureAfterReorderingItself_RemovesOnlyTheFailedRow`、`UAO.FailureAfterApplyingItsOwnRemoval_KeepsOthersAndNewRegistration`、`UAO.FailureAloneAfterApplyingItsOwnRemoval_KeepsOriginalException`、`UAO.RowStartedByNestedActivation_SurvivesOuterFailure` |
| AC5 | `UAO.FailedElement_LeavesNoHandleAndCanJoinAnotherLayer`、`UAO.FailureAfterUnregisteringItself_CanRegisterAgain`、`UAO.FailedElementUsedByNative_KeepsHandleAndNativeRun`、`UAO.FailureAfterMovingToNative_CanRegisterAgain` |
| AC6 | `SAG.StartFailure_RunsUpdateThenThrowsOriginal` |
| AC7 | `UAO.Failure_StopsPassAndRestStartsInNextPass`、`SAG.StartFailure_RestStartsInNextFrameWithoutNewRequest`、`SAG.StartFailure_RestWaitsForSceneTransition` |
| AC8 | `SAG.StartFailure_KeepsRequestMadeDuringStart` |
| AC9 | `SAG.QueueFailure_RestStartsInNextFrame` |
| AC11 | `UAO.ReorderingUnstartedElementFromStart_ChangesStartOrder` |
| AC10 | filter の既存の class の全件 |

### 誤った実装の patch

判定 C の担当が言明から書く。1 本ずつ当て、名指しの test が赤くなる事と、名指しの test が複数なら全部が赤くなる事を見る。

| # | 言明 | 条件 | 赤くなる test |
|---|---|---|---|
| M1 | 活性化の始めに開始待ちの全行を配列へ写し、表を空にする（失敗時は残りを戻す） | AC1・AC2 | `UAO.ReregisteringUnstartedElementFromStart_IsRejected`、`UAO.UnregisteringUnstartedElementFromStart_NeverStartsIt` |
| M2 | 入れ子の活性化の終わりに、上限を外側の値ではなく 0 に戻す | AC3 | `UAO.SecondNestedActivation_LeavesOuterRowsToOuter` |
| M3 | 失敗した行を、handle ではなく active の末尾として外す | AC4 | `UAO.FailureAfterReorderingItself_RemovesOnlyTheFailedRow`、`UAO.RowStartedByNestedActivation_SurvivesOuterFailure` |
| M4 | 失敗を Coordinator へ知らせず、登録表を片付けない | AC5 | `UAO.FailedElement_LeavesNoHandleAndCanJoinAnotherLayer` |
| M5 | Host が、失敗の後に印を戻さない | AC7・AC9 | `SAG.StartFailure_RestStartsInNextFrameWithoutNewRequest`、`SAG.QueueFailure_RestStartsInNextFrame` |
| M6 | Host が、失敗の後に印を必ず `Reevaluate` にする（`Explicit` を上書きする） | AC8 | `SAG.StartFailure_KeepsRequestMadeDuringStart` |
| M7 | `RunUpdate` を `finally` に置かず、活性化が成功した時だけ走らせる | AC6 | `SAG.StartFailure_RunsUpdateThenThrowsOriginal` |

patch の run の filter は、M1〜M4 は `UAO`、M5〜M7 は `SAG` の 1 class とする。

次の 4 種は、.NET 8 の試作で `UAO` に当たる例を赤くする事を見たので、判定 C では繰り返さない: 入れ子が全行を扱う、native の利用を見ずに登録表から消す、解除の予約を消さない、開始時の並び順を写して使う。M1〜M4 も試作では赤になった。M5〜M7 は Host の code なので試作に載らず、code の読みだけである。

- offline .NET の証拠の出所: `なし`。更新系を含む offline の project は無く、試作は使い捨てで証拠にしない。
- 15 分以上の実行: 判定の限定 run 1 本と patch の run 7 本。1 本ごとの所要はこの環境で測っていない。最初の限定 run が 15 分を超えたら、patch の run を始める前に合計の見込みを HANDOFF に書く。
- 全回帰ゲート: `流さない`。製品の変更は更新系の 4 file に閉じ、活性化を直接呼ぶ EditMode の test は filter に入れてある。
- 統合・Unity テスト: 上の判定必須テスト。
- 操作・実行時・目視条件の検証経路: `なし`。Driver の配線は、`UpdaterDriver.Update` が `RunUpdateFrame` だけを呼ぶ事を code で照合する。
- 未知の操作経路の疎通結果: `なし`
- 人間の判断が必要な条件: `なし`
- 高コスト証拠: `なし`
- 判定 C の照合 script の方式: `なし`
- 機械検査: `pwsh tools/docs-audit.ps1`、`pwsh tools/contract-audit.ps1`、`git diff --check`
- A0/A1 主担当・モデル・ベンダー: Claude（Anthropic）
- 独立レビュー・証拠の監査の担当: 計画と実装に関与していない担当。別の系列かベンダーを優先する
- 独立性の推奨を満たせない場合の記録: §5.1

### 5.1 A2 の独立レビューと A3 の採否

- 入力版: base `513d7fe248f9` の checkout。HANDOFF の初稿の sha256 は `bc6dac977c2578c0b88b7ff29ab41401c6a376629867dacf4b34bd7e195c2dd5`、目的レビューへ渡した原文は `57a49502754060fcce31c3cd11905f22fe1441501e5273f7f27677cfcf0dac16`、代替構成へ渡した A0 は `9d06288bba0c6eb02bf4982f674b40f048259a5f5d98fb26205b7057dcef46ac`。
- 担当: 初稿と統合は Claude（Anthropic）。レビューは同じ系列の、互いの結果を見ない別 context の 2 人。1 人はアーキテクチャゲートと反例。もう 1 人は目的レビューの後に、初稿を見ずに代替構成。`独立性制約あり`（同じ系列なので、共通の盲点が残りうる）。

| 観点 | 指摘 | 採否 |
|---|---|---|
| 構造・反例 | 責務の配置は妥当。managed だけの範囲で不変条件を破る操作列は見つからない | 記録 |
| 構造・反例 | 初稿の patch 2 本（解除の予約を消さない、`Explicit` を上書きする）は、名指しの test では赤くならない | 採用。前者は native へ移してから投げる例を test に足し、patch は試作で確かめて外した。後者は AC8 の操作を直した |
| 構造・反例 | 入れ子の終わりに 0 へ戻す、並び順を写す、失敗後も続ける、の 3 つの誤実装が全 test を通る | 採用。AC3・AC7 に操作を足し、AC11 を新設 |
| 構造・反例 | E7 の再登録が毎回の再試行になりうる。S2 と合わない | 採用。適用の後の再登録は別の登録だと決め、AC4 で固定 |
| 構造・反例 | native 共有では、handle が行を一意に決めない列がある | 既知の限界として記載。行の id は足さない |
| 構造・反例 | `AggregateException` と投げ直しは作り過ぎ | 採用。`finally` にした |
| 構造・反例 | 現況の E4、計算量の数値、「利用者の test は filter に在る」が誤り。待ち 0 の早期 return が形に無い | 採用。数値は測り直した |
| 目的 | 投げた要素の前後の要素は、成功した時と同じ frame で開始すべき | 不採用。理由は「選ばなかった形」 |
| 目的 | 自動再試行、巻き戻し、開始順の依存解決、新しい通知の口を作らない | 初稿と一致 |
| 代替構成 | 行を表に残す・通し番号の上限・handle の片付けを知らせる、は初稿と同じ形に独立に達した | 記録 |
| 代替構成 | 同じ回で続け、2 件目からは記録する。Host は変えない | 不採用。理由は「選ばなかった形」。遷移が始まると待ちが延びる点は代償に書いた |
| 代替構成 | 入れ子は、行が先に外れるので範囲の区別が要らない | 不採用。内側が外側の残りを先に開始し、今の範囲（S1）が変わる |
| 代替構成 | `AppInitializer` は、他の要素の失敗で Camera の登録を外せない | 後続へ。code で確認し、「ここでは答えない問い」に書いた |

- 統合の後の確認: 直した test の操作 17 例を .NET 8 の試作で流した。候補は全部緑、今の code は 11 例が赤、Layer の誤実装 8 種はどれも対応する例が赤。Unity では何も実行していない。

## 6. Phase B 実装結果

未着手

## 7. Phase C

未着手

## 8. Phase C'

未着手

## 9. Phase D

未着手
