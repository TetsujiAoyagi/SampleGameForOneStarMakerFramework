#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using E = OneStarMaker.Tests.Editor.Spikes.UnitAppend.UnitExpected;
using V = OneStarMaker.Tests.Editor.Spikes.UnitAppend.UnitVerdict;

namespace OneStarMaker.Tests.Editor.Spikes.UnitAppend
{
    /// <summary>
    /// 補助の判定（UnitVerdict）の写像を、Unity を使わない合成の record で固定する（HANDOFF AC8）。record は <see cref="Synth"/> が round の
    /// 操作の列から作る「全て期待どおり」の形（B が自分で決めた世界。U1・U2 の root の後の要求は既載に寄り、`_runtime` は全ての経路で 41、
    /// 上書きの round は L1 の U1・U2 の root と `SceneU1` の 2 つ目の copy が S）を基にし、場合ごとに書き換える。判定の表の全ての行と
    /// (r1)〜(r17)、問ごとの欠けた値を持つ。この fixture は判定 C の合成 fixture と共有しない。test は写像を守るだけで、判定 C の読みの代わりではない。
    /// </summary>
    public sealed class UnitVerdictTests
    {
        // ───── 組み立て ─────

        private static List<RoundRecord> All(Synth.World? world = null)
        {
            var list = new List<RoundRecord>();
            foreach (var round in E.Rounds)
                for (var n = 1; n <= E.ProcessesPerRound; n++)
                    list.Add(Synth.Record(round, P(round, n), world));
            return list;
        }

        private static string P(string round, int n, int attempt = 1) => round + "-" + n + ".a" + attempt;
        private static RoundRecord Get(List<RoundRecord> all, string round, int n, int attempt = 1) => all.First(x => x.Process == P(round, n, attempt));
        private static IEnumerable<RoundRecord> Of(List<RoundRecord> all, string round) => all.Where(x => x.Round == round);

        // 同じ round の case の取り直し（同じ世界の新しい record）を足す。
        private static RoundRecord Retake(List<RoundRecord> all, string round, int n, int attempt, Synth.World? world = null)
        {
            var r = Synth.Record(round, P(round, n, attempt), world);
            all.Add(r);
            return r;
        }

        // 上書きの round の record を、別の世界で作り直す。
        private static void Rebuild(List<RoundRecord> all, string round, int n, Synth.World world)
        {
            var i = all.FindIndex(x => x.Process == P(round, n));
            all[i] = Synth.Record(round, P(round, n), world);
        }

        private static UnitJudgement Judge(List<RoundRecord> all, JsonObject? facts = null) => V.Judge(facts ?? Synth.Facts(), all);

        private static JsonObject Answer(UnitJudgement j, string answer) => (JsonObject)j.Answers[answer]!;

        private static string Dump(UnitJudgement j) =>
            string.Join("\n", j.Reasons.Concat(j.Marks).Concat(j.Records.SelectMany(x =>
                new[] { x.Process + " exclusion=" + x.Exclusion + " " + string.Join("; ", x.ExclusionReasons) + " header=" + string.Join("; ", x.HeaderReasons) }
                    .Concat(x.Answers.Values.Select(a => "  " + a.Answer + " " + a.Value + " " + a.Kind + " " + string.Join("; ", a.Reasons))))));

        private static void Expect(UnitJudgement j, string answer, string value, string? count = null)
        {
            var a = Answer(j, answer);
            Assert.That(a.Str("value"), Is.EqualTo(value), answer + " " + UnitJson.Write(a) + "\n" + Dump(j));
            if (count != null) Assert.That(a.Str("count"), Is.EqualTo(count), answer + " " + UnitJson.Write(a));
        }

        private static JsonObject L(RoundRecord r, string key) => r.Lines.First(x => x.Str("key") == key);
        private static int I(RoundRecord r, string key) => r.Lines.FindIndex(x => x.Str("key") == key);
        private static int OpBegin(RoundRecord r, string op, string label) => r.Lines.FindIndex(x => x.Str("type") == "op-begin" && x.Str("op") == op && x.Str("label") == label);

        // 操作の失敗を round の code と同じ形で書く: 失敗した行、load なら結果の行を失敗にし、以後の観測の行を「観測できなかった」にする。
        private static void FailAt(RoundRecord r, string key, string error = "System.InvalidOperationException: boom")
        {
            var i = I(r, key);
            r.Lines[i]["succeeded"] = false;
            r.Lines[i]["error"] = error;
            var next = i + 1;
            if (next < r.Lines.Count && r.Lines[next].Str("type") == "loaded")
            {
                r.Lines[next]["succeeded"] = false;
                r.Lines[next]["snapshot"] = null;
                r.Lines[next]["entityId"] = "";
                next++;
            }
            for (var j = next; j < r.Lines.Count; j++)
            {
                var line = r.Lines[j];
                if (line.Str("type") is "op-begin" or "read-begin") { r.Lines.RemoveAt(j--); continue; }
                if (line.Str("key").Length == 0) continue;
                r.Lines[j] = new JsonObject
                {
                    ["type"] = line.Str("type"), ["key"] = line.Str("key"), ["op"] = line["op"], ["label"] = line["label"], ["name"] = line["name"],
                    ["item"] = line["item"], ["group"] = line["group"], ["observed"] = false, ["unobservedAfter"] = key,
                };
            }
        }

        private static void CutAfter(RoundRecord r, int index) => r.Lines.RemoveRange(index + 1, r.Lines.Count - index - 1);

        private static void InsertLog(RoundRecord r, int afterIndex, string logType = "Error") =>
            r.Lines.Insert(afterIndex + 1, new JsonObject { ["type"] = "unity-log", ["logType"] = logType, ["message"] = "synthetic" });

        private static void RemoveStep(RoundRecord r, string op, string label)
        {
            r.Lines.RemoveAll(x => x.Str("key") == "op:" + op + ":" + label || x.Str("key") == "loaded:" + label);
            r.Lines.RemoveAt(OpBegin(r, op, label));
        }

        private static JsonObject At(RoundRecord r, string cp, string label) => L(r, "cp:" + cp).Objs("items").First(x => x.Str("label") == label).Obj("snapshot")!;

        // label の物の snapshot を、loaded の行と全ての確認点で同じように変える。
        private static void Everywhere(RoundRecord r, string label, Action<JsonObject> change)
        {
            change(L(r, "loaded:" + label).Obj("snapshot")!);
            foreach (var cp in r.Lines.Where(x => x.Str("type") == "checkpoint" && x.Bool("observed") == true))
                foreach (var item in cp.Objs("items").Where(x => x.Str("label") == label)) change(item.Obj("snapshot")!);
        }

        private static void SetEntity(RoundRecord r, string label, string id)
        {
            L(r, "loaded:" + label)["entityId"] = id;
            Everywhere(r, label, s => s["id"] = id);
        }

