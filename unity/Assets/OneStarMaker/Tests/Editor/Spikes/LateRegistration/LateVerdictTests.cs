#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using E = OneStarMaker.Tests.Editor.Spikes.LateRegistration.LateExpected;
using V = OneStarMaker.Tests.Editor.Spikes.LateRegistration.LateVerdict;

namespace OneStarMaker.Tests.Editor.Spikes.LateRegistration
{
    /// <summary>
    /// 補助の判定（LateVerdict）の写像を、Unity を使わない合成の record で固定する（HANDOFF AC6）。record は <see cref="Synth"/> が
    /// round の操作の列から作る「全て期待どおり」の形を基にし、場合ごとに書き換える。判定の表の全ての行、Q2 の (i)〜(v)、HANDOFF §5 の
    /// S-1〜S-31 と同じ答えを持つ（S-n の名前の test）。この fixture は判定 C の合成 fixture と共有しない。test は harness の写像を守るだけで、
    /// 判定 C の読みの代わりではない。
    /// </summary>
    public sealed class LateVerdictTests
    {
        // ───── 組み立て ─────

        private static List<RoundRecord> All()
        {
            var list = new List<RoundRecord>();
            foreach (var round in E.Rounds)
                for (var n = 1; n <= E.ProcessesPerRound; n++)
                    list.Add(Synth.Record(round, round + "-" + n + ".a1"));
            return list;
        }

        private static IEnumerable<RoundRecord> Of(List<RoundRecord> all, string round) => all.Where(x => x.Round == round);

        private static LateJudgement Judge(List<RoundRecord> all, JsonObject? facts = null) => V.Judge(facts ?? Synth.Facts(), all);

        private static RecordVerdict MainOf(LateJudgement j, string process) => j.Records.First(x => x.Process == process);

        private static JsonObject L(RoundRecord r, string key) => r.Lines.First(x => x.Str("key") == key);
        private static int I(RoundRecord r, string key) => r.Lines.FindIndex(x => x.Str("key") == key);

        // 操作の失敗を round の code と同じ形で書く: 失敗した行、load なら結果の行を失敗にし、以後の行を「観測できなかった」にする。
        private static void FailAt(RoundRecord r, string key, string error = "System.InvalidOperationException: boom", string? outcome = null)
        {
            var i = I(r, key);
            var op = r.Lines[i];
            op["succeeded"] = false;
            op["error"] = error;
            if (outcome != null) op["outcome"] = outcome;
            var next = i + 1;
            if (next < r.Lines.Count && r.Lines[next].Str("type") == "loaded")
            {
                r.Lines[next]["succeeded"] = false;
                r.Lines[next]["snapshot"] = null;
                r.Lines[next]["entityId"] = "";
                r.Lines[next]["version"] = E.NoVersion;
                next++;
            }
            for (var j = next; j < r.Lines.Count; j++)
            {
                var line = r.Lines[j];
                // 最初の失敗の後、round の code は開始行（op-begin、read-begin）と読みの中の native の行を書かない。
                if (line.Str("type") is "op-begin" or "read-begin" or "native-begin" or "native-end") { r.Lines.RemoveAt(j--); continue; }
                if (line.Str("key").Length == 0) continue;
                r.Lines[j] = new JsonObject
                {
                    ["type"] = line.Str("type"), ["key"] = line.Str("key"), ["op"] = line["op"], ["label"] = line["label"], ["name"] = line["name"],
                    ["item"] = line["item"], ["group"] = line["group"], ["observed"] = false, ["unobservedAfter"] = key,
                };
            }
        }

        // index の行までを残して切る（落ちた record）。
        private static void CutAfter(RoundRecord r, int index) => r.Lines.RemoveRange(index + 1, r.Lines.Count - index - 1);

        private static int OpBegin(RoundRecord r, string op, string label) => r.Lines.FindIndex(x => x.Str("type") == "op-begin" && x.Str("op") == op && x.Str("label") == label);

        private static void InsertLog(RoundRecord r, int afterIndex, string logType = "Error") =>
            r.Lines.Insert(afterIndex + 1, new JsonObject { ["type"] = "unity-log", ["logType"] = logType, ["message"] = "synthetic", ["phase"] = "synthetic" });

        private static JsonObject CpSnapshot(RoundRecord r, string cp, string label) => L(r, "cp:" + cp).Objs("items").First(x => x.Str("label") == label).Obj("snapshot")!;

        // label の物の snapshot を、loaded の行と全ての確認点で同じように変える（以後は変わらない物）。
        private static void Everywhere(RoundRecord r, string label, Action<JsonObject> change)
        {
            change(L(r, "loaded:" + label).Obj("snapshot")!);
            foreach (var cp in r.Lines.Where(x => x.Str("type") == "checkpoint" && x.Bool("observed") == true))
                foreach (var item in cp.Objs("items").Where(x => x.Str("label") == label)) change(item.Obj("snapshot")!);
        }

        private static void ReplaceEverywhere(RoundRecord r, string label, JsonObject snapshot)
        {
            L(r, "loaded:" + label)["snapshot"] = snapshot;
            L(r, "loaded:" + label)["entityId"] = snapshot.Str("id");
            foreach (var cp in r.Lines.Where(x => x.Str("type") == "checkpoint" && x.Bool("observed") == true))
                foreach (var item in cp.Objs("items").Where(x => x.Str("label") == label)) item["snapshot"] = Synth.Clone(snapshot);
        }

        private static void BreakC4(RoundRecord r) => L(r, "cp:C4").Objs("items").First(x => x.Str("label") == "L0.SharedPrefab@A")["snapshot"] = new JsonObject { ["kind"] = "object", ["null"] = true };

        private static void Missing(JsonObject snapshot, int position) =>
            snapshot.List("components")[position] = new JsonObject { ["missing"] = true, ["type"] = "", ["json"] = "" };

        private static void AssertAnswer(LateJudgement j, string outcome, string spike)
        {
            Assert.That(j.Outcome, Is.EqualTo(outcome), string.Join("\n", j.Reasons.Concat(j.Records.Select(x => x.Process + " " + x.Answer + " " + string.Join("; ", x.Reasons)))));
            Assert.That(j.Spike, Is.EqualTo(spike), string.Join("\n", j.Records.Select(x => x.Process + " " + x.Answer + " " + string.Join("; ", x.Reasons))));
        }

