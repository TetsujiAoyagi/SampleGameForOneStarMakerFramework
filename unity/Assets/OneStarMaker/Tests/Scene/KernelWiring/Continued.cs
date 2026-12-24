#nullable enable

using System;
using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Tests.SceneSystem.TestDoubles;
using UnityEngine;
using UnityEngine.TestTools;

namespace OneStarMaker.Tests.SceneSystem.KernelWiring
{
    /// <summary>
    /// 書き換えた test（…_Continued）の道具。契約の変更を言明していた所は、値を記録し、対照と候補のそれぞれの期待と比べて続ける。
    /// 違いが 1 つでも在れば、最後まで走った後に赤にする。保証の言明は、今までどおり Assert で書き、直後に <see cref="Seen"/> で印を残す。
    /// </summary>
    public static class Continued
    {
        private static readonly List<string> s_diffs = new();
        private static string s_test = "";
        private static int s_number;

        /// <summary>候補（新しい中核）で走っているか。期待値を選ぶ時だけに使い、言明や操作を飛ばす分岐には使わない。</summary>
        public static bool Candidate => KernelWiringSwitch.UseKernel();

        internal static void Begin(string test)
        {
            s_test = test;
            s_number = 0;
            s_diffs.Clear();
            SceneLedger.Reset();
        }

        public static IEnumerator Test(Func<UniTask> body)
            => UniTask.ToCoroutine(async () =>
            {
                await body();
                Done();
            });

        /// <summary>1 つの test が Director を作り直して別の場面を始める時に呼ぶ。閉鎖した前の Director の個体を、片付けの観測から外す。</summary>
        public static void NextCase() => SceneLedger.NextCase();

        /// <summary>最後まで走った印。期待との違いと、同じ名前の実体の重なりが在れば、ここで赤にする。</summary>
        public static void Done()
        {
            KernelWiringRecord.Write("DONE", s_test, s_number, s_diffs.Count);
            AssertNoOverlap();
            Assert.That(s_diffs, Is.Empty, "期待値と違う: " + string.Join(" | ", s_diffs));
        }

        /// <summary>替えた言明。値と、対照・候補の期待値を記録する。</summary>
        public static void Replaced(string what, object? actual, object? control, object? candidate)
        {
            object? expected = Candidate ? candidate : control;
            Record("REPLACED", what, actual, control, candidate, Same(actual, expected));
        }

        /// <summary>複数の行をまとめて比べる言明の、期待値だけが両側で違う時に使う。値の比較は、直後の言明がする。</summary>
        public static T Pick<T>(string what, T control, T candidate)
        {
            T expected = Candidate ? candidate : control;
            Record("REPLACED", what, expected, control, candidate, true);
            return expected;
        }

        /// <summary>前提（注入した例外・握った段・再入が起きたか）と、対照・候補の予想。</summary>
        public static void Premise(string what, bool happened, bool control = true, bool candidate = true)
            => Record("PREMISE", what, happened, control, candidate, happened == (Candidate ? candidate : control));

        /// <summary>直前の言明で観測した保証（"G1 G2"）。言明が落ちれば、この行は残らない。</summary>
        public static void Seen(string guarantees, string how = "")
            => KernelWiringRecord.Write("SEEN", s_test, guarantees, how);

        private static void Record(string kind, string what, object? actual, object? control, object? candidate, bool ok)
        {
            s_number++;
            KernelWiringRecord.Write(kind, s_test, s_number, what, Text(actual), "control=" + Text(control), "candidate=" + Text(candidate), ok ? "OK" : "DIFF");
            if (!ok)
            {
                s_diffs.Add("#" + s_number + " " + what + ": " + Text(actual) + "（期待 " + Text(Candidate ? candidate : control) + "）");
            }
        }

        private static bool Same(object? a, object? b)
            => a is IConvertible && b is IConvertible && !(a is Enum) && !(a is string) && !(a is bool) && !(b is string)
                ? Convert.ToDouble(a) == Convert.ToDouble(b)
                : Equals(a is Enum && b is string ? a.ToString() : a, b);

        private static string Text(object? value) => value == null ? "null" : value.ToString()!;

        /// <summary>S4: 片方の側だけに来る log。来る側では待ち、来ない側では、来れば Unity の test runner が赤にする。</summary>
        public static void ExpectLog(bool control, bool candidate, LogType type, Regex message)
        {
            bool expected = Candidate ? candidate : control;
            Record("REPLACED", "log: " + message, expected, control, candidate, true);
            if (expected)
            {
                LogAssert.Expect(type, message);
            }
        }

        // ── 値の読み方 ──

        /// <summary>待った結果の例外を、期待値と比べられる短い名前にする。</summary>
        public static string Kind(Exception? ex) => ex switch
        {
            null => "none",
            SceneNotReadyException notReady => "NotReady:" + notReady.End.Reason,
            SceneRequestRejectedException rejected => "Rejected:" + rejected.Reason,
            SceneReleaseFailedException => "ReleaseFailed",
            OperationCanceledException => "Canceled",
            _ => ex.GetType().Name,
        };