        private static void SetPixels(RoundRecord r, string label, string pixels) => Everywhere(r, label, s => s["pixels"] = pixels);

        private static void SetVersion(RoundRecord r, string label, string version)
        {
            SetEntity(r, label, "tex:EditTex:" + version);
            SetPixels(r, label, E.TextureSha(E.EditTex, version));
        }

        private static void SetSceneEdit(RoundRecord r, string label, string version) =>
            Everywhere(r, label, s => s.Objs("materials").First(m => m.Str("name") == E.EditMat)["texPixels"] = E.TextureSha(E.EditTex, version));

        private static void SetRuntime(JsonObject snapshot, long? value)
        {
            var holder = snapshot.Str("kind") == "state" ? snapshot : snapshot.Obj("stateRef")!;
            holder["runtime"] = value == null ? new JsonObject { ["ok"] = false, ["reason"] = "reflection failed" } : new JsonObject { ["ok"] = true, ["value"] = value.Value };
        }

        private static void MissingAt(JsonObject snapshot, int position) =>
            snapshot.List("components")[position] = new JsonObject { ["missing"] = true, ["type"] = "", ["json"] = "" };

        private static string Rows(UnitJudgement j, string process, string answer) =>
            string.Join(",", j.Records.First(x => x.Process == process).Answers[answer].Rows);

        // ───── 全て期待どおり ─────

        [Test]
        public void AllExpected_IsGoWithA1D1OBAndReturns()
        {
            var j = Judge(All());
            Assert.That(j.Outcome, Is.EqualTo(V.Go), Dump(j));
            Expect(j, V.A, "A1", "3 of 3");
            Expect(j, V.D, "D1", "3 of 3");
            Expect(j, V.O, "O-B", "6 of 6");
            Expect(j, V.R, "returns", "3 of 3");
            Assert.That(j.Marks, Is.Empty);
            Assert.That(UnitJson.Write(j.Answers["preconditions"]), Does.Contain("P6"));
        }

        [Test]
        public void Q2NewOne_IsStillA1()
        {
            var all = All();
            foreach (var r in Of(all, E.LateU))
                foreach (var label in new[] { "L1.SharedMat@U1", "L1.SharedMat@U2" }) SetEntity(r, label, "mat:new");
            var j = Judge(all);
            Expect(j, V.A, "A1");
            Assert.That(UnitJson.Write(Answer(j, V.A)["notes"]), Does.Contain(V.NewOne));
        }

        // ───── U1（前提の表） ─────

        [Test]
        public void U1_AloneU2Missing_LeavesAORUndecidedAndDDecided()
        {
            var all = All();
            Everywhere(Get(all, E.AloneU2, 1), "S.SceneU2@U2", s => MissingAt(s, 3));
            var j = Judge(all);
            Expect(j, V.A, V.UndecidedValue);
            Expect(j, V.O, V.UndecidedValue);
            Expect(j, V.R, V.UndecidedValue);
            Expect(j, V.D, "D1");
            Assert.That(j.Outcome, Is.EqualTo(V.Undecided));
        }

        [Test]
        public void U1_AloneRuntimeNotReadAgain_LeavesAORUndecided()
        {
            var all = All();
            SetRuntime(At(Get(all, E.AloneU1, 2), "S1", "R.StateSo@U1"), 0);
            var j = Judge(all);
            Expect(j, V.A, V.UndecidedValue);
            Expect(j, V.D, "D1");
        }

        [Test]
        public void U1_P4Overlap_LeavesDUndecided()
        {
            var facts = Synth.Facts();
            facts.Obj("p4")!["overlaps"] = new List<object?> { "U3 and U1d share a fixture file" };
            var j = Judge(All(), facts);
            Expect(j, V.D, V.UndecidedValue);
            Expect(j, V.A, "A1");
        }

        [Test]
        public void U1_AloneU3Missing_LeavesDUndecided()
        {
            var all = All();
            Everywhere(Get(all, E.AloneU3, 3), "S.SceneU3@U3", s => MissingAt(s, 3));
            var j = Judge(all);
            Expect(j, V.D, V.UndecidedValue);
            Expect(j, V.O, "O-B");
        }

        [Test]
        public void U1_PlayCountTwo_LeavesEverythingUndecided()
        {
            var all = All();
            Get(all, E.LateDisjoint, 1).Lines.First(x => x.Str("type") == "round-start")["playCount"] = 2L;
            var j = Judge(all);
            foreach (var a in new[] { V.A, V.D, V.O, V.R }) Expect(j, a, V.UndecidedValue);
        }

        [Test]
        public void U1_ControlEntitiesDiffer_LeavesAUndecided()
        {
            var all = All();
            SetEntity(Get(all, E.PreU, 1), "L1.SharedMat@U2", "mat:other");
            var j = Judge(all);
            Expect(j, V.A, V.UndecidedValue);
            Expect(j, V.O, "O-B");
        }

        [Test]
        public void U1_ControlLinesOutOfOrder_LeavesAUndecided()
        {
            var all = All();
            var r = Get(all, E.PreU, 2);
            var i = I(r, "op:unload-unused:L2");
            var line = r.Lines[i];
            r.Lines.RemoveAt(i);
            r.Lines.Insert(I(r, "op:release:L1.StateSo@U2"), line);
            Expect(Judge(all), V.A, V.UndecidedValue);
        }

        [Test]
        public void U1_RecordPremiseTwice_LeavesAUndecided()
        {
            var all = All();
            InsertLog(Get(all, E.LateU, 1), I(Get(all, E.LateU, 1), "cp:C0"));
            InsertLog(Retake(all, E.LateU, 1, 2), I(Get(all, E.LateU, 1, 2), "cp:C0"));
            var j = Judge(all);
            Expect(j, V.A, V.UndecidedValue);
            Assert.That(Answer(j, V.A).Long("excludedRecords"), Is.EqualTo(1));
        }

        [Test]
        public void U1_RecordPremiseOnceThenRetakeHolds_IsA1()
        {
            var all = All();
            InsertLog(Get(all, E.LateU, 1), I(Get(all, E.LateU, 1), "cp:C0"));
            Retake(all, E.LateU, 1, 2);
            Expect(Judge(all), V.A, "A1", "3 of 3");
        }

        [Test]
        public void U1_RecordPremiseTwiceWithTElsewhere_TakesTheT()
        {
            var all = All();
            InsertLog(Get(all, E.LateU, 1), I(Get(all, E.LateU, 1), "cp:C0"));
            InsertLog(Retake(all, E.LateU, 1, 2), I(Get(all, E.LateU, 1, 2), "cp:C0"));
            InsertLog(Get(all, E.LateU, 2), I(Get(all, E.LateU, 2), "cp:C1"));
            var j = Judge(all);
            Expect(j, V.A, "A3", "1 of 2");
            Assert.That(Answer(j, V.A).Long("excludedRecords"), Is.EqualTo(1));
        }