        // ───── 基礎 ─────

        [Test]
        public void JsonRoundTripKeepsOrderAndValues()
        {
            var o = new JsonObject { ["b"] = 1L, ["a"] = new List<object?> { "x\"\n", true, null, 2.5 }, ["c"] = new JsonObject { ["d"] = false } };
            var text = LateJson.Write(o);
            Assert.That(LateJson.Write(LateJson.Parse(text)), Is.EqualTo(text));
            Assert.That(text.IndexOf("\"b\"", StringComparison.Ordinal), Is.LessThan(text.IndexOf("\"a\"", StringComparison.Ordinal)));
        }

        [Test]
        public void HeldAtFollowsTheScript()
        {
            // L5 は SceneEdit の copy と L3 の EditedTex だけを離す（SceneLate は C3 まで保持する。HANDOFF §2.2 の LateKeep）。
            Assert.That(E.HeldAt(E.LateKeep, "C3"), Is.EqualTo(new[] { "L0.SceneKeep@A", "L0.EditedTex@A", "L0.SharedPrefab@A", "L3.SceneLate@B", "L5.EditedTex@A" }));
            Assert.That(E.HeldAt(E.LateDrop, "C4"), Is.EqualTo(new[] { "L0.SceneKeep@A", "L0.SceneEdit@A", "L0.EditedTex@A", "L0.SharedPrefab@A", "M.EditedTex@A" }));
        }

        [Test]
        public void TextureShaFollowsTheFixtureFormula()
        {
            Assert.That(E.PatternPixel(1, 15, 15), Is.EqualTo(new byte[] { 240, unchecked((byte)(15 * 16 + 64)), 97, 255 }));
            Assert.That(E.VersionOfPixels(E.TextureSha(E.EditedTex, E.V1)), Is.EqualTo(E.V1));
            Assert.That(E.TextureSha(E.SharedTex, ""), Is.Not.EqualTo(E.TextureSha(E.KeepTex, "")));
        }

        [Test]
        public void SyntheticBaselinesHold()
        {
            foreach (var r in All().Where(x => E.BaselineRounds.Contains(x.Round)))
                Assert.That(V.Baseline(r), Is.Empty, r.Process);
        }

        [Test]
        public void PreconditionsFailWhenP2OrP5DoesNotHold()
        {
            var facts = Synth.Facts();
            facts.Objs("files").First(x => x.Str("item") == E.EditedTex)["shaB"] = facts.Objs("files").First(x => x.Str("item") == E.EditedTex).Str("shaA");
            AssertAnswer(Judge(All(), facts), V.Undecided, "");
            var late = Synth.Facts();
            late["sceneLateInLayoutA"] = true;
            AssertAnswer(Judge(All(), late), V.Undecided, "");
            var missing = Synth.Facts();
            missing["scriptSourcesB"] = null;
            Assert.That(LatePreconditions.Check(missing), Is.Not.Empty);
        }

        [Test]
        public void BaselineObservationsThatDifferBetweenProcessesAreUndecided()
        {
            var all = All();
            var r = Of(all, E.AloneA).Last();
            L(r, "counts:S1").Objs("items").First(x => x.Str("item") == E.SharedTex).List("enumerated").Add("extra");
            AssertAnswer(Judge(all), V.Undecided, "");
        }

        // ───── HANDOFF §5 の合成の場合（期待する答えは HANDOFF のとおり） ─────

        [Test]
        public void S01_AllAsExpectedWithLaterWins_Answer1()
        {
            var j = Judge(All());
            AssertAnswer(j, V.Go, "1");
            var keep = MainOf(j, "LateKeep-1.a1");
            Assert.That(keep.Answers.Str("Q2.EditedTex"), Is.EqualTo(V.LaterWins));
            Assert.That(keep.Answers.Str("Q2.SceneEdit"), Is.EqualTo(V.LaterWins));
            Assert.That(keep.Answers.Str("Q1"), Is.EqualTo(V.Intact));
            Assert.That(keep.Answers.Str("Q3"), Is.EqualTo(V.Correct));
            Assert.That(keep.Answers.Str("Q4"), Is.EqualTo(V.Fits));
            Assert.That(MainOf(j, "LateDrop-1.a1").Answers.Strs("Q5"), Is.EqualTo(new[] { V.Intact }));
            Assert.That(j.Marks, Is.Empty);
        }

        [Test]
        public void S02_C4BrokenWithAnErrorAfterTheUnregister_Answer2()
        {
            var all = All();
            foreach (var r in Of(all, E.LateDrop)) { BreakC4(r); InsertLog(r, I(r, "cp:C4")); }
            var j = Judge(all);
            AssertAnswer(j, V.Go, "2");
            var drop = MainOf(j, "LateDrop-1.a1");
            Assert.That(drop.Rows, Is.EqualTo(new[] { "T8" }));
            Assert.That(drop.Answers.Long("X"), Is.EqualTo(0));
        }

        [Test]
        public void S03_UnregisterThrowsAndLaterObservationsAreMissing_Answer2()
        {
            var all = All();
            foreach (var r in Of(all, E.LateDrop)) { FailAt(r, "op:unregister:B"); InsertLog(r, I(r, "op:unregister:B")); }
            var j = Judge(all);
            AssertAnswer(j, V.Go, "2");
            var q5 = MainOf(j, "LateDrop-1.a1").Answers.Strs("Q5").ToList();
            Assert.That(q5.Any(x => x.StartsWith(V.CannotUnregister, StringComparison.Ordinal)), Is.True, string.Join("; ", q5));
            Assert.That(q5.Any(x => x.StartsWith(V.Unobserved, StringComparison.Ordinal)), Is.True, string.Join("; ", q5));
            Assert.That(q5, Has.None.EqualTo(V.Intact));
        }

