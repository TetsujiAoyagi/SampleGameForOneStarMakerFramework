# 測定用 backend の模型（S-9a-1、`STREAMING_BENCHMARK_BACKEND`）

## 0. メタデータ

このtracked文書の全Phase欄では、各成果物の取得案内を渡す既存の引渡し先・担当と状態（未生成／未保存／ローカル固定済み（未昇格）／引渡し未完了／確認済み）を、公開可能な範囲で記録する。取得に使うreference・期待packageSha256の実値、ローカルpath、内部catalog/receiptはこの文書へ転記しない。空欄を保存済み・引渡し済みと扱わない。

- type: `slice`
- status: `D`（Phase D。§9。harvest と削除の後に merge）
- 位置付け: 小計画 [STREAMING_POLICY_BENCHMARK.md](STREAMING_POLICY_BENCHMARK.md) §4 の S-9a-1。6 本のうちの最初の 1 本
- 版の経緯:
  - 2026-11-29 Phase D。決定記録 D1（AC11 の `AC2_` の読み）、C / C' の突合、Evidence の取得側の確認（§9）
  - 2026-11-29 C' 完了（1 巡目・最終 C'。§8）。C' の結果をローカル固定した
  - 2026-11-29 判定 C 完了（GO）。全 EditMode 回帰は XML の failed 0・root `Passed`、新 fixture 28 case Passed（§7）。evidence bundle と C' blind bundle をローカル固定した
  - 2026-11-29 発見 C 完了。現在の問いを阻害する指摘なし。後続への移送 2 件。起点 filter の限定実行は 204 件 Passed（§7）。全 EditMode 回帰は未実行
  - 2026-11-28 Phase B 完了。§3 の 2 file を実装し、Editor で compile を確かめた（§6）。Unity テストは未実行
  - 2026-11-27 A1 初稿（S-9a を 1 スライスで行う初稿を owner が「大きい」と判断し、小スライスに分けた後の 1 本目）
  - 2026-11-27 **A3 凍結**（owner）。凍結前再レビュー（入力は head `b85d4872`）を反映した版を凍結した（§5.1）
  - 2026-11-27 A3 統合案の改訂 4。凍結前の実行検証レビュー（入力は head `60cc4b06`）を反映した（§5.1）。模型の動きは変えず、AC の漏れを埋めた
  - 2026-11-27 owner の裁定: 採否は外部計画レビューの推奨どおりとする（§5.1 の「owner の裁定」）。凍結の記録はまだ無い
  - 2026-11-27 A3 統合案の改訂 3。Draft PR #218 の外部計画再レビュー（入力は head `0c0adb8`。判定「ごく小さい AC の補正後に凍結推奨」）を反映した（§5.1）
  - 2026-11-27 A3 統合案の改訂 2。Phase C が判定できない所を主担当が見直した（§5.1 の「Phase C の観点の見直し」）
  - 2026-11-27 A3 統合案の改訂。Draft PR #218 の外部計画レビュー（入力は head `03eb1ced`。判定「小修正後に凍結推奨」）を反映した（§5.1）
  - 2026-11-27 A3 統合案。A2 の 2 件（アーキテクチャゲート、目的レビュー）の採否を §5.1 に記録し、模型の定義と受け入れ条件を改めた
- branch: `claude/s9a-policy-benchmark-handoff-qbq8fq`（`origin/develop` の `61b60e63` から切った計画ブランチ。PR の base は `develop`）
- implementation base commit: `61b60e635a59c35730f39ebac52a7482eb278f43`
- implementation head commit: `1a453eac05a83cc01c8a9d84c9d795b1bde16853`
- A3 凍結記録: 承認者 owner（root）。日付 2026-11-27。対象 revision 1（この記録を含む commit が A3 凍結版）。根拠: Draft PR #218 の外部計画レビュー 3 巡（最後の判定は「新たな blocker なし。Python の実行検証の結論の扱いを直してから凍結を推奨」）を反映した後の、owner の凍結の指示
- risk: `low`（test の code だけ。Runtime、公開 API、asmdef を変えない）
- owner: root（依頼者）
- created: 2026-11-27
- expires: 2026-12-31、または置換 revision
- harvest to: 無し（test の道具で、恒久の設計判断を持たない）。模型の定義は小計画 §5.1 に残り、S-9a-3 の測定記録と一緒に `docs/streaming/STREAMING_CURRENT_SPEC.md` §6 へ移る
- Phase A snapshot の取得案内・状態: 未生成（Git 外の補助 file、機械向けの期待値、照合 script が無いので、凍結版は commit だけで固定する。C' 用の入力は Phase C が同じ commit から作る）
- Phase B result snapshot の取得案内・状態: 未生成（実装は commit だけで固定する。発見 C は implementation head の commit を読む）
- evidence bundle の取得案内・状態: ローカル固定済み（未昇格）。判定 C が GO 候補 head（implementation head）の証拠から作り、Artifact Storage に `evidence stage` した（task `s9a1-streaming-benchmark-backend`）。取得案内は進行役の session 群の共有メモ（Git 外）にある。送信側の別 process の fetch で読めることを確かめた。取得側の確認は未了
- C' blind bundle の取得案内・状態: ローカル固定済み（未昇格）。evidence bundle と同じ生の証拠に、A3 凍結 commit の HANDOFF と小計画、§6 の Phase B 実装結果（発見 C の前の記録 commit `6d9d8e7e` から取った。所見を含まない）を加えた。取得案内は所見と分けた別の file で、上と同じ共有メモにある。送信側の fetch は確認済み。C' の packet を作る進行役が別 process で fetch し（hash 照合 `passed`）、中身を閲覧できた
- C' 結果の取得案内・状態: ローカル固定済み（未昇格）。C' の最終回答、stream-json の全イベント、C' への指示を `evidence stage` した（同じ task）。取得案内は同じ共有メモの別 file。取得側の確認は未了（Phase D）
- 引継ぎ票（C' の出口、2026-11-29）:
  - 次の Phase・役割と作業: Phase D（owner のマージ判断）。§7 の判定 C と §8 の C' を突き合わせ、[保存・引渡し確認](../../.agents/skills/osm-workflow/references/review-evidence.md#phase-d-の保存引渡し確認) を行う。harvest 先は無し（上の `harvest to`）。
  - 次の担当が読む範囲: 既定どおり §0〜§8。
  - 凍結した Phase A の revision と implementation base / head: 上の `implementation base commit` / `implementation head commit` 行のとおり。本票は implementation head とは別の記録 commit にある（implementation head から本票の commit までの差分は本書だけ）。引き継ぐ commit の SHA は tree の外（PR の状態ブロック）で渡す。
  - 入力の取得案内: evidence bundle、C' blind bundle、C' 結果（上の 3 欄。どれもローカル固定済み、未昇格）。
  - 必要な権限: 取得案内の fetch（同一 PC・同一 Windows ユーザーの非仮想化の pwsh、sandbox 外。`tools/Artifacts` の 3 project の Release build が要る）。Evidence の日次清掃 job の `schedule status` の確認。
  - 停止規則: §2 の判定定義。
  - 引き渡さないもの: なし（C' は完了した）。

## 1. 目的と対象外

- 目的: Streaming の距離政策を件数と時間で測る後続の測定が土台にできるように、要求の完了とロード済みの状態を Tick の番号だけで決め、照会と要求を数える、test 専用の backend を用意する。
- 利用者: なし
- 対象外:
  - oracle、runner、workload、記録、統計（S-9a-2〜4）。`WorldStreamingController` を測る事自体。
  - `FakeStreamingBackend` の変更。`Runtime/Streaming` を含む Runtime の全て。
  - 確保しない作りの検証（確保量を測る口は S-9a-4 が作る。本スライスは作りだけ揃える）。
  - 小計画 §7 の、他の 2 ラインの領域。
- 現況: 小計画 §2 の表のとおり、`FakeStreamingBackend` は完了してもロード済みにせず、完了を test が 1 件ずつ呼び、`IsLoaded` を数えず、二重要求は保留中の Add への再 Add しか見ない。
- UC ごとの利用者の入力: なし

## 2. 意思決定と受け入れ境界

