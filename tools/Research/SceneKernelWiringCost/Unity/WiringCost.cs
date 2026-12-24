#nullable enable

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using Cysharp.Threading.Tasks;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Runtime.SceneSystem.Kernel;
using OneStarMaker.Runtime.UISystem;

namespace OneStarMaker.SceneKernelCost
{
    /// <summary>配線つきの場面 1 つ（計画 §2.5 の C1〜C5）。形は、2 の場面（CostScenes）から取る。</summary>
    internal sealed class WiringScene
    {
        internal string Id = "";
        internal KernelDefinitions Definitions = null!;
        internal string[] Population = Array.Empty<string>();
        internal string[] Removes = Array.Empty<string>();
        internal string[] Adds = Array.Empty<string>();
        /// <summary>Add した最初の個体を、Ready の後に外す（往復）。</summary>
        internal bool RemoveFirstAdded;
        /// <summary>Add の実体のロードを握ったまま終える。</summary>
        internal bool HoldAdds;
        /// <summary>1 標本の中の往復の数（C5 だけ 1 より大きい）。</summary>
        internal int Trips = 1;
        internal int AliveBefore;
        internal int AliveAfter;
        internal int Unloads;
        internal int Samples;
        internal int Warmup = CostScenes.Warmup;
        /// <summary>中核だけの所要（2 の口）を取る場面。</summary>
        internal CostScene? KernelOnly;
    }

    /// <summary>標本 1 つ（C5 は、最初と最後の 64 回の合計で 2 行）。</summary>
    internal struct WiringRow
    {
        internal int Order;
        internal string Scene;
        internal int Sample;
        internal string Part;
        internal long Call;
        internal long Interval;
        internal int Pauses;
        internal int Resumes;
        internal int Unloads;
        internal int Collections;
        internal int AliveBefore;
        internal int AliveAfter;
        internal string Error;
    }

    internal sealed class WiringCost
    {
        internal const string Header =
            "source,side,launch,order,scene,sample,part,call_ticks,interval_ticks,frequency,pauses,resumes,unloads,gc,alive_before,alive_after,error";

        internal const int Edge = 64;
        private const int Trips = 1024;
        private const int WaitFrames = 600;
        private static readonly byte[] Unrelated = new byte[32 << 20];
        internal static int Sink;

        private readonly List<WiringScene> _scenes;
        private readonly bool _candidate;
        private readonly UICommon _ui;
        private readonly Dictionary<KernelDefinitions, SceneResourceMap> _maps = new Dictionary<KernelDefinitions, SceneResourceMap>();
        internal readonly List<WiringRow> Rows = new List<WiringRow>(2048);
        private int _messages;

        internal WiringCost(List<WiringScene> scenes, bool candidate, UICommon ui)
        {
            _scenes = scenes;
            _candidate = candidate;
            _ui = ui;
            for (int i = 0; i < Unrelated.Length; i += 4096) Unrelated[i] = (byte)((i >> 12) | 1);
            foreach (WiringScene s in scenes)
            {
                if (!_maps.ContainsKey(s.Definitions)) _maps.Add(s.Definitions, WiringWorld.MapOf(s.Definitions));
            }

            UnityEngine.Application.logMessageReceived += (_, _, _) => _messages++;
        }