        [Test]
        public void S04_PreloadedBrokenAtC5_Answer3()
        {
            var all = All();
            foreach (var r in Of(all, E.LateDrop)) CpSnapshot(r, "C5", "L0.SceneKeep@A").Objs("materials").ElementAt(1)["texPixels"] = "changed";
            var j = Judge(all);
            AssertAnswer(j, V.Go, "3");
            var drop = MainOf(j, "LateDrop-1.a1");
            Assert.That(drop.Rows, Does.Contain("T3"));
            Assert.That(drop.Answers.Strs("Q5"), Is.EqualTo(new[] { V.NotRead }));
        }

        [Test]
        public void S05_BRegistrationThrows_Answer3AndNothingAfterIsPositive()
        {
            var all = All();
            foreach (var r in Of(all, E.LateKeep)) FailAt(r, "op:register:B");
            var j = Judge(all);
            AssertAnswer(j, V.Go, "3");
            var a = MainOf(j, "LateKeep-1.a1").Answers;
            Assert.That(MainOf(j, "LateKeep-1.a1").Rows, Is.EqualTo(new[] { "T1" }));
            Assert.That(a.Str("Q1"), Does.StartWith(V.Unobserved));
            Assert.That(a.Str("Q2.EditedTex"), Is.EqualTo(V.Unobserved));
            Assert.That(a.Str("Q2.SceneEdit"), Is.EqualTo(V.Unobserved));
            Assert.That(a.Str("Q3"), Does.StartWith(V.Unobserved));
            Assert.That(a.Str("Q4"), Is.EqualTo(V.Unobserved));
        }

        [Test]
        public void S06_CutAfterTheBRegistrationStarted_Answer3()
        {
            var all = All();
            foreach (var r in Of(all, E.LateKeep)) CutAfter(r, OpBegin(r, RoundStep.Register, E.B));
            var j = Judge(all);
            AssertAnswer(j, V.Go, "3");
            var v = MainOf(j, "LateKeep-1.a1");
            Assert.That(v.Rows, Does.Contain("T2"));
            Assert.That(v.Reasons.Any(x => x.Contains("inside the native call register:B")), Is.True, string.Join("; ", v.Reasons));
            Assert.That(v.Answers.Str("Q1"), Does.StartWith(V.Unobserved));
            Assert.That(v.Answers.Str("Q3"), Does.StartWith(V.Unobserved));
            Assert.That(v.Answers.Str("Q4"), Is.EqualTo(V.Unobserved));
        }

        [Test]
        public void S07_CutBeforeTheBRegistrationTwice_Undecided()
        {
            var all = All();
            foreach (var r in Of(all, E.LateKeep).ToList())
            {
                CutAfter(r, I(r, "cp:C0"));
                var retake = Synth.Record(E.LateKeep, V.CaseOf(r.Process) + ".a2");
                CutAfter(retake, I(retake, "cp:C0"));
                all.Add(retake);
            }
            var j = Judge(all);
            AssertAnswer(j, V.Undecided, "");
            Assert.That(j.Records.Where(x => x.Round == E.LateKeep).Select(x => x.Rows.Single()).Distinct(), Is.EqualTo(new[] { "U3" }));
        }

        [Test]
        public void S08_ControlEditedTexFromTheARootIsV1_Undecided()
        {
            var all = All();
            foreach (var r in Of(all, E.Control)) ReplaceEverywhere(r, "K.EditedTex@A", Synth.Snapshot(E.EditedTex, "K.EditedTex@A", E.A));
            AssertAnswer(Judge(all), V.Undecided, "");
        }

        [Test]
        public void S09_PreloadedReturnedAndSplitByRequest()
        {
            var all = All();
            foreach (var r in Of(all, E.LateKeep))
            {
                ReplaceEverywhere(r, "L3.EditedTex@B", Synth.Snapshot(E.EditedTex, "L0.EditedTex@A", E.A));
                ReplaceEverywhere(r, "L3.SceneEdit@A", Synth.Snapshot(E.SceneEdit, "L3.SceneEdit@A", E.A));
            }
            var a = MainOf(Judge(all), "LateKeep-1.a1").Answers;
            Assert.That(a.Str("Q2.EditedTex"), Is.EqualTo(V.PreloadedReturned));
            Assert.That(a.Str("Q2.SceneEdit"), Does.StartWith(V.Split));
        }

        [Test]
        public void S10_EndedRecordMissingC2_Undecided()
        {
            var all = All();
            foreach (var r in Of(all, E.LateKeep)) r.Lines.RemoveAt(I(r, "cp:C2"));
            var j = Judge(all);
            AssertAnswer(j, V.Undecided, "");
            Assert.That(MainOf(j, "LateKeep-1.a1").Rows, Is.EqualTo(new[] { "U2" }));
        }

        [Test]
        public void S11_OneProcessSplits_Answer1WithAMark()
        {
            var all = All();
            var r = Of(all, E.LateKeep).Last();
            ReplaceEverywhere(r, "L3.EditedTex@A", Synth.Snapshot(E.EditedTex, "L0.EditedTex@A", E.A));
            var j = Judge(all);
            AssertAnswer(j, V.Go, "1");
            Assert.That(MainOf(j, r.Process).Answers.Str("Q2.EditedTex"), Does.StartWith(V.Split));
            Assert.That(j.Marks.Count, Is.EqualTo(1));
        }

        [Test]
        public void S12_C4BrokenAndC7ProbeMissing_Answer2()
        {
            var all = All();
            foreach (var r in Of(all, E.LateDrop)) { BreakC4(r); Everywhere(r, "P.SceneEdit@A", s => Missing(s, 4)); }
            var j = Judge(all);
            AssertAnswer(j, V.Go, "2");
            Assert.That(MainOf(j, "LateDrop-1.a1").Answers.Str("Q3"), Is.EqualTo(V.Correct));
        }

        [Test]
        public void S13_WorstAcrossRecords_Answer3()
        {
            var all = All();
            foreach (var r in Of(all, E.LateDrop)) BreakC4(r);
            foreach (var r in Of(all, E.LateKeep)) Everywhere(r, "L3.SceneLate@B", s => Missing(s, 3));
            var j = Judge(all);
            AssertAnswer(j, V.Go, "3");
            var keep = MainOf(j, "LateKeep-1.a1");
            Assert.That(keep.Rows, Is.EqualTo(new[] { "T5" }));
            Assert.That(keep.Answers.Bool("Q3.overlayOnlyMissingOnly"), Is.True);
        }

