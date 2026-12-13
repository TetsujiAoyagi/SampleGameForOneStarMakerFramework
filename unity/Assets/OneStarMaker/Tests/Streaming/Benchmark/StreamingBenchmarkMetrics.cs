#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;

namespace OneStarMaker.Tests.Streaming.Benchmark
{
    /// <summary>配送と P/Q の整合を先に検査し、整合した Tick だけを政策の結果として集計する。</summary>
    internal static class StreamingBenchmarkMetrics
    {
        internal sealed class TickResult
        {
            public long Tick, Calls, Adds, Removes;
            public int Backlog, PendingAdd, PendingRemove, DistanceViolations;
            public readonly HashSet<string> IssuedAdd = new(StringComparer.Ordinal);
            public readonly HashSet<string> IssuedRemove = new(StringComparer.Ordinal);
        }
        internal sealed class Result
        {
            public bool Valid = true, Duplicate, WindowComplete;
            public long? InvalidTick, Convergence;
            public string Error = "";
            public int MaxPendingAdd, MaxUnissued, MaxIssueWait, MaxLoadWait;
            public int NoIssueNeeded, NoIssueExited, NoIssueContinuing, LoadUnmetExited, LoadInterrupted;
            // 観測終了まで desired のまま続いた区間の数。発行・初回ロードの待ちの最大には継続中の区間の
            // 観測済みの値も入るため、離脱で閉じた区間だけの結果ではないことをこの数で示す。
            public int ContinuingIntervals;
            public int StaleCompleted, StaleIncomplete, MaxStaleTicks, StaleReentered;
            public long WindowOutside, WindowPendingAdd, WindowPendingRemove, WindowAdds, WindowRemoves;
            public readonly List<TickResult> Ticks = new();

            public bool HasClearWindow => WindowComplete && WindowOutside == 0 && WindowPendingAdd == 0 &&
                WindowPendingRemove == 0 && WindowAdds == 0 && WindowRemoves == 0;
        }
        private sealed class Interval
        {
            public long Start;
            public bool Issued, Loaded;
        }
        private sealed class Stale
        {
            public string Id = "";
            public long Start;
            public bool Reentered;
        }

