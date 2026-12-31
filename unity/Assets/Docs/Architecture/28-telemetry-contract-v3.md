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
| `Lifecycle` | ScenePhase、SceneRequest、合流・早期 return の Scene 要求 | targetIdentity / stage と、取得できた個体の識別・境界時刻。memory は省略 |
| `StreamingStats` | StreamingStats | 距離政策の要約と候補・要求の詳細。計数・識別・観測時刻は型付きの任意欄 |
| `AssetRetention` | AssetRetention | 資産台帳の所有回数、cache の entry、attached Content Directory の保持を同じ frame で記録 |
| `LoadProbe` | ContentSceneLoad / UpdateActivationGate / SceneLoadPeriod | Scene load・活性化 gate・個体寿命の span 計測 |

Scene span に cpu/gpu 欄を持たない。GPU 非対応時は `gpuMs` キーを出さない。  
MessagePack wire 上の `elapsedMs` は型都合で常に存在するが、**export / NDJSON では sample と瞬間 event(0) でキー省略**する。

`JsonFileTelemetrySink`（ZLogger 経路）はテンプレート制約により nested `payload` オブジェクトを出せないため、`kind` / `payloadShape` / `payload*` フラット property で代替する。消費者は `kind` + `payloadShape` で解釈すること。

### Scene load probes

Summary では `ContentSceneLoad`、`UpdateActivationGate`、`SceneLoadPeriod` を `LoadProbe` span として記録する。3 種は session ごとの `probeSequence` を共用する。各端点の UTC と frame を観測し、経過時間と区間の照合には単調時計を使う。取得できなかった欄は省略し、実測の 0 は保存する。

- `ContentSceneLoad` は Content Directory の Scene を対象とし、semaphore の待ち、Unity に渡した時刻、native 完了までの所要を持つ。native 区間には Unity 内の順番待ちと PlayerLoop への復帰が入りうる。幅の効果は同じ飛行の `elapsedMs` を比較し、queue と native は内訳として読む。発行元は `Runtime/AssetTelemetry` の `ContentSceneLoadProbe` で、AssetManagement からは区間の通知だけを受ける。終わりの時刻は次の load に gate を返す前に採り、行は返した後に発行する。開始から終わりまでの観測点で 1 度でも Off だった load は行を出さない。
- `UpdateActivationGate` は Director 接続後の最初の要請（`ElementRegistered` または `SceneAdded`）から活性化終了までを測る。閉じていた Update の回数と活性化件数を保存し、活性化が投げた時は件数を省略する。
- `SceneLoadPeriod` は PreLoad 開始から Stable または片付け開始までを測る。最初の閉鎖理由で分類し、撤去された個体では閉鎖後の時間も保存する。PreLoad 前の待ちを読むときは、Verbose の `StreamingStats` の発行・`AddBound` と `SceneRequest` を参照する。個体は `directorObservationId` と `instanceSequence` で照合する。
- `FrameIntervalSummary` は既存の `FrameInterval` sample。Profiler が有効で窓が閉じるたび、16.667 ms と 33.334 ms 以上の累積件数と窓の終了時刻を保存する。連続する窓が覆った観測時間と一緒に集計し、抜けた窓には欠測を記す。