        [Test]
        public void U1_OverlayC0NotO_ExcludesTheRecordsAndTakesTheRestackT()
        {
            var all = All();
            for (var n = 1; n <= 3; n++)
            {
                SetVersion(Get(all, E.LateOverlay, n), "L0.EditTex@O", E.VS);
                SetVersion(Retake(all, E.LateOverlay, n, 2), "L0.EditTex@O", E.VS);
            }
            var j = Judge(all);
            Expect(j, V.O, "O-B", "3 of 3");
            Assert.That(Answer(j, V.O).Long("excludedRecords"), Is.EqualTo(3));
            Expect(j, V.R, "returns");
        }

        // ───── T1〜T6 ─────

        [Test]
        public void T1_AddRegistrationFails_IsA3()
        {
            var all = All();
            foreach (var r in Of(all, E.LateU)) FailAt(r, "op:register:U2");
            var j = Judge(all);
            Expect(j, V.A, "A3", "3 of 3");
            Assert.That(Rows(j, P(E.LateU, 1), V.A), Does.Contain("T1"));
        }

        [Test]
        public void T2_CutAfterTheAddRegistrationStarted_IsA3OnceWithoutRetake()
        {
            var all = All();
            var r = Get(all, E.LateU, 1);
            CutAfter(r, OpBegin(r, "register", E.U2));
            var j = Judge(all);
            Expect(j, V.A, "A3", "1 of 3");
            Assert.That(Rows(j, P(E.LateU, 1), V.A), Is.EqualTo("T2"));
        }

        [Test]
        public void T3_PreloadedBrokenAtC1_IsA3()
        {
            var all = All();
            L(Get(all, E.LateU, 1), "cp:C1").Objs("items").First(x => x.Str("label") == "L0.SharedMat@U1")["snapshot"] = new JsonObject { ["kind"] = "material", ["null"] = true };
            var j = Judge(all);
            Expect(j, V.A, "A3", "1 of 3");
            Assert.That(Rows(j, P(E.LateU, 1), V.A), Is.EqualTo("T3"));
        }

        [Test]
        public void T4_AddedSceneProbeMissing_IsD3()
        {
            var all = All();
            foreach (var r in Of(all, E.LateDisjoint)) Everywhere(r, "L1.SceneU3@U3", s => MissingAt(s, 3));
            var j = Judge(all);
            Expect(j, V.D, "D3", "3 of 3");
            Assert.That(Rows(j, P(E.LateDisjoint, 1), V.D), Is.EqualTo("T4"));
        }

        [Test]
        public void R13_StateFromU2IsNotProbeState_IsA3ByT4NotMissing()
        {
            var all = All();
            Everywhere(Get(all, E.LateU, 1), "L1.StateSo@U2", s => { s["type"] = "UnityEngine.ScriptableObject"; s["runtime"] = new JsonObject { ["ok"] = false, ["reason"] = "no field" }; });
            var j = Judge(all);
            Expect(j, V.A, "A3", "1 of 3");
            Assert.That(Rows(j, P(E.LateU, 1), V.A), Does.Contain("T4"));
        }

        [Test]
        public void T5_EditTexFromU2Fails_IsA3()
        {
            var all = All();
            FailAt(Get(all, E.LateU, 1), "op:load-object:L1.EditTex@U2");
            var j = Judge(all);
            Expect(j, V.A, "A3", "1 of 3");
            Assert.That(Rows(j, P(E.LateU, 1), V.A), Does.Contain("T5").And.Contain("T1"));
        }

        [Test]
        public void T5_EditTexFromU2IsNotS_IsA3()
        {
            var all = All();
            SetVersion(Get(all, E.LateU, 2), "L1.EditTex@U2", E.VO);
            var j = Judge(all);
            Expect(j, V.A, "A3");
            Assert.That(Rows(j, P(E.LateU, 2), V.A), Does.Contain("T5"));
        }

        [Test]
        public void R12_ErrorAfterAddInOneProcess_IsA3OneOfThreeWithoutMark()
        {
            var all = All();
            InsertLog(Get(all, E.LateU, 1), I(Get(all, E.LateU, 1), "cp:C1"));
            var j = Judge(all);
            Expect(j, V.A, "A3", "1 of 3");
            Assert.That(j.Marks, Is.Empty);
        }

        [Test]
        public void R14_ExceptionInC2ReadAndC2LineMissing_IsA3ByT6BeforeU2()
        {
            var all = All();
            var r = Get(all, E.LateU, 1);
            InsertLog(r, I(r, "cp:C1"), "Exception");
            r.Lines.RemoveAt(I(r, "cp:C2"));
            var j = Judge(all);
            Expect(j, V.A, "A3", "1 of 3");
            Assert.That(Rows(j, P(E.LateU, 1), V.A), Is.EqualTo("T6"));
        }

        [Test]
        public void R15_AssertAfterAdd_IsA3()
        {
            var all = All();
            InsertLog(Get(all, E.LateU, 3), I(Get(all, E.LateU, 3), "cp:C2"), "Assert");
            Expect(Judge(all), V.A, "A3", "1 of 3");
        }

        [Test]
        public void WarningAfterAdd_IsOnlyNoted()
        {
            var all = All();
            InsertLog(Get(all, E.LateU, 3), I(Get(all, E.LateU, 3), "cp:C2"), "Warning");
            var j = Judge(all);
            Expect(j, V.A, "A1");
            Assert.That(UnitJson.Write(Answer(j, V.A)["notes"]), Does.Contain("\"X.warnings\":1"));
        }

        // ───── T7・T8（状態） ─────

        [Test]
        public void T7_SplitByAdding_IsA2EvenWithTheQ2Wobble()
        {
            var all = All();
            foreach (var r in Of(all, E.LateU))
            {
                SetEntity(r, "L1.StateSo@U2", "state:new");
                SetEntity(r, "L2.StateSo@U2", "state:new");
                SetRuntime(At(r, "C2", "L1.StateSo@U2"), 0);
                SetRuntime(At(r, "C3", "L2.StateSo@U2"), 0);
            }
            var j = Judge(all);
            Expect(j, V.A, "A2", "3 of 3");
            Assert.That(Rows(j, P(E.LateU, 1), V.A), Is.EqualTo("T7"));
        }

        [Test]
        public void Q3_SplitInTheControlToo_IsA1()
        {
            var all = All();
            foreach (var r in Of(all, E.LateU).Concat(Of(all, E.PreU))) SetRuntime(At(r, "C2", "L1.SceneU1@U1"), 0);
            var j = Judge(all);
            Expect(j, V.A, "A1");
            Assert.That(UnitJson.Write(Answer(j, V.A)["notes"]), Does.Contain("split in the control too"));
        }