        [Test]
        public void S14_BHandleRemainsAfterTheUnregister_Answer2()
        {
            var all = All();
            foreach (var r in Of(all, E.LateDrop))
                L(r, "op:unregister:B").List("listing").Add(new JsonObject { ["buildName"] = E.BuildName(E.B), ["valid"] = true, ["roots"] = new List<object?> { E.BuildName(E.B) } });
            var j = Judge(all);
            AssertAnswer(j, V.Go, "2");
            Assert.That(MainOf(j, "LateDrop-1.a1").Answers.Strs("Q5").Single(), Does.StartWith(V.CannotUnregister));
        }

        [Test]
        public void S15_PlayCountTwo_Undecided()
        {
            var all = All();
            foreach (var r in Of(all, E.LateKeep)) r.Lines.First(x => x.Str("type") == "round-start")["playCount"] = 2L;
            var j = Judge(all);
            AssertAnswer(j, V.Undecided, "");
            Assert.That(MainOf(j, "LateKeep-1.a1").Rows, Is.EqualTo(new[] { "U1" }));
        }

        [Test]
        public void S16_StoppedWhileGrowing_RetakeOnceThenUndecided()
        {
            List<RoundRecord> Build(bool retakeAlsoStopped)
            {
                var all = All();
                foreach (var r in Of(all, E.LateKeep).ToList())
                {
                    CutAfter(r, I(r, "op:register:B"));
                    r.StoppedWhileGrowing = true;
                    var retake = Synth.Record(E.LateKeep, V.CaseOf(r.Process) + ".a2");
                    if (retakeAlsoStopped) { CutAfter(retake, I(retake, "op:register:B")); retake.StoppedWhileGrowing = true; }
                    all.Add(retake);
                }
                return all;
            }
            var stopped = Judge(Build(true));
            AssertAnswer(stopped, V.Undecided, "");
            Assert.That(MainOf(stopped, "LateKeep-1.a1").Rows, Is.EqualTo(new[] { "U4" }));
            AssertAnswer(Judge(Build(false)), V.Go, "1");
        }

        [Test]
        public void S17_BRegistrationThrowsAndLaterLinesAreAbsent_Undecided()
        {
            var all = All();
            foreach (var r in Of(all, E.LateKeep))
            {
                FailAt(r, "op:register:B");
                var at = I(r, "op:register:B");
                for (var i = r.Lines.Count - 1; i > at; i--) if (r.Lines[i].Str("key").Length != 0) r.Lines.RemoveAt(i);
            }
            var j = Judge(all);
            AssertAnswer(j, V.Undecided, "");
            Assert.That(MainOf(j, "LateKeep-1.a1").Rows, Is.EqualTo(new[] { "U2" }));
        }

        [Test]
        public void S18_Q5IntactButTheFinalAUnregisterFails_Answer3()
        {
            var all = All();
            foreach (var r in Of(all, E.LateDrop)) FailAt(r, "op:unregister:A");
            var j = Judge(all);
            AssertAnswer(j, V.Go, "3");
            Assert.That(MainOf(j, "LateDrop-1.a1").Rows, Is.EqualTo(new[] { "T1" }));
        }

        [Test]
        public void S19_C4BrokenThenCrashDuringTheC7Reload_Answer3()
        {
            var all = All();
            foreach (var r in Of(all, E.LateDrop)) { BreakC4(r); CutAfter(r, OpBegin(r, RoundStep.LoadScene, "P.SceneEdit@A")); }
            var j = Judge(all);
            AssertAnswer(j, V.Go, "3");
            Assert.That(MainOf(j, "LateDrop-1.a1").Rows, Is.EquivalentTo(new[] { "T2", "T8" }));
        }

        [Test]
        public void S20_UnobservedWithoutAPrecedingFailure_Undecided()
        {
            var all = All();
            foreach (var r in Of(all, E.LateKeep)) r.Lines[I(r, "cp:C2")] = new JsonObject { ["type"] = "checkpoint", ["key"] = "cp:C2", ["name"] = "C2", ["observed"] = false, ["unobservedAfter"] = "op:load-scene:L3.SceneLate@B" };
            var j = Judge(all);
            AssertAnswer(j, V.Undecided, "");
            Assert.That(MainOf(j, "LateKeep-1.a1").Rows, Is.EqualTo(new[] { "U2" }));
        }

        [Test]
        public void S21_C7SceneEditIsV2_Answer2()
        {
            var all = All();
            foreach (var r in Of(all, E.LateDrop)) ReplaceEverywhere(r, "P.SceneEdit@A", Synth.Snapshot(E.SceneEdit, "P.SceneEdit@A", E.B));
            var j = Judge(all);
            AssertAnswer(j, V.Go, "2");
            Assert.That(MainOf(j, "LateDrop-1.a1").Answers.Strs("Q5").Single(), Does.StartWith(V.NotBackToA));
        }

        [Test]
        public void S22_C7EditedTexHasNoVersion_Answer2()
        {
            var all = All();
            foreach (var r in Of(all, E.LateDrop)) Everywhere(r, "P.EditedTex@A", s => s["pixels"] = "0000");
            AssertAnswer(Judge(all), V.Go, "2");
        }

        [Test]
        public void S23_C7SceneEditLoadThrows_Answer2()
        {
            var all = All();
            foreach (var r in Of(all, E.LateDrop)) FailAt(r, "op:load-scene:P.SceneEdit@A");
            var j = Judge(all);
            AssertAnswer(j, V.Go, "2");
            Assert.That(MainOf(j, "LateDrop-1.a1").Rows, Is.EqualTo(new[] { "T8" }));
        }

        [Test]
        public void S24_AHandleMissingAfterTheUnregister_Answer2()
        {
            var all = All();
            foreach (var r in Of(all, E.LateDrop)) L(r, "op:unregister:B")["listing"] = new List<object?>();
            AssertAnswer(Judge(all), V.Go, "2");
        }

