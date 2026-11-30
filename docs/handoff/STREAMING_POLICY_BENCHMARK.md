# Streaming の純政策の測定器の定義（`STREAMING_POLICY_BENCHMARK`）

> type: program
> ステータス: **[STREAMING_S9_PROGRAM.md](STREAMING_S9_PROGRAM.md) の付属の定義書。実装キューではない。** 完了済みの S-9a-1（測定用 backend、PR #218）、S-9a-2（oracle と件数の runner、PR #229）、S-9a-2b（pending 入力検証、PR #230）が作った測定器の定義と、後続への申し送りだけを持つ。S-9a を 7 スライスに分ける列（S-9a-3〜6）は、owner の裁定（2026-12-01）で program のスライス列に置き換えた。
> 位置付け: [SEASON_WORLD_DESIGN.md](SEASON_WORLD_DESIGN.md) §6 の S-9。計画と順序は program が持ち、本書は持たない。
> owner: root（依頼者）。created: 2026-11-27。期限: 2027-01-31、または program のスライスへの取り込み。
> harvest 先: `docs/streaming/STREAMING_CURRENT_SPEC.md` §6（測定記録）、`unity/Assets/Docs/Architecture/21-scene-streaming.md` §9（計測の口の現況）。program の harvest の時に本書を `git rm` する。
> Phase C / C' の欄は持たない（各スライスの HANDOFF が持つ）。`docs-audit.ps1` 検査3 の対象にしない。
> 読み方: 本文に残る「S-9a-3」「S-9a-4」は program の S-9-2（政策の基準値と構造の guard）、「S-9a-5」「S-9a-6」は S-9-4a、「S-9b」は S-9-1・S-9-5・S-9-6、「S-9c」は S-9-7 と読む。§2・§3・§7 は欠番（現況、Telemetry の不備の一覧、触らない場所は program の §3・§4 に置き換えた）。

## 1. owner の決定

| 日付 | 決定 | 効果 |
|---|---|---|
| 2026-11-27 | S-9a だけを S-5・S-8a より前に出す。S-9b・S-9c は入れない | `SEASON_WORLD_DESIGN.md` §1・§6 に反映済み |
| 2026-11-27 | 測定の中で Telemetry の不備を一覧にする。Streaming の中に閉じる計測の口は S-9a で直し、Telemetry の基盤側は後続へ送る | §3 |
| 2026-11-27 | A1 初稿（S-9a を 1 スライスで行う案。新規 code 約 1,400 行）は大きい。もっと細かく切る | §4 の測定 4 スライス。初稿の「分割しない」案は捨てた |
| 2026-11-27 | 実行時の Telemetry の修正も S-9a の列に入れる（Controller の読み口と、Streaming の Telemetry の 2 本） | §4 の S-9a-5・S-9a-6。「後続（S-9b の Phase A）へ送る」だけの扱いをやめた |
| 2026-11-27 | PR #218 の外部計画レビューの推奨を採る | S-9a-1 の採否（S-9a-1 の HANDOFF §5.1。HANDOFF は削除済みで、PR #218 の git の履歴にある）。P5: system ごとの Tick 時間と frame ごとの確保量は UpdateSystem / Profiler の独立した計画で持ち、S-9a-6 の完了条件に混ぜない。P1・P2（時間と確保の予算、対象の機械）は S-9a-4 まで保留。§4 の後続スライスへの提言は各スライスの A1 の入力にする |
| 2026-11-30 | PR #229 の外部レビューの指摘（作れない pending を有効と扱う列がある）は S-9a-2 の blocker にせず、S-9a-3 の実測の前に別の小スライスで直す | §4 の S-9a-2b |
| 2026-12-01 | S-9 を [STREAMING_S9_PROGRAM.md](STREAMING_S9_PROGRAM.md) の構成に置き換える（PR #232） | §4 の S-9a-3〜6 の列、§5.2 の 24 workload、§5.4 の B5・B6 の予算、§6 の P1・P2 は使わない。完了済みの測定器の定義（§5.1・§5.3〜§5.5）は残す |

文書にモデル・製品の担当割当を書かない（owner 指示）。

## 4. 完了したスライスと、後続への申し送り

下の 3 本は test の code だけで、asmdef は既存の `OneStarMaker.Tests` を使う。Runtime の code は変えていない。