        public static Result Measure(IReadOnlyList<StreamingBenchmarkRunner.Observation> input, long stopTick, long windowStart, long windowEnd)
        {
            var result = new Result();
            var intervals = new Dictionary<string, Interval>(StringComparer.Ordinal);
            var skipped = new Dictionary<string, int>(StringComparer.Ordinal);
            var stale = new List<Stale>();
            StreamingBenchmarkRunner.Snapshot? previous = null;
            // 後の Tick に duplicate があれば、先行する不整合で走査を打ち切っても
            // 反復全体の分類は duplicate FAIL が優先する。件数の診断範囲は先行の不整合で打ち切る。
            long? duplicateTick = null;
            foreach (var candidate in input)
            {
                if (HasDuplicate(candidate.P) || HasDuplicate(candidate.Q))
                {
                    duplicateTick = candidate.P.Tick;
                    break;
                }
            }
            foreach (var observation in input)
            {
                var p = observation.P;
                var q = observation.Q;
                // duplicate の task は即時完了して Controller の会計も変え得る。
                // 他の不整合より優先し、この Tick 以降を計数しない。
                if (HasDuplicate(p) || HasDuplicate(q))
                {
                    result.Valid = false; result.Duplicate = true; result.InvalidTick = p.Tick; result.Error = "duplicate"; break;
                }
                var error = Validate(previous, observation);
                if (error != null)
                {
                    result.Valid = false;
                    result.Duplicate = duplicateTick.HasValue;
                    result.InvalidTick = duplicateTick ?? p.Tick;
                    result.Error = duplicateTick.HasValue ? $"duplicate（先行する入力不正: Tick {p.Tick}: {error}）" : error;
                    break;
                }
                var tick = new TickResult { Tick = p.Tick, Calls = q.Calls - p.Calls, Adds = q.Adds - p.Adds,
                    Removes = q.Removes - p.Removes, PendingAdd = q.PendingAdd.Count, PendingRemove = q.PendingRemove.Count };
                tick.IssuedAdd.UnionWith(q.PendingAdd.Except(p.PendingAdd));
                tick.IssuedRemove.UnionWith(q.PendingRemove.Except(p.PendingRemove));
                var desired = observation.Oracle.Desired;
                var retain = observation.Oracle.Retain;

                // focus は配送より先に確定する。以前から残っている stale がこの Tick に
                // retain へ戻ってから Remove 配送される場合も、再入を消さずに記録する。
                foreach (var item in stale)
                {
                    if (retain.Contains(item.Id) && !item.Reentered)
                    {
                        item.Reentered = true;
                        result.StaleReentered++;
                    }
                }
                // 配送順を維持することで同期限 Add→Remove を 0 Tick と数えられる。
                foreach (var delivery in observation.Delivered)
                {
                    if (delivery.Kind == StreamingBenchmarkBackend.CompletionKind.Add && !retain.Contains(delivery.CellId))
                        stale.Add(new Stale { Id = delivery.CellId, Start = p.Tick });
                    if (delivery.Kind == StreamingBenchmarkBackend.CompletionKind.Remove)
                        FinishStale(stale, delivery.CellId, p.Tick, result);
                }
                foreach (var item in stale.ToArray())
                {
                    if (!p.Loaded.Contains(item.Id)) FinishStale(stale, item.Id, p.Tick, result);
                }
                // desired の連続区間は離脱時に閉じる。Add 保留の再入だけでは
                // 「発行不要」と確定できないため、実際の発行と初回ロードを別々に保持する。
                // 終了 Tick まで続く区間も、既に観測した待ち時間を最大値から落とさない。
                foreach (var id in intervals.Keys.ToArray())
                    if (!desired.Contains(id)) { CloseInterval(intervals[id], false, result); intervals.Remove(id); }
                foreach (var id in desired)
                {
                    if (!intervals.TryGetValue(id, out var interval))
                    {
                        interval = new Interval { Start = p.Tick }; intervals.Add(id, interval);
                    }
                    if (!interval.Loaded && (p.Loaded.Contains(id) || q.Loaded.Contains(id)))
                    {
                        interval.Loaded = true; result.MaxLoadWait = Math.Max(result.MaxLoadWait, checked((int)(p.Tick - interval.Start)));
                    }
                    if (tick.IssuedAdd.Contains(id))
                    {
                        interval.Issued = true; result.MaxIssueWait = Math.Max(result.MaxIssueWait, checked((int)(p.Tick - interval.Start)));
                    }
                    if (!q.Loaded.Contains(id) && !q.PendingAdd.Contains(id)) tick.Backlog++;
                }
                // 枠が満杯でも候補自体は発行可能集合に残す。そうしないと、
                // 近い候補を見送って遠い候補を出す政策の距離違反を数えられない。
                // 同距離は違反ではなく、要求順や priority も snapshot から推測しない。
                var eligible = new HashSet<string>(desired, StringComparer.Ordinal);
                eligible.ExceptWith(p.Loaded); eligible.ExceptWith(p.PendingAdd); eligible.ExceptWith(p.PendingRemove);
                foreach (var id in skipped.Keys.ToArray()) if (!eligible.Contains(id)) skipped.Remove(id);
                foreach (var id in eligible)
                {
                    if (tick.IssuedAdd.Contains(id)) { skipped.Remove(id); continue; }
                    var count = skipped.TryGetValue(id, out var old) ? old + 1 : 1;
                    skipped[id] = count; result.MaxUnissued = Math.Max(result.MaxUnissued, count);
                    foreach (var issued in tick.IssuedAdd)
                        if (eligible.Contains(issued) && observation.Oracle.DistanceSquared[id] < observation.Oracle.DistanceSquared[issued])
                            tick.DistanceViolations++;
                }
                result.MaxPendingAdd = Math.Max(result.MaxPendingAdd, tick.PendingAdd);
                // 収束は P の包含と pending 消滅だけでは足りない。同じ Tick の
                // Controller が新たに要求を出さなかったことを Q で事後確認する。
                if (result.Convergence == null && p.Tick >= stopTick && desired.IsSubsetOf(p.Loaded) &&
                    p.Loaded.IsSubsetOf(retain) && p.PendingAdd.Count == 0 && p.PendingRemove.Count == 0 && tick.Adds == 0 && tick.Removes == 0)
                    result.Convergence = p.Tick - stopTick;
                if (p.Tick >= windowStart && p.Tick <= windowEnd)
                {
                    result.WindowOutside += q.Loaded.Count(id => !retain.Contains(id));
                    result.WindowPendingAdd += q.PendingAdd.Count; result.WindowPendingRemove += q.PendingRemove.Count;
                    result.WindowAdds += tick.Adds; result.WindowRemoves += tick.Removes;
                }
                result.Ticks.Add(tick);
                previous = q;
            }
            if (result.Valid)
            {
                foreach (var interval in intervals.Values) CloseInterval(interval, true, result);
                result.StaleIncomplete = stale.Count;
                result.WindowComplete = input.Count > 0 && input[0].P.Tick <= windowStart && input[input.Count - 1].P.Tick >= windowEnd;
            }
            return result;
        }