        [Test]
        public void S25_DirectoriesRemainAfterTheFinalUnregister_Answer3()
        {
            var all = All();
            foreach (var r in Of(all, E.LateKeep)) L(r, "op:unregister:A")["listingCount"] = 1L;
            var j = Judge(all);
            AssertAnswer(j, V.Go, "3");
            Assert.That(MainOf(j, "LateKeep-1.a1").Rows, Is.EqualTo(new[] { "T1" }));
        }

        [Test]
        public void S26_C0DiffersFromTheFixture_Undecided()
        {
            var all = All();
            foreach (var r in Of(all, E.LateKeep)) Everywhere(r, "L0.SceneKeep@A", s => s.Objs("materials").ElementAt(1)["texPixels"] = "not-v1");
            var j = Judge(all);
            AssertAnswer(j, V.Undecided, "");
            Assert.That(MainOf(j, "LateKeep-1.a1").Rows, Is.EqualTo(new[] { "U1" }));
        }

        [Test]
        public void S27_SceneLateReferencesANewV1Texture_Answer3()
        {
            var all = All();
            foreach (var r in Of(all, E.LateKeep)) Everywhere(r, "L3.SceneLate@B", s => SetEditedTexture(s, "tex:EditedTex:X"));
            var j = Judge(all);
            AssertAnswer(j, V.Go, "3");
            Assert.That(MainOf(j, "LateKeep-1.a1").Rows, Is.EqualTo(new[] { "T5" }));
        }

        [Test]
        public void S28_SceneLateReferenceResolvesToThePreloadedTexture_Answer1()
        {
            var all = All();
            foreach (var r in Of(all, E.LateKeep)) Everywhere(r, "L3.SceneLate@B", s => SetEditedTexture(s, Synth.Snapshot(E.EditedTex, "L0.EditedTex@A", E.A).Str("id")));
            var j = Judge(all);
            AssertAnswer(j, V.Go, "1");
            Assert.That(MainOf(j, "LateKeep-1.a1").Answers.Str("Q3.note"), Is.EqualTo(V.ResolvedToPreloaded));
        }

        private static void SetEditedTexture(JsonObject snapshot, string id)
        {
            var m = snapshot.Objs("materials").ElementAt(1);
            m["texId"] = id;
            m["texPixels"] = E.TextureSha(E.EditedTex, E.V1);
        }

        [Test]
        public void S29_ACopyOfSceneEditLosesProbeBoth_Answer3()
        {
            var all = All();
            foreach (var r in Of(all, E.LateKeep)) Everywhere(r, "L3.SceneEdit@A", s => Missing(s, 4));
            var j = Judge(all);
            AssertAnswer(j, V.Go, "3");
            Assert.That(MainOf(j, "LateKeep-1.a1").Rows, Is.EqualTo(new[] { "T5" }));
        }

        [Test]
        public void S30_NoNewSceneCopy_Answer3()
        {
            var all = All();
            foreach (var r in Of(all, E.LateKeep)) FailAt(r, "op:load-scene:L3.SceneEdit@B", "", "no-new-copy");
            var j = Judge(all);
            AssertAnswer(j, V.Go, "3");
            // B の要求の失敗は Q2 の (i)（不成立）にも当たる。
            Assert.That(MainOf(j, "LateKeep-1.a1").Rows, Is.EquivalentTo(new[] { "T1", "T4" }));
        }

        [Test]
        public void S31_TwoNewSceneCopies_Undecided()
        {
            var all = All();
            foreach (var r in Of(all, E.LateKeep)) FailAt(r, "op:load-scene:L3.SceneEdit@B", "", "multiple-new-copies");
            var j = Judge(all);
            AssertAnswer(j, V.Undecided, "");
            Assert.That(MainOf(j, "LateKeep-1.a1").Rows, Is.EqualTo(new[] { "U2" }));
        }

        // ───── 判定の表の残りの行と Q2 の分類 ─────

        [Test]
        public void T4_Q2NonviableWhenBReturnsANewV1()
        {
            var all = All();
            foreach (var r in Of(all, E.LateKeep)) Everywhere(r, "L3.EditedTex@B", s => { s["id"] = "tex:EditedTex:Z"; s["pixels"] = E.TextureSha(E.EditedTex, E.V1); });
            var j = Judge(all);
            AssertAnswer(j, V.Go, "3");
            Assert.That(MainOf(j, "LateKeep-1.a1").Answers.Str("Q2.EditedTex"), Is.EqualTo(V.Nonviable));
            Assert.That(MainOf(j, "LateKeep-1.a1").Rows, Does.Contain("T4"));
        }

        [Test]
        public void Q2NonviableWhenBIsV2AndAHasNoVersion()
        {
            var all = All();
            foreach (var r in Of(all, E.LateKeep)) Everywhere(r, "L3.EditedTex@A", s => s["pixels"] = "0000");
            Assert.That(MainOf(Judge(all), "LateKeep-1.a1").Answers.Str("Q2.EditedTex"), Is.EqualTo(V.Nonviable));
        }

        [Test]
        public void T6_UnmappedEntityExceeds()
        {
            var all = All();
            foreach (var r in Of(all, E.LateKeep)) L(r, "counts:C2").Objs("items").First(x => x.Str("item") == E.SharedMat).List("enumerated").Add("mat:unmapped");
            var j = Judge(all);
            AssertAnswer(j, V.Go, "3");
            Assert.That(MainOf(j, "LateKeep-1.a1").Rows, Is.EqualTo(new[] { "T6" }));
        }

        [Test]
        public void T7_AnErrorInTheCountedSegment()
        {
            var all = All();
            foreach (var r in Of(all, E.LateKeep)) InsertLog(r, I(r, "cp:C1"), "Exception");
            var j = Judge(all);
            AssertAnswer(j, V.Go, "3");
            Assert.That(MainOf(j, "LateKeep-1.a1").Rows, Is.EqualTo(new[] { "T7" }));
        }