| # | 答える問い | 作る物 | 見込み | owner の裁定 | 前提 |
|---|---|---|---|---|---|
| **S-9a-1** 測定用 backend | 測定用 backend の模型は、定義どおりに完了・ロード済み・計数を返すか | `StreamingBenchmarkBackend`（Tick 番号で完了する模型、`IsLoaded` と要求の計数、duplicate の検出、保留の一覧）と自己 test | 約 400 行 | 不要 | なし |
| **S-9a-2** oracle と件数の runner（**完了**、PR #229） | Controller を呼ばない oracle と runner は、小さい格子で収束・backlog・待ち・starvation・stale・残留を正しく数えるか | `StreamingBenchmarkOracle`、`StreamingBenchmarkRunner`、`StreamingBenchmarkMetrics`（件数だけ。時間と確保は測らない）、実 Controller の列と手書き列の自己 test（定義は §5.3・§5.5） | 実績 988 行（本体 374、test 614） | 不要 | S-9a-1 |
| **S-9a-2b** 件数の測定器の入力検証の補強（**完了**、PR #230） | 件数の測定器は、模型が作れない pending を含む観測列を、現れた Tick で入力不正に分類するか（合法な同期限 Add→Remove と、政策の悪い結果は拒まない） | `StreamingBenchmarkMetrics` の P→Q の検査と正例・負例の test（§5.3・§5.5） | test-only | 不要 | S-9a-2 |

- program の S-9-2 への提言（PR #218 の外部計画再レビュー。A1 の入力で、決定ではない）:
  - **規模の比較（S-9a-3）:** 1,000 候補の格子（幅 4,000）では、複数 Focus の最大の x は 1,500 で、テレポート先は x = 4,000 の境界の上になる。10,000 候補では内側である。密の workload は desired / retain の数と境界での欠け方が 2 つの規模で違うので、候補数だけの比較にならない。Tick ごとの desired / retain / resident の数と移動の区間を記録する。候補数だけを比べる問いを立てる時は、同じ局所の配置・経路・desired / retain を持つ組（遠くの候補だけを増やす等）を選ぶ。
  - **時間と確保の測り方（S-9a-4）:** 引き算で測定器の費用を消した値を正本にしない。(A) 同じ backend を使った `controller.Tick` 全体の実測を正本にする。(B) backend だけを同じ条件で再生した値を診断として併記する（同じ候補、ロード済みと保留の状態、`IsLoaded` の呼び出しの列、要求の種別と順序。trace は測定の外の別の反復で取り、測定中に呼び出しごとの timer や履歴を持たない。Controller の await と継続の登録を含まない等の差を明記する）。(C) 測定器の空の区間の overhead を健全性の確認にする。p99(A) − p99(B) は Controller の p99 ではない。B が大きければ帰属を「分離不能」とし、A を「Controller と模型 backend の呼び出し経路」の値として扱う。Runtime に計測の hook を足さない。
  - **集計の区間（S-9a-4）:** 静止の開始直後のロード、移動・テレポート中、止まった後の収束、収束後の 50 Tick を別に集計する（全 Tick の p99 だけだと、密の長い収束が移動中の spike を薄める）。区間ごとに標本数、反復数、中央値・p95・p99・最大、要求数を残す。標本が少なくて p99 が最大と同じになる区間はそう明記し、反復で補う。確保は 1 Tick あたりの byte と、5 Hz での 1 秒あたりの平均 byte を分ける。対象の機械が指定される前に、実機での合格を主張しない。予算外は測定スライスの失敗ではなく S-9c への結果である。
- S-9a-1 の Phase C から後続の A1 に入れる事（2026-11-29。どれも S-9a-1 の凍結条件の違反ではない）:
  - **N1（S-9a-4）:** 要求の受付は、completion source の他に、期限ごとの列の辞書の拡張・列の新規作成・列の容量の拡張で確保しうる。同時に存在する期限の数（最大の遅延以下）と 1 期限の件数で上限があり、使い回すので長い実行で伸び続けはしないが、立ち上がりの間は `controller.Tick` の測定の区間の中で起きる。warm-up、冷状態と定常状態、要求を出す Tick と出さない Tick の確保の読みを A1 で固定する。測定値は `controller.Tick` の中の backend の呼び出しを含み、Controller 単独や政策の総 CPU 時間ではない、という区別を保つ。
  - **N2（S-9a-4）:** 戻り値の view を `foreach` で回すと、列挙のたびに enumerator を確保する（`yield` の iterator）。`AdvanceTick()` は測定の外なので S-9a-1 の条件ではないが、runner が測定の区間の中で回すなら添字で読む（S-9a-2 の runner は添字で読んで写す）。