        /// <summary>完了を待ち、結果か例外の名前を返す。上限は呼び手の Within が持つ。</summary>
        public static async UniTask<(T? Value, Exception? Failure)> Catch<T>(UniTask<T> task)
            where T : class
        {
            try
            {
                return (await task, null);
            }
            catch (AssertionException)
            {
                throw;
            }
            catch (Exception ex)
            {
                return (null, ex);
            }
        }

        public static async UniTask<Exception?> Catch(UniTask task)
        {
            try
            {
                await task;
                return null;
            }
            catch (AssertionException)
            {
                throw;
            }
            catch (Exception ex)
            {
                return ex;
            }
        }

        public static bool IsEnded(ISceneInstance? instance) => instance != null && instance.WhenEnded.Status == UniTaskStatus.Succeeded;

        /// <summary>個体の終わりの理由。まだなら "alive"。</summary>
        public static string EndOf(ISceneInstance? instance)
            => instance == null ? "null" : IsEnded(instance) ? instance.WhenEnded.GetAwaiter().GetResult().Reason.ToString() : "alive";

        /// <summary>待つ条件に、候補で同じ操作の後に来る節目を足す。b は 10 回続けて成り立った時だけ採る（途中の一瞬を拾わない）。</summary>
        public static Func<bool> Or(Func<bool> a, Func<bool> b)
        {
            var held = 0;
            return () =>
            {
                if (a())
                {
                    return true;
                }

                held = b() ? held + 1 : 0;
                return held >= 10;
            };
        }

        /// <summary>受理済みで終わっておらず、まだ PreLoad を始めていない。</summary>
        public static bool NotStarted(ISceneInstance? instance)
            => instance != null && !IsEnded(instance) && !SceneLedger.Started(instance.Identity);

        // ── 片付けの観測（SceneLedger の事実から） ──

        /// <summary>名前ごとの個体の全部が片付いた事（空なら、この test の全部）。残りが在れば理由。</summary>
        public static string Left(params string[] identities) => SceneLedger.Left(identities);

        public static string LeftOf(params ISceneInstance[] instances) => SceneLedger.Left(instances);

        public static void AssertClean(string what, params string[] identities)
            => Assert.That(Left(identities), Is.Empty, what + ": 片付いていない個体");

        /// <summary>この test で、同じ名前の次の個体の PreLoad が、前の個体の実体と hook の対の返却より先に始まっていない。</summary>
        public static void AssertNoOverlap() => Assert.That(SceneLedger.Overlaps, Is.Empty, "G6: 同じ名前の実体が重なった");

        /// <summary>
        /// 決着の継続で読んだ残り。投げずに控え、<see cref="Done"/> でこの test を赤にする。待つ人の居ない task の例外にすると、
        /// 途中で落ちた test の残りが、後の別の test の log に出る。
        /// </summary>
        public static void Settled(string when, string left)
        {
            if (left.Length != 0)
            {
                KernelWiringRecord.Write("UNCLEAN", s_test, when, left);
                s_diffs.Add("G2: " + when + ": 片付いていない個体 " + left);
            }
        }

        /// <summary>撤去の決着の直接の継続で、部分木の片付けが終わっている事を読む（決着が早ければ、ここで赤になる）。</summary>
        public static async UniTask<SceneEnd> Clean(SceneRemoval removal, params string[] identities)
        {
            SceneEnd end = await removal;
            Settled("Remove の決着の時点", Left(identities));
            return end;
        }

        /// <summary>同じ名前の次の個体が、決着の前に始まる件で使う（名前でなく個体で読む）。</summary>
        public static async UniTask<SceneEnd> CleanOf(SceneRemoval removal, params ISceneInstance[] instances)
        {
            SceneEnd end = await removal;
            Settled("Remove の決着の時点", SceneLedger.Left(instances));
            return end;
        }

        public static async UniTask CleanOf(UniTask unload, params ISceneInstance[] instances)
        {
            await unload;
            Settled("UnloadScene の戻りの時点", SceneLedger.Left(instances));
        }

        /// <summary>個体の終わりの公開の直接の継続で、片付けが終わっている事を読む。</summary>
        public static async UniTask<SceneEnd> Clean(UniTask<SceneEnd> whenEnded, params string[] identities)
        {
            SceneEnd end = await whenEnded;
            Settled("個体の終わりの時点", Left(identities));
            return end;
        }

        /// <summary>旧い Unload の戻りの直接の継続で読む。</summary>
        public static async UniTask Clean(UniTask unload, params string[] identities)
        {
            await unload;
            Settled("UnloadScene の戻りの時点", Left(identities));
        }
    }
}