        [Test]
        public void ErrorsBeforeTheFirstRegistrationAreNotCounted()
        {
            var all = All();
            foreach (var r in Of(all, E.LateKeep)) InsertLog(r, r.Lines.FindIndex(x => x.Str("type") == "round-start"));
            AssertAnswer(Judge(all), V.Go, "1");
        }

        // ───── 欠けた値を肯定に読まない（問ごと） ─────

        [Test]
        public void MissingNullFlagIsNotIntact()
        {
            var all = All();
            foreach (var r in Of(all, E.LateKeep)) { var s = CpSnapshot(r, "C1", "L0.SharedPrefab@A"); s["null"] = null; }
            Assert.That(MainOf(Judge(all), "LateKeep-1.a1").Answers.Str("Q1"), Does.StartWith(V.Broken));
        }

        [Test]
        public void MissingSucceededIsNotAVersion()
        {
            var all = All();
            foreach (var r in Of(all, E.LateKeep)) L(r, "loaded:L3.EditedTex@B")["succeeded"] = null;
            Assert.That(MainOf(Judge(all), "LateKeep-1.a1").Answers.Str("Q2.EditedTex"), Is.EqualTo(V.Nonviable));
        }

        [Test]
        public void MissingComponentsAreNotCorrect()
        {
            var all = All();
            foreach (var r in Of(all, E.LateKeep)) Everywhere(r, "L3.SceneLate@B", s => s["components"] = null);
            Assert.That(MainOf(Judge(all), "LateKeep-1.a1").Answers.Str("Q3"), Does.StartWith(V.Wrong));
        }

        [Test]
        public void MissingCountItemsAreUndecided()
        {
            var all = All();
            foreach (var r in Of(all, E.LateKeep)) L(r, "counts:C2")["items"] = new List<object?>();
            var j = Judge(all);
            AssertAnswer(j, V.Undecided, "");
            Assert.That(MainOf(j, "LateKeep-1.a1").Answers.Has("Q4"), Is.False);
        }

        [Test]
        public void MissingListingIsNotBackToA()
        {
            var all = All();
            foreach (var r in Of(all, E.LateDrop)) L(r, "op:unregister:B")["listing"] = null;
            AssertAnswer(Judge(all), V.Go, "2");
        }

        [Test]
        public void MissingCheckpointItemsAreUndecided()
        {
            var all = All();
            foreach (var r in Of(all, E.LateDrop)) L(r, "cp:C4")["items"] = null;
            AssertAnswer(Judge(all), V.Undecided, "");
        }

        [Test]
        public void ARecordWithoutAnEndLineIsNotAnswer1()
        {
            var all = All();
            foreach (var r in Of(all, E.LateKeep)) r.Lines.RemoveAll(x => x.Str("type") == "round-end");
            var j = Judge(all);
            AssertAnswer(j, V.Go, "3");
            Assert.That(MainOf(j, "LateKeep-1.a1").Rows, Is.EqualTo(new[] { "T2" }));
        }

        // T2 の止まった所（HANDOFF §2.5 の T2 の段落、発見 C の C-1）: B を登録した後の C1 の読みの中で止まった record。
        private static string StoppedAtC1(string cutAfterType, bool timeoutFinish)
        {
            var all = All();
            foreach (var r in Of(all, E.LateKeep))
            {
                var c1 = I(r, "cp:C1");
                var cut = r.Lines.FindLastIndex(c1, x => x.Str("type") == cutAfterType);
                CutAfter(r, cut);
                // round の test の Timeout で止まった時に Finish が足す行。
                if (timeoutFinish)
                {
                    InsertLog(r, r.Lines.Count - 1, "Log");
                    r.Lines.Add(new JsonObject { ["type"] = "log-capture", ["subscribed"] = false });
                    r.Lines.Add(new JsonObject { ["type"] = "process-aftercare" });
                    r.Lines.Add(new JsonObject { ["type"] = "process-end" });
                }
            }
            var j = Judge(all);
            AssertAnswer(j, V.Go, "3");
            var v = MainOf(j, "LateKeep-1.a1");
            Assert.That(v.Rows, Is.EqualTo(new[] { "T2" }));
            return v.Reasons.Single(x => x.StartsWith("T2", StringComparison.Ordinal));
        }

        [Test]
        public void StoppedInsideTheListingOfACheckpointIsInsideTheNativeCall()
        {
            Assert.That(StoppedAtC1("native-begin", false), Does.Contain("inside the native call listing (in cp:C1)"));
            Assert.That(StoppedAtC1("native-begin", true), Does.Contain("inside the native call listing (in cp:C1)"));
        }

        [Test]
        public void StoppedInACheckpointReadOutsideTheNativeCallIsAHarnessRead()
        {
            Assert.That(StoppedAtC1("read-begin", false), Does.Contain("in a harness wait or a checkpoint read (read checkpoint:C1)"));
            Assert.That(StoppedAtC1("native-end", false), Does.Contain("in a harness wait or a checkpoint read (native-end)"));
            Assert.That(StoppedAtC1("op-end", true), Does.Contain("in a harness wait or a checkpoint read (op-end)"));
        }
    }

    /// <summary>
    /// 合成の record（Unity を使わない）。round の操作の列のとおりに、全て期待どおりの観測の行を作る。どの directory の file が載るかの
    /// 模型は「SceneEdit と EditedTex は B の登録中なら B、SceneLate は B、他は A」（対照の順の実測の事実と、後勝ちの答えの形）。
    /// EntityId は「物と directory」で決め、Scene の root の GameObject は copy ごとに別にする。
    /// </summary>
    internal static class Synth
    {
        public static JsonObject Facts()
        {
            JsonObject File(string item, bool a, bool b, string shaA, string shaB) => new JsonObject
            {
                ["item"] = item, ["foundA"] = a, ["foundB"] = b, ["idA"] = a ? "id-" + item : null, ["idB"] = b ? "id-" + item : null,
                ["nameA"] = a ? item + ".file" : null, ["nameB"] = b ? item + ".file" : null, ["shaA"] = shaA, ["shaB"] = shaB,
            };
            return new JsonObject
            {
                ["runId"] = "run", ["head"] = new string('a', 40), ["buildsSucceeded"] = true, ["problems"] = new List<object?>(),
                ["digests"] = new List<object?> { "A=1", "B=2" },
                ["scriptFile"] = new JsonObject { ["foundA"] = true, ["foundB"] = true, ["idA"] = "scripts", ["idB"] = "scripts", ["shaA"] = "s1", ["shaB"] = "s2" },
                ["scriptSourcesA"] = new List<object?> { E.BaseOnly, E.Both }, ["scriptSourcesB"] = new List<object?> { E.OverlayOnly, E.Both },
                ["files"] = new List<object?>
                {
                    File(E.SceneEdit, true, true, "e1", "e2"), File(E.EditedTex, true, true, "t1", "t2"),
                    File(E.SharedTex, true, true, "x", "x"), File(E.SharedMat, true, true, "y", "y"), File(E.SharedShader, true, true, "z", "z"), File(E.EditedMat, true, true, "w", "w"),
                    File(E.SceneLate, false, true, "", "l2"),
                },
                ["sceneLateInLayoutA"] = false,
            };
        }