- S-9a-4 の A1 に入れる事（同上）: 計測の外へ出す `AdvanceTick` には、backend の配送だけでなく Controller の await の継続と in-flight の解放も入る。測定値 A は「同期の `controller.Tick` の呼び出しの区間（模型 backend の受付を含む）」で、政策の処理の総 CPU 時間ではないと明記する。配送の時間を測る仕組みは足さない。Editor の条件に UniTask Tracker の off を入れ、UniTask は版ではなく lock の hash を記録する（tag の無い git URL のため）。
- duplicate が出た事そのものを FAIL と記録する。無効な反復を除いて成功の扱いにしない。
- 予算外が出ても、どのスライスも Controller の Tick の計算を直さない（直すかは program の S-9-7 で決める）。

### S-9a-2 から後続へ送る事（2026-11-30）

S-9a-2b で作れない pending の検査を追加した。以下の任意の候補と S-9a-3 向けの項目は引き続き未解決である。

- **S-9a-2b: 作れない pending。** 新規 Add 保留が P の loaded と交わる列と、新規 Remove 保留が P の loaded にも Q の Add 保留にも含まれない列を発行 Tick で拒む。正遅延・観測 ID が候補内という前提に限り、未知 ID・任意 trace の完全性は検査しない。配送の「ロード済みへの Add 配送」は防御的に残すが、有効な prefix を経る列からは新検査が先に拒む。保留なし・逆順配送の拒否は別 fixture で維持する。
- **任意の候補:** AC6 の test は拒否の理由（`Error`）を照合していない場合がある。runner の構築は `removeDelay` が不正でも `nameof(addDelay)` を報告する。`Measure` は `stopTick` と窓の a ≤ b を検査しない。
- **S-9a-3: ヒステリシスの帯。** retain にあって desired に無い帯を通る Metrics・runner の test は無い。stale の開始、収束の `resident ⊆ retain`、窓の retain 外を desired で計算する誤りは今の test では落ちない。workload はこの帯を通るので、測定の前に確かめる。
- **S-9a-3: runner の使い方。** runner は Tick ごとに全候補を走査して P と Q の集合を複製し、`Measure` は観測の列全体を受け取る。収束 Tick は列から事後に求まるので、終端の窓をどう指定するかと、10,000 候補・長い列での記憶量と所要は未確認である。
- **S-9a-3: B4 の成立域。** §5.4 の上界は条件付きで、成立域の確認は測定の前に行う。

## 5. スライスをまたいで固定する定義

各スライスが着手時の A3 で凍結する。凍結するスライスを見出しに書く。A3 の前の値は案である。

### 5.1 測定用 backend の模型（S-9a-1 で凍結）

S-9a-1 で凍結し（A3 revision 1、2026-11-27）、PR #218 で実装・判定した（2026-11-29、GO）。S-9a-1 の HANDOFF は harvest の後に削除した。以下が定義の正本で、実装は `unity/Assets/OneStarMaker/Tests/Streaming/Benchmark/StreamingBenchmarkBackend.cs`（`internal sealed`、`ISceneStreamingBackend`）、自己 test は同じ folder の `StreamingBenchmarkBackendTests.cs`（test 名の接頭辞 `AC1_`〜`AC10_` が S-9a-1 の受け入れ条件の番号）。

