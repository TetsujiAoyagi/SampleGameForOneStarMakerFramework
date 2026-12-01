# 参照フライトの予備確認の記録（取り下げた S-9-1 の計画から）

## 0. メタデータ

- type: `research`（確かめた事実の記録。**実装指示ではない。** Phase C / C' の欄は持たない）
- status: 2026-12-01 に S-9-1（参照フライトと初回観測）のスライスを取り下げた。本書はその Phase A（revision 0、未凍結のまま終了）で確かめた事実だけを残す。[STREAMING_S9_PROGRAM.md](STREAMING_S9_PROGRAM.md) §9 の S-9-5 の A0 の入力である
- owner: root。created: 2026-12-01。expires: 2027-01-31、または S-9-5 の HANDOFF への取り込み
- harvest to: S-9-5 の HANDOFF の A0。取り込んだ後に本書を `git rm` する。公開面へは移さない
- 参照 base: `19d345c6af5f8d872486e20dd0c1b5d2dc931784`。Unity 6000.6.9f1、Windows、Editor
- 取り下げた計画の全文（受け入れ条件 AC1〜AC7、責務マップ、A2 と A3 の採否の記録）は commit `5520e1be` の `docs/handoff/STREAMING_S9_1_REFERENCE_FLIGHT.md` にある。復活させない
- Evidence: 下記の予備確認の非秘密の原記録は、同一 PC 向けにローカル固定済み（未昇格）。別担当の取得と閲覧を確認した。取得案内は既存の Evidence の引渡し先にある。凍結済みの Phase A snapshot は無い

文書にモデル・製品の担当割当を書かない。

## 1. 取り下げた理由

S-9 の目的は、OSM と DebugStudio で使える有用なテレメトリ基盤を作ることである（owner、2026-12-01、PR #233）。取り下げた計画は次の形だった。

- 成果物は「既存の記録で 10 問のどこまで読めるか」の表で、その答えは静的な読解で出ていた（program §3.1）。
- 変更は 1,150〜1,900 行の見込みで、全部が SampleGame と `tools/` に入り、OSM と DebugStudio の code を増やさなかった。
- telemetry が運べない値（phase の event、地点ごとの写し）を取るために、SampleGame の記録器、run ID 付きの待ち合わせ、ページ読み、Harness の helper の終了口、表の生成器を足していた。

参照フライトは、観測を作った後の S-9-5 で、経路の再生だけの駆動役として作る。

## 2. 確かめた事実

どれも 2026-12-01 の 1 回ずつの確認で、全往復、本番の再生器、Player の保証ではない。

### 2.1 起動と入場

- Play As の `spring-planner-whitebox` を空の開始 Scene から起動すると、Play 要求は受理され、起動と `ProfilerSummary` は出たが Title は載らなかった。source の Play As の空 Scene は Title の成立経路ではない。
- directory の `VerifyAsync(spring-planner-whitebox, interactive: false)` は、5 秒の eval timeout の後も処理が続き、終端に `PlayRequested at EnterPlaymode` を返した。
- installed の `spring-planner-whitebox` の Built Play でも Title に届いた。
- Play 中に `UICommon` の `start-button` へ `NavigationSubmitEvent` を送ると、InGameSession と `Spring_Cell_0_4` が Stable、rig は `(125,28,1125)`、入力は ON だった。Title の開始ボタンは `TitleScene` の Title → Home を呼び、Home の Stable は `SceneFlow.EnterInGame` を呼ぶ。
- base では global の primary 表現は Whitebox、Title entry の実効表現は Full である。Title の `GetContentLoadRecord` で revision・digest と実効表現を照合できる。

### 2.2 経路と体積（当時の Spring の fixture）

- 保存された Spring の Cell は 54 件で座標の重複が無い。中心は各行 z = 125, 375, 625, 875, 1125, 1375、各列 x = 125〜2125（間隔 250）。Season の子参照 57 件は Cell 54 件と、候補でない Event / Atmosphere / Lighting の 3 件。全 Cell で、空でない候補でない直接子の保存体積は親の保存体積に含まれた。
- これは保存 asset の照合で、実行時の候補集合が一致する証明ではない。単件の `ISceneVolumeQuery` を 54 回呼ぶ方法では、追加された候補を見逃す。実行時の候補は active な driver の `Controller.Candidates` から読む。
- 距離の判定は体積の中心の XZ 距離。LoadRadius 375、UnloadRadius 550、最大 Add 2、Tick 0.2 秒。
- 北側の経路 z = 1700、x = 125〜2125 では、y=4 との最短距離は 575（UnloadRadius の外、余裕 25）、y=5 とは 325。z = 1550 では y=4 は desired の外だが retain の中に残る。
- 通常の spawn は `(0,4)` なので、初期ロードには y=4 が入る。
- この fixture は SampleGame の制作を制限しない（program §1）。候補や体積が変われば、別の workload として記録する。