        internal static List<WiringScene> Scenes(string[] definitionLines)
        {
            Dictionary<string, CostScene> known = CostScenes.All(definitionLines).ToDictionary(s => s.Id);
            CostScene n1 = known["N1"], n3b = known["N3b"], b1 = known["B1"], l1 = known["L1"];
            WiringScene From(string id, CostScene s, int unloads) => new WiringScene
            {
                Id = id, Definitions = s.Definitions, Population = s.Population, Removes = s.Removes, Adds = s.Adds,
                RemoveFirstAdded = s.RemoveFirstAdded, HoldAdds = s.HoldMask != 0, AliveBefore = s.AliveBefore, AliveAfter = s.AliveAfter,
                Unloads = unloads, Samples = s.Samples,
            };
            WiringScene c4 = From("C4", l1, 256);
            c4.Samples = 100;
            var pair = new KernelDefinitions(new List<KernelDefinition>
            {
                new KernelDefinition("P", null, KernelChildKind.Root), new KernelDefinition("D", "P", KernelChildKind.OnDemand),
            });
            return new List<WiringScene>
            {
                From("C1", n1, 2), From("C2", n3b, 22), From("C3", b1, 116), c4,
                new WiringScene
                {
                    Id = "C5", Definitions = pair, Population = new[] { "P" }, Adds = new[] { "D" }, RemoveFirstAdded = true, Trips = Trips,
                    AliveBefore = 1, AliveAfter = 1, Unloads = 1, Samples = 10, Warmup = 1,
                },
                new WiringScene { Id = "K2", Definitions = n3b.Definitions, KernelOnly = n3b, Samples = n3b.Samples },
                new WiringScene { Id = "K3", Definitions = b1.Definitions, KernelOnly = b1, Samples = b1.Samples },
            };
        }

        /// <summary>全部の場面を流す。limit が 0 より大きければ、場面ごとの標本と暖機と往復をそこまでに減らす（口の確認だけの run）。</summary>
        internal async UniTask Run(int rotation, int limit)
        {
            for (int i = 0; i < _scenes.Count; i++)
            {
                WiringScene scene = _scenes[(i + rotation) % _scenes.Count];
                // C5 の対照は往復ごとに frame を待つので、待ちだけを短くする（計るのは呼び出しの中で、frame の間隔は入らない）。
                UnityEngine.Application.targetFrameRate = scene.Trips > 1 ? -1 : 60;
                int warmup = limit > 0 ? 1 : scene.Warmup;
                int samples = limit > 0 ? Math.Min(limit, scene.Samples) : scene.Samples;
                for (int sample = -warmup; sample < samples; sample++)
                {
                    if (scene.KernelOnly != null)
                    {
                        KernelSample(i, scene, sample);
                    }
                    else
                    {
                        await Sample(i, scene, sample);
                    }

                    await UniTask.Yield(PlayerLoopTiming.Update);
                }
            }
        }

        private static void EvictCache()
        {
            int sum = 0;
            byte[] data = Unrelated;
            for (int i = 0; i < data.Length; i += 64) sum += data[i];
            Sink += sum;
        }

        private void KernelSample(int order, WiringScene scene, int sample)
        {
            var kernel = new CostSample(scene.KernelOnly!, new SilentPort());
            int before = kernel.Alive;
            string error = before == scene.KernelOnly!.AliveBefore && kernel.CountReady() == before ? "" : "start";
            GC.Collect();
            kernel.Prepare(0);
            EvictCache();
            int collections = GC.CollectionCount(0);
            long from = Stopwatch.GetTimestamp();
            kernel.Execute();
            long ticks = Stopwatch.GetTimestamp() - from;
            Rows.Add(new WiringRow
            {
                Order = order, Scene = scene.Id, Sample = sample, Part = "all", Call = ticks, Collections = GC.CollectionCount(0) - collections,
                AliveBefore = before, AliveAfter = kernel.Alive, Error = (error + " " + kernel.EndError()).Trim(),
            });
        }

