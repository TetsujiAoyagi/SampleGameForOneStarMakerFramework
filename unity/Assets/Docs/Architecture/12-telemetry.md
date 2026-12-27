# 12. テレメトリ設計

> ステータス: **実装更新済み** (2026-04-29 時点で現行コードに同期)  
> Contract v3（kind + payload）の正本: [28-telemetry-contract-v3.md](28-telemetry-contract-v3.md)。旧フラット Metadata は段階移行のため deprecated 併記。

---

## 目次

1. [目的](#1-目的)
2. [決定事項サマリ](#2-決定事項サマリ)
3. [現状ギャップ分析](#3-現状ギャップ分析)
4. [Telemetry 基盤 (Foundation)](#4-telemetry-基盤-foundation)
5. [Scene テレメトリ (Runtime)](#5-scene-テレメトリ-runtime)
6. [App 起動テレメトリ](#6-app-起動テレメトリ)
7. [Profiler 統合 (Debug)](#7-profiler-統合-debug)
8. [DEBUG / Release 切替](#8-debug--release-切替)
9. [施行 (T1-T8)](#9-施行-t1-t8)
10. [ZString ホットパス最適化](#10-zstring-ホットパス最適化)
11. [変更ファイル一覧](#11-変更ファイル一覧)
12. [実装時の注意点](#12-実装時の注意点)
13. [将来拡張](#13-将来拡張)

---

## 1. 目的

Framework に統一的なテレメトリ基盤を導入し、以下を実現する:

- **Scene 遷移の各フェーズ所要時間**を自動計測（どこで時間がかかっているかの特定）
- **App 起動の 3 フェーズ所要時間**を自動計測
- **構造化テレメトリイベント**を JSON ファイルに記録（将来 Elastic に送信）
- **TraceId / SpanId** によるイベント間の因果関係紐付け（OpenTelemetry 互換）
- **Profiler データ**（FPS/GPU）を同一テレメトリストリームに統合
- **ユーザー操作コンテキスト**（どのボタン押下が遷移を起こしたか）の紐付け

---

## 2. 決定事項サマリ

| 項目 | 決定 |
|---|---|
| Elastic 連携 | Unity 側は local rolling file + DebugSocket realtime stream、DebugStudio 側は `DebugStudio.App` と `DebugStudio.Export` に責務分離した上で NDJSON / Elastic Bulk export、template / pipeline、Kibana saved objects artifact まで実装済み |
| Elastic 投入導線 | `DebugStudio.Export` が artifact bundle / bulk ingest command / Kibana import command / one-shot ingest runner を生成する |
| Trace モデル | `AppTelemetry` 独自の lightweight span (`TelemetrySpan`) ベース |
| 計測粒度 | ライフサイクルフェーズ単位（PreLoad / Load / Init / ViewIn 等） |
| 記録頻度 | `TelemetryLevel.Verbose/Summary/Off` で制御。Profiler summary / anomaly も同一 stream に統合 |
| テレメトリ配置 | Foundation に span/sink、Runtime/Debug に metadata factory と producer を配置 |
| 実装スコープ | Scene 遷移 + App 起動 + Profiler + DebugSocket / DebugStudio export |

---

## 2.1 Elastic 投入フロー

`DebugStudio.Export` 側では、観測済みデータを Elastic / Kibana へ持っていく operator 導線を次の 2 段で扱う。

1. **DebugStudio.App**
   - retain 済み telemetry / service status / log を
   - NDJSON または Elastic Bulk NDJSON として export する
2. **DebugStudio.Export**
   - template / pipeline / saved objects / command 群を生成する
   - operator は生成された PowerShell を使って Elastic / Kibana へ投入する

この分離により、**WPF の export UI** と **Elastic 運用 artifact** を分離しつつ、
Unity runtime へ Elastic 固有責務を持ち込まない。

### 生成される主な artifact

| 種別 | 既定パス | 役割 |
|---|---|---|
| telemetry index template | `templates\\debugstudio-telemetry.index-template.json` | telemetry 用 mapping |
| service-status index template | `templates\\debugstudio-service-status.index-template.json` | service status 用 mapping |
| log index template | `templates\\debugstudio-log.index-template.json` | log 用 mapping |
| telemetry ingest pipeline | `pipelines\\debugstudio-telemetry.ingest-pipeline.json` | telemetry 正規化 |
| log ingest pipeline | `pipelines\\debugstudio-log.ingest-pipeline.json` | log 正規化 |
| Filebeat sample config | `filebeat\\debugstudio-filebeat.yml` | 継続取り込み用 sample |
| bulk ingest command | `commands\\import-telemetry.ps1` | template / pipeline 登録 + telemetry / log bulk 投入 |
| Kibana import command | `commands\\import-kibana.ps1` | saved objects import |
| one-shot runner | `commands\\invoke-ingest.ps1` | bulk ingest -> Kibana import の順で実行 |
| Kibana saved objects | `kibana\\debugstudio-overview.ndjson` | data view / saved search / dashboard |

### 推奨実行順

1. `ElasticArtifactBundleWriter` で artifact 一式を出力する
2. DebugStudio.App 側で telemetry / log の bulk NDJSON を export する
3. `import-telemetry.ps1` を実行する
4. `import-kibana.ps1` を実行する
5. 通し運用では `invoke-ingest.ps1` を使う

### いまの主経路

- **推奨:** one-shot ingest runner
- **補助線:** Filebeat sample config

現段階では、まず **bulk で確実に入ること** を主経路にし、
継続取り込みの Filebeat 常設化は後段で運用判断する。

---

## 3. 現状ギャップ分析

### 3.1 今あるもの

| 機能 | 状態 | テレメトリ観点 |
|---|---|---|
| `ILogger<T>` + ZLogger | ✅ 稼働 | rolling file と realtime stream を AppLoggerFactory で構成 |
| `DebugProfilerView` | ✅ 稼働 | 画面表示 + `ILogger<T>` + `AppTelemetry.WriteRecord(...)` + alert stream |
| `SceneEvent` Observable | ✅ 稼働 | StateChanged/Added/Removed と、直前 phase の所要時間を通知 |
| `SceneLifecycleManager` | ✅ 稼働 | 14 状態の遷移を検証し、Stopwatch で phase の滞在時間を計測 |

### 3.2 ギャップ

| # | 領域 | ギャップ | 配置先 |
|---|---|---|---|
| G1 | DebugStudio export | telemetry 以外の normalized export はまだ薄い | DebugStudio |
| G2 | sender 実装 | realtime stream は formatter 主導で、processor hook への置き換えは未着手 | Foundation |
| G3 | receiver app | companion app の schema/version handling は文書化と最小実装が残る | External / DebugStudio |
| G4 | Runtime module layout | `Runtime\\Telemetry\\` への物理分割は Unity project 再生成待ち | Runtime |
| G5 | Logging | `AppLoggerFactory` の rolling JSON と realtime JSON は有限 `Vector3` を `x` / `y` / `z` の数値として記録する。JSON 変換失敗を `BufferedJsonFormatter` の entry 内で隔離し、失敗 entry の断片・改行を通常出力へ渡さない。成功した JSON と UTF-8 の環境改行を内部 buffer にまとめ、外側へ一度だけ確定する。変換失敗は provider ごとの既存通知へ一度送り、通知 callback 自身の例外を隔離する。外側 writer の例外は provider の `InternalErrorLogger` へ伝播させる。通知は同じ directory の `logging-errors_yyyy-MM-dd_nnn.txt` に型名だけを残し、例外 Message / StackTrace を含めない。通常ログと通知の起動時清掃は、最終更新 UTC が4日を超えた管理対象に限る。Unity Editor 6000.6.0f1 の実 factory で、同期・容量条件の成立した正常 A→末尾変換失敗 B→Dispose における両 provider の A 保持、A→失敗 B→C で A/C だけの行境界、失敗のみで0 bytes、通知の provider 各1行と成功対照の通知0を確認した。通知先を含む I/O 故障からの回復、producer/Dispose の競合、強制終了、Player / AOT は保証しない。修正と検証は [#192](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/192)、元の問いは [#183](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/issues/183)。ログに Error が無いことはアプリ内で Error が起きなかった証拠にはならない。過去の欠落例は [§18 §4](18-asset-description.md#buildsystem-の後続bs5abs5b-1-から送った事項) を参照 | Foundation |

`WithLineBreak` は worker 開始時に一度だけ読まれるため、wrapper は常に false を返して成功行の改行まで所有する。内側変換の例外を worker へ返すと同じ drain の正常行の Flush を迂回するので、catch は内側の呼出しだけに限定する。成功・失敗・外側 writer 例外の全経路で finally の Reset を通す。rolling の同一 drain / 未 flush は直接の runtime 計測ではなく、同梱 ZLogger DLL の経路照合と同期・容量条件からの導出である。

検証箇所は [AppLoggerTailFailureTests](../../OneStarMaker/Tests/Foundation/AppLoggerTailFailureTests.cs)、[AppLoggerFactoryJsonTests](../../OneStarMaker/Tests/Foundation/AppLoggerFactoryJsonTests.cs)、[BufferedJsonFormatterTests](../../OneStarMaker/Tests/Foundation/BufferedJsonFormatterTests.cs)。Player/AOT での通知例外型と I/O 故障下の保持・回復は、今回の Editor で確認した条件から一般化しない。

---

## 4. Telemetry 基盤 (Foundation)

### 4.1 AppTelemetry (static class)

zero-allocation を優先した lightweight trace/span façade。全層からアクセス可能。

```csharp
namespace OneStarMaker.Foundation.Telemetry
{
    public static class AppTelemetry
    {
        public static TelemetryLevel Level { get; set; } = TelemetryLevel.Verbose;
        public static TelemetryThresholds? Thresholds { get; set; }
        public static TelemetryAlertStream AlertStream { get; }

        public static TelemetrySpan? StartSpan(TelemetryStartType name, TelemetryTagType? tags);
        public static TelemetrySpan? StartChildSpan(TelemetryStartType name, TelemetryTagType? tags, in TelemetrySpan parent);
        public static double FinishSpan(in TelemetrySpan? span, in Metadata metadata, bool isSuccess = true, TelemetryLevel level = TelemetryLevel.Verbose, TelemetryTagType? tags = null);
        public static void WriteRecord(in TelemetryRecord record);
    }
}
```

通常の span は開始時に時刻源と開始 tick を捕捉し、`FinishSpan` まで保持する。開始・終了の UTC は記録時刻で、所要時間は別の `Stopwatch.GetTimestamp()` と `Frequency` から測る。時計調整により終了 UTC が開始 UTC より前になることもあり、UTC の差から `ElapsedMs` を再計算しない。`Stopwatch` の精度や単調性をすべての platform で無条件に保証するものではない。nullable の `default(TelemetrySpan)` は既存互換のため UTC 差分で処理する。

`FinishSpan` は対象が current span なら解除し、level で除外される場合も経過時間を返す。閾値は負値で無効、超過判定は厳密に `>`。超過時の alert 通知は sink 書込みより先で、購読者が例外を投げるとその record は sink へ書かれない。Scene の finally 内で `FinishSpan` が投げた場合は、その例外が body 側の例外より優先される。

### 4.2 TelemetryLevel

```csharp
public enum TelemetryLevel
{
    /// <summary>全フェーズをリアルタイム出力。</summary>
    Verbose = 0,
    /// <summary>遷移完了時にサマリのみ。</summary>
    Summary = 1,
    /// <summary>テレメトリ無効。</summary>
    Off = 2,
}
```

### 4.3 ITelemetrySink

```csharp
public interface ITelemetrySink
{
    void Write(TelemetryRecord record);
}
```

`TelemetryRecord` は immutable struct。`TelemetryStartType` を「操作種別」、`TelemetryTagType` を「異常/補助分類」に分離する。

> **数値 detail の置き場は Contract v3 で変わった。** 新しい数値は [28-telemetry-contract-v3.md](28-telemetry-contract-v3.md) の `payload` に入れる。フラットな `Metadata` は deprecated 併記中（削除は TC-09）。ここに数値を足すと §28 §1.1 の 0 埋め汚染が戻る。

### 4.4 ZLogger 経由の telemetry transport

`JsonFileTelemetrySink` は名前に反して「JSONL 直書き」ではなく、telemetry record を固定キーの structured ZLogger entry として流す。

- rolling file 側は JSON formatter（telemetry 行もここに残る）
- realtime stream 側は `MessagePackZLoggerFormatter` が通常ログのみ framed message 化
- telemetry EventId の entry は formatter が意図的に捨て、DebugStudio への telemetry は `DebugSocketTelemetrySink` 専用経路のみ

この構成により、Unity 側 producer は `TelemetryRecord` だけを意識し、transport 事情は logging infrastructure に閉じ込める。

---

## 5. Scene テレメトリ (Runtime)

### 5.1 SceneEvent 拡張 (T3)

```csharp
public readonly struct SceneEvent
{
    public SceneEventType Type { get; }
    public string SceneIdentify { get; }
    public SceneState State { get; }
    public long ElapsedMs { get; }         // ★ 追加: フェーズ所要時間
    public long TimestampUtcTicks { get; } // ★ 追加: イベント発生時刻
    ...
}
```

### 5.2 SceneLifecycleManager フェーズ計測 (T3)

`TransitionTo()` 内で `Stopwatch` を使い、フェーズの開始/終了時に経過時間を記録。
各フェーズ完了時に子 Activity を Stop する。

```
SceneTransition (親 span)                          ← T4
├── SceneLoad (子 span)                            ← T4
│   ├── PreLoad   ──→ SceneEvent(ElapsedMs=12)    ← T3
│   ├── Load      ──→ SceneEvent(ElapsedMs=85)    ← T3
│   ├── WaitChild ──→ SceneEvent(ElapsedMs=200)   ← T3
│   ├── Init      ──→ SceneEvent(ElapsedMs=5)     ← T3
│   └── ViewIn    ──→ SceneEvent(ElapsedMs=30)    ← T3
└── SceneUnload (子 span)                          ← T4
    ├── PreUnload ──→ SceneEvent(ElapsedMs=15)
    ├── Unload    ──→ SceneEvent(ElapsedMs=45)
    └── AfterUnload ──→ SceneEvent(ElapsedMs=3)
```

### 5.3 遷移全体 Span (T4)

遷移の層（`SceneTransitions`）の遷移の始めに `SceneTransition`、Scene の生成の手順の始めに `SceneLoad` の span を開始する。
シーンの名前（遷移では遷移先）は payload の `targetIdentity` に載る。

### 5.4 操作コンテキスト (T8)

遷移の `SceneTransitionOptions.TelemetryTags` で呼び手の tag を受けるが、今の遷移の span には載せない。`IScenes` の要求に tag の引数は無い。

---

## 6. App 起動テレメトリ

### T5: AbstractApplicationInitializer

3 フェーズの前後に Activity Start/Stop を埋め込み:

```
App Startup (親 Activity)
├── SubsystemRegistration  ──→ 12ms
├── BeforeSceneLoad        ──→ 45ms
└── AfterSceneLoad         ──→ 230ms
```

---

## 7. Profiler 統合 (Debug)

### T7: DebugProfilerView → telemetry / alert stream

- 1 秒サマリを `AppTelemetry.WriteRecord(...)` で出力
- GC spike / UI cost anomaly も `TelemetryStartType` + `TelemetryTagType` で同一 stream に統合
- 警告表示は `TelemetryAlertStream` を購読して受ける
- `ProfilerRecorder` の寿命管理は `ProfilerUiCostCollector` に分離済み

---

## 8. DEBUG / Release 切替

`telemetry:level` は `verbose` / `summary` / `off` を大小文字を区別せず受け付ける。省略または空文字では `Debug.isDebugBuild` が true の Editor・Development Build は Verbose、それ以外は Summary。無効な値も同じ既定を使い、logger 構築後に warning を一度出す。Scene の対象・stage と Summary の範囲は [Contract v3](28-telemetry-contract-v3.md#scene-の-phase-と要求の結末) を参照。

Verbose は Verbose と Summary の記録を受け付け、Summary は Summary 以上、Off はどちらも受け付けない。`ScenePhase`、`SceneRequest` と `ProfilerSummary` は Verbose である。Level による費用は別途測定が必要であり、Off がゼロコストという保証はない。

---

## 9. 施行 (T1-T8)

### 依存グラフ

```
T1 (Foundation基盤)
├── T2 (ZLogger enrichment)
├── T3 (Scene フェーズ計測) ─── T4 (遷移全体Span) ─── T8 (操作タグ)
├── T5 (App 起動計測)
└── T6 (テレメトリSink) ─── T7 (Profiler統合)
```

### 実装順

| Phase | 内容 | Assembly | 新規/変更 |
|---|---|---|---|
| T1 | `AppTelemetry`, `ITelemetrySink`, `TelemetryLevel`, `TelemetryRecord` | Foundation | 完了 |
| T2 | `AppLoggerFactory` / realtime stream / MessagePack formatter | Foundation | 完了 |
| T3 | Runtime telemetry metadata factory / memory snapshot helper | Runtime | 完了 |
| T4 | 遷移（`SceneTransition`）/ ロード（`SceneLoad`）/ 撤去（`SceneUnload`）/ startup の span 再配線 | Runtime | 完了 |
| T5 | threshold / bottleneck / alert stream | Foundation + Debug | 完了 |
| T6 | `JsonFileTelemetrySink` / DebugSocket telemetry envelope | Foundation | 完了 |
| T7 | `DebugProfilerView` summary + GC spike + UI cost + collector 分離 | Debug | 完了 |
| T8 | DebugStudio tag decode / export / telemetry UI | DebugStudio | 完了 |

---

## 10. ZString ホットパス最適化

GC Alloc を最小化するため、ホットパス（毎フレーム・毎遷移で呼ばれる箇所）に ZString を導入した。

### 方針: ホットパス限定

| 箇所 | ZString 化 | 理由 |
|---|---|---|
| `DebugProfilerView.Update()` テキスト更新 | ✅ `ZString.Format` | 毎フレーム実行。最大効果 |
| `DebugProfilerView.LogSummary()` ログ構築 | ✅ `ZString.Format` | 毎秒実行 |
| `JsonFileTelemetrySink.FormatJson()` | ✅ `ZString.CreateStringBuilder()` | 毎遷移で StringBuilder 割り当て回避 |
| `TelemetryRecord.ToString()` | ✅ `ZString.Format` | デバッグ・ログから頻繁に呼ばれる |
| `SceneEvent.ToString()` | ✅ `ZString.Format` | Observable 購読者から毎遷移で呼ばれる |
| Editor コード (SceneGraph 等) | ❌ そのまま | GC 非感受。可読性優先 |
| 例外メッセージ / 起動時1回 | ❌ そのまま | 最適化不要 |

### ZString パッケージ構成

| パッケージ | 用途 |
|---|---|
| `ZString.2.6.0` (NuGet DLL) | `ZString.Format`, `ZString.Concat`, `Utf16ValueStringBuilder` |
| `ZStringFormatExtension.0.0.6` (NuGet DLL) | `IPEndPoint` 等の `TryFormat` 拡張。TMP 拡張は含まない |

> **注意:** ZString の TMP 拡張 (`SetTextFormat`) は UPM パッケージ版にのみ含まれる。
> NuGet DLL 版では使用不可のため、`ZString.Format` + `text =` を使用する。

### `Utf16ValueStringBuilder` と `ref` の注意

`ZString.CreateStringBuilder()` が返す `Utf16ValueStringBuilder` は struct。
`using var sb = ...` で宣言すると C# の仕様で readonly 扱いになり、`ref` で渡せない。
ヘルパーメソッドに `ref` 渡しが必要な場合は `try/finally` で手動 Dispose する:

```csharp
var sb = ZString.CreateStringBuilder();
try
{
    AppendString(ref sb, "key", "value"); // ref 渡し可能
    return sb.ToString();
}
finally
{
    sb.Dispose();
}
```

---

## 10.5 realtime transport と DebugStudio 連携

### 概要

- Unity 側は `AppLoggerFactory` の realtime stream に通常ログのみを流す。
- realtime stream は `MessagePackZLoggerFormatter` により、`DebugSocketProtocol` の framed Log message に変換される。
- logger は溜まった行を 1 回の書き込みにまとめる事が在り、受け手は 1 回に 1 行しか読まない。`DebugSocketRealtimeStream` が送り手の側で 1 行ずつに切り分け、途中で割れた行は次の書き込みへ持ち越す（PR #363。直す前は 2 行目以降が無言で消えていた）。
- telemetry EventId の ZLogger entry は formatter が意図的に捨て、DebugStudio ログパネルへの二重送信を防ぐ。
- telemetry は `DebugSocketTelemetrySink` → `DebugSocketService.EnqueueTelemetry` の専用経路のみで DebugStudio へ届く。
- ローカル rolling file（JSON formatter）は telemetry 行を従来どおり保持する。
- `DebugSocketService` は realtime log frame を WebSocket session に enqueue する。
- DebugStudio 側は message type ごとに envelope を解釈し、UI 表示と NDJSON export に流す。

### クライアント構成

1. **Producer（ログ）**
   - 通常の `ILogger<T>` 呼び出し → realtime stream
2. **Producer（telemetry）**
   - `DebugSocketTelemetrySink` → `DebugSocketService.EnqueueTelemetry`
   - `JsonFileTelemetrySink` → rolling file のみ（realtime stream には載せない）
3. **Formatter**
   - `MessagePackZLoggerFormatter` が通常 `LogInfo` を `DebugSocketEnvelopeV1` + `LogEnvelopeV1` に変換
   - telemetry EventId の entry は 0 バイト出力（フレーム未生成）
4. **Transport**
   - `DebugSocketRealtimeStream` → `DebugSocketService.EnqueueRealtimeLogFrame(...)`
   - telemetry 専用 → `DebugSocketService.EnqueueTelemetry(...)`
5. **Receiver**
   - DebugStudio が `DebugSocketMessageType` ごとに decode し、store / export / UI に反映

### incoming control の任意 catalog

アプリが同期コマンドを内部呼出しと socket adapter で共有する場合は、
App の composition root が `DebugCommandCatalog` を作り、初期登録を完了してから
同じ instance を内部呼出し側と `CatalogDebugCommandDispatcher` へ明示的に渡す。
この adapter は opt-in であり、default の `CreateDebugCommandDispatcher` と
組込 `ping` / `runtime-diagnostics` の経路はそのまま使える。

SampleGame は Editor のときだけ catalog を配線し、`debug.set-active` を 1 つ登録する
（Player では既定の dispatcher のままで、DebugSocket を有効にしても登録しない）。
このコマンドは、今の hierarchy で payload の NodeId が指す既存の GameObject の activeSelf を指定値にする。
対象を名前・タグ・印・許可リストで絞らず、SampleGame は GameObject を作らない。
handler は `DebugSocketService.TryGetHierarchyGameObject` で NodeId を GameObject に解決する。
これは inspect と同じ lookup を包む読み取り口で（main thread で呼ぶ）、
未 capture・prune 済み・接続の切替えによる reset 後・破棄済み・hierarchy に出ない GameObject、
および service の Dispose 後は false を返す。書き込みの意味は Game 側のコマンドが持ち、Framework は書き込み口を持たない。
NodeId は Play ごとに 1 から振り直されるので、前の Play の NodeId が次の Play の別の GameObject を指すことがある。
送り方と結果の読み方は `tools/DebugStudio/src/DebugStudio.Cli/README.md` にある。

catalog は handler の依存を取得・Dispose しない。
closure は App 寿命の依存だけを保持し、Scene 所有オブジェクトの強参照登録は非対応。
App 所有者は終了時に新規呼出しを止め、catalog / adapter への参照を破棄する。
登録は初期化時に限定し、利用中の Register と並行アクセスは非対応である。

TryExecute は呼出し側 thread で handler を同期実行する。
Unity API を使う handler は main thread から呼び、socket 経路では既存の
`MainThreadDebugCommandDispatcher` を維持する。内部呼出しも同じ thread 義務を負う。
catalog に token はなく、必要な事前キャンセル判断は呼出し側で行う。
adapter の token 検査時点で cancel 済みなら handler を呼ばず固定失敗 envelope を返す。
検査後の競合と、開始済みの同期 handler の中断は保証しない。

名前は Ordinal の完全一致で、空白を trim しない。空白だけの名前も非emptyとして登録できる。
Register の null / empty 名は ArgumentException、null handler は ArgumentNullException、
同名重複は InvalidOperationException になる。
TryExecute の null / empty / 未登録名は handler を呼ばず false と固定失敗 result を返す。
戻り値 bool は名前解決の成否であり、handler が失敗 result を返しても true になる。
業務成否は `DebugCommandResult.Success` で読む。
payload は opaque JSON 文字列のまま渡し、直接呼出しの null のみ empty へ正規化する。
JSON parse は handler に強制しない。

result のコンストラクタは null message / payload を empty にする。
default(struct) の文字列値は null になり得るため、adapter はそれも empty に正規化する。
adapter は RequestId、Success、Message、PayloadJson を既存 envelope へ転写し、
null command は固定 missing 失敗 envelope にする。
handler 例外は catalog / adapter の直接呼出しから呼出し側へ伝播する。
実際に socket router を通る経路では、既存 router が例外を失敗 envelope に変換する。
catalog は System のみ、adapter は wire DTO と UniTask に依存し、VM の採否に依存しない。
同一 instance の共有 fixture は実アプリ配線や実 socket 往復の実証ではない。

### Framework 自身のコマンド（Editor の Play だけ）

Framework も Editor の Play でだけ自分のデバッグコマンドを持つ。今は Scene の状態を読む `osm.scenes` だけで（出力の意味は [05-scene.md §5.12](05-scene.md#512-scenedirector-observableイベント監視)）、書き込みのコマンドは無い。

- **構成:** `AbstractApplicationInitializer.CreateDebugSocketService` は、`CreateDebugCommandDispatcher()` の戻り値（Game の dispatcher）を `FrameworkDebugCommands.Compose(Application.isEditor, game, () => SceneDirector)`（internal、`Bootstrap/`）に通してから `DebugSocketService` に渡す。Player では Game の dispatcher を同じ参照のまま返すので、Player の全てのコマンドの結果と文言は変わらない。Editor では振り分けの dispatcher を作り、Framework のコマンドを登録して返す。`CreateDebugCommandDispatcher` の signature・既定値・呼ばれる回数（1 回）と時点は変わらない。`CreateDebugSocketService` を override した Game では Framework のコマンドは無い。「Editor でだけ Framework のコマンドを持つ」は composition root の方針で、catalog や dispatcher の意味ではない。新しい Framework のコマンドは `Compose` に足す。`Compose` は固定の名前の登録だけを行い、Editor でだけ例外を投げて BeforeSceneLoad を止める経路を作らない。
- **振り分け:** `FrameworkFirstDebugCommandDispatcher`（internal、`DebugSocketServices/`）は内部に Framework 用の `DebugCommandCatalog` と、それを包む `CatalogDebugCommandDispatcher` を持つ。登録した名前の Ordinal の完全一致だけで振り分け、接頭辞では振り分けない。Framework の名前は内部の catalog で処理し、Game の dispatcher を呼ばない（Game が同じ名前を登録していても Editor では Framework が先に引く）。事前に cancel 済みなら `Debug command was canceled.` の固定の失敗で、handler も Game も呼ばない。それ以外（null の command、未登録の `osm.*`、大小文字の違う名前、cancel 済みの Game のコマンドを含む）は同じ command と token で Game へ 1 回だけ渡し、結果と例外をそのまま返す。handler の例外は伝播させ、router が今どおり失敗の envelope にする。この dispatcher はコマンドの中身を知らない。
- **名前:** 組込みの `ping` / `debugsocket.ping` / `runtime-diagnostics` / `debugsocket.runtime-diagnostics` は router が大小文字を区別せずに dispatcher より先に処理する。Framework が登録した名前は今は `osm.scenes` だけ。`osm.` を Framework の名前に使うのは規約で、強制はしない。
- **寿命:** 振り分けの dispatcher と Framework の catalog は `DebugSocketService` を通してだけ参照され（Play 1 回）、initializer の field に持たない。handler は対象を登録の時ではなく実行の時に `() => SceneDirector` で解決する。`DebugSocketService.Dispose` は dispatcher を手放さないので、旧 Play の service の handler が動くと initializer を通して今の Play の SceneDirector（または null）を読む。読み取り専用のコマンドなので許容した制約で、Play の世代を区別する仕組みは無い。
- **置き方:** 機能が自分の診断を持ち（`SceneSystem/Diagnostics/`）、コマンドは写しを出力に変える薄い adapter、登録は composition root、transport は機能を知らない。`Runtime/DebugCommands/` は System だけに依存する folder なので、`JsonUtility` と SceneSystem を使うコマンドは置かない。

### 期待効果

- Unity 側 producer は transport 実装を直接持たずに済む。
- telemetry と通常 log の経路が分離され、二重送信が起きない。
- ローカル解析用 rolling file には telemetry が残り、DebugStudio 側は専用 sink 経由で正本を受け取る。

### Telemetry / Log frame 相関（L2 前提）

Unity producer が wire 作成時に付与する additive field。DebugStudio export 時の後付けは行わない。

| field | 対象 | 意味 |
|---|---|---|
| `sessionId` | Log / Telemetry | Unity 起動単位 ID。handshake Welcome と同一 |
| `producerSequence` | Log / Telemetry | session 内で Log / Telemetry が共有する単調増加順序 |
| `unityFrameAtStart` / `unityFrameAtEnd` | Telemetry span | span 開始・終了 frame。非 main thread は null |
| `unityFrameAtEmit` | Log | formatter が envelope を組み立てた時点の frame |
| `traceId` / `spanId` | Log（optional） | active span 内のみ。span 外は null |

Kibana / NDJSON 突合例:

```text
sessionId:"<id>" AND unityFrameAtEmit:100
sessionId:"<id>" AND producerSequence:[1 TO 10]
sessionId:"<id>" AND traceId:9001
```

multi-frame span は `unityFrameAtStart < unityFrameAtEnd`。worker log は `unityFrameAtEmit` が null のため `threadId` + `timestamp` + optional `traceId` で判別する。

---

## 11. 変更ファイル一覧

### Foundation (新規 5 + 変更 2)

| ファイル | 種別 | 内容 |
|---|---|---|
| `Foundation/Telemetry/AppTelemetry.cs` | 新規 | lightweight span、alert stream、Sink 管理 |
| `Foundation/Telemetry/TelemetryRecord.cs` | 新規 | immutable struct + `Metadata` |
| `Foundation/Telemetry/TelemetryLevel.cs` | 新規 | Verbose/Summary/Off enum |
| `Foundation/Telemetry/ITelemetrySink.cs` | 新規 | 出力先インターフェース |
| `Foundation/Telemetry/JsonFileTelemetrySink.cs` | 新規 | telemetry を structured ZLogger entry として流す Sink |
| `Foundation/Logging/AppLoggerFactory.cs` | 変更 | rolling file + realtime stream + MessagePack formatter |
| `Foundation/OneStarMaker.Foundation.asmdef` | 変更 | DiagnosticSource, System.Text.Json, ZString DLL 参照追加 |

### Runtime (変更 6)

| ファイル | 種別 | 内容 |
|---|---|---|
| `Runtime/SceneSystem/SceneLifecycleManager.cs` | 変更 | Stopwatch フェーズ計測 |
| `Runtime/SceneSystem/SceneEvent.cs` | 変更 | ElapsedMs / TimestampUtcTicks 追加 + ZString 化 |
| `Runtime/SceneSystem/Transitions/SceneTransitions.cs` | 変更 | 遷移の span |
| `Runtime/SceneSystem/SceneDirector.Loading.cs` | 変更 | ロードの span |
| `Runtime/SceneSystem/SceneDirector.Instances.cs` | 変更 | 撤去の span |
| `Runtime/Bootstrap/AbstractApplicationInitializer.cs` | 変更 | 起動フェーズ span + Sink 登録 + runtime telemetry helper |
| `Runtime/OneStarMaker.Runtime.asmdef` | 変更 | DiagnosticSource, ZString DLL 参照追加 |

### Debug (変更 2)

| ファイル | 種別 | 内容 |
|---|---|---|
| `Debug/Profiler/DebugProfilerView.cs` | 変更 | Profiler summary / GC spike / UI cost / alert 表示 |
| `Debug/OneStarMaker.Debug.asmdef` | 変更 | ZString, ZStringFormatExtension DLL 参照追加 |

---

## 12. 実装時の注意点

### asmdef の precompiledReferences

現在の telemetry 実装は `Activity` 依存を外し、Foundation/Runtime/Debug の独自型で閉じている。
そのため telemetry 自体のために `System.Diagnostics.DiagnosticSource.dll` を必須にはしない。

| Assembly | 必要な precompiledReferences (テレメトリ関連) |
|---|---|
| Foundation | `ZString.dll`, MessagePack 関連 DLL, logging 関連 DLL |
| Runtime | `ZString.dll` |
| Debug | `ZString.dll`, `ZStringFormatExtension.dll` |

### ZLogger AdditionalFormatter の in パラメータ

`AdditionalFormatter` デリゲートの第2引数 `LogInfo` は `in` 修飾子が必要:

```csharp
formatter.AdditionalFormatter = (Utf8JsonWriter writer, in LogInfo info) => { ... };
```

型推論に頼ると `in` が省略されコンパイルエラーになるため、明示的型宣言が必須。

---

## 13. 将来拡張

| # | 内容 | トリガー |
|---|---|---|
| F1 | `ElasticTelemetrySink` — HTTP 直送 | Elastic 環境構築時 |
| F2 | Filebeat 設定自動生成 | 運用基盤決定時 |
| F3 | Addressable 個別アセットの子 Span | 大規模アセット管理着手時 |
| F4 | Input イベントとの Correlation | Input 基盤実装時 |
| F5 | OTel SDK 移行 | IL2CPP 互換性確認後 |
| F6 | Kibana ダッシュボード | Elastic 連携後 |