### 2.3 位置列の再生と入力

- rig の入力を OFF にして公開の `Teleport` で `(125,28,1700)` へ移した約 20 秒後、y=4 の 9 件は `IsSceneLoaded` が false、y=5 の 0 と 1 は Stable だった。
- Editor の一時 callback から、経過時間で毎 update `Teleport` する 42m/s の位置列を 12.029 秒再生した。1 秒ごとの 13 点で rig と Session の Focus が一致し、x = 125.294 → 629、z = 1700、完了時に入力は ON に戻った。移動に伴う `SceneEvent` 18 件を一時の購読で取れた。
- 毎 update の位置指定は、衝突を伴う物理の飛行ではない。入力 OFF では `FixedUpdate` が速度を 0 にし、ON ではキーボードと F1〜F4 が競合する。
- debug の Teleport（F1〜F4）は非同期で、`finally` が入力を ON に戻す。再生が入力を占有する時は、debug の Teleport が保留中なら開始を拒み、占有と入力 OFF を同じ main thread の同期の操作にする必要がある。
- `PlayerScene` の unload や rig の破棄の時は、入力を ON に戻さない。破棄済みの rig に触れない（偽 null）。

### 2.4 記録の出方

- `IsSceneLoaded` は unload を始めた時点で false になる。SceneDirector の管理集合から消えるのは `Removed` の時である。`ResidentCellIdentities` は Stable だけを返す。どちらも、進行中の unload が無い事の証明にならない。
- 端点の event は脚の途中で出る。z = 1700 の往路では、`Spring_Cell_0_5` は x ≈ 569 で retain を外れ、42m/s では折返しの約 37 秒前に Remove が出る。`Spring_Cell_8_5` が desired に入るのは x ≈ 1938 以降で、到着の約 4.5 秒前である。停止した後の新しい event だけを待つと、正常な往復が timeout する。
- `SceneLoad` / `SceneUnload` の span は、合流、cancel、保留で作られない経路がある。Stable の `StateChanged` と `Added` は同じ phase の時間を持つので、足すと二重になる。span と phase は別の時計を使う。
- rolling log は非同期で、終了の前にファイルが見えるだけでは drain や欠落 0 を証明できない。`producerSequence` は filter と他の log でも欠番になる。
- `ProfilerSummary` は約 1 秒の平均で、個々の frame の値ではない。
- 終了後の rolling log には SceneLoad 10、SceneUnload 6、ProfilerSummary があり、Error / Critical は 0 だった。

### 2.5 DebugStudio と Harness

- 固定 base の DebugStudio と CLI を Release で build し、ローカルの `--listen` と Built Play を接続した。`osm.scenes` は Title で管理中 2 件、InGame で管理中 13 件の `id` / `state` / `pendingUnload` と `capturedFrame` を返した。`pendingUnload` は管理集合の中の行だけである。
- Unity に未接続の CLI の `ping` は exit 1 を返す。WPF の起動と Runtime の接続は別である。
- Harness の `Read-ScenarioEditor` / `Wait-ScenarioEditor` に 30 秒を指定し、CLI の応答を偽時計で 31 秒後に返すと、どちらも正常値を返した。`TimeoutMs` は厳密な応答の期限ではない。実 Editor の timeout の再現ではない。
- Harness の公開面は `Send-ScenarioEditor` / `Read-ScenarioEditor` / `Wait-ScenarioEditor` で、`Start-ScenarioHelper` は Pid / StartedUtc / Ready だけを返す。helper を止める公開の口は無い。隔離した copy で、case が所有する helper の窓へ終了を要求する試作を足し、実 DebugStudio で signal、exit 0、forced false を確認した。所有外の PID は拒否した。起動の直後に例外を入れると窓が未生成で要求は false、期限の後に forced true・exit -1 になった。試作は本番の実装ではない。
- 前回の Editor は終了の要求の後も残り、PID・親・作成時刻を照合して強制停止した。自然終了の証拠ではない。

## 3. S-9-5 の A1 で使う時の注意

- 本書の値は当時の base と fixture の物で、S-9-5 の着手時の code と content で取り直す。
- S-9-5 は記録を DebugStudio の保存で取る（program §4 の規則 7）。本書の §2.4 と §2.5 にある既存の口の限界は、S-9-4a〜4d が観測を足した後に残る物だけが S-9-5 の制約になる。
- helper の終了口は、S-9-5 が DebugStudio を Harness の helper として起動する設計を選んだ時にだけ要る。