        private async UniTask Sample(int order, WiringScene scene, int sample)
        {
            var errors = new List<string>();
            var row = new WiringRow { Order = order, Scene = scene.Id, Sample = sample, Part = "all" };
            var tail = new WiringRow { Order = order, Scene = scene.Id, Sample = sample, Part = "last64" };
            int messages = _messages;
            using var world = new WiringWorld(_maps[scene.Definitions], _ui);
            try
            {
                foreach (string name in scene.Population)
                {
                    SceneRequest add = world.Scenes.Add(name);
                    await Until(() => add.Status != SceneRequestStatus.Pending, "populate " + name);
                }

                row.AliveBefore = CountReady(world, scene.Definitions, out int found);
                if (row.AliveBefore != scene.AliveBefore || found != scene.AliveBefore) errors.Add("start=" + row.AliveBefore + "/" + found);
                var targets = new ISceneInstance[scene.Removes.Length];
                for (int i = 0; i < targets.Length; i++) targets[i] = world.Scenes.Find(scene.Removes[i])!;
                world.Unloads = 0;
                GC.Collect();
                EvictCache();
                int collections = GC.CollectionCount(0);
                if (scene.Trips > 1)
                {
                    row.Part = "first64";
                    int trips = Trips;
                    for (int trip = 0; trip < trips; trip++)
                    {
                        var one = new WiringRow();
                        await Operate(world, scene, targets, errors, r => one = r);
                        if (trip < Edge) Sum(ref row, one);
                        if (trip >= trips - Edge) Sum(ref tail, one);
                        if (errors.Count > 0) break;
                    }
                }
                else
                {
                    await Operate(world, scene, targets, errors, r => Sum(ref row, r));
                }

                row.Collections = GC.CollectionCount(0) - collections;
                // 終わりの生存数は、2 と同じく在る個体の数。ロードを握ったままの Add は、在るが Ready ではない。
                int ready = CountReady(world, scene.Definitions, out found);
                row.AliveAfter = found;
                int held = scene.HoldAdds ? scene.Adds.Length : 0;
                if (found != scene.AliveAfter || ready != scene.AliveAfter - held) errors.Add("end=" + ready + "/" + found);
                if (scene.HoldAdds && world.HeldLoads.Count != scene.Adds.Length) errors.Add("held=" + world.HeldLoads.Count);
                if (scene.HoldAdds)
                {
                    world.OpenLoads();
                    foreach (string name in scene.Adds) await Until(() => world.Scenes.Find(name) is { IsAvailable: true }, "late " + name);
                }
            }
            catch (Exception ex)
            {
                errors.Add("exception:" + ex.GetType().Name + ":" + ex.Message.Replace(',', ';').Replace('\n', ' '));
            }

            if (_messages != messages) errors.Add("log=" + (_messages - messages));
            row.Error = string.Join(" ", errors);
            Rows.Add(row);
            if (scene.Trips > 1)
            {
                tail.Error = row.Error;
                tail.Collections = row.Collections;
                tail.AliveBefore = row.AliveBefore;
                tail.AliveAfter = row.AliveAfter;
                Rows.Add(tail);
            }
        }

        private static void Sum(ref WiringRow total, in WiringRow one)
        {
            total.Call += one.Call;
            total.Interval += one.Interval;
            total.Pauses += one.Pauses;
            total.Resumes += one.Resumes;
            total.Unloads += one.Unloads;
        }