        [Test]
        public void Q3_ControlHolds41AndLateU0_IsA2()
        {
            var all = All();
            foreach (var r in Of(all, E.LateU)) SetRuntime(At(r, "C2", "L1.SceneU1@U1"), 0);
            Expect(Judge(all), V.A, "A2");
        }

        [Test]
        public void Q3_ControlWobbles_IsNotBlamedOnAdding()
        {
            var all = All();
            SetRuntime(At(Get(all, E.PreU, 3), "C2", "L1.SceneU1@U1"), 0);
            foreach (var r in Of(all, E.LateU)) SetRuntime(At(r, "C2", "L1.SceneU1@U1"), 0);
            var j = Judge(all);
            Expect(j, V.A, "A1");
            Assert.That(UnitJson.Write(Answer(j, V.A)["notes"]), Does.Contain("control wobbles"));
        }

        [Test]
        public void Q3_JoinedByAdding_IsA1()
        {
            var all = All();
            foreach (var r in Of(all, E.PreU)) SetRuntime(At(r, "C2", "L1.SceneU2@U2"), 0);
            var j = Judge(all);
            Expect(j, V.A, "A1");
            Assert.That(UnitJson.Write(Answer(j, V.A)["notes"]), Does.Contain("joined by adding"));
        }

        [Test]
        public void T8_Q3dSplit_IsD2()
        {
            var all = All();
            foreach (var r in Of(all, E.LateDisjoint))
            {
                SetEntity(r, "L1.StateSo@K", "state:new");
                SetRuntime(At(r, "C2", "L1.StateSo@K"), 0);
            }
            var j = Judge(all);
            Expect(j, V.D, "D2", "3 of 3");
            Assert.That(Rows(j, P(E.LateDisjoint, 1), V.D), Is.EqualTo("T8"));
        }

        // ───── T9〜T12（上書きと積み直し） ─────

        [Test]
        public void R5_T10_OneRootIsOther_IsOC()
        {
            var all = All();
            foreach (var r in Of(all, E.LateOverlay)) SetPixels(r, "L1.EditTex@U2", "0000");
            var j = Judge(all);
            Expect(j, V.O, "O-C", "3 of 6");
            Expect(j, V.R, V.NotRead);
            Assert.That(Rows(j, P(E.LateOverlay, 1), V.O), Is.EqualTo("T10"));
            Assert.That(j.Outcome, Is.EqualTo(V.Go));
        }

        [Test]
        public void R1_T11_O2RegistrationThrows_IsOBAndCannotStack()
        {
            var all = All();
            foreach (var r in Of(all, E.LateOverlayRestack)) FailAt(r, "op:register:O2");
            var j = Judge(all);
            Expect(j, V.O, "O-B", "6 of 6");
            Expect(j, V.R, "cannot-stack", "3 of 3");
        }

        [Test]
        public void S46_O2RejectedAsTheSameIdentity_IsNoted()
        {
            var all = All();
            foreach (var r in Of(all, E.LateOverlayRestack)) FailAt(r, "op:register:O2", "System.InvalidOperationException: already registered");
            var j = Judge(all);
            Expect(j, V.R, "cannot-stack");
            Assert.That(UnitJson.Write(Answer(j, V.R)["notes"]), Does.Contain("\"sameIdentityRejected\":true"));
        }

        [Test]
        public void R2_ErrorAfterO2_IsOBAndCannotStack()
        {
            var all = All();
            foreach (var r in Of(all, E.LateOverlayRestack)) InsertLog(r, I(r, "cp:C4"));
            var j = Judge(all);
            Expect(j, V.O, "O-B", "6 of 6");
            Expect(j, V.R, "cannot-stack", "3 of 3");
        }

        [Test]
        public void R3_CutAfterO2_IsOBAndCannotStack()
        {
            var all = All();
            var r = Get(all, E.LateOverlayRestack, 1);
            CutAfter(r, I(r, "cp:C4"));
            var j = Judge(all);
            Expect(j, V.O, "O-B", "6 of 6");
            Expect(j, V.R, "cannot-stack", "1 of 3");
        }

        [Test]
        public void R7_Q6OneUnreadable_IsCannotStackNotReturns()
        {
            var all = All();
            SetPixels(Get(all, E.LateOverlayRestack, 2), "L3.EditTex@U1", "unreadable: not readable");
            Expect(Judge(all), V.R, "cannot-stack", "1 of 3");
        }

        [Test]
        public void T12_ThirdSceneCopyStaysS_IsNotReturned()
        {
            var all = All();
            foreach (var r in Of(all, E.LateOverlayRestack)) SetSceneEdit(r, "L3.SceneU1@U1", E.VS);
            var j = Judge(all);
            Expect(j, V.R, "not-returned", "3 of 3");
            Assert.That(Rows(j, P(E.LateOverlayRestack, 1), V.R), Is.EqualTo("T12"));
        }

        [Test]
        public void R4_AllOAndO2Throws_IsOAWithoutR()
        {
            var all = All(Synth.World.AllO());
            foreach (var r in Of(all, E.LateOverlayRestack)) FailAt(r, "op:register:O2");
            var j = Judge(all);
            Expect(j, V.O, "O-A", "6 of 6");
            Expect(j, V.R, V.NotRead);
            Assert.That(j.Outcome, Is.EqualTo(V.Go), Dump(j));
        }

        [Test]
        public void R6_OnlyLateOverlayIsOB_LeavesRUndecided()
        {
            var all = All();
            for (var n = 1; n <= 3; n++) Rebuild(all, E.LateOverlayRestack, n, Synth.World.AllO());
            var j = Judge(all);
            Expect(j, V.O, "O-B", "3 of 6");
            Expect(j, V.R, V.UndecidedValue);
            Assert.That(j.Outcome, Is.EqualTo(V.Undecided));
        }

        [Test]
        public void R8_OneFrontRecordIsOB_IsOBOneOfSixAndRFromThatRecord()
        {
            var all = All(Synth.World.AllO());
            Rebuild(all, E.LateOverlayRestack, 3, new Synth.World());
            var j = Judge(all);
            Expect(j, V.O, "O-B", "1 of 6");
            Expect(j, V.R, "returns", "1 of 1");
        }

        [Test]
        public void R9_ErrorAfterAddInOneFrontRecord_IsOC()
        {
            var all = All(Synth.World.AllO());
            var r = Get(all, E.LateOverlayRestack, 1);
            InsertLog(r, I(r, "cp:C1"));
            var j = Judge(all);
            Expect(j, V.O, "O-C", "1 of 6");
            Expect(j, V.R, V.NotRead);
        }

        [Test]
        public void R10_CutAfterTheU2RegistrationInOneFrontRecord_IsOC()
        {
            var all = All(Synth.World.AllO());
            var r = Get(all, E.LateOverlayRestack, 2);
            CutAfter(r, OpBegin(r, "register", E.U2));
            var j = Judge(all);
            Expect(j, V.O, "O-C", "1 of 6");
            Assert.That(Rows(j, P(E.LateOverlayRestack, 2), V.O), Is.EqualTo("T2"));
        }