- 実物の SceneDirector（キャンセル窓と保留 unload の両方がある）の再現は主張しない。実物は S-9b が測る。
- **構築。** 候補の identity の列（重複なし）、Add の遅延、Remove の遅延（どちらも Tick 数、0 以上）を受ける。id ごとの状態は構築時に確保する。列が null・空・重複あり、列の要素が null か空文字、または遅延が負なら、構築は `ArgumentException`（派生型を含む）にする。列に無い id（null と空文字を含む）を渡す呼び出し（`RequestAdd` / `RequestRemove` / `IsLoaded` / id ごとの読み口）も `ArgumentException` にする（test の誤用で、duplicate ではない）。
- **時間。** 現在の Tick は 0 から始まり、`AdvanceTick()` で 1 だけ進む。任意の Tick へ飛ぶ口は持たない。
- **Add。** `RequestAdd(id, priority)` は `現在の Tick + Add の遅延` に完了し、その時点で id はロード済みになる。`priority` は読まず、記録もしない。
- **Remove。** `RequestRemove(id)` は `現在の Tick + Remove の遅延` に完了し、その時点で id は未ロードになる。ロード済みの id への Remove の保留中は、完了まで id はロード済みである。
- **保留中の Add への Remove（保留 unload の模型）。** Add は元の時点で完了してロード済みになり、Remove は「Add の完了と `現在の Tick + Remove の遅延` の遅い方」に完了して未ロードになる。両方が同じ Tick なら Add、Remove の順に配送する。
- **遅延 0。** 遅延 0 の Add と、保留中の Add が無い id への遅延 0 の Remove は、呼び出しの中で完了する。状態を反映してから戻り、返る task は完了済みである。遅延 0 で完了した要求は `AdvanceTick()` の戻り値に出ない。duplicate の判定は即時の完了より先に行う（ロード済みの id への遅延 0 の Add は duplicate）。保留中の Add への Remove は、Remove の遅延が 0 でも上の行に従う。
- **配送。** `AdvanceTick()` は、進めた後の Tick が期限の完了を、要求の順に 1 件ずつ配送する。1 件の配送は「状態の反映 → その task の完了」の順で、次の 1 件は前の task の継続が戻った後に反映する（`UniTaskCompletionSource.TrySetResult` が継続を同期に呼ぶ）。戻り値はその 1 回の `AdvanceTick()` で配送した完了だけの列（種別と id。配送が無ければ空）で、backend が持つ buffer の読み取り専用の view である。次の `AdvanceTick()` までだけ有効とし、その後の内容は保証しない。
- **再入。** 配送の最中（task の継続の中）から `RequestAdd` / `RequestRemove` / `AdvanceTick` が呼ばれたら `InvalidOperationException` にする（列に無い id での再入も、再入の検査を先に行う）。拒否した呼び出しは状態も計数も現在の Tick も変えず、拒否の後も backend は通常どおり要求と `AdvanceTick()` を受け、その `AdvanceTick()` の残りの配送は続く。`IsLoaded` と読み口は呼んでよい。継続が自分で捕まえなかった例外を backend は扱わない（UniTask の扱いに従う）。
- **duplicate。** 次の 3 種類を別々に数え、例外は投げず、状態を変えず、完了済みの task を返す: (1) 保留中の Add がある id、またはロード済みの id への Add、(2) 保留中の Remove がある id への Remove、(3) 未ロードで保留中の Add も無い id への Remove。Remove は (2) を先に見る。duplicate に完了済みの task を返すので、duplicate が出た後の Controller の in-flight の会計は実物とずれる（§4 の S-9a-2 の扱い）。
- **計数。** `IsLoaded` の呼び出し、Add の要求、Remove の要求を累計で数える。要求の計数は duplicate を含む全ての呼び出しの数である。計数を 0 に戻す口は持たない（区間の値は読む側が差を取る）。
- **読み口（どれも `IsLoaded` の計数に入らない）。** 現在の Tick、保留中の Add の数、保留中の Remove の数、ロード済みの数、id ごとの「ロード済み / 保留中の Add がある / 保留中の Remove がある」。
- **持たない物。** 呼び出しの履歴、失敗・取消・再試行・優先度の模型、要求ごとに違う遅延、乱数。
- **作りの制約（測定を支配しない）。** identity から状態への索引を構築時に作り、`IsLoaded` と要求の受付で候補や保留の全件を走査・整列しない。保留は期限ごとに要求の順で持つ（Remove の期限は要求の順に単調ではない）。配送の buffer は候補数の 2 倍で確保し、伸ばさない。完了には pool しない `UniTaskCompletionSource` を使う（保留ごとの確保は許容。確保量の確認は S-9a-4）。
- **実装の名前。** 読み口は `CurrentTick`、`PendingAddCount`、`PendingRemoveCount`、`LoadedCount`、`PeekLoaded(id)`、`HasPendingAdd(id)`、`HasPendingRemove(id)`。計数は `IsLoadedCallCount`、`AddRequestCount`、`RemoveRequestCount`、`DuplicateAddCount`（(1)）、`DuplicateRemoveOnPendingRemoveCount`（(2)）、`DuplicateRemoveOnUnloadedCount`（(3)）。Tick と計数は `long`。戻り値の要素は入れ子の `Completion`（`CompletionKind` と id）。
- **判定の記録。** Phase D の決定記録 D1（2026-11-29）: S-9a-1 の XML の集合の `AC2_` は、AC2 の case を分けた `AC2a_`〜`AC2d_` を受け入れる読みで確定した（合否は変わらない）。未確認のまま残った事: 継続が例外を漏らした時に Unity Test Framework の test が落ちるか（S-9a-1 の自己 test は継続の中で捕まえる）。

