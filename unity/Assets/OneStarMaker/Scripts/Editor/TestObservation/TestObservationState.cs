#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace OneStarMaker.Editor.TestObservation
{
    [Serializable] internal sealed class TestLeaf
    {
        public string id = "", name = "", fullname = "", uniqueName = "", assemblyName = "", runState = "";
    }

    [Serializable] internal sealed class TestEvent
    {
        public long sequence, ticks;
        public int domainOrdinal;
        public string kind = "", id = "", result = "", label = "", utc = "";
    }

    [Serializable] internal sealed class TestResultLeaf
    {
        public string id = "", name = "", fullname = "", result = "", label = "";
    }

    [Serializable] internal sealed class TestDomain
    {
        public int ordinal;
        public string id = "", bootstrapUtc = "", reloadBeforeUtc = "";
        public long bootstrapTicks, reloadBeforeTicks;
    }

    [Serializable] internal sealed class AssemblyObservation
    {
        public int domainOrdinal;
        public long ticks;
        public string observedAtUtc = "", fullName = "", location = "", loadedModuleVersionId = "", diskSha256 = "", status = "", failure = "";
    }

    [Serializable] internal sealed class TestClock
    {
        public string status = "unobserved", runStartedUtc = "", runFinishedUtc = "";
        public long frequency, runStartedTicks, runFinishedTicks;
        public double durationMs;
    }

    [Serializable] internal sealed class TestObservationState
    {
        public int schemaVersion = 1;
        public string recordKind = "unity-test-observation", invocationId = "", projectPath = "", platform = "EditMode";
        public int processId;
        public string status = "incomplete";
        public List<string> failure = new List<string>();
        public bool @sealed;
        public long sealSequence, sequence;
        public TestClock clock = new TestClock();
        public List<TestDomain> domains = new List<TestDomain>();
        public List<TestLeaf> selected = new List<TestLeaf>();
        public List<TestEvent> events = new List<TestEvent>();
        public List<TestResultLeaf> results = new List<TestResultLeaf>();
        public List<AssemblyObservation> assemblies = new List<AssemblyObservation>();
        // 進行判定は凍結済み clock の原値から復元する。field にすると JsonUtility が閉じた v1 に余分なキーを出す。
        internal bool runStarted => clock.runStartedTicks != 0 || !string.IsNullOrEmpty(clock.runStartedUtc);
        internal bool runFinished => clock.runFinishedTicks != 0 || !string.IsNullOrEmpty(clock.runFinishedUtc) || clock.status == "observed";

        internal static TestObservationState Create(string invocation, string project, int pid, long frequency)
        {
            return new TestObservationState { invocationId = invocation, projectPath = project,
                processId = pid, clock = new TestClock { frequency = frequency } };
        }

        // 失敗は後続の正常 callback で消さない。欠測した時点の理由を最後の seal まで運ぶ。
        internal void Fail(string reason, bool invalid = true)
        {
            sequence++;
            if (!failure.Contains(reason)) failure.Add(reason);
            status = invalid ? "invalid" : (status == "invalid" ? "invalid" : "incomplete");
        }

        internal void Bootstrap(string id, string utc, long ticks, long frequency)
        {
            if (@sealed) { Fail("seal 後に domain が開始しました"); return; }
            // RunFinished 後の復帰は終了候補を覆せない。reload 境界の保存状態が壊れてもここで拒否する。
            if (runFinished) Fail("RunFinished 後に domain が復帰しました");
            if (clock.frequency != frequency || frequency <= 0) { Fail("時計 frequency が変化しました"); return; }
            var ordinal = domains.Count;
            if (ordinal > 0 && string.IsNullOrEmpty(domains[ordinal - 1].reloadBeforeUtc))
                Fail("beforeReload のない domain 復帰です");
            domains.Add(new TestDomain { ordinal = ordinal, id = id, bootstrapUtc = utc, bootstrapTicks = ticks });
            sequence++;
        }

        internal void BeforeReload(string utc, long ticks)
        {
            if (@sealed) { Fail("seal 後に reload が起きました"); return; }
            // 終端 callback 以後の reload を通常の寿命延長として扱うと、旧 complete 候補が seal されてしまう。
            if (runFinished) Fail("RunFinished 後に reload が起きました");
            if (domains.Count == 0) { Fail("bootstrap 前の reload です"); return; }
            var domain = domains[domains.Count - 1];
            if (!string.IsNullOrEmpty(domain.reloadBeforeUtc)) { Fail("beforeReload が重複しました"); return; }
            domain.reloadBeforeUtc = utc;
            domain.reloadBeforeTicks = ticks;
            sequence++;
        }

        internal void RunStarted(IEnumerable<TestLeaf> leaves, string utc, long ticks)
        {
            if (@sealed || runStarted || runFinished) { Fail("RunStarted が重複または seal 後です"); return; }
            clock.runStartedUtc = utc;
            clock.runStartedTicks = ticks;
            selected.AddRange(leaves);
            sequence++;
            if (selected.Count == 0 || selected.Any(x => string.IsNullOrEmpty(x.id)) ||
                selected.Select(x => x.id).Distinct(StringComparer.Ordinal).Count() != selected.Count)
                Fail("初回選択 leaf が空または ID 重複です");
        }

        internal void Event(string kind, string id, string result, string label, string utc, long ticks)
        {
            if (@sealed || !runStarted || runFinished) { Fail("実行範囲外の test callback です"); return; }
            if (!selected.Any(x => x.id == id)) { Fail("選択外の test callback です: " + id); return; }
            if (kind != "started" && kind != "finished") { Fail("未知の event 種別です"); return; }
            if (kind == "started" && events.Any(x => x.id == id && x.kind == "finished"))
                Fail("finished 後に started が来ました: " + id);
            if (kind == "finished" && !events.Any(x => x.id == id && x.kind == "started"))
                Fail("started 前に finished が来ました: " + id, false);
            if (kind == "finished" && !KnownResult(result)) Fail("未知の test result です: " + result);
            if (kind == "started" && (result != "" || label != "")) Fail("started に結果が含まれます");
            sequence++;
            events.Add(new TestEvent { sequence = sequence, domainOrdinal = domains.Count - 1,
                kind = kind, id = id, result = result, label = label, utc = utc, ticks = ticks });
        }

        internal void RunFinished(IEnumerable<TestResultLeaf> leaves, string utc, long ticks, string rootResult = "Passed")
        {
            if (@sealed || !runStarted || runFinished) { Fail("RunFinished が重複または範囲外です"); return; }
            clock.runFinishedUtc = utc;
            clock.runFinishedTicks = ticks;
            clock.durationMs = 1000.0 * (ticks - clock.runStartedTicks) / clock.frequency;
            clock.status = "observed";
            results.AddRange(leaves);
            sequence++;
            ValidateResults();
            ValidateRootResult(rootResult);
            ValidateAssemblies();
            if (failure.Count == 0) status = "complete";
        }

        internal void AddAssemblies(IEnumerable<AssemblyObservation> values)
        {
            if (@sealed) { Fail("seal 後に assembly 観測が来ました"); return; }
            assemblies.AddRange(values);
            sequence++;
            ValidateAssemblies();
        }

        internal void Seal()
        {
            // RunFinished は候補に過ぎない。終了時にだけ完了を封印し、遅い異常は sequence 差で拒否する。
            if (@sealed) { Fail("seal が重複しました"); return; }
            if (!runStarted || !runFinished) Fail("RunStarted または RunFinished が欠測しました", false);
            if (domains.Count > 0 && !string.IsNullOrEmpty(domains[domains.Count - 1].reloadBeforeUtc))
                Fail("reload 復帰前に終了しました", false);
            if (runFinished && domains.Any(x => x.bootstrapTicks > clock.runFinishedTicks ||
                (x.reloadBeforeTicks > 0 && x.reloadBeforeTicks > clock.runFinishedTicks)))
                Fail("RunFinished の時計より後の domain/reload が含まれます");
            ValidateResults();
            ValidateAssemblies();
            ValidateCaptureCoverage();
            sequence++;
            @sealed = true;
            sealSequence = sequence;
        }

        private void ValidateResults()
        {
            if (!runFinished) return;
            foreach (var leaf in selected)
                if (string.IsNullOrEmpty(leaf.id) || string.IsNullOrEmpty(leaf.name) || string.IsNullOrEmpty(leaf.fullname) ||
                    string.IsNullOrEmpty(leaf.uniqueName) || string.IsNullOrEmpty(leaf.assemblyName) || string.IsNullOrEmpty(leaf.runState))
                    Fail("選択 leaf の identity が欠測しました");
            if (selected.Select(x => x.id).Distinct(StringComparer.Ordinal).Count() != selected.Count)
                Fail("選択 leaf の ID が重複しました");
            long previousSequence = 0, previousTicks = 0;
            foreach (var item in events)
            {
                if (!selected.Any(x => x.id == item.id) || (item.kind != "started" && item.kind != "finished") ||
                    item.sequence <= previousSequence || item.ticks < previousTicks ||
                    item.ticks < clock.runStartedTicks || item.ticks > clock.runFinishedTicks ||
                    item.domainOrdinal < 0 || item.domainOrdinal >= domains.Count || string.IsNullOrEmpty(item.utc) ||
                    (item.kind == "started" && (item.result != "" || item.label != "")) ||
                    (item.kind == "finished" && !KnownResult(item.result)))
                    Fail("callback event の順序または identity が不正です");
                previousSequence = item.sequence;
                previousTicks = item.ticks;
            }
            var resultIdSet = new HashSet<string>(results.Select(x => x.id), StringComparer.Ordinal);
            var omitted = selected.Where(x => !resultIdSet.Contains(x.id)).ToArray();
            foreach (var leaf in omitted)
            {
                var started = events.Where(x => x.id == leaf.id && x.kind == "started").ToArray();
                var finished = events.Where(x => x.id == leaf.id && x.kind == "finished").ToArray();
                if (started.Length != 1 || finished.Length != 1 || started[0].sequence >= finished[0].sequence ||
                    finished[0].result != "Skipped" || finished[0].label != "Explicit(Parent)")
                    Fail("結果にない leaf の callback が不正です: " + leaf.id);
            }
            var selectedIds = selected.Where(x => resultIdSet.Contains(x.id)).Select(x => x.id).ToArray();
            var resultIds = results.Select(x => x.id).ToArray();
            if (!selectedIds.SequenceEqual(resultIds, StringComparer.Ordinal)) Fail("選択と終端 leaf の ID/順序が不一致です");
            foreach (var result in results)
            {
                var match = selected.FirstOrDefault(x => x.id == result.id);
                if (match == null || match.name != result.name || match.fullname != result.fullname)
                    Fail("選択と終端 leaf の名前が不一致です");
                if (!KnownResult(result.result)) { Fail("未知の終端 result です: " + result.result); continue; }
                var started = events.Where(x => x.id == result.id && x.kind == "started").ToArray();
                var finished = events.Where(x => x.id == result.id && x.kind == "finished").ToArray();
                // retry/repeat の複数 attempt は今回の対象外。ID が同じでも間引かない。
                if (started.Length > 1 || finished.Length > 1) Fail("複数 attempt を検出しました: " + result.id);
                if (result.result != "Skipped" && (started.Length != 1 || finished.Length != 1))
                    Fail("実行 leaf の callback が欠測しました: " + result.id, false);
                if (result.result == "Skipped" && started.Length != finished.Length)
                    Fail("Skipped の callback が片方だけです: " + result.id);
                if (started.Length == 1 && finished.Length == 1 && started[0].sequence >= finished[0].sequence)
                    Fail("callback の開始/終了順序が逆です: " + result.id);
                if (finished.Length == 1 && (finished[0].result != result.result || finished[0].label != result.label))
                    Fail("callback と終端結果が不一致です: " + result.id);
            }
        }

        private void ValidateRootResult(string rootResult)
        {
            if (!KnownResult(rootResult)) { Fail("未知の RunFinished root result です: " + rootResult); return; }
            // root の Failed は通常の test failure でも起こる。観測の完全性と XML の成否を混ぜない。
            // leaf に現れない suite/setup failure は観測結果が足りず incomplete、矛盾した root は invalid とする。
            if (rootResult == "Passed" && results.Any(x => x.result == "Failed"))
                Fail("RunFinished root と leaf result が矛盾します");
            if (rootResult == "Skipped" && results.Any(x => x.result != "Skipped"))
                Fail("RunFinished root と leaf result が矛盾します");
            if (rootResult == "Failed" && results.All(x => x.result != "Failed"))
                Fail("RunFinished root failure に対応する leaf がありません", false);
            if (rootResult == "Inconclusive" && results.All(x => x.result != "Inconclusive"))
                Fail("RunFinished root inconclusive に対応する leaf がありません", false);
        }

        private void ValidateAssemblies()
        {
            foreach (var item in assemblies)
                if (item.status != "observed" || item.location == "" || item.diskSha256 == "" || item.loadedModuleVersionId == "")
                    Fail("assembly identity が取得不能です: " + item.fullName, false);
            foreach (var group in assemblies.GroupBy(x => x.fullName, StringComparer.Ordinal))
            {
                if (group.GroupBy(x => x.domainOrdinal + ":" + x.ticks).Any(x => x.Count() > 1))
                    Fail("同名 assembly の複数実体です: " + group.Key);
                if (group.Select(x => x.location + "|" + x.loadedModuleVersionId + "|" + x.diskSha256)
                    .Distinct(StringComparer.Ordinal).Count() > 1) Fail("assembly identity が実行中に変化しました: " + group.Key);
            }
        }

        private void ValidateCaptureCoverage()
        {
            if (!runStarted || !runFinished || domains.Count == 0) return;
            var start = domains.LastOrDefault(x => x.bootstrapTicks <= clock.runStartedTicks);
            var finish = domains.LastOrDefault(x => x.bootstrapTicks <= clock.runFinishedTicks);
            if (start == null || finish == null) { Fail("時計に対応する実行 domain がありません", false); return; }
            RequireCapture(start.ordinal, clock.runStartedUtc, clock.runStartedTicks, "RunStarted");
            // 初回選択より前の reload は実行中の capture 地点ではない。選択後の復帰は各 domain で必須。
            foreach (var domain in domains.Where(x => x.ordinal > start.ordinal && x.bootstrapTicks <= clock.runFinishedTicks))
                RequireCapture(domain.ordinal, domain.bootstrapUtc, domain.bootstrapTicks, "reload 復帰");
            RequireCapture(finish.ordinal, clock.runFinishedUtc, clock.runFinishedTicks, "RunFinished");
        }

        private void RequireCapture(int ordinal, string utc, long ticks, string phase)
        {
            if (ticks <= 0 || string.IsNullOrEmpty(utc) ||
                !assemblies.Any(x => x.domainOrdinal == ordinal && x.ticks == ticks && x.observedAtUtc == utc))
                Fail(phase + " の loaded assembly capture が欠測しました", false);
        }

        private static bool KnownResult(string value) => value == "Passed" || value == "Failed" || value == "Skipped" || value == "Inconclusive";
    }
}
