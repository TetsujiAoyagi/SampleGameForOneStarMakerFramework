# 28. Telemetry Contract v3（kind + payload）

> ステータス: **実装中（段階移行 案 A）**。旧フラット欄は `AppTelemetry.cs` で deprecated 併記中、削除は TC-09 待ち  
> [ARCHITECTURE.md](../../ARCHITECTURE.md) に戻る  
> 関連: [12-telemetry.md](12-telemetry.md)、[15-telemetry-v2.md](15-telemetry-v2.md)

---

## 1. 一文

輸送路（Sink / DebugSocket / DebugStudio / Filebeat）は残し、フラット `Metadata` に全部を詰める契約を廃して、**kind 分離 + payload 契約**へ立て直す。

### 1.1 なぜ立て直したか（旧契約の壊れ方）

v2 までは **1 レコード = 1 フラット `Metadata`**。用途の違う数値を同じ欄に同居させ、未設定を `0` / `-1` で表現していた。結果、Elastic 上でこうなった。

| レコード例 | 実際に埋まるもの | Elastic 上の見え方 |
|---|---|---|
| `ProfilerSummary` / `GcSpike` / `UiCost` | cpu/gpu/mem（点イベント）。`elapsedMs` は意図的に 0 | 件数が多く、elapsed=0 が全体平均を支配する |
| `CameraSystemSnapshot` | カメラカウンタのみ。elapsed/cpu/mem は空 | 「情報がない」行 |
| `SceneLoad` / `Unload` / `Transition` | elapsed + finish 時メモリ絶対値。cpu/gpu は未配線で常に 0 | 「半分空っぽ」 |
| `AppStartup` | elapsed のみ。`metadata: default` で mem も 0 | 芯なのに空 |

**0 埋めは「値が 0」と「観測していない」を区別できなくする。** §3 が「未設定は省略。0 埋め禁止」を要求しているのはこの再発防止であって、様式の好みではない。

### 1.2 壊してはいけない芯

v3 で契約を変えても、以下は維持する。

| 残すもの | 理由 |
|---|---|
| Sink 例外非伝播 | 観測がゲームを人質に取らない |
| enum `TelemetryStartType` / `TelemetryTagType` | hot path で文字列を増殖させない |
| 軽量 span（自前実装） | OTel SDK 全面導入は非目標（§1.3） |
| DebugSocket → DebugStudio → L0 NDJSON → Filebeat | 既に動いている輸送路 |
| Bottleneck 自己申告（閾値 + tag + AlertStream） | v2 の目的そのもの |
| Release でもゲームを止めない | Profiler API 不可時は欠測を明示する |

### 1.3 非目標

| やらない | 理由 |
|---|---|
| OpenTelemetry .NET/Unity SDK の全面導入 | hot path・依存・ライセンス面のコストが見合わない。概念（TraceId 等）は借用済み |
| Unity 内に Elastic 固有型を持ち込む | DebugStudio.Export / Filebeat 側の責務 |
| 「全レコードが全フィールドを埋める」 | 観測種が違うのに揃えると再び 0 埋めに戻る |
| 統計的異常検知 | データ蓄積後（[15-telemetry-v2.md](15-telemetry-v2.md)） |
| HLOD / Proxy テレメトリ | Streaming の後続フェーズ |

---

## 2. Kind

| kind | 意味 | elapsedMs |
|---|---|---|
| `span` | 開始〜終了（AppStartup / SceneLoad / …） | 必須 |
| `sample` | 周期スナップ（ProfilerSummary / CameraSystemSnapshot / …） | **export ではキー省略**（意味を持たない） |
| `event` | 発火（GcSpike / UiCost） | 任意 |

kind の増殖は禁止。増やすのは `TelemetryStartType`（name）と payload 形だけ。

---

## 2.5 共通エンベロープ（全 kind）

輸送・相関に必要な最小集合。**用途固有の数値をここに増やさない**（増やす先は §3 の payload）。

