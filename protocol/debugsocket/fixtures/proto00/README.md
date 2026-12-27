# PROTO-00 golden fixtures

Captured from the **pre-codegen** hand-written MessagePack DTOs on 2026-08-06
using `MessagePackSerializerOptions.Standard`.

These bytes are the regression anchor for YAML → generated C# migration.
Do not regenerate casually after Key/default changes; update only with an
intentional wire-contract change and both-side test updates.

| File | Content |
|---|---|
| `log_envelope_v1.hex` | `LogEnvelopeV1` payload |
| `debug_telemetry_payload_v1.hex` | `DebugTelemetryPayloadV1` (TimingMemory) |
| `debug_telemetry_envelope_v1.hex` | `DebugTelemetryEnvelopeV1` including nested payload |
| `framed_log_envelope_v1.hex` | `DebugSocketProtocol.SerializeMessage(Log, …)` |
| `framed_telemetry_envelope_v1.hex` | `DebugSocketProtocol.SerializeMessage(Telemetry, …)` |

CLI control message types 12/13 are intentionally excluded.

## Intentional updates

- 2026-12-15（SS-1）: `DebugTelemetryPayloadV1` に Key 21 `InstanceSequence`（optional i64、Scene の個体の連番）を足した。
  payload の配列は 21 → 22 要素になり、末尾に nil が 1 つ増える。envelope の入れ子の payload と、
  framed telemetry の長さ（4 byte の little endian と bin8）も 1 byte ずつ増える。他の bytes は変えていない。

- 2026-12-26（Scene Load Probes）: DebugTelemetryPayloadV1 に Key 77〜85 の optional load probe・frame overrun 欄を足した。payload の配列は 77 → 86 要素になり、末尾に nil が 9 つ増える。envelope と framed telemetry もその payload を反映する。