        [Test]
        public void R11_PreloadedBrokenAtC1InOneFrontRecord_IsOC()
        {
            var all = All(Synth.World.AllO());
            L(Get(all, E.LateOverlayRestack, 1), "cp:C1").Objs("items").First(x => x.Str("label") == "L0.EditTex@U1")["snapshot"] = new JsonObject { ["kind"] = "texture", ["null"] = true };
            Expect(Judge(all), V.O, "O-C", "1 of 6");
        }

        [Test]
        public void SceneCopyWasSBeforeTheOverlay_IsExcludedFromQ5()
        {
            var world = new Synth.World { RootsAllO = true, C0SceneS = true, L1SceneU1 = E.VS };
            var j = Judge(All(world));
            Expect(j, V.O, "O-A", "6 of 6");
            Assert.That(UnitJson.Write(Answer(j, V.O)["notes"]), Does.Contain("excluded"));
        }

        // ───── T13（対照でも壊れる） ─────

        [Test]
        public void T13_ControlClassBrokenAndLateUPremiseTwice_IsA3ThreeOfThree()
        {
            var all = All();
            void Break(RoundRecord r) { foreach (var label in new[] { "L0.SceneU1@U1", "L1.SceneU1@U1" }) Everywhere(r, label, s => MissingAt(s, 3)); }
            foreach (var r in Of(all, E.PreU).ToList()) Break(r);
            for (var n = 1; n <= 3; n++) { Break(Get(all, E.LateU, n)); Break(Retake(all, E.LateU, n, 2)); }
            var j = Judge(all);
            Expect(j, V.A, "A3", "3 of 3");
            Assert.That(Answer(j, V.A).Long("excludedRecords"), Is.EqualTo(3));
            Assert.That(Rows(j, P(E.PreU, 1), V.A), Is.EqualTo("T13"));
        }

        // ───── U2（欠落） ─────

        [Test]
        public void U2_C2LineMissing_IsUndecided()
        {
            var all = All();
            var r = Get(all, E.LateU, 2);
            r.Lines.RemoveAt(I(r, "cp:C2"));
            Expect(Judge(all), V.A, V.UndecidedValue);
        }

        [Test]
        public void U2WithTElsewhere_TakesTheTAndCountsTheUndecided()
        {
            var all = All();
            var a = Get(all, E.LateU, 1);
            L(a, "cp:C2")["observed"] = false;
            L(a, "cp:C2")["unobservedAfter"] = "nothing";
            InsertLog(Get(all, E.LateU, 2), I(Get(all, E.LateU, 2), "cp:C1"));
            var j = Judge(all);
            Expect(j, V.A, "A3", "1 of 3");
            Assert.That(Answer(j, V.A).Long("undecidedRecords"), Is.EqualTo(1));
        }

        [Test]
        public void R16_BackO2LineMissing_LeavesRUndecidedAndOFromTheFront()
        {
            var all = All();
            foreach (var r in Of(all, E.LateOverlayRestack)) RemoveStep(r, "load-object", "L3.EditTex@O2");
            var j = Judge(all);
            Expect(j, V.O, "O-B", "6 of 6");
            Expect(j, V.R, V.UndecidedValue);
        }

        [Test]
        public void R17_FrontU1LineMissing_IsUndecidedForOAndNotReadForR()
        {
            var all = All();
            RemoveStep(Get(all, E.LateOverlayRestack, 1), "load-object", "L1.EditTex@U1");
            var j = Judge(all);
            Expect(j, V.O, "O-B", "5 of 6");
            Assert.That(Answer(j, V.O).Long("undecidedRecords"), Is.EqualTo(1));
            Expect(j, V.R, "returns", "2 of 2");
            Assert.That(j.Records.First(x => x.Process == P(E.LateOverlayRestack, 1)).Answers[V.R].Value, Is.EqualTo(V.NotRead));
        }

        // ───── 問ごとの欠けた値（既定値で埋めて肯定にしない） ─────

        [Test]
        public void MissingQ1_C1NotObservedWithoutFailure_IsUndecided()
        {
            var all = All();
            foreach (var r in Of(all, E.LateU)) { L(r, "cp:C1")["observed"] = false; L(r, "cp:C1")["unobservedAfter"] = "nothing"; }
            Expect(Judge(all), V.A, V.UndecidedValue);
        }

        [Test]
        public void MissingQ1_C1ItemsDifferFromTheHeldSet_IsUndecided()
        {
            var all = All();
            foreach (var r in Of(all, E.LateU)) L(r, "cp:C1").List("items").RemoveAt(0);
            Expect(Judge(all), V.A, V.UndecidedValue);
        }

        [Test]
        public void MissingQ2_NoEntityId_IsUndecided()
        {
            var all = All();
            foreach (var r in Of(all, E.LateU)) L(r, "loaded:L1.SharedMat@U2")["entityId"] = "";
            var j = Judge(all);
            Expect(j, V.A, V.UndecidedValue);
        }

        [Test]
        public void MissingQ3_RuntimeNotReadable_IsUndecidedNotA1OrA2()
        {
            var all = All();
            foreach (var r in Of(all, E.LateU)) SetRuntime(At(r, "C2", "L1.StateSo@U1"), null);
            Expect(Judge(all), V.A, V.UndecidedValue);
        }

        [Test]
        public void MissingQ3d_RuntimeNotReadable_IsUndecided()
        {
            var all = All();
            foreach (var r in Of(all, E.LateDisjoint)) SetRuntime(At(r, "C2", "L1.StateSo@K"), null);
            Expect(Judge(all), V.D, V.UndecidedValue);
        }

        [Test]
        public void MissingQ4_LoadedNotObservedWithoutFailure_IsUndecided()
        {
            var all = All();
            foreach (var r in Of(all, E.LateDisjoint)) L(r, "loaded:L1.SceneU3@U3")["observed"] = false;
            Expect(Judge(all), V.D, V.UndecidedValue);
        }

        [Test]
        public void MissingQ5_U2RootNotObserved_IsUndecided()
        {
            var all = All();
            foreach (var r in Of(all, E.LateOverlay).Concat(Of(all, E.LateOverlayRestack))) L(r, "loaded:L1.EditTex@U2")["observed"] = false;
            Expect(Judge(all), V.O, V.UndecidedValue);
        }

        // ───── U3（足す登録の前に切れた） ─────