### 5.2 （欠番）

24 workload の manifest は採らない（owner 裁定 2026-12-01）。参照実験の条件と、記録に添える manifest は program の §5 が持つ。

### 5.3 測る値（件数は S-9a-2 で凍結済み、時間と確保は S-9a-4 で凍結）

**1 Tick の順序（件数）。** Tick k の注視点を確定し、k > 0 なら `AdvanceTick` を 1 回呼んで配送列を添字で写す（k = 0 は初期状態）。oracle をその Tick の注視点で計算し、snapshot P[k]（配送の後、要求の前）を取り、`controller.Tick` を呼び、snapshot Q[k]（要求の後）を取る。snapshot の読み口は `IsLoaded` の計数に入らない。Add と Remove の遅延は正に限る（遅延 0 は runner の入力範囲外）。発行した id は Q の新規の保留と P の差で復元する。発行の順と priority は復元せず、検査もしない。

**観測列の分類。** duplicate（§5.1 の 3 種のどれか）が 1 件でもあれば反復全体を FAIL・無効とする。他の不整合より優先し、その Tick 以後は数えない。先行する入力不正があればその Tick より前の値だけを診断用に残す。次は入力不正として無効にする: P[0] が模型の初期状態（Tick 0、全 id 未ロード、保留なし、累計 0、配送なし）でない、Tick の欠落・重複、P→Q で resident が変わる・既存の保留が消える・要求の累計差と新規の保留の件数が違う、新規 Add 保留が P の loaded に含まれる、新規 Remove 保留が P の loaded と Q の Add 保留のどちらにも含まれない、直前の Q に配送を順に当てた結果が次の P と合わない（Add の配送は保留があって未ロードの id、Remove の配送は保留があってロード済みの id に限る。同じ Tick の Add→Remove は合法）。不正 Tick は数えず、無効結果の窓は未完成で途中値は診断用とする。遠い id の優先と未収束は、入力が整合する限り政策の結果として有効である。観測 ID は候補内という前提で、未知 ID、配送の期限、別の id の間の配送順は検査せず、汎用の trace validator ではない。