        private static bool HasDuplicate(StreamingBenchmarkRunner.Snapshot snapshot)
            => snapshot.DuplicateAdd != 0 || snapshot.DuplicatePendingRemove != 0 || snapshot.DuplicateUnloadedRemove != 0;

        private static void FinishStale(List<Stale> stale, string id, long tick, Result result)
        {
            foreach (var item in stale.Where(x => x.Id == id).ToArray())
            {
                result.StaleCompleted++; result.MaxStaleTicks = Math.Max(result.MaxStaleTicks, checked((int)(tick - item.Start))); stale.Remove(item);
            }
        }
        private static void CloseInterval(Interval interval, bool continuing, Result result)
        {
            // 発行済みかつロード済みの区間は下の分類のどれにも数えないので、継続の事実は先に記録する。
            if (continuing) result.ContinuingIntervals++;
            if (!interval.Issued)
            {
                if (continuing) result.NoIssueContinuing++;
                else if (interval.Loaded) result.NoIssueNeeded++;
                else result.NoIssueExited++;
            }
            if (!interval.Loaded)
            {
                if (continuing) result.LoadInterrupted++; else result.LoadUnmetExited++;
            }
        }

        private static string? Validate(StreamingBenchmarkRunner.Snapshot? previous, StreamingBenchmarkRunner.Observation o)
        {
            var p = o.P; var q = o.Q;
            if (p.Tick != q.Tick || (previous == null ? p.Tick != 0 : p.Tick != previous.Tick + 1)) return "Tick の欠落・重複";
            if (previous == null)
            {
                if (p.Loaded.Count != 0 || p.PendingAdd.Count != 0 || p.PendingRemove.Count != 0 ||
                    p.Calls != 0 || p.Adds != 0 || p.Removes != 0 || o.Delivered.Count != 0) return "初期状態が不正";
            }
            else
            {
                // 前の Q に配送を順番に適用した結果が今回の P と一致する必要がある。
                // 同期限の Add→Remove は途中だけ loaded になる合法な配送であり、
                // 最終集合だけを比較する場合もその途中順序を消してはいけない。
                var loaded = new HashSet<string>(previous.Loaded, StringComparer.Ordinal);
                var adds = new HashSet<string>(previous.PendingAdd, StringComparer.Ordinal);
                var removes = new HashSet<string>(previous.PendingRemove, StringComparer.Ordinal);
                // 模型の Add は未ロードの id を、Remove はロード済みの id を完了させる。同じ id の
                // 保留中の Add と Remove は Add が先に届く。順序が逆でも最終集合は次の P と一致し得るため、
                // 末尾の集合比較に頼らず、配送 1 件ごとにその時点のロード状態を確かめる。
                foreach (var d in o.Delivered)
                {
                    if (d.Kind == StreamingBenchmarkBackend.CompletionKind.Add)
                    {
                        if (!adds.Remove(d.CellId)) return "保留のない Add 配送";
                        if (!loaded.Add(d.CellId)) return "ロード済みへの Add 配送";
                    }
                    else
                    {
                        if (!removes.Remove(d.CellId)) return "保留のない Remove 配送";
                        if (!loaded.Remove(d.CellId)) return "未ロードへの Remove 配送";
                    }
                }
                if (!loaded.SetEquals(p.Loaded) || !adds.SetEquals(p.PendingAdd) || !removes.SetEquals(p.PendingRemove) ||
                    previous.Calls != p.Calls || previous.Adds != p.Adds || previous.Removes != p.Removes) return "配送と次の P が不一致";
            }
            // 正遅延なら Controller の Tick 中に完了は配送されない。したがって
            // resident は変化せず、元の pending は残り、新規 pending が要求の件数に一致する。
            // この前提の下でのみ差分を発行 ID として扱える。
            if (!p.Loaded.SetEquals(q.Loaded) || !p.PendingAdd.IsSubsetOf(q.PendingAdd) || !p.PendingRemove.IsSubsetOf(q.PendingRemove)) return "Tick 中の状態変化が不正";
            if (q.Adds - p.Adds != q.PendingAdd.Count - p.PendingAdd.Count || q.Removes - p.Removes != q.PendingRemove.Count - p.PendingRemove.Count || q.Calls < p.Calls)
                return "要求数と新規 pending が不一致";
            // 同 Tick の Add→Remove は可能だが、既に loaded の Add と、
            // loaded でも Add 保留でもない ID の Remove は模型で受け付けられない。
            foreach (var id in q.PendingAdd.Except(p.PendingAdd))
                if (p.Loaded.Contains(id)) return "ロード済みへの Add 発行";
            foreach (var id in q.PendingRemove.Except(p.PendingRemove))
                if (!p.Loaded.Contains(id) && !q.PendingAdd.Contains(id)) return "未ロードへの Remove 発行";
            return null;
        }
    }
}