        public static JsonObject Clone(JsonObject o) => (JsonObject)LateJson.Parse(LateJson.Write(o))!;

        private static string Served(RoundStep step, ICollection<string> registered) => step.Item switch
        {
            E.SceneLate => E.B,
            E.SceneEdit or E.EditedTex => registered.Contains(E.B) ? E.B : E.A,
            _ => E.A,
        };

        /// <summary>label の物を directory served の file から載せた時の snapshot。</summary>
        public static JsonObject Snapshot(string item, string label, string served)
        {
            if (item == E.EditedTex)
                return new JsonObject { ["kind"] = "texture", ["null"] = false, ["id"] = "tex:EditedTex:" + served, ["name"] = E.EditedTex,
                    ["pixels"] = E.TextureSha(E.EditedTex, served == E.A ? E.V1 : E.V2) };
            var version = item == E.SceneEdit ? (served == E.A ? E.V1 : E.V2) : item == E.SceneLate ? E.V2 : E.Single;
            var components = E.FixedComponents.Select(t => (object?)new JsonObject { ["missing"] = false, ["type"] = t, ["json"] = "" })
                .Concat(E.Probes(item, version).Select(p => (object?)new JsonObject { ["missing"] = false, ["type"] = p.FullName,
                    ["json"] = "{\"_tag\":\"" + p.Tag + "\",\"_value\":" + p.Value + "}" })).ToList();
            var materials = E.Materials(item, version).Select(m =>
            {
                var texDir = m.Texture == E.EditedTex ? (m.Version == E.V1 ? E.A : E.B) : served;
                return (object?)new JsonObject
                {
                    ["null"] = false, ["id"] = "mat:" + m.Material + ":" + served, ["name"] = m.Material,
                    ["shaderNull"] = false, ["shaderId"] = "shader:" + served, ["shader"] = E.ShaderObjectName,
                    ["texNull"] = false, ["texId"] = "tex:" + m.Texture + ":" + texDir, ["tex"] = m.Texture, ["texPixels"] = E.TextureSha(m.Texture, m.Version),
                };
            }).ToList();
            return new JsonObject
            {
                ["kind"] = "object", ["null"] = false, ["id"] = item == E.SharedPrefab ? "prefab:" + served : "go:" + label, ["name"] = E.RootName(item, version),
                ["rendererNull"] = false, ["components"] = components, ["materials"] = materials,
            };
        }

        private static List<object?> Listing(IEnumerable<string> registered) =>
            registered.Select(d => (object?)new JsonObject { ["buildName"] = E.BuildName(d), ["valid"] = true, ["roots"] = new List<object?> { E.BuildName(d) } }).ToList();

        private static List<object?> CountItems(IEnumerable<(RoundStep step, JsonObject snapshot)> held)
        {
            var reached = E.Counted.ToDictionary(x => x, _ => new List<(string id, string route)>());
            void Add(string item, string id, string route) { if (reached.ContainsKey(item)) reached[item].Add((id, route)); }
            foreach (var (step, s) in held)
            {
                if (s.Str("kind") == "texture") { Add(s.Str("name"), s.Str("id"), step.Label); continue; }
                if (step.Item == E.SharedPrefab) Add(E.SharedPrefab, s.Str("id"), step.Label);
                foreach (var m in s.Objs("materials"))
                {
                    Add(m.Str("name"), m.Str("id"), step.Label);
                    Add(E.SharedShader, m.Str("shaderId"), step.Label);
                    Add(m.Str("tex"), m.Str("texId"), step.Label);
                }
            }
            return E.Counted.Select(item => (object?)new JsonObject
            {
                ["item"] = item,
                ["reached"] = reached[item].Select(x => (object?)new JsonObject { ["id"] = x.id, ["route"] = x.route }).ToList(),
                ["enumerated"] = reached[item].Select(x => x.id).Distinct().Select(x => (object?)x).ToList(),
            }).ToList();
        }