| 値 | 定義 |
|---|---|
| `IsLoaded` の照会数 | 各 Tick の呼び出し数（Q と P の累計差）。workload の最小と最大は測定側が取る |
| 収束 Tick 数 | 動きが止まった Tick s の P から調べ、P[k] で oracle の `desired ⊆ resident ⊆ retain`（ヒステリシスがあるので `desired = resident` ではない）かつ backend の Add・Remove の保留が 0 で、**同じ Tick k** の `controller.Tick` が要求を出さない最初の k。値は k−s。観測の末まで満たさなければ未収束 |
| in-flight の最大 | Q の保留中の Add の数の最大 |
| backlog の最大 | 各 Tick の Q で「desired のうち、未ロードで Add の保留も無い」件数の最大 |
| 最古の待ち | id ごとに desired に入り続けた区間（開始 Tick e。離脱の直前か観測の末まで）で、発行待ちはその区間の実際の Add の発行 Tick − e の最大（同じ区間の複数の発行を全て数える）、初回ロード待ちは区間の中で P か Q が初めて loaded になる Tick − e（配送の途中だけの loaded は数えない。開始時に loaded なら 0。後の再ロードで上書きしない）。観測の末まで続く区間の観測済みの値も最大に含め、継続中の区間の数を別に出す |
| 待ちの未完了 | 発行の無い区間は、ロード達成して離脱 = 発行不要、未達で離脱 = 発行なし・離脱、観測の末まで継続 = 発行なし・継続中。ロード未達の区間は、離脱 = ロード未達・離脱、観測の末 = ロード未達・観測中断。確定した 0 と混ぜない |
| starvation | 2 つを分けて数える。距離順の違反: P で発行できる desired（未ロードで Add も Remove も保留していない。枠が満杯でも含む）のうち、同じ Tick に発行された id より距離が小さく発行されなかった id の組の数（同じ距離は違反でない）。長い未発行: P で発行できる id が Q でも未発行である連続 Tick 数の最大（すぐ発行 = 0、2 Tick 見送って発行 = 2）。発行できない Tick、desired からの離脱、発行で連続を切る |
| stale completion | その Tick の注視点の retain の外で配送された Add の件数と、未ロードになるまでの Tick 差の最大。同じ配送の中の後の Remove で外れれば 0。途中で retain に戻っても取り消さず、再入を別に数える。観測の末まで未ロードにならなければ未完了 |
| cancel 後残留 | 指定した閉区間（終端の窓。測定側が指定する）の各 Tick の、Q の retain 外の resident の数、Add と Remove の保留の数、P→Q の Add と Remove の要求数をそれぞれ合計する。観測が区間の末に届かなければ窓全体を未完了とする |
| Tick 時間 | `controller.Tick` の呼び出しの前後の時刻の差。中央値・p95・p99・最大（nearest-rank） |
| Tick の確保量 | 呼び出しの前後の確保 byte 数の差。全 Tick、要求を出した Tick、静かな Tick（要求を 1 件も出さず直前の配送も 0 件）に分けた分布 |

### 5.4 予算（測定の前に凍結し、後から変えない）

予算は、実装を測った結果からではなく、仕様と構成から導く。

| # | 予算 | 導出 | 凍結 |
|---|---|---|---|
| B1 | `IsLoaded` の照会は 1 Tick に候補数以下 | 再照合（G-6）は候補 1 件につき 1 回で足りる | S-9a-3 |
| B2 | 保留中の Add は常に `maxInFlight` 以下 | `StreamingPolicySettings` の契約 | S-9a-3 |
| B3 | duplicate request = 0、starvation（距離順の違反）= 0、cancel 後残留の値が全て 0 | 政策の仕様（§21 §8、§34 §4）。duplicate = 0 はこの模型での条件で、実物の backend に一般化しない | S-9a-3 |
| B4 | 収束 Tick 数 ≤ `D + ceil(need / M) × A`（A・R は Add・Remove の遅延、D = max(A, R)、M = `maxInFlight`、need = 停止 Tick s の P で desired のうち未ロードか Remove 保留中の数）。条件付き（表の下） | 表の下 | S-9a-3 |
| B5 | 採らない。Tick 時間は合否にせず、参照条件の特性値として記録する | program §6 | — |
| B6 | 静穏な Tick の確保 0 byte は設計の目標。測定の成立条件にしない | program §6 | — |

**B4 の導出（S-9a-2 の案。値の凍結は S-9a-3）。** s より前に出た要求と、s に出る retain 外への Remove は、遅くとも s+D に配送される（保留中の Add への Remove は両方の期限の遅い方）。s 以後は desired の外への Add も、desired への新しい Remove も出ない。s+D には desired の Remove が消え、残る need 件以下を同時に M 件、A Tick 以下の波で運べる。収束の確認は最後の配送と同じ Tick でできるので、波ごとの再発行の 1 Tick は足さない。