        [Test]
        public void U3_CutBeforeTheAddTwice_IsUndecided()
        {
            var all = All();
            CutAfter(Get(all, E.LateU, 1), I(Get(all, E.LateU, 1), "cp:C0"));
            var retake = Retake(all, E.LateU, 1, 2);
            CutAfter(retake, I(retake, "cp:C0"));
            var j = Judge(all);
            Expect(j, V.A, V.UndecidedValue);
            Assert.That(j.Records.First(x => x.Process == P(E.LateU, 1)).Exclusion, Is.EqualTo("U3"));
        }

        [Test]
        public void U3_NotRetakenYet_IsUndecided()
        {
            var all = All();
            CutAfter(Get(all, E.LateU, 1), I(Get(all, E.LateU, 1), "cp:C0"));
            Expect(Judge(all), V.A, V.UndecidedValue);
        }

        [Test]
        public void U3_RetakeHolds_IsA1()
        {
            var all = All();
            CutAfter(Get(all, E.LateU, 1), I(Get(all, E.LateU, 1), "cp:C0"));
            Retake(all, E.LateU, 1, 2);
            Expect(Judge(all), V.A, "A1", "3 of 3");
        }

        [Test]
        public void U3_ControlCutTwice_LeavesAUndecided()
        {
            var all = All();
            CutAfter(Get(all, E.PreU, 1), I(Get(all, E.PreU, 1), "cp:C1"));
            var retake = Retake(all, E.PreU, 1, 2);
            CutAfter(retake, I(retake, "cp:C1"));
            Expect(Judge(all), V.A, V.UndecidedValue);
        }

        // ───── U4 と印 ─────

        [Test]
        public void U4_Q2Wobble_IsUndecided()
        {
            var all = All();
            SetEntity(Get(all, E.LateU, 1), "L1.SharedMat@U2", "mat:other");
            Expect(Judge(all), V.A, V.UndecidedValue);
        }

        private static List<RoundRecord> Marked()
        {
            var all = All();
            foreach (var label in new[] { "L1.SharedMat@U1", "L1.SharedMat@U2" }) SetEntity(Get(all, E.LateU, 3), label, "mat:new");
            return all;
        }

        [Test]
        public void Mark_RetakeAgrees_IsA1FromSixRecords()
        {
            var all = Marked();
            for (var n = 1; n <= 3; n++) Retake(all, E.LateU, n, 2);
            var j = Judge(all);
            Expect(j, V.A, "A1", "6 of 6");
            Assert.That(j.Marks, Has.Some.Contains("read from the retake"));
        }

        [Test]
        public void Mark_RetakeMarkedAgain_IsUndecided()
        {
            var all = Marked();
            for (var n = 1; n <= 3; n++)
            {
                var r = Retake(all, E.LateU, n, 2);
                if (n == 1) foreach (var label in new[] { "L1.SharedMat@U1", "L1.SharedMat@U2" }) SetEntity(r, label, "mat:new");
            }
            var j = Judge(all);
            Expect(j, V.A, V.UndecidedValue);
            Assert.That(j.Marks, Has.Some.Contains("remains"));
        }

        [Test]
        public void Mark_NotRetakenYet_IsUndecided()
        {
            Expect(Judge(Marked()), V.A, V.UndecidedValue);
        }

        [Test]
        public void Mark_T2RecordIsNotCompared()
        {
            var all = All();
            var r = Get(all, E.LateU, 3);
            foreach (var label in new[] { "L1.SharedMat@U1", "L1.SharedMat@U2" }) SetEntity(r, label, "mat:new");
            CutAfter(r, I(r, "cp:C3"));
            var j = Judge(all);
            Assert.That(j.Marks, Is.Empty);
            Expect(j, V.A, "A3", "1 of 3");
        }

        /// <summary>
        /// 凍結の規則の字義（HANDOFF §2.5「取り直しにも印が付けば、答え A は未判定のまま owner へ返す」）: T6 の record があっても、
        /// 印が取り直しの後も残れば答え A は未判定。否定の観測を消さない規則（T1〜T13）と緊張するので、§6 に所見として書き C と owner へ渡す。
        /// </summary>
        [Test]
        public void Mark_PersistingWithT6_IsUndecidedByTheFrozenRule()
        {
            var all = Marked();
            InsertLog(Get(all, E.LateU, 1), I(Get(all, E.LateU, 1), "cp:C1"));
            for (var n = 1; n <= 3; n++)
            {
                var r = Retake(all, E.LateU, n, 2);
                if (n == 2) foreach (var label in new[] { "L1.SharedMat@U1", "L1.SharedMat@U2" }) SetEntity(r, label, "mat:new");
            }
            Expect(Judge(all), V.A, V.UndecidedValue);
        }

        // ───── record の切り方と読みの補助 ─────

        [Test]
        public void StoppedInsideTheNativeCall_IsNamed()
        {
            var all = All();
            var r = Get(all, E.LateU, 1);
            CutAfter(r, OpBegin(r, "load-scene", "L1.SceneU2@U2"));
            var j = Judge(all);
            Assert.That(string.Join("; ", j.Records.First(x => x.Process == P(E.LateU, 1)).Answers[V.A].Reasons), Does.Contain("inside the native call load-scene"));
        }

        [Test]
        public void CaseAndAttempt_AreParsed()
        {
            Assert.That(V.CaseOf("LateU-2.a3"), Is.EqualTo("LateU-2"));
            Assert.That(V.AttemptOf("LateU-2.a3"), Is.EqualTo(3));
        }

        [Test]
        public void MissingFacts_LeavesEverythingUndecided()
        {
            var j = V.Judge(null, All());
            foreach (var a in new[] { V.A, V.D, V.O }) Expect(j, a, V.UndecidedValue);
        }
    }

    /// <summary>
    /// 合成の record（B が決めた世界）。round の操作の列（<see cref="UnitExpected.Script"/>）を順に通し、round の code と同じ形の行を書く。
    /// 実体の id は物ごとに 1 つ（U1・U2 の root の後の要求は既載に寄る）、EditTex の版の違う物は別の id、`_runtime` は書いた後の全ての経路で 41。
    /// </summary>
    internal static class Synth
    {
        public sealed class World
        {
            // 上書きの round の L1 の U1・U2 の root からの EditTex を O にする（答え O-A の世界）。
            public bool RootsAllO;
            // 上書きの round の C0 の 1 つ目の copy の EditMat の版を S にする。
            public bool C0SceneS;
            // 上書きの round の SceneU1 の 2 つ目の copy の EditMat の版（null なら RootsAllO に従う）。
            public string? L1SceneU1;

            public static World AllO() => new World { RootsAllO = true };
        }