[PR #345](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/345) の Editor Built Play で、Title → InGame の Summary 保存ログと CLI の 4 種の出力を照合した。Unity 6000.6.9f1、Direct3D11、`spring-planner-whitebox` を使用した。異なる 12 identity の native 区間に重なりはなく、保存範囲の `probeSequence` は連続した。

飛行の記録を読む時の範囲（2026-12-27、[PR #363](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/363)。Editor と Player の 24 本）:

- 値は、飛行の log の `[ReferenceFlight] event=start` から `event=complete` までで数える。Player の起動の直後の窓には 85〜98 ms の間隔が在り、含めると飛行の値でない物が混ざる。
- 待ちの区間は「観測の時刻 − 所要」から「それに `queueMicroseconds` を足した時刻」まで、保持の区間はそこから観測の時刻までと読む。ある行の待ちと、別の identity の保持が重なれば、その行は競合した待ちである。

### Scene の phase と要求の結末

`ScenePhase` は状態から次の状態へ進む時に、終わった状態名と滞在時間を Verbose で出す。`None` と常駐の `Stable` は出さず、最後の `AfterUnloading` は個体の同期片付けが戻る時に閉じる。`Release()` による一括解放では最後の phase は欠測する。`PreUnloading` は ViewOut と `OnPreUnLoaded` の両方と、その間の待ち（子孫の退場、一緒に外れる個体の退場）を含む。

`SceneLoad`・`SceneUnload`・`ScenePhase`・`SceneRequest` の payload には、作用した Scene の個体の連番 `TelemetryPayload.InstanceSequence`（[§05 §5.14](05-scene.md) の `ISceneInstance.Sequence`）が入る。DebugSocket の wire では `DebugTelemetryPayloadV1` の Key 21（optional i64）、JSON の file sink では `payloadInstanceSequence` である。連番は SceneDirector の中で受理の順に 1 から振る観測用の値で、run ごとに変わる。比較の key にしない。個体が決まらない行（受理の前に拒否された要求など）では欠測する（wire では省略、file sink では 0）。span の名前・stage・`targetIdentity` は変えていない。同じ identity の行を個体に結ぶには、traceId や行順ではなくこの連番を使う。DebugStudio は取得した個体の連番を export の `payload.instanceSequence` に出す。

`SceneLoad` の stage は `Completed`、`AlreadyActive`、`Joined`、`Canceled`、`Failed`。`SceneUnload` は `Completed`、`Joined`、`NotManaged`、`AlreadyUnloading`、`AlreadyDeferred`、`CancelRequested`、`Deferred`、`Failed`。`Completed` は API が正常に戻った事で、unload が実際に対象を除去した事は保証しない。`CancelRequested` は取消の依頼であり、取消が効いた事は保証しない。

今の Framework は、`SceneLoad` の `AlreadyActive`・`Joined` と `SceneUnload` の `NotManaged`・`Joined` を書かない。値と読み手は、過去の記録を読むために残している（過去の記録で合流した load の成否は、先発が `Completed` の場合だけ成功である）。今の Add の合流は `SceneRequest` の行で読む。合流した要求も自分の行を持ち、`instanceSequence` が同じ個体を指す。撤去中の個体への `Remove` は `AlreadyUnloading` になる。`Remove` が個体を閉じた時の行は、その時に走っている段と、必須の子かで決まる。

| その `Remove` がした事 | `SceneUnload` の行 |
|---|---|
| 個体を閉じた（Ready の後と、Unity の Scene のロードから後のロード中） | 個体の終わりで `Completed` か `Failed` の span を 1 本 |
| PreLoad の間に閉じた | `CancelRequested` の点の行を 1 本。span は無い |
| `NecessaryAlways` の子なので遅らせた（[§05 §5.8](05-scene.md#58-キャンセルと撤去)） | `Deferred` の点の行を 1 本。効いた時から個体の終わりまでの span を 1 本 |
| 既に遅らせてある個体への `Remove` | `AlreadyDeferred` の点の行 |
| 既に閉じている個体への `Remove` | `AlreadyUnloading` の点の行 |
| `SceneBase` を作る前の個体を閉じた・終わった個体への `Remove` | 行は無い |

`SceneLoad` は、要求が作った個体ごとに 1 本で、受理から Ready か個体の終わりまで。Ready なら `Completed`、失敗なら `Failed`、ほかの終わりは `Canceled`。

同じ session と identity の `ScenePhase` を producerSequence の順に読むと `PreLoading` から `AfterUnloading` までが一つの寿命で、同じ identity の寿命は重ならない。要求の完了行は phase に対して前後しうるため、要求を行順や traceId で特定の寿命に結び付けない。再帰で作られた Scene と親によって落ちた子には、その Scene 自身の要求行が無い場合もある。

phase の時計は Stopwatch、既存の `SceneLoad`・`SceneUnload` の span は従来の時計を使う。`SceneLoad` は受理から Ready（か個体の終わり）までで、親や同じ名前の旧い世代を待つ時間を含む。受付から Stable までの計測ではない。Stable に達したと別に確かめられた寿命では、ロード側 phase の和で待ちを除く内訳を読めるが、Stable の到達を確定する場合は、次節の個体キーと観測時刻を持つ `Initializing` 行を使う。

既存の `SceneLoad`・`SceneUnload` の記録は全件を保証しない。ロードのメモリ警告通知の例外では、span の終了に到達せず `SceneLoad` の行が出ない。撤去の span はメモリの差分を payload に載せるが、メモリの警告は通知しない。記録だけでは欠測した要求やその結果を識別できず、行がないことを未要求や成功と解釈できない。警告の受け手が投げた例外は、`Add` の呼び手へ届かず、例外として log に 1 回出る。要求の結果（Ready、または hook の元の例外）は変わらない。

Summary では `ScenePhase`、`SceneRequest`、`AlreadyUnloading`、`AlreadyDeferred` は出ない。要求側が Verbose を指定した結末も出ない（streaming のセル要求を含む）。既存 span の閾値通知では alert 購読者が例外を投げると記録が出ない場合がある。新しい phase と早期結末は閾値通知を通らない。Unity の rolling log は固定列のため Lifecycle の未測定 memory に 0 を書くが、`payloadShape` で区別できる。

---

### SceneRequest

`SceneRequest` は Add 要求の構築から確定済みの結果を待ち手へ公開する直前までの span。両端で Verbose が有効な場合に、公開した要求ごとに 1 行出す。stage は `Ready`、`Withdrawn`、`NotReady.<終わりの理由>`、`Rejected.<拒否の理由>`。理由が不明なら `Unknown` を使う。成功は `Ready` の場合だけである。

`observationMicroseconds` は終点の単調時計（整数 µs）。`elapsedMs` は同じ時計の差を ms に換算した値で、終点の µs から `Round(elapsedMs × 1,000)` を引くと開始を得られる。受理で個体が決まった要求は `instanceSequence` と `directorObservationId` を持つ。個体が無い要求では両方が欠測するため、行から Director を特定できない。受理の前に同期に投げる未定義名の `Add` には要求行がない。

`SceneRequest` の UTC と Unity frame は構築と公開直前にそれぞれ観測する。取得できない frame は欠測のままにする。

同じ session・対象・両 ID を使って `SceneRequest` と Stable の境界を結ぶ。境界は `ScenePhase/Initializing` のうち `observationMicroseconds` を持つ行で識別する。合流や Ready 後の要求でも同じ個体の行が出る。対象個体を作った要求は台本と候補行の数で照合し、一意に結べる場合に開始と終点の差を使う。

### 距離 Streaming の StreamingStats

`WorldStreamingController` は、距離判定と既存の `IsLoaded` を読み終えた時点 P と、要求を発行した後を区別して記録する。P の候補には desired、retain、reportedResident、AddPending、RemovePending が同時に成立しうる。reportedResident は backend が政策に返した値である。Unity Scene やアセット実体の常駐は別の記録で確かめる。

Summary の `StreamingStats` は `kind=sample`。Controller ごとに同じ `(sessionId, traceId)` で分ける。候補数、Focus 数、desired 数、reportedResident 数、retain 外 reportedResident 数と backlog は全て P の値である。backlog は desired、AddPending なし、かつ未利用可（`!reportedResident || RemovePending`）の候補数。初回を送り、以降は前回の送信から 1 秒以上経って計数の組が変化した最初の Tick で送る。間引かれた変化は復元できない。

Verbose の詳細は `kind=event`。各区間に独立の `traceId` があり、最初と前回の全体写しから 10 秒以上後の P で全候補を出す。間は `Candidate` の差分を出す。成功した Tick の `TickEnd` は写しの有無、候補数、真の初回政策評価かを示す。session 全体の詳細専用 `detailSequence` と完全な写しで連続性を確かめる。対象の絞り込みや通常の `producerSequence` だけでは連続性を確かめられない。

観測処理が失敗すると、現在の詳細区間を閉じる。詳細を再開できた時は新しい `traceId` と全候補の写しから始まる。前の区間の遅延完了は新しい区間へ移さない。同期例外で Tick が中断した場合も `TickEnd` は出ない。Level や session の切替でも詳細区間は切り替わる。`TickEnd` の欠落や `traceId` の変化だけから原因は確定できない。P が desired、未 loaded、Add/Remove 保留なしの候補を枠待ちと読めるのは、詳細が揃い、同じ Tick の `TickEnd` があり、その候補が発行されなかった時に限る。

`AddIssued` / `RemoveIssued` の `spanId` は、bind と終端の `parentSpanId` に対応する。標準 backend が同期に返した Add の個体を `AddBound` が記録する。同一 session の `directorObservationId` と `instanceSequence` が揃う `ScenePhase` を探す。既存の `Initializing` 行に個体キーと `observationMicroseconds` が揃うのは Stable への遷移時だけである。Initializing のままの撤去、通常の phase 終了、Add の Ready は Stable の代わりに使わない。時刻差は同一プロセス・session の単調時計（整数 µs）から取り、UTC、frame、到着順で補わない。

| 読みたい値 | 必要な行と欠測の扱い |
|---|---|
| 需要の開始 | 連続した P の非 desired → desired、または真の初回政策評価の P。途中取得・再開・欠番後の最初の写しで既に desired なら開始は欠測 |
| 政策待ち・Stable 待ち | 需要開始から最初の Add 発行と、関連付けた同一個体の最初の確認済み Stable までをそれぞれ求める。再入は別需要。再入後の発行がなければ政策待ちは欠測。同じ未完 attempt を連続した観測で追えた場合は、再入後の Stable を再入の P に結べる。開始時に resident で RemovePending が無ければ既に利用可能で待ち 0。開始前に Stable でも Ready が未確認なら利用可能 0 に数えない |
| stale | 発行より前に既達でなかった個体の Stable を連続する P が挟み、直前の P で retain 外なら 1 個体。合流を二重計上せず、右側の P が欠けた時は確定しない。再入は過去の stale を消さない |
| 取消比 | 連続した区間で発行と終端を両方観測し、`Unknown` 以外に分類できた距離 Add が分母。そのうち型付きの取り下げを示す `Canceled` が分子。分母が 0 の時は比を省く。未解決と `Unknown` は別々に数える |

`AddEnded` は gate の拒否を `GateRejected`、Ready を `Completed`、`NotReady(Removed)` を `RemovedBeforeReady` として記録する。親の撤去、失敗、拒否は typed outcome に従う。汎用 backend の正常完了は `Completed` だが個体の Ready / Stable は未確認であり、理由が取れない失敗は `Unknown`。Remove の発行・正常完了だけで Add の取消や実体解放を確定しない。

DebugStudio は rolling NDJSON と Elastic に型付きの観測を出す。欠測欄は省き、実測の 0 は保持する。CLI はフィルターに合う原行を返す。待ち、stale、取消比は上の規則で行から導出する。

---

### Asset の保持数

`AssetRetention` は Summary と Verbose で使える Sample。App に登録された sampler が main thread の LateUpdate で 1 秒以上の間隔を空けて採取し、初回、変化、Off からの復帰、前回発行から 10 秒以上経過した場合に発行する。Off 中は台帳を走査しない。1 発行の行は `sessionId`・`traceId`・採取 frame を共有し、それぞれ固有の `producerSequence` を持つ。`Summary` の `snapshotSequence` は発行試行ごとに 1 から増え、`observationRestarted` は最初の発行と Off 復帰を示す。

| 欄 | 観測する値 |
|---|---|
| `registryEntries`, `refCountMismatches` | 資産と instantiate の entry 数、および Owners 数と RefCount が異なる entry 数。Scene 本体は含めない |
| `appOwnerRefs`, `manualOwnerRefs`, `sceneOwnerRefs`, `bindOwnerRefs` | owner 区分ごとの取得回数。同じ entry の共有や同じ owner の二重取得も取得ごとに数える |
| `sceneOwnerRows`, `bindOwnerRows` | 各区分の明細行数。区分ごとに owner が 64 を超えたら個別行を省略し、対応する `*OwnerOmissionReason` に `OwnerLimitExceeded` を出す。明細は stage `Scene` または `Bind`、target は Scene identity または entity ID の文字列、値は `ownerRefs` |
| `cacheState`, `cacheEntries` | `NotConfigured`、`Unavailable`、`Observed`。構成済み空は `Observed` と 0 |
| `directoryState`, `attachedSessions` | `NotAttached` は 0。port の値が読めない `Unavailable` では session 以下の欄を省く。`Observed` は 1 |
| `directorySessionState`, `registeredSessions`, `unreleasedLayers`, `reservationReturnConfirmed` | 状態の優先順は `Closed`、`CloseFailed`、`Faulted`、`Stopping`、`Accepting`。登録済みで解除されていない layer があれば登録 session は 1。予約返却処理の正常完了は別欄で示す |
| `liveTokens`, `pendingOperations`, `failedCleanups` | handoff 済みの token、進行中の Directory 操作、失敗した cleanup を各台帳で数える。token は Scene、資産、instance、cache にまたがる。native Release の失敗では token と cleanup に同じ対象が現れ得るため合算しない |

明示 close の成功は同じ同期区間で detach するので、直前の状態から直接 `NotAttached` に移り得る。この状態だけでは当初から未 attach、明示 close、Play 停止を区別できない。未解除 layer が 0 でも予約返却の正常完了は未確認の場合がある。予約欄から OS lease の実残存は推定できない。pending の 0 は供給 worker の停止、Append や取得 gate の待ちの消滅を示さない。

全 rolling file から今回の session を選び、`traceId` ごとに Sample の有効な Summary が 1 行、採取 frame が一致し、`refCountMismatches=0` であることを確かめる。個別 owner の不在を 0 と読むには、その区分の明細行数、stage と target の一意な組の数、取得回数の和が全て Summary と一致する必要がある。上限超過時は区分合計だけを読める。明細最大 128 行と Summary 1 行の発行が最大 1 Hz で続くことがあり、queue や rolling の保持枠で行が失われ得る。

旧 Scene 個体に結び付けるには、Verbose で単一 Director と確認できる記録の同じ session、identity、`instanceSequence` の `ScenePhase/AfterUnloading` を終了境界に使う。直接 unload の `SceneUnload/Completed` は API の正常復帰を補足する。終了 frame より後の完全な標本を記録の終端まで読み、旧個体に結び付けるのは、再入の開始前に採取したと別の観測で確認できた標本に限る。次の `PreLoading` は相が終わった時の行で、終了 UTC と elapsed の差は探索用の近似に限る。

記録の終端までに次の `PreLoading` が現れない場合、採取が再入前だと独立に確認できない場合、その他の理由で個体の境界を確定できない場合は、正の値を Scene identity の時点別件数として報告する。制御した検証区間では、再入を発行していないことを操作記録で確かめ、今回の区間の境界判断に用いる。

標本の 0 はその frame の値を示す。確認範囲で 0 の後に正の件数があれば、その残留も報告する。欠番、再開、欠落した明細、前後の境界不足、標本間に起きた変化は連続した 0 の証拠に使えない。この観測は Unity Object 数、実常駐メモリ、OSM 外の資産、Play 停止後の保持を対象にしない。

### フレーム間隔の度数とロード診断

`FrameIntervalSummary` は Summary と Verbose で出る sample。Profiler LateUpdate の同じ観測点間の Stopwatch 差を整数 µs に切り捨て、連続する Unity frame の後側に割り当てる。既存 `ProfilerSummary` の描画時間は別の値である。

- `firstFrame` から `lastFrame` までの閉区間は 120 slot。`validSlots` と `missingSlots` の合計が 120 になり、四つの桶の合計が `validSlots` になる。`framesUnder25000`、`framesUnder41667`、`framesUnder58333`、`framesAtLeast58333` はそれぞれ <25000、[25000, 41667)、[41667, 58333)、58333 以上の排他的な度数。最大値 `maxIntervalMicroseconds` は有効標本がある場合に付く。
- 起動・Off 復帰の最初の slot、飛ばした frame と着地 frame、時計差が無効な slot は欠測。同じ frame の再観測は無視する。前回との差が 120 以上なら途中の窓を捨て、着地 frame から新しい窓を始める。Off と app の終了でも途中の窓を捨てる。
- `FrameIntervalCapture` は起動時に Profiler が有効で、Level が Verbose、`telemetry:profiler:captureScene` に Scene identity が指定されたときに待機する。対象自身の最初の成功した `SceneLoad/Completed` span の両端に Unity frame がある場合、その終了 frame E の −479 から +120 までの 600 slot を観測する。LateUpdate が非 Verbose を観測するか emitter が停止すると、未送出分を破棄して待機を終了する。
- 診断の `Start` と `End` は event。どちらも予定範囲と `expectedSlots` を持つ。`Start` は契機の `triggerProducerSequence` を持ち、`End` は `validSlots` と `missingSlots` を持つ。途中の sample は `payload.unityFrame` と `intervalMicroseconds` を持つ。両端と sample は同一 session で、`Start.spanId` を `traceId` として共有する。終了範囲の到達後、1 LateUpdate あたり最大 8 行を出す。未観測 slot の sample は生成しない。
- 取得側の欠測は `End` が報告する。保存側の不足は一意な slot と `End.validSlots` の差。両端が揃わないと総数は不明になる。ロード前後の比較には同じ session の契機 span も必要で、完全性とは独立して判定する。契機は同一 session の `SceneLoad/Completed` と `triggerProducerSequence` で一意に結ぶ。開始 S と終了 E は S≤E を満たし、S=E は同じ frame 内のロードを表す。S>E や端点・契機の欠落では比較を確定しない。標本の末尾 frame F が F<S なら前、S≤F≤E+1 なら重なり、F>E+1 なら後と数える。前後が各 1 件以上なら比較可能。個別の Scene に間隔の伸びの原因は帰属しない。
- Off 中は Profiler emitter の値取得と Scene の観測用メモリ取得・レコード組立を止める。Level の確認、常駐状態、Scene の phase 時計、開始済み span の context 解放、独立した画面・StreamingStats 経路、config 読み込み前の起動観測は残る。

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
| Q-D | 距離 Streaming 政策が見た常駐と待ち | `StreamingStats` の Summary / Verbose と対応する `ScenePhase` |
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
| `StreamingStats` の emit 周期 | Summary は初回と変化時（上限 1 Hz）。Verbose は各 Tick の差分・発行・終了と定期的な全候補の写し |
| 単位 | **ワイヤは bytes（整数）。MB 換算は表示層のみ** |

---

## 8. 更新履歴

| 日付 | 内容 |
|---|---|
| 2026-08-01 | 初版。§16 は Update 基盤が占有していたため §28 として採番 |
| 2026-08-15 | 設計理由（§1.1〜§1.3）と決定済み論点（§7）を計画書から吸収し、本書を単独で読めるようにした |
| 2026-12-16 | Scene の payload に個体の連番（`InstanceSequence`）を足した（SS-1、PR #293） |