| フィールド | 必須 | 説明 |
|---|---|---|
| `schemaVersion` | ✅ | v3 から明示（現行 envelope の 1 と区別） |
| `kind` | ✅ | `span` / `sample` / `event` |
| `name` | ✅ | `TelemetryStartType` 文字列（拡張時は enum 追加） |
| `traceId` / `spanId` / `parentSpanId` | span は ✅ | sample / event は生成 ID でよい |
| `startTimestampUtcTicks` / `endTimestampUtcTicks` | ✅ | sample / event は同一時刻可 |
| `elapsedMs` | span のみ ✅ | sample では**キー自体を出さない**（0 埋め禁止） |
| `isSuccess` | span 推奨 | sample は省略可 |
| `level` | ✅ | Verbose / Summary / Off |
| `tags` / `tagBits` | 任意 | Bottleneck 等 |
| `sessionId` / `producerSequence` | ✅ | 相関 |
| `unityFrameAtStart` / `unityFrameAtEnd` | 任意 | |
| `payload` | ✅ | kind × name ごとのオブジェクト（§3） |

span の UTC 開始・終了は記録時刻であり、`elapsedMs` は独立した経過時間である。時計調整によって終了 UTC が開始 UTC を下回ることもあるため、consumer は UTC 差分から所要時間を再計算しない。測定経路は [12 章](12-telemetry.md#41-apptelemetry-static-class) を参照。

---

## 3. Payload（未設定は省略。0 埋め禁止）

| Shape | 主な name | 内容 |
|---|---|---|
| `TimingMemory` | Scene* / AppStartup | targetIdentity / stage + memory before/after/delta（bytes） |
| `Frame` | ProfilerSummary | fps / cpuMs / gpuMs? / managedBytes / nativeBytes |
| `EventDetail` | GcSpike / UiCost | gcGen0Delta? / unityFrame（Gc 差分が無い UiCost は gc キー省略） |
| `CameraCounters` | CameraSystemSnapshot | total/additional/blending view 数 + max stack depth |
| `Lifecycle` | ScenePhase、合流・早期 return の Scene 要求 | targetIdentity / stage のみ。memory は測らず省略 |

Scene span に cpu/gpu 欄を持たない。GPU 非対応時は `gpuMs` キーを出さない。  
MessagePack wire 上の `elapsedMs` は型都合で常に存在するが、**export / NDJSON では sample と瞬間 event(0) でキー省略**する。

`JsonFileTelemetrySink`（ZLogger 経路）はテンプレート制約により nested `payload` オブジェクトを出せないため、`kind` / `payloadShape` / `payload*` フラット property で代替する。消費者は `kind` + `payloadShape` で解釈すること。

### Scene の phase と要求の結末

`ScenePhase` は状態から次の状態へ進む時に、終わった状態名と滞在時間を Verbose で出す。`None` と常駐の `Stable` は出さず、最後の `AfterUnloading` は管理集合からの除去時に閉じる。`Release()` による一括解放では最後の phase は欠測する。ViewOut は `PreUnloading` より前なので phase のどれにも含まれない。

`SceneLoad`・`SceneUnload`・`ScenePhase` の payload には、作用した Scene の個体の連番 `TelemetryPayload.InstanceSequence`（[§05 §5.14](05-scene.md) の `ISceneInstance.Sequence`）が入る。DebugSocket の wire では `DebugTelemetryPayloadV1` の Key 21（optional i64）、JSON の file sink では `payloadInstanceSequence` である。連番は SceneDirector の中で受理の順に 1 から振る観測用の値で、run ごとに変わる。比較の key にしない。個体が決まらない行（対象が無い Unload など）では欠測する（wire では省略、file sink では 0）。span の名前・stage・`targetIdentity` は変えていない。同じ identity の行を個体に結ぶには、traceId や行順ではなくこの連番を使う。DebugStudio は wire の項目を受けるが、export と表示にはまだ出さない。

`SceneLoad` の stage は `Completed`、`AlreadyActive`、`Joined`、`Canceled`、`Failed`。`SceneUnload` は `Completed`、`Joined`、`NotManaged`、`AlreadyUnloading`、`AlreadyDeferred`、`CancelRequested`、`Deferred`、`Failed`。`Completed` は API が正常に戻った事で、unload が実際に対象を除去した事は保証しない。`CancelRequested` は取消の依頼であり、取消が効いた事は保証しない。合流した load の成否は先発が `Completed` の場合だけ成功である。

同じ session と identity の `ScenePhase` を producerSequence の順に読むと `PreLoading` から `AfterUnloading` までが一つの寿命で、同じ identity の寿命は重ならない。要求の完了行は phase に対して前後しうるため、要求を行順や traceId で特定の寿命に結び付けない。再帰で作られた Scene と親によって落ちた子には、その Scene 自身の要求行が無い場合もある。

phase の時計は Stopwatch、要求 span は既存の時計を使う。`SceneLoad` は後続処理を含む API 全体の時間であり、受付から Stable までの厳密な計測ではない。Stable に達したと別に確かめられた寿命では、ロード側 phase の和で待ちを除く内訳を読めるが、phase の行だけでは Stable 到達を判定できない。

要求の記録は全件を保証しない。Add のロード画面 `Show` の失敗・取消、Add の後始末中の `Hide` 例外、Add / Unload のメモリ警告通知の例外では、既存の span 終了に到達せず要求行が出ない。Unload の `Show` / `Hide` の例外は既存の `Failed` の対象である。記録だけでは欠測した要求やその結果を識別できず、行がないことを未要求や成功と解釈できない。例外がログに残るかは呼び出し側の扱いによる。

Summary では `ScenePhase`、`AlreadyActive`、`NotManaged`、`AlreadyUnloading`、`AlreadyDeferred` は出ない。要求側が Verbose を指定した結末も出ない（streaming のセル要求を含む）。保留 unload の実行は phase で読むため Summary では分からない。既存 span の閾値通知では alert 購読者が例外を投げると記録が出ない場合がある。新しい phase と早期結末は閾値通知を通らない。Unity の rolling log は固定列のため Lifecycle の未測定 memory に 0 を書くが、`payloadShape` で区別できる。

---

## 4. 段階移行（案 A）

1. envelope に `kind` + `payload` を追加（SchemaVersion=3、MessagePack Key 27/28）
2. 旧フラット欄（CpuTime / ManagedMem 等）は deprecated 併記
3. 消費者は **payload / kind を正**とする。**旧フラット欄は fallback にのみ使う** — 併記中に旧欄を正本として読むと §1.1 の 0 埋め汚染がそのまま戻る。payload にキーが無いのは「欠測」であって「0」ではない
4. 旧欄削除は TC-09（併記期間終了時）

---

## 5. 受け入れ（5 問）

| # | 問い | フィルタ |
|---|---|---|
| Q-A | AppStartup は何 ms か | `kind=span`, `name=AppStartup` + `payload.stage` |
| Q-B | SceneLoad は何 ms か | `kind=span`, `name=SceneLoad` + memory delta |
| Q-C | フレーム負荷 | `kind=sample`, `name=ProfilerSummary`（elapsed 無し） |
| Q-D | Streaming 常駐 | `StreamingStats`（TC-08・未実装） |
| Q-E | Bottleneck | tags に Bottleneck |

---

## 6. 実装マップ

| 層 | 触点 |
|---|---|
| Foundation | `TelemetryKind`, `TelemetryPayload`, `TelemetryRecord`, `AppTelemetry.FinishSpan`, `DebugTelemetryEnvelopeV1` |
| Runtime | `RuntimeTelemetryMetadataFactory`, SceneDirector.*, `AbstractApplicationInitializer` |
| Debug | `DebugProfilerView` |
| DebugStudio | Contracts / ExportMapper / `TelemetryExportRecord` / Elastic index template |

---

## 7. 決定済みの論点

再燃しやすいので結論だけ残す。

| 論点 | 結論 |
|---|---|
| 移行戦略 | **案 A: 段階併記**（kind + payload を追加し、旧フラットは deprecated 併記） |
| payload を string JSON にすると alloc が増える | Unity 側は **struct / typed writer を維持**し、オブジェクト化は Serialize 境界だけで行う |
| kind を増やしたい | **禁止。** 増やしてよいのは `name`（`TelemetryStartType`）と payload 形のみ |
| Bottleneck 超過 span を event としても二重発行するか | **しない**（span に tag を付け、AlertStream は現状維持） |
| `StreamingStats` の emit 周期 | 変化時 + 上限 1 Hz |
| 単位 | **ワイヤは bytes（整数）。MB 換算は表示層のみ** |

---

## 8. 更新履歴

| 日付 | 内容 |
|---|---|
| 2026-08-01 | 初版。§16 は Update 基盤が占有していたため §28 として採番 |
| 2026-08-15 | 設計理由（§1.1〜§1.3）と決定済み論点（§7）を計画書から吸収し、本書を単独で読めるようにした |
| 2026-12-16 | Scene の payload に個体の連番（`InstanceSequence`）を足した（SS-1、PR #293） |