        public static JsonObject Facts()
        {
            JsonObject F(string id, string sha) => new JsonObject { ["found"] = true, ["id"] = id, ["sha"] = sha };
            var files = UnitPreconditions.P1Items.Select(item =>
            {
                var o = new JsonObject { ["item"] = item, [E.U1] = F("id:" + item, "sha:" + item), [E.U2] = F("id:" + item, "sha:" + item) };
                if (item == E.EditTex) o[E.O] = F("id:" + item, "sha:EditTex:O");
                return (object?)o;
            }).ToList();
            var scripts = new JsonObject();
            foreach (var d in new[] { E.U1, E.U1d, E.U2, E.U3, E.K })
                scripts[d] = new JsonObject { ["found"] = true, ["id"] = "scripts", ["sha"] = "scripts:" + d, ["probes"] = UnitPreconditions.ProbesOf(d).Select(x => (object?)x).ToList() };
            return new JsonObject
            {
                ["runId"] = "run", ["head"] = new string('a', 40), ["buildsSucceeded"] = true, ["problems"] = new List<object?>(),
                ["digests"] = E.Directories.Select(d => (object?)(d + "=digest")).ToList(),
                ["files"] = files, ["scriptFile"] = scripts, ["o2Matches"] = true,
                ["p4"] = new JsonObject { ["observed"] = true, ["overlaps"] = new List<object?>(), ["sameName"] = new List<object?>() },
                ["p6"] = new JsonObject { ["observed"] = true, ["collides"] = true, ["bytesDiffer"] = true },
            };
        }

        public static JsonObject Clone(JsonObject o) => (JsonObject)UnitJson.Parse(UnitJson.Write(o))!;

        private static bool Overlay(string round) => round == E.LateOverlay || round == E.LateOverlayRestack;

        private static string Prefix(string label) => label.Substring(0, label.IndexOf('.'));
        private static string DirOf(string label) => label.Substring(label.IndexOf('@') + 1);

        private static string EditVersion(string round, string label, World w)
        {
            if (!Overlay(round)) return E.VS;
            var prefix = Prefix(label);
            if (E.IsScene(label.Substring(label.IndexOf('.') + 1, label.IndexOf('@') - label.IndexOf('.') - 1)))
            {
                if (!label.Contains(".SceneU1@")) return E.VS;
                return prefix switch { "L0" => w.C0SceneS ? E.VS : E.VO, "L1" => w.L1SceneU1 ?? (w.RootsAllO ? E.VO : E.VS), _ => E.VO };
            }
            if (prefix == "L0" || prefix == "L3") return E.VO;
            return w.RootsAllO || DirOf(label) == E.O ? E.VO : E.VS;
        }

        private static JsonObject Runtime(bool written) => new JsonObject { ["ok"] = true, ["value"] = written ? (long)E.Written : 0L };

        private static JsonObject State(bool written) => new JsonObject
        {
            ["kind"] = "state", ["null"] = false, ["id"] = "state:StateSo", ["name"] = E.StateSo, ["type"] = E.State,
            ["json"] = "{\"_tag\":\"" + E.StateTag + "\",\"_value\":" + E.StateValue + "}", ["runtime"] = Runtime(written),
        };

        private static JsonObject Material(string name, string shader, string tex, string version)
        {
            var texId = tex == E.EditTex ? "tex:EditTex:" + version : "tex:" + tex;
            return new JsonObject
            {
                ["null"] = false, ["id"] = tex == E.EditTex ? "mat:EditMat:" + version : "mat:" + name, ["name"] = name,
                ["shaderNull"] = false, ["shaderId"] = "shader:" + shader, ["shader"] = shader,
                ["texNull"] = false, ["texId"] = texId, ["tex"] = tex, ["texPixels"] = tex == E.EditTex ? E.TextureSha(tex, version) : E.TextureSha(tex),
            };
        }

        public static JsonObject Snapshot(string round, RoundStep step, World w, bool written)
        {
            var item = step.Item;
            if (item == E.StateSo) return State(written);
            if (E.Textures.Contains(item))
            {
                var version = item == E.EditTex ? EditVersion(round, step.Label, w) : E.Single;
                return new JsonObject
                {
                    ["kind"] = "texture", ["null"] = false, ["id"] = item == E.EditTex ? "tex:EditTex:" + version : "tex:" + item, ["name"] = item,
                    ["pixels"] = item == E.EditTex ? E.TextureSha(item, version) : E.TextureSha(item),
                };
            }
            if (E.Materials.Contains(item))
            {
                var m = Material(item, E.SharedShaderName, E.TextureOfMaterial(item), E.VS);
                m["kind"] = "material";
                return m;
            }
            var scene = E.SceneOf(item);
            var edit = EditVersion(round, step.Label, w);
            var components = E.FixedComponents.Select(t => (object?)new JsonObject { ["missing"] = false, ["type"] = t, ["json"] = "" })
                .Concat(scene.Probes.Select(p =>
                {
                    var json = new JsonObject { ["_tag"] = p.Tag, ["_value"] = (long)p.Value };
                    if (p.FullName == E.Both)
                        json["_state"] = scene.HasState ? new JsonObject { ["null"] = false, ["name"] = E.StateSo, ["tag"] = E.StateTag } : new JsonObject { ["null"] = true };
                    return (object?)new JsonObject { ["missing"] = false, ["type"] = p.FullName, ["json"] = UnitJson.Write(json) };
                })).ToList();
            var materials = scene.Materials.Select(m => (object?)Material(m.Material, m.Shader, m.Texture, edit)).ToList();
            var stateRef = scene.HasState ? State(written) : new JsonObject { ["null"] = true };
            stateRef.Add("kindOfRef", "ProbeBoth._state");
            return new JsonObject
            {
                ["kind"] = "object", ["null"] = false, ["id"] = "go:" + step.Label, ["name"] = scene.RootName,
                ["components"] = components, ["materials"] = materials, ["stateRef"] = stateRef,
            };
        }

        private static void Patch(JsonObject s, bool written)
        {
            if (s.Str("kind") == "state") s["runtime"] = Runtime(written);
            else if (s.Obj("stateRef") is JsonObject r && r.Bool("null") == false) r["runtime"] = Runtime(written);
        }

        private static List<object?> CountItems(IEnumerable<(RoundStep step, JsonObject snapshot)> held)
        {
            var reached = E.Counted.ToDictionary(x => x, _ => new List<(string id, string route)>());
            void Add(string item, string id, string route) { if (reached.ContainsKey(item)) reached[item].Add((id, route)); }
            void Mat(JsonObject m, string route)
            {
                Add(m.Str("name"), m.Str("id"), route);
                Add(m.Str("shader") == E.U3ShaderName ? E.U3Shader : E.SharedShader, m.Str("shaderId"), route);
                Add(m.Str("tex"), m.Str("texId"), route);
            }
            foreach (var (step, s) in held)
            {
                switch (s.Str("kind"))
                {
                    case "texture": Add(s.Str("name"), s.Str("id"), step.Label); break;
                    case "state": Add(E.StateSo, s.Str("id"), step.Label); break;
                    case "material": Mat(s, step.Label); break;
                    default:
                        foreach (var m in s.Objs("materials")) Mat(m, step.Label);
                        if (s.Obj("stateRef") is JsonObject r && r.Bool("null") == false) Add(E.StateSo, r.Str("id"), step.Label + "._state");
                        break;
                }
            }
            return E.Counted.Select(item => (object?)new JsonObject
            {
                ["item"] = item,
                ["reached"] = reached[item].Select(x => (object?)new JsonObject { ["id"] = x.id, ["route"] = x.route }).ToList(),
                ["enumerated"] = reached[item].Select(x => x.id).Distinct().Select(x => (object?)x).ToList(),
            }).ToList();
        }