        /// <summary>
        /// 1 回の更新の中の呼び出し。Call は呼び出しの始まりから戻りまでの合計（途中で Ready を待つ時は、その間を除く）、Interval は最後の
        /// Remove の直前から、対象自身の unload の発行まで（KernelWiringClock。相手が 1 つの場面だけ）。
        /// </summary>
        private async UniTask Operate(WiringWorld world, WiringScene scene, ISceneInstance[] targets, List<string> errors, Action<WiringRow> done)
        {
            IScenes scenes = world.Scenes;
            string[] adds = scene.Adds;
            var requests = new SceneRequest[adds.Length];
            var removals = new SceneRemoval[Math.Max(targets.Length, 1)];
            int unloads = world.Unloads;
            bool clocked = targets.Length <= 1;
            world.Target = clocked ? (scene.RemoveFirstAdded ? adds[0] : scene.Removes[0]) : null;
            world.HoldLoads = scene.HoldAdds;
            long call = 0;
            long from = Stopwatch.GetTimestamp();
            if (clocked && !scene.RemoveFirstAdded) KernelWiringClock.Begin();
            for (int i = 0; i < targets.Length; i++) removals[i] = scenes.Remove(targets[i]);
            for (int i = 0; i < adds.Length; i++) requests[i] = scenes.Add(adds[i]);
            if (scene.RemoveFirstAdded)
            {
                if (!AllReady(requests))
                {
                    call = Stopwatch.GetTimestamp() - from;
                    if (_candidate) errors.Add("ready_not_in_call");
                    await Until(() => AllReady(requests), "ready");
                    from = Stopwatch.GetTimestamp();
                }

                ISceneInstance added = requests[0].Instance!;
                KernelWiringClock.Begin();
                removals[0] = scenes.Remove(added);
            }

            call += Stopwatch.GetTimestamp() - from;
            bool uncounted = clocked && KernelWiringClock.IsRunning;
            int settled = 0;
            foreach (SceneRemoval removal in removals) Watch(removal, () => settled++, errors).Forget();
            if (_candidate && settled != removals.Length) errors.Add("settled_in_call=" + settled);
            for (int frame = 0; settled < removals.Length && frame < WaitFrames; frame++)
            {
                await UniTask.Yield(PlayerLoopTiming.LastPostLateUpdate);
                uncounted |= clocked && KernelWiringClock.IsRunning;
            }

            if (settled != removals.Length) errors.Add("settled=" + settled);
            if (uncounted) errors.Add("uncounted_wait");
            var row = new WiringRow { Call = call, Unloads = world.Unloads - unloads };
            if (row.Unloads != scene.Unloads) errors.Add("unloads=" + row.Unloads);
            if (clocked)
            {
                row.Interval = KernelWiringClock.Ticks;
                row.Pauses = KernelWiringClock.Pauses;
                row.Resumes = KernelWiringClock.Resumes;
                int expected = _candidate ? 0 : 2;
                if (row.Pauses != expected || row.Resumes != expected) errors.Add("pauses=" + row.Pauses + "/" + row.Resumes);
                if (row.Interval <= 0) errors.Add("no_interval");
            }

            done(row);
        }

        private static bool AllReady(SceneRequest[] requests)
        {
            foreach (SceneRequest r in requests)
            {
                if (r.Status != SceneRequestStatus.Ready) return false;
            }

            return true;
        }

        private static async UniTaskVoid Watch(SceneRemoval removal, Action settled, List<string> errors)
        {
            try
            {
                await removal;
            }
            catch (Exception ex)
            {
                errors.Add("removal:" + ex.GetType().Name);
            }

            settled();
        }

        private static async UniTask Until(Func<bool> condition, string what)
        {
            for (int frame = 0; !condition(); frame++)
            {
                if (frame == WaitFrames) throw new TimeoutException(what);
                await UniTask.Yield(PlayerLoopTiming.Update);
            }
        }

        /// <summary>公開の口で見た、Ready で閉じていない個体の数と、在る個体の数。</summary>
        private static int CountReady(WiringWorld world, KernelDefinitions definitions, out int found)
        {
            int ready = 0;
            found = 0;
            for (int i = 0; i < definitions.Count; i++)
            {
                if (world.Scenes.Find(definitions.NameOf(i)) is not { } x) continue;
                found++;
                if (x.IsAvailable) ready++;
            }

            return ready;
        }

        /// <summary>ticks が偽なら所要の値を書かない（口の確認だけの run で、値を見ないため）。</summary>
        internal void WriteCsv(string path, string source, int launch, bool ticks)
        {
            var text = new StringBuilder(Header).Append('\n');
            foreach (WiringRow r in Rows)
            {
                text.Append(source).Append(',').Append(_candidate ? "candidate" : "control").Append(',').Append(launch).Append(',').Append(r.Order)
                    .Append(',').Append(r.Scene).Append(',').Append(r.Sample).Append(',').Append(r.Part).Append(',').Append(ticks ? r.Call : 0)
                    .Append(',').Append(ticks ? r.Interval : 0).Append(',').Append(Stopwatch.Frequency).Append(',').Append(r.Pauses).Append(',')
                    .Append(r.Resumes).Append(',').Append(r.Unloads).Append(',').Append(r.Collections).Append(',').Append(r.AliveBefore)
                    .Append(',').Append(r.AliveAfter).Append(',').Append(r.Error).Append('\n');
            }

            File.WriteAllText(path, text.ToString());
        }
    }
}