        public static RoundRecord Record(string round, string process)
        {
            var r = new RoundRecord { Round = round, Process = process };
            var seq = 0L;
            void Add(string type, params (string key, object? value)[] fields)
            {
                var line = new JsonObject { ["process"] = process, ["round"] = round, ["seq"] = ++seq, ["type"] = type };
                foreach (var (k, v) in fields) line[k] = v;
                r.Lines.Add(line);
            }
            Add("scope");
            Add("round-header", ("domainReloadDisabled", true), ("targetOk", true), ("runMatched", true), ("headMatched", true), ("digestsMatched", true));
            Add("round-start", ("playCount", 1L), ("p0", true), ("directoryCount", 0L));
            var registered = new List<string>();
            var held = new List<(RoundStep step, JsonObject snapshot)>();
            var order = 0L;
            foreach (var step in E.Script(round))
            {
                if (step.IsOperation) Add("op-begin", ("op", step.Kind), ("label", step.Label));
                var common = new (string, object?)[] { ("key", step.OpKey), ("op", step.Kind), ("label", step.Label), ("observed", true), ("succeeded", true), ("error", "") };
                switch (step.Kind)
                {
                    case RoundStep.Register:
                        registered.Add(step.Directory);
                        Add("op-end", common.Concat(new (string, object?)[] { ("handleValid", true), ("listing", Listing(registered)), ("listingCount", (long)registered.Count),
                            ("rootsOfHandle", new List<object?> { E.BuildName(step.Directory) }), ("identityMatched", true) }).ToArray());
                        break;
                    case RoundStep.Unregister:
                        registered.Remove(step.Directory);
                        Add("op-end", common.Concat(new (string, object?)[] { ("listing", Listing(registered)), ("listingCount", (long)registered.Count) }).ToArray());
                        break;
                    case RoundStep.LoadScene:
                    case RoundStep.LoadObject:
                        var snapshot = Snapshot(step.Item, step.Label, Served(step, registered));
                        Add("op-end", common.Concat(step.Kind == RoundStep.LoadScene ? new (string, object?)[] { ("outcome", "new-copy") } : new (string, object?)[] { ("entityId", snapshot.Str("id")) }).ToArray());
                        Add("loaded", ("key", step.LoadedKey), ("label", step.Label), ("item", step.Item), ("dir", step.Directory), ("group", step.Group), ("order", ++order),
                            ("idValue", "id:" + step.Item), ("observed", true), ("succeeded", true), ("entityId", snapshot.Str("id")),
                            ("version", V.VersionOf(step.Item, snapshot)), ("snapshot", snapshot));
                        held.Add((step, snapshot));
                        break;
                    case RoundStep.UnloadScene:
                    case RoundStep.Release:
                        held.RemoveAll(x => x.step.Label == step.Label);
                        Add("op-end", common);
                        break;
                    case RoundStep.DropAll:
                        var items = Enumerable.Reverse(held).Select(x => (object?)new JsonObject { ["label"] = x.step.Label, ["succeeded"] = true, ["error"] = "" }).ToList();
                        held.Clear();
                        Add("op-end", common.Concat(new (string, object?)[] { ("items", items) }).ToArray());
                        break;
                    case RoundStep.UnloadUnused:
                        Add("op-end", common);
                        break;
                    case RoundStep.Checkpoint:
                        Add("read-begin", ("read", step.Kind), ("name", step.Label));
                        Add("native-begin", ("call", "listing"), ("in", step.ObservationKey));
                        Add("native-end", ("call", "listing"), ("in", step.ObservationKey));
                        Add("checkpoint",("key", step.ObservationKey), ("name", step.Label), ("observed", true),
                            ("items", held.Select(x => (object?)new JsonObject { ["label"] = x.step.Label, ["item"] = x.step.Item, ["dir"] = x.step.Directory, ["group"] = x.step.Group,
                                ["snapshot"] = Clone(x.snapshot) }).ToList()));
                        break;
                    case RoundStep.Counts:
                        Add("read-begin", ("read", step.Kind), ("name", step.Label));
                        Add("counts",("key", step.ObservationKey), ("name", step.Label), ("observed", true), ("items", CountItems(held)));
                        break;
                    case RoundStep.Ids:
                        Add("read-begin", ("read", step.Kind), ("name", step.Label));
                        foreach (var d in new[] { E.A, E.B, E.A, E.B })
                        {
                            Add("native-begin", ("call", "get-roots:" + d), ("in", step.ObservationKey));
                            Add("native-end", ("call", "get-roots:" + d), ("in", step.ObservationKey));
                        }
                        Add("ids",("key", step.ObservationKey), ("name", step.Label), ("observed", true), ("sceneIdsEqual", true), ("loadableIdsEqual", true));
                        break;
                }
            }
            Add("round-end");
            Add("round-cleanup", ("cleanedUp", true));
            Add("process-end");
            return r;
        }
    }

    /// <summary>
    /// 補助の判定の行（HANDOFF §5 の driver の Verdict の case）。driver が渡す外部 root の first-facts.json と records/ の全ての round の record を読み、
    /// LateVerdict.Judge の結果を verdict.json に書く。判定 C は record の観測の行から自分で読み、この出力は参考にする。
    /// test が失敗するのは record を読めない時だけで、答えの向きは assert しない。
    /// </summary>
    public sealed class LateVerdictReport
    {
        [Test, Explicit]
        public void Judge()
        {
            var root = Environment.GetEnvironmentVariable(LateRun.RootVariable) is { Length: > 0 } v ? Path.GetFullPath(v) : throw new InvalidOperationException(LateRun.RootVariable + " is not set.");
            var factsPath = Path.Combine(root, "first-facts.json");
            var facts = File.Exists(factsPath) ? LateJson.Parse(File.ReadAllText(factsPath)) as JsonObject : null;
            var records = new List<RoundRecord>();
            foreach (var file in Directory.GetFiles(Path.Combine(root, "records"), "*.jsonl").OrderBy(x => x, StringComparer.Ordinal))
            {
                var lines = LateJson.ParseLines(File.ReadAllLines(file));
                var round = lines.Select(x => x.Str("round")).FirstOrDefault(x => x.Length != 0) ?? "";
                if (!E.Rounds.Contains(round)) continue;
                records.Add(new RoundRecord { Process = Path.GetFileNameWithoutExtension(file), Round = round, Lines = lines });
            }
            var j = LateVerdict.Judge(facts, records);
            var output = new JsonObject
            {
                ["outcome"] = j.Outcome, ["spike"] = j.Spike, ["reasons"] = j.Reasons, ["marks"] = j.Marks,
                ["records"] = j.Records.Select(x => (object?)new JsonObject
                {
                    ["process"] = x.Process, ["round"] = x.Round, ["answer"] = x.Answer, ["rows"] = x.Rows, ["reasons"] = x.Reasons, ["answers"] = x.Answers,
                }).ToList(),
                ["processes"] = records.Select(x => x.Process).ToList(),
                ["note"] = "auxiliary; the judgement reads the observation lines of the records (HANDOFF §5)",
            };
            File.WriteAllText(Path.Combine(root, "verdict.json"), LateJson.Write(output));
            Assert.That(records, Is.Not.Empty, "no round records under " + root);
        }
    }
}