- 成り立つ条件: 正の遅延、候補と settings は固定、模型へ要求するのはこの Controller だけ、duplicate と再入の例外が無い、注視点は s 以後固定、毎 Tick Controller を呼ぶ。
- **数値の表現の一致:** さらに、その入力の全候補・注視点・該当 Tick で、oracle（double）の desired・retain の集合と距離順が、Controller（float）の集合と順序に一致する領域に限る。半径の境界と距離順は float の丸めで変わりうるので、有限値というだけでは保証しない。外部レビューの静的な例（実行未確認）: LoadRadius 0.5 / UnloadRadius 1、中心 (1, 0, 0.0001) の候補を一度ロードし、注視点を原点で止めると、float の二乗和が 1 に丸まれば Controller は retain に残し、oracle は retain の外と数える。S-9a-3 は各 workload がこの領域にあることを測定の前に独立した根拠で確かめるか、曖昧な結果を別に分類する。測定の後で不都合な結果を前提違反として消さず、結果と適用の可否の根拠を併記する。
- 固定列の確認は、停止時に desired 2 件が loaded かつ Remove 保留中の列で実収束 5 ≤ 上界 6、need = 0 の安定状態で実収束 0 ≤ 上界 2 の実 Controller の test である。これは導出の証明ではない。

stale completion の件数には予算を置かない（テレポートでは起きるのが正しい）。

### 5.5 oracle と件数の runner（S-9a-2 で凍結）

実装は `unity/Assets/OneStarMaker/Tests/Streaming/Benchmark/` の `StreamingBenchmarkOracle`、`StreamingBenchmarkRunner`、`StreamingBenchmarkMetrics`（どれも `internal`、`OneStarMaker.Tests`）。

- **独立した oracle。** 候補の `Volume.center` と注視点の XZ を double にしてから引き、二乗距離（複数の注視点は最小）が半径の二乗以下なら desired / retain に含める。Controller、Controller の距離と並べ替えの helper、backend の状態を呼ばない。入力は有限値に限る。一般の float で境界が Controller と一致するとは主張しない（§5.4 の B4）。
- **runner。** 1 反復の間だけ Controller と模型を持つ。`Tick(focuses)` が 1 Tick の配送の写し、oracle の結果、P、Q を返し、`Measure(観測の列, stopTick, windowStart, windowEnd)` が分類と件数を返す。順序と値の定義は §5.3。
- **判定の記録。** 判定 C は GO で、全回帰 EditMode を owner が条件付きで受け入れた裁定（2026-11-30）による。受け入れの根拠は、対象の 31 case（runner 7、Metrics 24）が起点 filter と全回帰の双方で Passed、全回帰の Failed 0、実 Controller の小疎通が手表と一致、である。全回帰は exit 0 の合格ではない: step `failed`、Unity の終了コード 2、runner の終了コード 1、Inconclusive 25（描画 device の無い Vfx の PlayTests）、Skipped 35（Explicit）のままで、全件の実行担当は Phase B と同じモデルだった。最終の独立監査は、監査担当の結論が未判定・閲覧が一部のまま、owner がその範囲を明示して監査記録に数えたもので、独立監査の GO ではない。
- **S-9a-2b の判定。** PR #230 の implementation head で Benchmark filter の Backend 28・Metrics 28・Runner 7、計 63 case が Passed、step と runner は exit 0 で自然終了。判定 C と独立 C′ は GO。初回の package 解決停滞で強制停止した run は未実行として除外した。run と Git SHA の対応は実行担当と bundle 作成側の記録に依存し、step / XML は SHA を持たない。全 EditMode は test-only の変更範囲と Benchmark filter・静的照合を代替として除外した。
- **未確認。** 追加した照合が誤った実装で落ちることは、多くが静的な確認だけである。合法な列を網羅実行したものではない。retain-only の帯、B4 の float/double 一致域、長い観測列の記憶量と終端窓は §4 の S-9a-3 に残る。

## 6. 未決事項

| # | 論点 | 決める時期 |
|---|---|---|
| P6 | **導出案は S-9a-2 で決めた**（§5.4。Remove の保留が残る再入を need に含む。観測の順序は §5.3）。残るのは値の凍結と、workload が成立域にあることの確認 | S-9a-3 |
| P4 | `[Explicit]` の test を `run-tests.ps1 -Filter` で選べるか、`TestContext.Progress` の行が保存される出力に残るか | S-9a-3 の Phase C で初回確認 |

P1・P2（B5・B6 の値と対象の機械）は owner 裁定（2026-12-01）で不要になった。P3・P5 は解決済みで、P5（system ごとの Tick 時間と frame ごとの確保、driver の接続）は UpdateSystem / Profiler の独立した計画が持つ。