- このスライスが答える問い: 測定用 backend の模型は、定義（下）どおりに完了・ロード済み・計数を返すか。
- 模型の定義（**本節が正本**。A3 で凍結する。小計画 §5.1 は本節を指す）:
  - **構築。** 候補の identity の列（重複なし）、Add の遅延、Remove の遅延（どちらも Tick 数、0 以上）を受ける。id ごとの状態は構築時に確保する。列が null・空・重複あり、列の要素が null か空文字、または遅延が負なら、構築は `ArgumentException`（派生型を含む。以下同じ）にする。列に無い id（null と空文字を含む）を渡す呼び出し（`RequestAdd` / `RequestRemove` / `IsLoaded` / id ごとの読み口）も `ArgumentException` にする（test の誤用で、duplicate ではない）。
  - **時間。** 現在の Tick は 0 から始まり、`AdvanceTick()` で 1 だけ進む。任意の Tick へ飛ぶ口は持たない。
  - **Add。** `RequestAdd(id, priority)` は `現在の Tick + Add の遅延` に完了し、その時点で id はロード済みになる。`priority` は読まず、記録もしない。
  - **Remove。** `RequestRemove(id)` は `現在の Tick + Remove の遅延` に完了し、その時点で id は未ロードになる。ロード済みの id への Remove の保留中は、完了まで id はロード済みである。
  - **保留中の Add への Remove。** Add は元の時点で完了してロード済みになり、Remove は「Add の完了と `現在の Tick + Remove の遅延` の遅い方」に完了して未ロードになる。両方が同じ Tick なら Add、Remove の順に配送する。
  - **遅延 0。** 遅延 0 の Add と、保留中の Add が無い id への遅延 0 の Remove は、呼び出しの中で完了する。状態を反映してから戻り、返る task は完了済みである（継続は生じないので、下の「再入」の対象にならない）。遅延 0 で完了した要求は `AdvanceTick()` の戻り値に出ない。duplicate の判定は即時の完了より先に行う（ロード済みの id への遅延 0 の Add は duplicate である）。保留中の Add への Remove は、Remove の遅延が 0 でも上の行に従う。
  - **配送。** `AdvanceTick()` は、進めた後の Tick が期限の完了を、要求の順に 1 件ずつ配送する。1 件の配送は「状態の反映 → その task の完了」の順で、次の 1 件は前の task の継続が戻った後に反映する。戻り値はその 1 回の `AdvanceTick()` で配送した完了だけの列（種別と id。配送が無ければ空で、前の Tick の配送を含まない）で、backend が持つ buffer の読み取り専用の view である。次の `AdvanceTick()` までだけ有効とし、その後の内容は保証しない。
  - **再入。** 配送の最中（task の継続の中）から `RequestAdd` / `RequestRemove` / `AdvanceTick` が呼ばれたら `InvalidOperationException` にする（列に無い id での再入も、再入の検査を先に行い `InvalidOperationException` にする）。拒否した呼び出しは状態も計数も現在の Tick も変えず、拒否の後も backend は通常どおり要求と `AdvanceTick()` を受け、その `AdvanceTick()` の残りの配送は続く。`IsLoaded` と読み口は呼んでよい。継続が自分で捕まえなかった例外を backend は扱わない（UniTask の扱いに従う）。
  - **duplicate。** 次の 3 種類を別々に数え、例外は投げず、状態を変えず、完了済みの task を返す: (1) 保留中の Add がある id、またはロード済みの id への Add、(2) 保留中の Remove がある id への Remove、(3) 未ロードで保留中の Add も無い id への Remove。Remove は (2) を先に見る（保留中の Add と保留中の Remove の両方がある id への Remove は (2)）。
  - **計数。** `IsLoaded` の呼び出し、Add の要求、Remove の要求を累計で数える。要求の計数は duplicate を含む全ての呼び出しの数である。計数を 0 に戻す口は持たない（区間の値は読む側が差を取る）。
  - **読み口（どれも `IsLoaded` の計数に入らない）。** 現在の Tick、保留中の Add の数、保留中の Remove の数、ロード済みの数、id ごとの「ロード済み / 保留中の Add がある / 保留中の Remove がある」。
  - **持たない物。** 呼び出しの履歴、失敗・取消・再試行・優先度の模型、要求ごとに違う遅延、乱数。
- 進める最低条件:
  - 不変条件:
    - **I1 模型が時間を自分で進めない。** 状態が変わるのは要求と `AdvanceTick` の呼び出しの中だけで、実時間・frame・thread に依らない。
      - 崩しうる経路: 完了を `UniTask.Delay` や `Yield` で作る。`Task.Delay` / `Thread.Sleep` を使う。完了の継続が `AdvanceTick` から戻った後に走る。継続の中から要求が再入して、配送中の保留の列が変わる。状態の反映より先に task が完了して、継続が古い状態を読む。
      - 探索した境界: `ISceneStreamingBackend`、`FakeStreamingBackend`、`WorldStreamingController` の完了の観測（`ObserveAddCompletionAsync`）。確認済み（実行検証レビューが source で確かめた。UniTask 2.5.11、`packages-lock.json` の hash `e5acc106`）: `UniTaskCompletionSource.TrySetResult` は継続をその場で同期に呼ぶ。`async UniTaskVoid` が未完了の task を await した継続は PlayerLoop を通らない（PlayerLoop に触れるのは IL2CPP の枝だけ）。継続の例外は `TrySetResult` の呼び出し元へ伝わらず、未観測例外として `Debug.LogException` へ行く（repo は handler を登録していない）。完了済みの task の await は同期に続く。未確認: その log で Unity Test Framework の test が落ちる事（AC9 は例外を継続の中で捕まえるので、どちらでも成り立つ）。C# は動かしていないので、AC1 でも直接確かめる。
    - **I2 誤った要求を黙って受けない。** duplicate の 3 種類は必ず数えられ、状態を変えない。
      - 崩しうる経路: 二重の Add が保留を上書きして、先の task が完了しないまま残る。未ロードへの Remove がロード済みの数を負にする。Remove を受けた時点でロード済みを外す実装にすると、Remove の保留中の Add が受理される。候補に無い id を受理して状態を増やす。
    - **I3 既存の test と Runtime を変えない。** 変更は §3 の新規 file だけである。
  - 成立条件:
    - **S1** 定義の各行が、下の「定義と確認の対応」のとおりに test か構造レビューで確かめられる。
    - **S2** 同じ要求と `AdvanceTick` の列を 2 回与えると、配送の列と計数が一致する。
    - **S3** 10,000 件の id への Add を出して進めても、定義どおりに全件がロード済みになる。
- 受け入れ条件:
  - **AC1（S1・I1）** Tick 0 に遅延 3 の Add を出す。`AdvanceTick()` を 2 回呼んだ後（Tick 2）は未ロードで task は未完了、3 回目の後（Tick 3）はロード済みで task は完了している。task に付けた継続は 3 回目の `AdvanceTick()` から戻る前に走っており、継続の中で読んだ `IsLoaded` は true である。読み口の「現在の Tick」は `AdvanceTick()` のたびに 1 増える。配送の無い `AdvanceTick()`（1 回目と 2 回目）の戻り値は空で、配送のあった Tick の次の `AdvanceTick()` の戻り値も、前の配送を含まない。Remove も同じ形で確かめる: ロード済みの id に正の遅延の Remove を出すと、期限の前は保留中の Remove = true でロード済み = true、期限の `AdvanceTick()` の後は未ロードで、Remove の task の継続の中で読んだ `IsLoaded` は false である。不合格の例: 3 回目から戻った直後に継続がまだ走っていない。継続の中の `IsLoaded` が false である。
  - **AC2（S1）** 保留中の Add に Remove を出すと、Add の期限でロード済みになり、Remove の期限で未ロードになる。次の 3 つを別々に確かめる。(a) Remove の期限が Add の期限より後: Add の期限の Tick の後はロード済み、Remove の期限の 1 つ前の Tick の後はまだロード済みで保留中の Remove = true、Remove の期限の Tick の後は未ロード。(b) `現在の Tick + Remove の遅延` が Add の期限以下（等しい場合を含む）: Add の期限の 1 回の `AdvanceTick()` が Add、Remove の順に 2 件を返し、終わりは未ロード。(c) Remove の遅延が 0 で Add が保留中: Remove の task は呼び出しから戻った時点で未完了で、(b) と同じく Add の期限に配送される。(b) と (c) では Add の task と Remove の task に継続を 1 つずつ付け（同じ task を 2 回 await しない）、継続の中から読んだ状態を確かめる: Add の継続ではロード済み = true、保留中の Add = false、保留中の Remove = true。Remove の継続ではロード済み = false、保留は両方 false。Add の継続が Remove の継続より先に走る。不合格の例: Add と Remove の状態をまとめて反映してから task を順に完了する実装（Add の継続の中でロード済みが false に見える）。(d) 期限が要求の順に並ばない列（Add 3 / Remove 1）: Y をロード済みにしておき、Tick 3 に X へ Add（期限 6）、Tick 4 に X へ Remove（期限 6）、続けて Y へ Remove（期限 5）を出す。Tick 5 の戻り値は Y の Remove だけで Y は未ロード、Tick 6 の戻り値は X の Add、X の Remove の順である。不合格の例: Remove を要求の順の列で持ち、先頭の期限が来るまで後ろを出さない実装（Tick 5 の戻り値が空になる）。
  - **AC3（S1）** 遅延 0 の Add と、保留中の Add が無い id への遅延 0 の Remove は、呼び出しの中で完了し、返る task は完了済みである。遅延 0 で完了した要求は、次の `AdvanceTick()` の戻り値に出ない。呼び出しから戻った直後に、Add ではロード済み = true、Remove ではロード済み = false で、保留中の Add の数と保留中の Remove の数はどちらも 0 である。
  - **AC4（I2。失敗経路）** 次の 7 つを 1 件ずつ出す: 保留中の Add がある id への Add、保留中の Add と保留中の Remove の両方がある id への Add（種類は (1)）、ロード済みの id への Add、ロード済みで Remove の保留中の id への Add、保留中の Remove がある id への Remove、保留中の Add と保留中の Remove の両方がある id への Remove（種類は (2)）、未ロードで保留も無い id への Remove。それぞれ、対応する種類の duplicate の計数が 1 増え、返る task は完了済みで、呼び出しの直後の保留の数とロード済みの数は呼び出しの前と同じである。先に出した要求は元の期限で完了する。「ロード済みの id への Add」は、Add の遅延が 0 の instance でも 1 件確かめる（即時に完了せず duplicate になる）。
  - **AC5（S1）** `IsLoaded`、Add、Remove の計数が呼び出しの数と一致する。有効な Add 1 回と duplicate の Add 1 回の後、Add の計数は 2、duplicate は 1 である。duplicate の Remove も Remove の計数に入る。読み口を何回呼んでも `IsLoaded` の計数は増えない。
  - **AC6（S2）** 同じ列を 2 つの instance に与えると、`AdvanceTick()` が返す列と全ての計数が一致する。同じ期限の完了は要求の順に並ぶ。この順は、id の序数順とも構築時の列の順とも違う順で要求して確かめ、違う id の Add と Remove が同じ期限になる case を 1 つ含める（Add を全部出してから Remove、のような種別ごとの並びにならない事）。違う id の 2 つの Add が同じ期限の時、先の Add の継続の中から読むと、後の id はまだ未ロードで、保留中の Add が true である。
  - **AC7（S3）** 10,000 件の id に Add を出して期限まで進めると、ロード済みの数が 10,000、保留が 0 になる。別の新しい instance で、10,000 件の Add を全て保留にしたまま 10,000 件の Remove を出し、Add と Remove の期限を同じ Tick に揃えると、その 1 回の `AdvanceTick()` が 20,000 件を返し、duplicate は 0、終わりは全件が未ロードである。view の再利用と読み取り専用である事は構造レビューで見る（期限を過ぎた view の内容は契約にしない）。
  - **AC8（I1・I3）** `git diff --name-status <A3 凍結 commit> <implementation head>` が、§3 の 5 file の追加と、本書（`docs/handoff/STREAMING_BENCHMARK_BACKEND.md`）への実装・レビューの記録だけである。他の計画の文書の変更は含めない（implementation base からの差分には計画の文書 4 file が入るので、基準にしない。Phase B は `develop` を branch へ取り込まない）。`pwsh tools/contract-audit.ps1`（`Task.Delay` / `Thread.Sleep`、`#nullable enable`、`record` を含む）と `pwsh tools/docs-audit.ps1` が違反なし。
  - **AC11（I3）** GO 候補 head の全 EditMode 回帰（空 filter）が failed 0 で、XML に `StreamingBenchmarkBackendTests` の test が §5 の「XML で確かめる集合」のとおり入っている。本スライスと関係の無い test が落ちた時の扱いは §5 に従う。
  - **AC9（I1。失敗経路）** task の継続の中から `RequestAdd`、`RequestRemove`、`AdvanceTick` を呼ぶと、それぞれ `InvalidOperationException` になる。test の継続は例外を自分で捕まえて記録し、`AdvanceTick()` から戻った後に確かめる（継続から例外を漏らすと、UniTask の未観測例外として log に出て、別の理由で test が落ちる）。拒否した呼び出しの直前と直後に継続の中で読み口を読み、計数・保留の数・現在の Tick が変わっていない。同じ `AdvanceTick()` の後続の配送は行われている。戻った後、現在の Tick は 1 だけ進んでおり、次の `RequestAdd` と `AdvanceTick()` は通常どおり受理される。
  - **AC10（I2。失敗経路）** 構築時の列に無い id（null と空文字を含む）で `RequestAdd`、`RequestRemove`、`IsLoaded`、id ごとの読み口を呼ぶと `ArgumentException` になり、計数と状態は変わらない。構築は、列そのものが null、列が空、列に重複がある、列の要素が null、列の要素が空文字、遅延が負、のそれぞれで `ArgumentException` になる。