        public static RoundRecord Record(string round, string process, World? world = null)
        {
            var w = world ?? new World();
            var r = new RoundRecord { Round = round, Process = process };
            var seq = 0L;
            void Add(string type, params (string key, object? value)[] fields)
            {
                var line = new JsonObject { ["process"] = process, ["round"] = round, ["seq"] = ++seq, ["type"] = type };
                foreach (var (k, v) in fields) line[k] = v;
                r.Lines.Add(line);
            }
            Add("round-header", ("domainReloadDisabled", true), ("targetOk", true), ("runMatched", true), ("headMatched", true), ("digestsMatched", true));
            Add("round-start", ("playCount", 1L), ("p0", true), ("directoryCount", 0L));
            var registered = new List<string>();
            var held = new List<(RoundStep step, JsonObject snapshot)>();
            var written = false;
            foreach (var step in E.Script(round))
            {
                if (step.IsOperation) Add("op-begin", ("op", step.Kind), ("label", step.Label));
                var common = new (string, object?)[] { ("key", step.OpKey), ("op", step.Kind), ("label", step.Label), ("observed", true), ("succeeded", true), ("error", "") };
                switch (step.Kind)
                {
                    case RoundStep.Register:
                        registered.Add(step.Directory);
                        Add("op-end", common.Concat(new (string, object?)[] { ("listingCount", (long)registered.Count), ("rootIdentity", E.IdentityOf(step.Directory)), ("identityMatched", true) }).ToArray());
                        break;
                    case RoundStep.Unregister:
                        registered.Remove(step.Directory);
                        Add("op-end", common.Concat(new (string, object?)[] { ("listingCount", (long)registered.Count) }).ToArray());
                        break;
                    case RoundStep.LoadScene:
                    case RoundStep.LoadObject:
                        var snapshot = Snapshot(round, step, w, written);
                        Add("op-end", common.Concat(step.Kind == RoundStep.LoadScene ? new (string, object?)[] { ("outcome", "new-copy") } : new (string, object?)[] { ("entityId", snapshot.Str("id")) }).ToArray());
                        Add("loaded", ("key", step.LoadedKey), ("label", step.Label), ("item", step.Item), ("dir", step.Directory), ("group", step.Group),
                            ("observed", true), ("succeeded", true), ("entityId", snapshot.Str("id")), ("snapshot", snapshot));
                        held.Add((step, snapshot));
                        break;
                    case RoundStep.WriteRuntime:
                        written = true;
                        Add("op-end", common);
                        break;
                    case RoundStep.UnloadScene:
                    case RoundStep.Release:
                        held.RemoveAll(x => x.step.Label == step.Label);
                        Add("op-end", common);
                        break;
                    case RoundStep.DropAll:
                        held.Clear();
                        Add("op-end", common);
                        break;
                    case RoundStep.UnloadUnused:
                        Add("op-end", common);
                        break;
                    case RoundStep.Checkpoint:
                        Add("read-begin", ("read", step.Kind), ("name", step.Label));
                        Add("checkpoint", ("key", step.ObservationKey), ("name", step.Label), ("observed", true),
                            ("items", held.Select(x =>
                            {
                                var s = Clone(x.snapshot);
                                Patch(s, written);
                                return (object?)new JsonObject { ["label"] = x.step.Label, ["item"] = x.step.Item, ["dir"] = x.step.Directory, ["group"] = x.step.Group, ["snapshot"] = s };
                            }).ToList()));
                        break;
                    case RoundStep.Counts:
                        Add("read-begin", ("read", step.Kind), ("name", step.Label));
                        Add("counts", ("key", step.ObservationKey), ("name", step.Label), ("observed", true), ("items", CountItems(held)));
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
    /// UnitVerdict.Judge の結果を verdict.json に書く。判定 C は record の観測の行から自分で読み、この出力は参考にする。
    /// test が失敗するのは record を読めない時だけで、答えの向きは assert しない。
    /// </summary>
    public sealed class UnitVerdictReport
    {
        [Test, Explicit]
        public void Judge()
        {
            var root = Environment.GetEnvironmentVariable(UnitRun.RootVariable) is { Length: > 0 } v ? Path.GetFullPath(v) : throw new InvalidOperationException(UnitRun.RootVariable + " is not set.");
            var factsPath = Path.Combine(root, "first-facts.json");
            var facts = File.Exists(factsPath) ? UnitJson.Parse(File.ReadAllText(factsPath)) as JsonObject : null;
            var records = new List<RoundRecord>();
            var recordsDir = Path.Combine(root, "records");
            if (Directory.Exists(recordsDir))
                foreach (var file in Directory.GetFiles(recordsDir, "*.jsonl").OrderBy(x => x, StringComparer.Ordinal))
                {
                    var lines = UnitJson.ParseLines(File.ReadAllLines(file));
                    var round = lines.Select(x => x.Str("round")).FirstOrDefault(x => x.Length != 0) ?? "";
                    if (!E.Rounds.Contains(round)) continue;
                    records.Add(new RoundRecord { Process = Path.GetFileNameWithoutExtension(file), Round = round, Lines = lines });
                }
            var j = V.Judge(facts, records);
            var output = new JsonObject
            {
                ["outcome"] = j.Outcome, ["answers"] = j.Answers, ["reasons"] = j.Reasons, ["marks"] = j.Marks,
                ["records"] = j.Records.Select(x => (object?)new JsonObject
                {
                    ["process"] = x.Process, ["round"] = x.Round, ["exclusion"] = x.Exclusion, ["exclusionReasons"] = x.ExclusionReasons,
                    ["headerReasons"] = x.HeaderReasons, ["values"] = x.Values,
                    ["answers"] = x.Answers.Values.Select(a => (object?)new JsonObject { ["answer"] = a.Answer, ["value"] = a.Value, ["kind"] = a.Kind, ["rows"] = a.Rows, ["reasons"] = a.Reasons }).ToList(),
                }).ToList(),
                ["processes"] = records.Select(x => x.Process).ToList(),
                ["note"] = "auxiliary; the judgement reads the observation lines of the records (HANDOFF §5)",
            };
            File.WriteAllText(Path.Combine(root, "verdict.json"), UnitJson.Write(output));
            Assert.That(records, Is.Not.Empty, "no round records under " + root);
        }
    }
}