- 定義と確認の対応（S1。判定 C はこの表で漏れを見る）:

  | 定義の行 | 確かめる方法 |
  |---|---|
  | 構築 | AC10 |
  | 時間 | AC1（現在の Tick）。任意の Tick へ飛ぶ口が無い事は構造レビュー |
  | Add | AC1 |
  | Remove | AC2 (a)、AC4（Remove の保留中もロード済み） |
  | 保留中の Add への Remove | AC2 |
  | 遅延 0 | AC3（戻り値に出ない事を含む）、AC2 (c)。duplicate の判定が先である事は AC4 の「ロード済みの id への Add」を遅延 0 の instance でも 1 件確かめる |
  | 配送 | AC1（戻り値は当該 Tick の配送だけ）、AC2（中間の状態、(d) の期限が要求の順に並ばない列）、AC6（要求の順）、AC7（件数）。戻り値の view の再利用と読み取り専用は構造レビュー |
  | 再入 | AC9 |
  | duplicate | AC4 |
  | 計数 | AC5 |
  | 読み口 | AC1、AC2、AC5、AC6 |
  | `priority` を読まない、持たない物 | 構造レビュー（test では示せない） |
  | 実装制約の「全件を走査・整列しない」「buffer を伸ばさない」「履歴を溜めない」 | 構造レビュー（発見 C が code を読んで判定する。時間や確保の test は足さない） |
- ここでは答えない問いと所有する後続スライス:
  - oracle と runner が件数を正しく数えるか → S-9a-2
  - runner が、どの id に要求が出たかを知る方法 → S-9a-2。この backend は履歴を持たず、遅延 0 の完了は `AdvanceTick()` の戻り値に出ない。S-9a-2 は、正の遅延の workload で Tick の前後の id ごとの状態の差から復元できる条件を示すか、要る最小の観測の口を S-9a-2 で足す。本スライスでは履歴も通知も足さない
  - Controller が件数の予算に収まるか → S-9a-3
  - 時間と確保 → S-9a-4。backend 自身が測定中に確保しない事の確認も S-9a-4
  - 実物の SceneDirector との一致 → S-9b（`SEASON_WORLD_DESIGN.md` §6）
- スライス分割の判断: 契機なし。小計画 §4 で分けた後の 1 本で、問いは 1 つ、新規 code は約 530 行である（A2 と見直しと実行検証の反映で約 400 行から増えた。問いは 1 つのままで、増えたのは test である。backend は約 260 行のまま）。500 行の警報に当たるが、test の case を別のスライスに分けると測定器の正しさを 1 回で判定できなくなるので、分割しない。
- 判定定義: **GO** は I1〜I3 と S1〜S3 を満たす事（AC1〜AC11 が全て合格）。**NO-GO** はそのいずれかを満たさない事。
- 停止規則: 進める最低条件を満たし、現在の問いに致命的な反証がなければ GO で終了する。最低条件未達のまま終了しない。oracle や runner を作り始めたら停止する。
- A3 後の例外承認: なし
- 決定記録: §9 の D1（版 1、2026-11-29）
- 本文へ転記した実装制約:
  - Unity 側の `.cs` は先頭に `#nullable enable`。`record` を使わない。
  - test で `Task.Delay` / `Thread.Sleep` を使わない。
  - asmdef の参照を足さない。既存の `OneStarMaker.Tests` に置く。
  - repo 相対 path は 150 文字以内（`tools/path-budget.json`）。
  - 長い実行で確保が伸びない作りにする: 呼び出しの履歴を溜めない。id ごとの状態は構築時に受けた identity の列で確保する。`AdvanceTick()` の戻り値は再利用する buffer にする。保留ごとの completion source の確保は本スライスでは許容する（要求を出さない Tick では走らない。確保量の確認は S-9a-4）。
  - backend が測定を支配しない作りにする（後続の S-9a-4 は `controller.Tick` の中の `IsLoaded` / `RequestAdd` / `RequestRemove` ごと測る）: identity から状態への索引を構築時に作る。`IsLoaded` と要求の受付で、候補の全件も保留の全件も走査・整列しない。配送の buffer は、同じ Tick に Add と Remove の両方が全候補分（候補数の 2 倍）来ても伸ばさずに済む大きさで確保する。`AdvanceTick()` の処理は Tick の時間の測定の外である。時間や確保を測る code と test は本スライスでは足さない。
  - Remove の期限は要求の順に単調ではない（保留中の Add への Remove は Add の期限まで延びる）。期限ごとに、要求の順で取り出せる持ち方にする。
  - 完了には pool しない `UniTaskCompletionSource` を使う（`AutoResetUniTaskCompletionSource` は結果の取得で返却され、その後に task の状態を読むと例外になるので、AC1・AC4 の「task は完了している」を継続の後に読めない）。
  - Unity テストは Phase C。Phase B は Editor での compile 確認まで。
- 未決事項:
  - A1 の U1（保留中の Add への Remove の模型は 1 通りで足りるか）と U2（duplicate を例外ではなく計数にする）は、A2 で「1 通りで足りる」「計数でよい」となり、その形で定義に入れた（§5.1）。
  - なし（目的の文言は owner が「変えない」と裁定した。§5.1）。

## 3. 責務マップ

新規 file は `unity/Assets/OneStarMaker/Tests/Streaming/Benchmark/` に置く（asmdef は既存の `OneStarMaker.Tests`、namespace は `OneStarMaker.Tests.Streaming.Benchmark`）。所有者は test で、寿命は test の 1 件の中だけである。`.meta` は Editor が作る。

| file | 責務 | 依存 | 公開面 | 行数（現在 → 見込み） |
|---|---|---|---|---|
| `StreamingBenchmarkBackend.cs` | §2 の模型。`ISceneStreamingBackend` の実装、Tick 番号での完了、計数、保留とロード済みの読み口 | `ISceneStreamingBackend`、UniTask | `internal` | 0 → 約 260 |
| `StreamingBenchmarkBackendTests.cs` | AC1〜AC7、AC9、AC10 | 上 | test | 0 → 約 270 |

変更 file は 5 つ: 上の 2 file、それぞれの `.meta`、新しい folder `Benchmark` の `.meta`（`Benchmark.meta`）。

配置の理由: `FakeStreamingBackend` に遅延と計数を足すと既存の test の前提（例外、手動の完了）が変わるので、別の型にする。後続の測定器と同じ folder に置き、Runtime には置かない。行数の警報は合計 500 行に当たる（約 530 行）。非分割の理由は §2「スライス分割の判断」。3 責務と 50% 増には当たらない。

## 4. 実装計画

- 変更対象: §3 の 2 file。
- 順序: backend を作る → test を書く → Editor で compile を確認する。1 commit。
- test の書き方（Phase C が XML と AC を突き合わせられるようにする）:
  - 全て同期の `[Test]` にする（`[UnityTest]`、PlayerLoop、frame の待ちを使わない）。
  - 継続は、Controller の `ObserveAddCompletionAsync` と同じ形（task を 1 回だけ await する `async UniTaskVoid` の観測 method）で付ける。Controller が実際に使う形で I1 を確かめるためである。
  - test method の名前を `AC<番号>_` で始める（例: `AC2_RemoveOnPendingAdd_...`）。1 つの AC に複数の test があってよい。
  - `.meta` は手で書かず、Editor が作った物を commit する。
- Phase B の出口の記録（§6）: Editor での compile 確認の方法と結果（Console の error 0）、確認できなかった場合はその旨、test 未実行である事。
- Phase B から Phase A へ差し戻す条件: 模型の定義どおりに作れない（`UniTaskCompletionSource` の継続が同期に走らない等）。asmdef の参照か Runtime の変更が要ると分かった。
- 行数: 1 file が 300 行を超えるか、合計が 500 行を超えた時は、止めずに理由を §6 に書く（構造レビューの警報で、分割の命令ではない）。
- 対象外を維持する方法: 変更 file を AC8 で照合する。

## 5. テストとレビュー計画

- 単体テスト: `StreamingBenchmarkBackendTests`（AC1〜AC7、AC9、AC10）。
- 差し戻し中の起点 `-Filter`: `OneStarMaker.Tests.Streaming`（既存の Streaming の test と新しい fixture。限定実行では XML で新しい fixture の test が入った事を確かめる）
- 判定必須テスト（GO 候補 head）: 全 EditMode 回帰 `pwsh tools/run-tests.ps1`（空 filter、1 process）
- XML で確かめる集合（判定 C）: fixture `OneStarMaker.Tests.Streaming.Benchmark.StreamingBenchmarkBackendTests` に、名前が `AC1_`、`AC2_`、`AC3_`、`AC4_`、`AC5_`、`AC6_`、`AC7_`、`AC9_`、`AC10_` で始まる test がそれぞれ 1 件以上あり、全て Passed である。AC2 は (a)(b)(c) を別の test か別の case として持つ。全体の件数は固定しない（他の fixture の件数は本スライスの条件ではない）。接頭辞だけでは AC の中の個々の case の漏れは分からないので、判定 C は §2 の AC の文と「定義と確認の対応」の表を test の code と突き合わせて、case ごとに確かめる。test の名前と件数をこれ以上は固定しない。
- 本スライスと関係の無い test が全 EditMode 回帰で落ちた時: GO にしない。同じ test が A3 凍結 commit でも落ちる事を同じ環境の実行で示し、その証拠を付けて owner に返す（本スライスの欠陥ではないので B へは戻さない。owner が GO の扱いを決める）。Unity の終了時の native stall と `0xC0000005` は [Harness README の停止規則](../../tools/Harness/README.md#unity終了時の既知native-stallと調査の停止規則) に従い、XML が完成していれば XML と log の末尾で判定する。
- 判定の evidence に入れる物: `run-tests.ps1` の出力一式（XML、Unity の log、step の記録）、`git diff --name-status <A3 凍結 commit> <implementation head>` の出力、2 つの audit の出力。
- 全 EditMode 回帰の適用除外: なし
- 統合・Unity テスト: 上だけ。
- 操作・実行時・目視条件の検証経路: なし。動作確認は `対象なし`。
- 未知の操作経路の疎通結果と、必要な検証支援・確認地点: なし（既存の EditMode の経路だけを使う）
- 人間の判断が必要な条件: なし
- 高コスト証拠: なし
- 判定 C の照合 script の方式: なし（test の XML の合否で足りる）
- 機械検査: `pwsh tools/contract-audit.ps1`、`pwsh tools/docs-audit.ps1`
- A0/A1 主担当・モデル・ベンダー: Cloud の計画担当（owner の 2026-11-27 の指示により、文書にモデル・製品の割当を書かない）
- C' 用に予約した担当・モデル・ベンダー: owner が 2026-11-27 に指名した（A・B・C と外部計画レビューに関与していない系統。名前は owner の指示により文書に書かず、起動の時に owner が渡す）
- 独立性の強化条件を満たせない場合の理由: 該当なし（risk は `low`）

### 5.1 A2 の独立レビューと A3 の採否

- A2 独立レビュー（2026-11-27。互いの指摘を見せていない。モデル・製品の名前は owner の指示により書かない）:
  - **アーキテクチャゲート。** 担当: 主担当と別のモデルの独立した担当。入力版: 固定 base `c4bf4143186840b1d19010bec12c59e2cb43f3da`、本書の copy の sha256 `b11abe9114fd41862098a2bed8d1fc672355c3fad5e07c91998385e1571a4d5f`、小計画の copy の sha256 `ea2c7de7d271e6797ad73f9d48178773371a3dd403ac45aee96c2f5b352abc2a`。結果: blocker なし、major 6 件、minor 6 件、note 5 件。「A3 へ進めてよい。凍結の前に major を反映する」。
  - **目的レビュー。** 担当: 上の 2 者と別のモデルの独立した担当。入力: §1 の目的の原文だけ（利用者は `なし`）。原文の sha256 `93bdfc28be0a62196f0847446911a4a6f9fb5548da915f9eb03c91e75c83b286`。
- A3 統合担当・採否（統合は A1 の主担当。凍結の判断は owner）:

  | # | 出所 | 指摘 | 採否 | 反映 |
  |---|---|---|---|---|
  | G1 | ゲート major | 「遅延 0 は呼び出しの中で完了」と「保留中の Add への Remove は遅い方」が、Remove の遅延 0 で矛盾する | 採用 | 定義「遅延 0」、AC2 (c)、AC3 |
  | G2 | ゲート major | 「保留中の id への Add」が、Remove の保留を含むか読めない | 採用 | 定義「Remove」「duplicate」(1)、AC4 |
  | G3 | ゲート major | 構築引数（遅延だけ）と実装制約（候補数で確保）が食い違う。候補に無い id が未定義 | 採用 | 定義「構築」、AC10 |
  | G4 | ゲート major | 任意の Tick へ進める口の「現在の Tick」と、継続からの再入が未定義 | 採用 | 口を 1 Tick ずつ進める `AdvanceTick()` に絞り、配送中の再入を例外にした。定義「時間」「再入」、AC9 |
  | G5 | ゲート major | 状態の反映と task の完了の順序が未定義 | 採用 | 定義「配送」、AC1 |
  | G6 | ゲート major | 後続の oracle に、id ごとの保留の有無の読み口が足りない。配送の 1 件に完了 Tick が無い | 一部採用 | id ごとの保留の読み口を足した。完了 Tick は、1 Tick ずつ進める形にしたので現在の Tick と同じになり、足さない |
  | G7 | ゲート minor | 要求の計数が duplicate を含むか、読み口が照会数に入るかが読めない | 採用 | 定義「計数」「読み口」、AC5 |
  | G8 | ゲート minor | 過去の Tick を渡した時が未定義 | 採用（G4 で消えた） | 任意の Tick を渡す口が無い |
  | G9 | ゲート minor | 戻り値の列と保留ごとの completion source が「確保が伸びない作り」と食い違う | 採用 | 戻り値は再利用する buffer。completion source は許容と明記 |
  | G10 | ゲート minor | 「小計画 §5.1 と同じ」が事実と違う | 採用 | 本書 §2 を正本にし、小計画 §5.1 は本書を指す |
  | G11 | ゲート minor | 変更 file の照合に `.meta` が入っていない | 採用 | §3、AC8 |
  | G12 | ゲート minor | AC1・AC2・AC4 の時点の書き漏れ | 採用 | AC1、AC2 (b)、AC4 |
  | G13 | ゲート minor | `priority` の扱いが無い。duplicate の 3 種類別は合計で足りる | 一部採用 | `priority` は読まないと明記。3 種類別は診断に使えて費用が小さいので残す |
  | G14 | ゲート note | duplicate に完了済みの task を返すと Controller の in-flight の会計が実物とずれる。duplicate が出た後の件数の測定は無効として扱うべき | 後続へ移送 | S-9a-2（小計画 §4） |
  | G15 | ゲート note | U1: 模型は 1 通りで足りる。U2: 計数でよい。規模は適切 | 採用 | 未決事項から外した |
  | M1 | 目的 | 計数のリセット・履歴・通知は要らない（test ごとに作り直せば済む） | 採用 | 定義「計数」から 0 に戻す口を外した |
  | M2 | 目的 | 重複する要求も、呼ばれた数のまま数える | 採用 | G7 と同じ |
  | M3 | 目的 | 失敗・取消・再試行・優先度・乱数・実時間を作らない | 採用（初稿どおり） | 定義「持たない物」 |
  | M4 | 目的 | 完了までの Tick 数を要求ごとに変えられる | 不採用 | 小計画 §5.2 の 24 workload は一律の遅延で足りる。要る workload が出た時に足す |
  | M5 | 目的 | 既存の `IAssetManagement` 経由・寿命スコープに沿う | 不採用 | この backend は asset をロードしない。差し替えの境界は既存の `ISceneStreamingBackend` で、新設しない |
  | M6 | 目的 | Tick を進める独自の loop や UpdateSystem への登録を作らない | 採用（初稿どおり） | Tick は test が `AdvanceTick()` で進める |

- **目的の文言（owner が「変えない」と裁定済み。上の「owner の裁定」）:** 目的レビューは、目的の文だけからは次が読めないと指摘した: Tick の番号の出所、完了までの Tick 数の決め方、ロード済みの状態の単位と戻り方、「照会」の意味、数える対象の区別、test 専用の範囲、差し替える抽象が既存か新設か、後続の測定が要る値。目的・利用者の文言への指摘の採否は owner が裁定する。統合担当の案は「文言を変えない」である。理由: どれも §2 の定義で答えており、目的の文に入れると定義の写しになる。文言を変える裁定なら、変えた原文で目的レビューを 1 回やり直してから凍結する。
- A2 の入力の base について: A2 のゲートは `c4bf4143` を読んだ。implementation base は `61b60e63` である。2 つの差分は `docs/` の 4 file だけで、`unity/` 配下に差分は無い（`git diff --stat 61b60e6 c4bf414`）。ゲートが読んだ code は implementation base と同じである。
- Draft PR #218 の外部計画レビュー（2026-11-27、owner のアカウントからの投稿。入力は head `03eb1ced`。判定「S-9a-1 は小修正後に凍結推奨」）。下の採否は統合担当の案で、確定は owner の凍結判断による:

  | # | 指摘 | 採否（案） | 反映 |
  |---|---|---|---|
  | E1 | Major 1: AC2・AC6 は配送の順だけでなく、各完了の継続から見える中間の状態を固定する | 採用 | AC2、AC6 |
  | E2 | Major 2: backend の hot path の計算量、配送 buffer、`AdvanceTick` が測定の外である事を決める。件数の runner の観測の境界を残す | 採用 | 実装制約、「ここでは答えない問い」、小計画 §4 |
  | E3 | Minor: AC8 の差分の基準を A3 凍結 commit からにする。A2 の入力 base と implementation base の違いを確かめる | 採用 | AC8、上の行 |
  | E4 | 申し送り（S-9a-2/3）: 観測の時系列、B4 の導出、starvation の区別、duplicate は FAIL と記録 | 後続へ移送 | 小計画 §4・§5.3・§5.4・§6 |
  | E5 | 申し送り（S-9a-2/3）: 収束は `desired ⊆ resident ⊆ retain`。親計画の「`desired = resident`」を直す。B3 は模型の条件 | 採用 | 小計画 §5.4、`SEASON_WORLD_DESIGN.md` §6 |
  | E6 | 申し送り（S-9a-4）: 全 Tick・要求を出した Tick・静かな Tick の分布を分けて記録する。条件を A3 で固定する | 後続へ移送 | 小計画 §4・§5.3 |
  | E7 | 申し送り（S-9a-6）: 先行するのは純政策の値の emit と表示の基盤だけ。T-08 の完了は S-9b | 採用 | 小計画 §4、`SEASON_WORLD_DESIGN.md` §6 |
  | E8 | 目的の文言は変えなくてよい。M4・M5 の不採用、模型 1 通り、duplicate の計数に賛成 | —（owner の裁定の入力） | — |

- **owner の裁定（2026-11-27）:** 採否は外部計画レビューの推奨どおりとする。これにより次が確定した。
  - E1〜E8 と R1〜R7 の採否は、下の 2 つの表の「採否（案）」のとおり。
  - 目的の文言は変えない。目的レビューのやり直しは要らない。
  - A2 の M4（要求ごとの遅延）と M5（`IAssetManagement` 経由）は不採用。模型は 1 通り（保留 unload）、duplicate は計数。
  - C' は、A・B・C と外部計画レビューに関与していない担当を owner が指名する。
  - スライス分割と A2 の全面再実施はしない。
  - 凍結は、凍結前再レビューの反映の後に owner が指示した（§0 の A3 凍結記録）。
- 凍結前の実行検証レビュー（2026-11-27、owner の依頼。担当は主担当が起動した独立した担当。入力: head `60cc4b06307fd4dba8154cd280b36e781e0b4b8d`、本書の copy の sha256 `675ca8e62ffb0136e50bb4811bfcd02b276e21d6e67767b8c56a78f322f2df93`、小計画の copy の sha256 `f5d3b306502dc33ff0660286e4d2b4b9f34953242421d8e199681fb913199bdd`）:
  - **やった事。** §2 の定義だけから模型を python で実装し、AC を test にして通した。誤実装を 24 個作り、AC を全て通る物を探した。Controller の Tick を python に写して模型と組み、小計画の 24 workload（1,000 と 10,000 候補、縮小なし）と乱数の列 約 25 万を回した。UniTask の source（lock の hash の commit）を読んだ。
  - **限界。** C# は 1 行も動かしていない。全て python の写しでの結果である。script と結果は Git に入れておらず、Cloud の作業領域にあるだけで保存していない（Artifact Storage へは Cloud から届かない）。判定の証拠には使えない。
  - **結論。** blocker なし。定義だけで実装でき、状態（5 つ）× 操作（3 つ）の全ての組が定義の 1 行で決まる。UniTask の前提は source の読解で成り立つ。major は 1 群: AC を全て通る誤実装が 12 個あった。Controller の写しと組んだ試行では duplicate も配送中の再入も出なかったが、これは python の写しと有限の入力での探索で、C# で成り立つ事実ではない（S-9a-2 の最初の疎通と S-9a-3 の測定が確かめる）。
  - 採否（どれも既存の AC への 1〜2 文の追加で、模型の動きを変えない。凍結前再レビューが V1〜V7・V9 の採用、V8 の不採用、V10 の移送を推奨し、owner が凍結で確定した）:

  | # | 指摘 | 採否 | 反映 |
  |---|---|---|---|
  | V1 | major: 種別ごとの列で持ち、先頭の期限が来るまで後ろを出さない実装が AC を通る（実装制約から最も自然に出る形）。Remove の期限は要求の順に単調でない | 採用 | AC2 (d)、実装制約 |
  | V2 | major: 保留中の Add への Remove の期限が 1 Tick 早い実装が通る（測定値が変わる） | 採用 | AC2 (a) |
  | V3 | major: 戻り値を溜め続ける実装、遅延 0 の完了を次の戻り値に入れる実装が通る（後続の stale の計数が変わる） | 採用 | 定義「配送」「遅延 0」、AC1、AC3 |
  | V4 | minor: 同じ期限の順を id 順・列の順・種別ごとにした実装が通る | 採用 | AC6 |
  | V5 | minor: 拒否の後に guard を戻し忘れる実装、拒否した `AdvanceTick` が Tick だけ進める実装が通る。「拒否の後に変わらない」を戻った後に読むと文面どおりにならない | 採用 | 定義「再入」、AC9 |
  | V6 | minor: duplicate になる組は 7 つで、AC4 は 6 つ（両方の保留がある id への Add が無い） | 採用 | AC4 |
  | V7 | note: duplicate の Remove が計数に入る例が無い。列に無い id での再入の例外の型。Remove の保留中のロード済みの文。遅延 0 と duplicate の先後。AC10 の null と空文字 | 採用 | AC5、定義「再入」「Remove」「遅延 0」、AC10 |
  | V8 | note: 配送の中で読む現在の Tick を固定する | 不採用 | 測定値を変えず、要る利用者が無い |
  | V9 | note: UniTask の前提は確認済み。pool する completion source では AC1・AC4 の読み方ができない | 採用 | I1、実装制約 |
  | V10 | 小計画への入力（B4 の反例と式の候補、テレポートの読み、workload の値） | 後続へ移送 | 小計画 §4 |

- Draft PR #218 の凍結前再レビュー（2026-11-27、owner のアカウントからの投稿。入力は head `b85d4872`。判定「S-9a-1 の設計に新たな blocker なし。Python の実行検証の結論の扱いを直してから凍結を推奨。これ以上 mutation を潰すために A3 を膨らませない」）と owner の凍結:

  | # | 指摘 | 採否 | 反映 |
  |---|---|---|---|
  | F1 | 保存していない Python の写しの結論を、実物で成り立つ事実として書かない。stale の残留は Remove の遅延 1 でも 0 Tick に限らない。「テレポート中は何も resident にならない」は重なりの記述と合わない。B4 の式は候補として扱う | 採用 | 小計画 §4 の実行検証の節を「未検証の参考」に縮め、数値と 2 つの一般化を消した。上の「結論」の書き方 |
  | F2 | S-9a-2 の最初に、実物の Controller を新しい backend につなぐ小さい疎通を置く。本スライスの scope は増やさない | 後続へ移送 | 小計画 §4 |
  | F3 | S-9a-4 の測定値 A は同期の `controller.Tick` の区間で、政策の総 CPU 時間ではないと明記する | 後続へ移送 | 小計画 §4 |
  | F4 | 追加の Python 模型、mutation の基盤、独自の profiler、Runtime の計測 hook は要らない。C' を予約して凍結し、Phase B へ進む。C# の単体 test と疎通で反証が出た時だけ相応の Phase に戻る | 採用 | 凍結（§0） |

- Draft PR #218 の外部計画再レビュー（2026-11-27、owner のアカウントからの投稿。入力は head `0c0adb8`。判定「S-9a-1 はごく小さい AC の補正後に凍結推奨」。E1〜E8 の採否案には全て賛成、目的の文言は変更不要、スライス分割と A2 の全面再実施は不要、との意見）。下の採否は統合担当の案で、確定は owner の凍結判断による:

  | # | 指摘 | 採否（案） | 反映 |
  |---|---|---|---|
  | R1 | AC7 の「続けて」は全件ロード済みからの Add になり duplicate になる。新しい instance で、全 Add を保留中に全 Remove を出す。期限を過ぎた view の内容は契約にしない | 採用 | AC7、定義「配送」、対応表 |
  | R2 | AC3 に呼び出し直後の状態と保留数。ロード済みへの正の遅延の Remove の case。両方の保留がある id への Remove が種類 (2) になる case | 採用 | AC3、AC1、AC4 |
  | R3 | AC10 は列そのものの null・空と、要素の null・空を区別し、どちらも拒否する | 採用 | 定義「構築」、AC10 |
  | R4 | AC 接頭辞だけでは case の漏れを検出できない。判定 C が対応表で case を照合すれば足り、名前や件数をこれ以上固定しない | 採用 | §5「XML で確かめる集合」 |
  | R5 | AC8 の `docs/handoff` の許容を本書の記録に限る | 採用 | AC8 |
  | R6 | C' は A・B・C と外部計画レビューに関与していない担当を owner が予約する | 採用 | §5 |
  | R7 | 後続（S-9a-2〜4、P5）への提言 | 後続へ移送 | 小計画 §4・§5.2・§5.3・§5.4・§6 |

- Phase C の観点の見直し（2026-11-27、主担当。owner の依頼。レビューではなく、判定 C が合否を決められない所を埋めた）:

  | # | 判定できなかった所 | 直し方 |
  |---|---|---|
  | C1 | S1「定義の各行に対応する test」に対応表が無く、漏れを判定できない。test では示せない行（`priority`、持たない物、実装制約）の判定方法が無い | 「定義と確認の対応」の表。test で示せない行は構造レビューと明記 |
  | C2 | 判定 C は XML の test 名と件数で必要な集合を確かめるが、名前も件数も決まっていない | test 名を `AC<番号>_` で始める。§5「XML で確かめる集合」 |
  | C3 | 構築の引数が不正な時（null、空、重複、負の遅延）が未定義 | 定義「構築」、AC10 |
  | C4 | AC9 で継続から例外を漏らすと、未観測例外の log で test が別の理由で落ちる。拒否の後の状態と残りの配送が未定義 | 定義「再入」、AC9 |
  | C5 | 継続の付け方が決まっておらず、PlayerLoop に依る書き方をされると EditMode で不定になる | §4「test の書き方」（同期の `[Test]`、Controller と同じ観測の形） |
  | C6 | AC8 が file の差分・audit・全回帰を 1 つに束ね、無関係な test の失敗の扱いが無い | AC8 と AC11 に分けた。§5 に無関係な失敗の扱い |
  | C7 | 戻り値の view の「次の `AdvanceTick` まで有効」と buffer の大きさを確かめる条件が無い | AC7 |
  | C8 | duplicate の (2) と (3) の優先、遅延 0 と再入の関係が読めない | 定義「duplicate」「遅延 0」 |
  | C9 | Phase B の compile 確認の記録と、行数の警報に当たった時の扱いが無い | §4 |
  | C10 | C' の担当が「未定」のままで、凍結の時に誰が決めるかが無い | §5（owner が凍結の時に決める） |

  模型の動き（完了の時点、順序、duplicate の種類）は変えていない。変えたのは、未定義だった入力の扱い（C3、C4）と、確認の方法である。
- 設計の変更（G4 の口の絞り込み、G6 の読み口の追加）に対するアーキテクチャゲートの再レビュー: 不要と判断した。どちらもゲートの提案をそのまま採った物で、口を減らす向きの変更である。Draft PR の外部計画レビューはこの形を読んだ上で、凍結推奨とした。E1〜E3 は test と実装制約の追加で、模型の定義を変えないので、再レビューは不要と判断した。

## 6. Phase B 実装結果

- implementation head: `1a453eac05a83cc01c8a9d84c9d795b1bde16853`（§0 の欄と同じ）。`git diff --name-status <A3 凍結 commit> <implementation head>` は §3 の 5 file の追加だけ（`Benchmark.meta`、2 file とそれぞれの `.meta`）。`.meta` は Editor が作った物である。
- 実装した物:
  - `StreamingBenchmarkBackend.cs`（`internal sealed`、`ISceneStreamingBackend`）: §2 の模型。id ごとの状態（ロード済み、保留中の Add / Remove の completion source、保留中の Add の期限）は構築時の列の添字で配列に持ち、identity から添字への索引を構築時に作る。保留は「期限 → 要求の順の列」の辞書で持ち、`AdvanceTick()` はその Tick の列だけを取り出して配送する（全件を走査・整列しない）。空になった列は使い回す。戻り値は候補数の 2 倍で確保した buffer の読み取り専用の view で、毎回同じ instance を返す。完了は pool しない `UniTaskCompletionSource`。配送中の印は `finally` で外す。
  - `StreamingBenchmarkBackendTests.cs`: 19 method（`TestCase` / `TestCaseSource` の case を展開すると 28 case）。全て同期の `[Test]`。継続は `ObserveAddCompletionAsync` と同じ形（task を 1 回だけ await する `async UniTaskVoid`）で付け、継続の中では Assert せず値を記録して `AdvanceTick()` の後に確かめる。名前の接頭辞は `AC1_`〜`AC7_`、`AC9_`、`AC10_`。AC2 は `AC2a_`、`AC2b_`（`TestCase` で Remove の期限が Add より前の場合と等しい場合）、`AC2c_`、`AC2d_` に分けた。
- HANDOFF との差（どれも §2 の定義を変えない実装詳細）:
  - 公開面の名前: 読み口は `CurrentTick`、`PendingAddCount`、`PendingRemoveCount`、`LoadedCount`、`PeekLoaded(id)`、`HasPendingAdd(id)`、`HasPendingRemove(id)`。計数は `IsLoadedCallCount`、`AddRequestCount`、`RemoveRequestCount`、`DuplicateAddCount`（種類 (1)）、`DuplicateRemoveOnPendingRemoveCount`（(2)）、`DuplicateRemoveOnUnloadedCount`（(3)）。戻り値の要素は入れ子の `Completion`（`CompletionKind` と id）。file を増やさないため型は backend の中に入れ子にした。
  - 構築の例外: 列が null なら `ArgumentNullException`、遅延が負なら `ArgumentOutOfRangeException`（どちらも `ArgumentException` の派生）。test は派生を許す `Assert.Catch<ArgumentException>` で確かめる。
  - Tick と計数の型は `long`（長い測定で桁あふれしないため）。
  - test の追加: AC9 に「列に無い id での再入」の case を足した（§2 の再入の行の括弧書き）。AC6 の列には保留中の Add への Remove と duplicate の Add を 1 件ずつ入れ、期限 4 の配送を `Add:c3, Remove:c1, Add:c0, Add:c2, Remove:c2` で確かめる。
- 新しい事実: なし（分類の対象なし）。UniTask の継続が同期に走る事は compile の段では確かめられないので、AC1・AC2・AC6・AC9 の Phase C の実行で確かめる。
- compile 確認: Phase B の worktree の `unity/` を Unity 6000.6.9f1 で開き（`unity open`。Library は新規 import）、`tools/unity-editor.cmd` の `recompile_status`（`compilationFailed: false`）と `eval`（`EditorUtility.scriptCompilationFailed` = false、`OneStarMaker.Tests` に 2 型が載っている、`LogEntries` の error 0）で確かめた。Console の warning 142 件は既存で、Editor.log に新しい 2 file の名前は出ていない（警告も error も無い）。Editor が開いた時に書き換えた `unity/Assets/Settings/UniversalRenderPipelineGlobalSettings.asset` は範囲外なので戻し、commit していない。
- 機械検査: `pwsh tools/contract-audit.ps1` は errors=0 warnings=0。`pwsh tools/docs-audit.ps1` は errors=0、warnings=1（`docs/handoff/PLAY_CONTENT_RESOLUTION_PROGRAM.md` の harvest の頃合い。本スライスと無関係の既存の警告）。
- 未実行: Unity テスト（起点 filter、全 EditMode 回帰とも。Phase C の担当）。AC11 は未判定。
- 行数: `StreamingBenchmarkBackend.cs` 416 行、`StreamingBenchmarkBackendTests.cs` 562 行、合計 978 行（見込みは約 260 + 約 270）。1 file 300 行超と合計 500 行超の両方に当たる。理由: backend は寿命・順序・失敗境界の契約を残したコメント（`//` 71 行と XML doc）と、配送の view の型で増えた（コメント・空行・括弧だけの行を除くと 185 行）。test は AC の case を §2 の文どおりに 1 件ずつ書き（AC4 の 7 種類と遅延 0、AC10 の 6 呼び出し × 3 種類の id と構築 7 種類など）、各 case で状態・計数・継続の中の観測を全て確かめるので増えた。責務は backend と test の 2 つのままで、分割は §2 の「スライス分割の判断」どおり行わない。

### 動作確認

対象なし（§5）。

## 7. Phase C

### 発見 C（2026-11-29）

- 種別: 発見 C。GO の判定はしていない。C' は起動していない。
- 担当: 発見 C の担当（A・B と別の session。モデル・製品の名前は owner の指示により書かない）。
- 入力の固定: implementation base `61b60e63`・head `1a453eac` の commit（引き継いだ記録 commit `6d9d8e7e` の detached worktree）。`git diff --name-status <A3 凍結 commit 6fa9f899> 1a453eac` は §3 の 5 file の追加だけ（AC8 の前半）。implementation head から引き継いだ commit までの差分は本書だけ。PR #218 の timeline に B の後の新しい投稿は無い。
- 使用した evidence bundle の取得案内・状態: 未生成。発見 C の生の結果（下のテストの XML・log・step）はこの worktree の ignore 対象の `TestResults` にあるだけで、保存していない。判定 C が GO 候補 head から evidence bundle を作る。
- 機械検査（head `6d9d8e7e`。code は implementation head と同じ）: `pwsh tools/contract-audit.ps1` は errors=0 warnings=0（検査 1〜9）。`pwsh tools/docs-audit.ps1` は errors=0 warnings=1（`PLAY_CONTENT_RESOLUTION_PROGRAM.md` の harvest の頃合い。既存で本スライスと無関係）。
- 構造適合:
  - 配置・依存・公開面は §3 のとおり。新規 file は `Tests/Streaming/Benchmark/` の 2 file と `.meta` 3 つで、asmdef は既存の `OneStarMaker.Tests`、namespace は `OneStarMaker.Tests.Streaming.Benchmark`、backend は `internal sealed` で `ISceneStreamingBackend` の 3 member だけを実装する。Runtime・asmdef・既存の test は変わっていない（I3）。
  - 行数の警報（978 行、見込み約 530 行）: §6 の理由（契約のコメントと、AC の case を 1 件ずつ書いた test）を code で確かめた。backend の処理は構築・要求 2 つ・`AdvanceTick`・配送の 1 件で、責務は模型の 1 つ。test は AC ごとの節で、独立して変わる理由の混在は無い。分割を要する構造の劣化は無い。
  - 任意の Tick へ飛ぶ口が無い: `CurrentTick` は private set で、変えるのは `AdvanceTick()` の `CurrentTick++` だけ。
  - `priority` を読まない: `RequestAdd` の `priority` はどこからも読まれず、記録もされない。
  - 持たない物: 呼び出しの履歴、失敗・取消・再試行・優先度、要求ごとの遅延（遅延は構築時の 2 つの readonly の値）、乱数のどれも無い。配送 buffer は `AdvanceTick()` の先頭で件数を 0 に戻すので履歴にならない。
  - 全件を走査・整列しない: `IsLoaded`・読み口・要求の受付は構築時の `Dictionary<string,int>` の索引と添字の配列だけを使う。`AdvanceTick()` は「期限 → 要求の順の列」の辞書から当該 Tick の列だけを取り出す。整列は無い。
  - buffer を伸ばさない: 配送 buffer は候補数の 2 倍の固定長配列。各 id の保留は Add と Remove が高々 1 件ずつで、配送中の要求は拒否されるので、1 Tick の配送はこれを超えない。期限ごとの列は空になったら予備の stack へ戻して使い回す。
  - 戻り値の view: 毎回同じ `DeliveredView` の instance を返し、外へは `IReadOnlyList<Completion>` だけが見える（型は private の入れ子）。
  - 定義の各行との突き合わせ: 構築（列の null・空・要素の null と空文字・重複、遅延の負）、duplicate の 3 種類と (2) の先行、遅延 0 の即時完了と duplicate の先行、保留中の Add への Remove の期限 `max(Add の期限, 現在の Tick + Remove の遅延)` と同じ Tick での Add → Remove の順（Add が先に同じ列へ入っている）、配送の「状態の反映 → `TrySetResult`」の順、再入の検査が id の検査と計数より先で `finally` で印を外す事、読み口が `IsLoaded` の計数に入らない事を、それぞれ code で確かめた。状態（未ロード / 保留中の Add / ロード済み / ロード済みで保留中の Remove / 保留中の Add と Remove）× 操作（Add / Remove / 配送）の組で、定義と違う遷移は見つからなかった。保留中の Remove は、ロード済みか保留中の Add がある id にしか作られない（Add の期限は Remove の期限以下）ので、「未ロードで保留中の Remove だけがある」状態には入らない。
  - test と AC・対応表の突き合わせ: AC1（Add と Remove の 2 件、Tick 2 までの空の戻り値と未完了、継続の中の `IsLoaded`、次の Tick の空）、AC2 (a)〜(d)（(b) は Remove の期限が Add より前と等しいの 2 case、(b)(c) は task ごとに継続 1 つと継続の中の 3 つの状態と順）、AC3（呼び出し直後の状態と保留数、次の戻り値に出ない）、AC4（7 種類と遅延 0 の instance、種類ごとの計数・完了済みの task・保留とロード済みの数・元の期限での完了）、AC5、AC6（序数順・構築順と違う要求の順、同じ期限の Add と Remove の混在、先の Add の継続から見た後の id）、AC7（2 つの instance、20,000 件と duplicate 0）、AC9（3 つの操作と列に無い id、継続の中の拒否の前後の写し、後続の配送、次の要求と `AdvanceTick`）、AC10（3 種類の id × 6 呼び出し、構築 7 種類）が、§2 の文と case ごとに対応している。継続の中で読んだ値の初期値は期待値と違う値にしてあり、継続が走らないと test は落ちる。継続の付け方は Controller の `ObserveAddCompletionAsync` と同じ（task を 1 回だけ await する `async UniTaskVoid`）。
  - 常時契約: 2 file とも先頭に `#nullable enable`。`record`、`Task.Delay` / `Thread.Sleep`、`UnityEngine.Object`、ログ、UpdateSystem への登録は無い。repo 相対 path は最長 90 文字程度で予算内。
- 現在の問いを阻害する findings: なし。
- 後続スライスへ移送する findings（どれも凍結済みの条件・常時契約への違反根拠を持たない）:
  - N1（S-9a-4）: 要求の受付（`Enqueue`）は、completion source の他に、期限ごとの列の辞書の拡張・列の新規作成・列の容量の拡張で確保しうる。どれも同時に存在する期限の数（最大の遅延以下）と 1 期限の件数で上限があり、使い回すので長い実行で伸び続けはしないが、立ち上がりの間は `controller.Tick` の測定の区間の中で起きる。S-9a-4 は warm-up を測定の外に置くか、事前の確保を決める。
  - N2（S-9a-2 / S-9a-4）: 戻り値の view を `foreach` で回すと enumerator を確保する（`yield` の iterator）。`AdvanceTick()` は測定の外なので本スライスの条件ではないが、runner が測定の区間の中で回すなら添字で読む。
- 実行したテストコマンドと `-Filter`、対象を選んだ理由: `pwsh tools/run-tests.ps1 -Filter 'OneStarMaker.Tests.Streaming'`（sandbox 外。§5 の起点 filter のまま。§6 が Phase C の実行に送った「UniTask の継続が同期に走る事」を AC1・AC2・AC6・AC9 で確かめるため）。head `6d9d8e7e`（code は implementation head と同じ）。Library は新規 import。
- テスト結果（XML 上の実行テスト名と件数）: step は `status=passed`、`exitCode=0`、compile error なし。Unity の process は実 exit 0 で自然終了した（約 10 分。大半は import）。XML は total 204、passed 204、failed 0、skipped 0。fixture `OneStarMaker.Tests.Streaming.Benchmark.StreamingBenchmarkBackendTests` は 28 case が全て Passed: `AC1_` 2、`AC2a_` 1、`AC2b_` 2（`removeDelay` 1 と 3）、`AC2c_` 1、`AC2d_` 1、`AC3_` 1、`AC4_` 2、`AC5_` 1、`AC6_` 1、`AC7_` 2、`AC9_` 4、`AC10_` 10（列に無い id 3、構築 7）。§5 の「XML で確かめる集合」の接頭辞は全て揃っている（これは限定実行で、判定の証拠ではない）。Editor が import で書き換えた `unity/Assets/Settings/UniversalRenderPipelineGlobalSettings.asset` は範囲外なので戻した。
- 判定必須のうち未実行: 全 EditMode 回帰（空 filter。AC11。判定 C）。
- 重い検証を発見段階で限定実行した場合の理由と範囲: なし（起点 filter だけ）。
- 未確認事項: AC11（全 EditMode 回帰）。継続の例外を test が捕まえずに漏らした時に Unity Test Framework の test が落ちるか（§2 I1 の未確認。AC9 は捕まえるのでどちらでも成り立ち、本スライスの条件ではない）。
- 結果: blocker なし。GO 候補 head は implementation head `1a453eac`。次は判定 C。

### 判定 C（2026-11-29）

- 種別: 判定 C。GO 候補 head = implementation head `1a453eac`。
- 担当: 判定 C の担当（A・B・発見 C と別の session。モデル・製品の名前は owner の指示により書かない）。
- 入力の固定: 引き継いだ記録 commit `97e454db` の detached worktree。HEAD・作業ツリーが clean である事、implementation head が HEAD の祖先で差分が本書だけである事、PR #218 の状態ブロックの `引き継ぐ commit` と implementation base / head が一致する事を確かめた。PR の timeline に B の後の新しい投稿は無い。
- 使用した evidence bundle の取得案内・状態: §0 の欄のとおり（ローカル固定済み、未昇格）。中身は commit の対応、AC8 の name-status、完全 diff（A3 凍結→head、base→head）と stat、2 つの audit の出力、全 EditMode 回帰の `results.xml`・`unity.log`・`step.json`・runner の stdout。
- 機械検査（head `97e454db`。code は implementation head と同じ）: `pwsh tools/contract-audit.ps1` は errors=0 warnings=0（検査 1〜9）。`pwsh tools/docs-audit.ps1` は errors=0 warnings=1（`PLAY_CONTENT_RESOLUTION_PROGRAM.md` の harvest の頃合い。既存で本スライスと無関係）。
- AC8: `git diff --name-status 6fa9f899 1a453eac` は §3 の 5 file の追加（`Benchmark.meta`、2 file とそれぞれの `.meta`）だけ。implementation head から引き継いだ commit までの差分は本書だけ。
- 構造適合: 判定 C が 2 file を全文読んで確かめた。配置・namespace・asmdef・公開面は §3 のとおり（`internal sealed`、既存の `OneStarMaker.Tests`、Runtime・asmdef・既存の test は変わらない）。任意の Tick へ飛ぶ口は無い（`CurrentTick` は private set で `AdvanceTick()` だけが進める）。`priority` は読まれず記録されない。履歴・失敗・取消・再試行・要求ごとの遅延・乱数は無い。`IsLoaded`・読み口・要求の受付は構築時の索引と添字の配列だけを使い、全件の走査・整列は無い。`AdvanceTick()` は期限ごとの辞書から当該 Tick の列だけを取り出す。配送 buffer は候補数の 2 倍の固定長で、戻り値は同じ読み取り専用の view。全ての期限は要求の時点の Tick より後になる（Add と正の遅延の Remove、保留中の Add への Remove は `max(Add の期限, …)`）ので、取り出されずに残る列は無い。行数の警報（978 行）は §6 の理由（契約のコメントと、AC の case を 1 件ずつ書いた test）のとおりで、独立した変更理由の混在は無い。`UnityEngine.Object`・偽 null・ログ・UpdateSystem は関与しない。
- 定義と確認の対応（§2 の表）の照合: 判定 C が §2 の各 AC の文と test の code を case ごとに突き合わせた。AC1（Add と Remove、Tick 2 までの空の戻り値と未完了、継続の中の `IsLoaded`、次の Tick の空）、AC2 (a)〜(d)（(b) は Remove の期限が Add より前と等しいの 2 case、(b)(c) は task ごとに継続 1 つと継続の中の 3 つの状態と順、(d) は §2 の列そのまま）、AC3（呼び出し直後の状態と保留数、次の戻り値に出ない）、AC4（7 種類それぞれの種類別の計数・完了済みの task・保留とロード済みの数、元の期限 4 での完了、遅延 0 の instance の「ロード済みの id への Add」）、AC5、AC6（序数順・構築順・種別ごとのどれとも違う期限 4 の順 `Add:c3, Remove:c1, Add:c0, Add:c2, Remove:c2`、先の Add の継続から見た後の id）、AC7（2 つの instance、20,000 件、duplicate 0、全件未ロード）、AC9（3 つの操作と列に無い id、継続の中の拒否の前後の写し、後続の配送、Tick が 1 だけ進む事、次の要求と `AdvanceTick`）、AC10（3 種類の id × 6 呼び出し、構築 7 種類）に漏れは無い。継続の中で記録する値の初期値は期待値と違う値で、継続が走らなければ test は落ちる。
- 現在の問いを阻害する findings: なし。
- 後続スライスへ移送する findings: 判定 C の新規は無い（発見 C の N1・N2 のとおり）。
- 実行したテストコマンドと `-Filter`: `pwsh tools/run-tests.ps1`（空 filter、1 process、sandbox 外。§5 の判定必須テスト）。対象 head `97e454db`（code は implementation head と同じ）。Library は発見 C の import を再利用した。
- テスト結果（XML 上の実行テスト名と件数）: XML の root result は `Passed`、total 2471、passed 2411、failed 0、skipped 35、inconclusive 25。compile error なし。Unity は約 17 分で自然に終わった（native stall なし。process の実 exit code 2）。fixture `OneStarMaker.Tests.Streaming.Benchmark.StreamingBenchmarkBackendTests` は 28 case が全て Passed: `AC1_` 2、`AC2a_` 1、`AC2b_` 2、`AC2c_` 1、`AC2d_` 1、`AC3_` 1、`AC4_` 2、`AC5_` 1、`AC6_` 1、`AC7_` 2、`AC9_` 4、`AC10_` 10。§5 の「XML で確かめる集合」を満たす。
- step の `status=failed`・`exitCode=1` の扱い: 失敗理由は「Inconclusive のテストがあります」と Unity の exit code 2 だけである。inconclusive の 25 件は全て `SampleGame.Tests.Rendering.Vfx` の test で、理由は `-nographics` で graphics device が無く VFX Graph を有効にできない事（`GraphicsDeviceType.Null`）。本スライスと関係が無く、`PLAY_CONTENT_RESOLUTION_PROGRAM.md` の「全 EditMode 回帰の受け入れ条件の書き方」に記録された既知の挙動（`-WithGraphics` 無しでは step が常に failed になる）である。AC11 の凍結文は「XML が failed 0」で、failed の test は無いので、§5 の「本スライスと関係の無い test が落ちた時」には当たらない。AC11 は合格とする。
- 判定必須のうち未実行: なし。
- 動作確認: `対象なし`（§5）。高コスト証拠: なし。
- 未確認事項: 継続の例外を test が捕まえずに漏らした時に Unity Test Framework の test が落ちるか（§2 I1 の未確認。本スライスの条件ではない）。取得側（C'・Phase D）の bundle の取得。
- 結果: **GO**（I1〜I3、S1〜S3。AC1〜AC11 が全て合格）。次は C'。

## 8. Phase C'

### C' 1 巡目（2026-11-29、最終 C'）

- 種別: 最終 C'（高コスト証拠は無いので、判定 C と同じ head の C' が最終 C'）。1 巡目。C' 用決定記録は無い。
- 対象: implementation base `61b60e63` / head `1a453eac`。判定 C と同じ head。
- 使用した blind audit bundle の取得案内・状態: §0 の「C' blind bundle」の欄（ローカル固定済み、未昇格）。進行役が取得案内の reference と期待 hash で fetch し（`passed`）、bundle の file を加工せずに C' の作業場所へ写した。fetch 直後に発見 C・判定 C の所見の混入を grep で点検し、無かった（bundle の HANDOFF は A3 凍結版、Phase B の実装結果は発見 C の前の記録 commit から取った物）。
- bundle の外から C' に足した物: head の新規 2 file の source（diff と同じ内容）、既存の `ISceneStreamingBackend.cs`・`WorldStreamingController.cs`・`FakeStreamingBackend.cs`（base と head で同一）、規則の写し（`AGENTS.md`、`phase-c-prime.md`、`phases-and-handoff.md`、`architecture-gates.md`）、指示書。指示書は論点を「現在の問いを阻害する欠陥」と「後続スライスの入力」の 2 つに絞り、所見・疑念候補・探索先の例示を含めていない。
- 担当と独立性: 外部 CLI の担当（読み取り専用の ask モード、新規 session、テストは再実行していない）。owner は当初 C' を予約したが、2026-11-29 に担当の選択を進行役に任せた。選んだ担当は、B・発見 C・判定 C と別の系列で、PR #218 に投稿していない系列である。Phase A の A2 と外部計画レビューの担当の系列は本書に記録が無く、それとの重なりは確かめていない（risk `low` で強化条件の対象外）。発見 C・判定 C は B と同じ系列の新規 session で行い、`独立性制約あり`（owner 受容）。モデル・製品の名前は owner の指示により書かない。
- 現在の問いを阻害する findings: なし。
- 後続スライスへ移送する findings: なし（C' は後続への入力を挙げなかった）。
- 監査結果: 阻害する欠陥なし。C' は、§2 の定義と確認の対応（構造レビューの行を含む）、AC1〜AC11 の case と test の対応、常時契約、行数の警報（非分割は妥当と判断）、AC8 の name-status、2 つの audit、全 EditMode 回帰の XML・step・log を確かめた。
- C' が挙げた残存リスク（どれも凍結済み条件の違反ではない）: step の `status=failed`・Unity の exit code 2 は SampleGame の VFX の inconclusive 25 件（graphics device が無い）による物で、XML の failed は 0。戻り値の view の enumerator が列挙ごとに確保する（`AdvanceTick` は測定の区間の外）。継続が例外を漏らした時の未観測例外で test が落ちるかは凍結時から未確認（AC9 は継続の中で捕まえる）。
- C' が監査できなかった範囲: テストの再実行、Unity と UniTask の source、git の祖先関係と tree の一致の再計算（C' の作業場所は git repo ではない）、`unity.log` の末尾より前と無関係な fixture、`.meta` の本文。
- 次は Phase D。判定 C（§7）との突き合わせは Phase D で行う。

## 9. Phase D

- 担当: Phase D の進行役（owner の 2026-11-29 の指示「phaseDやってマージして後始末して」による。マージの判断は owner の指示）。
- 入力: PR #218 の 2026-11-29 のコメント 2 件（Draft PR 横断レビューのうち S-9a-1、対象 head `97e454db`。S-9a-1 個別レビュー、対象 PR head `5388c9e3`。どちらも owner のアカウントからの静的レビューで、blocker なし）。owner はこれを受けて「phaseDで直せば進んでええっぽい」と指示した。個別レビューが Phase D に求めた 4 点（AC11 の接頭辞の裁定、小計画への移送、証拠・独立性の確認、develop との統合の確認）を下で扱う。
- **決定記録 D1（版 1、2026-11-29 適用。owner の上の指示で、個別レビューの推奨どおりに裁定）:** §5「XML で確かめる集合」の `AC2_` は、§4 の「1 つの AC に複数の test があってよい」と §5 の「AC2 は (a)(b)(c) を別の test か別の case として持つ」に従い、AC2 の case を分けた接頭辞 `AC2a_`・`AC2b_`・`AC2c_`・`AC2d_` を受け入れる。凍結文は書き換えない。どの条件の合否も変えない読みの確定である（AC2 の (a)〜(d) の全 case が固定 XML に Passed で存在する事を下で照合した。名前の分類の不一致で、case の不足ではない）。判定 C の「§5 の接頭辞は全て揃っている」は、この読みを明示せずに書いた記録であり、C' もこの不一致を挙げていない。
- C / C' の突合: 判定 C は GO、C' は阻害する欠陥なし。どちらも現在の問いを阻害する findings は無い。後続への移送は、発見 C の N1・N2（判定 C の新規は無い）。C' は後続への入力を挙げず、残存リスクとして N2 と同じ事（戻り値の view の enumerator の確保）を独立に書いた。step の `status=failed`・Unity の exit code 2 を、判定 C と C' は同じく VFX の inconclusive 25 件によるものと読み、AC11 の「XML が failed 0」で合格とした。PR の横断レビューと個別レビューも blocker なし。食い違いは D1 の 1 件で、上の裁定で閉じた。
- 固定 XML の照合（Phase D、判定 C の evidence bundle を取得側で fetch して読んだ）: root の result は `Passed`、total 2471、passed 2411、failed 0、skipped 35、inconclusive 25。fixture `StreamingBenchmarkBackendTests` は 28 / 28 Passed。AC2 は `AC2a_`（1）、`AC2b_`（`removeDelay` 1 と 3 の 2 case）、`AC2c_`（1）、`AC2d_`（1）の 5 case が全て Passed。実行した commit は `97e454db`（code は implementation head と同じ）。全回帰は XML の上で failed 0 であり、process としては step `failed`・exit code 2 で終わった（全回帰が process として成功したとは書かない）。
- 独立性（owner の確認）: 発見 C・判定 C は B と同じモデル・同じ版の新規 session で行った（`独立性制約あり`）。C' は §5 で owner が指名すると定めていたが、owner は 2026-11-29 に「C'は適当に決めて」と担当の選択を進行役に委ね、進行役が B・C と別の系列を選んだ。Phase A の A2 と外部計画レビューの担当の系列との重なりは確かめていない。owner は Phase D の指示（上）で、この記録のまま進める事を認めた。C' のやり直しはしない。
- develop との統合: implementation base `61b60e63` から `origin/develop` は 76 commit 進んでいる。`git merge-tree` で PR の head と `origin/develop` の競合は無い。その間に `Tests/Streaming`、`Runtime/Streaming`、`Tests` の asmdef、`unity/Packages` の変更は無い（`git diff --stat` が空）。判定 C の証拠は固定 head の物で、merge 後の統合 tree の全回帰は行っていない。統合 tree の確認は通常の統合検証に委ねる。
- マージ判断: owner の指示により merge する（D1 と下の harvest の後）。
- 必要な Evidence の保存・取得・必須内容の閲覧確認: 判定 C の evidence bundle、C' blind bundle、C' 結果の 3 つは Artifact Storage にローカル固定済み（未昇格、task `s9a1-streaming-benchmark-backend`）。取得側の別 process の fetch（hash 照合 `passed`）と必須内容（XML・log・step、C' の最終回答）の閲覧を、evidence bundle と C' 結果は Phase D で、C' blind bundle は C' の packet を作る時に確かめた。削除前の本書（この §9 を含む版）も同じ task に固定する。R2 への昇格は owner の指示が無いので行わない。Evidence の日次清掃 job の `schedule status` は `passed`。
- 取得案内の引渡し確認: 取得案内は進行役の session 群の共有メモ（Git 外、削除予定の worktree の外）にある。
- harvest: 恒久の公開設計への harvest は無し（`harvest to`）。小計画 `STREAMING_POLICY_BENCHMARK.md` へ移送する: §5.1 に凍結した模型の定義（本書 §2）と D1、§4 に発見 C の N1・N2 を後続の A1 の入力として足す。小計画と `docs/README.md` の本書への参照を直す。
- 削除確認: harvest と同じ commit で本書を `git rm` する。
- 通常の task 終了・後始末: merge の後に `workflow-task.ps1 end`（completed）を記録し、本スライスの worktree を片付ける。結果は PR の会話に書く（本書は削除済みになるため）。
