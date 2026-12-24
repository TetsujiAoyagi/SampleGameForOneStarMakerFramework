#nullable enable

using System;
using System.Collections.Generic;
using OneStarMaker.Runtime.SceneSystem;

namespace OneStarMaker.Tests.SceneSystem.TestDoubles
{
    /// <summary>
    /// 偽の SceneBase と偽の実体の I/O が書く台帳。個体ごとに、hook の対（G4）、実体の出し入れ（G2）、
    /// 同じ名前の実体の重なり（G6）を、Director の自己申告に依らず読む。test ごとに空にする。
    /// </summary>
    public static class SceneLedger
    {
        private sealed class Entry
        {
            internal readonly object Director;
            internal readonly string Identity;
            internal readonly TestSceneBase Scene;
            internal int Loaded;
            internal int UnloadStarted;
            internal int UnloadEnded;

            internal Entry(object director, string identity, TestSceneBase scene)
            {
                Director = director;
                Identity = identity;
                Scene = scene;
            }

            internal bool Holds => Loaded > UnloadEnded || (Scene.PreLoadCount > 0 && Scene.DisposeCount == 0);
        }

        private static readonly List<Entry> s_entries = new();
        private static readonly List<string> s_overlaps = new();

        public static IReadOnlyList<string> Overlaps => s_overlaps;

        internal static void Reset()
        {
            s_entries.Clear();
            s_overlaps.Clear();
        }

        /// <summary>前の場面の個体を忘れる。重なりの記録は残す。</summary>
        internal static void NextCase() => s_entries.Clear();

        internal static void Created(TestSceneBase scene, object director) => s_entries.Add(new Entry(director, scene.SceneResource.Identity, scene));

        /// <summary>OnPreLoaded の始め。同じ名前の前の個体が、実体か hook の対を残していれば重なり。</summary>
        internal static void PreLoadStarted(TestSceneBase scene)
        {
            Entry? own = s_entries.Find(e => ReferenceEquals(e.Scene, scene));
            foreach (Entry e in s_entries)
            {
                if (own != null && !ReferenceEquals(e, own) && ReferenceEquals(e.Director, own.Director) && e.Identity == own.Identity && e.Holds)
                {
                    s_overlaps.Add(e.Identity + ": loaded=" + e.Loaded + " unloaded=" + e.UnloadEnded + " disposed=" + e.Scene.DisposeCount);
                }
            }
        }

        internal static void Loaded(object director, string identity)
        {
            if (Latest(director, identity) is { } entry)
            {
                entry.Loaded++;
            }
        }

        /// <summary>実体の unload の始め。返り値を終わりに渡す。ロード済みで未返却の個体が在ればその分、無ければ最後の個体の空の unload。</summary>
        internal static object? UnloadStarted(object director, string identity)
        {
            Entry? entry = s_entries.Find(e => ReferenceEquals(e.Director, director) && e.Identity == identity && e.Loaded > e.UnloadStarted)
                           ?? Latest(director, identity);
            if (entry != null)
            {
                entry.UnloadStarted++;
            }

            return entry;
        }

        internal static void UnloadEnded(object? started)
        {
            if (started is Entry entry)
            {
                entry.UnloadEnded++;
            }
        }

        /// <summary>その名前の個体が、この test で 1 つでも PreLoad を始めたか。</summary>
        public static bool Started(string identity) => s_entries.Exists(e => e.Identity == identity && e.Scene.PreLoadCount > 0);

        /// <summary>
        /// 片付いていない個体の一覧（空なら全部片付いた）。PreLoad を始めた個体は OnAfterUnLoaded と Dispose がちょうど 1 回、
        /// ロードに成功した個体は unload がちょうど 1 回で終わっている。ロードしていない個体の unload は 0 回か 1 回。
        /// </summary>
        public static string Left(string[] identities)
            => Left(e => identities.Length == 0 || Array.IndexOf(identities, e.Identity) >= 0);

        /// <summary>個体で指す（同じ名前の次の個体が、もう始まっている時）。PreLoad を始める前に閉じた個体は、行が無い。</summary>
        public static string Left(ISceneInstance[] instances)
            => Left(e => Array.Exists(instances, i => ReferenceEquals(i, e.Scene.InstanceForTest)));

        /// <summary>実体のロードに成功した回数。</summary>
        public static int LoadedCount(string identity)
        {
            var count = 0;
            foreach (Entry e in s_entries)
            {
                count += e.Identity == identity ? e.Loaded : 0;
            }

            return count;
        }

        /// <summary>実体の unload を始めた回数。</summary>
        public static int UnloadStartedCount(string identity)
        {
            var count = 0;
            foreach (Entry e in s_entries)
            {
                count += e.Identity == identity ? e.UnloadStarted : 0;
            }

            return count;
        }

        private static string Left(Predicate<Entry> wanted)
        {
            var left = new List<string>();
            foreach (Entry e in s_entries)
            {
                if (!wanted(e))
                {
                    continue;
                }

                bool started = e.Scene.PreLoadCount > 0;
                bool hooks = started
                    ? e.Scene.PreLoadCount == 1 && e.Scene.AfterUnLoadCount == 1 && e.Scene.DisposeCount == 1
                    : e.Scene.AfterUnLoadCount <= 1 && e.Scene.DisposeCount == 1;
                bool physical = e.UnloadStarted == e.UnloadEnded && (e.Loaded == 0 ? e.UnloadStarted <= 1 : e.Loaded == 1 && e.UnloadStarted == 1);
                if (!hooks || !physical)
                {
                    left.Add(e.Identity + "(preload=" + e.Scene.PreLoadCount + " after=" + e.Scene.AfterUnLoadCount + " dispose=" + e.Scene.DisposeCount
                             + " loaded=" + e.Loaded + " unload=" + e.UnloadStarted + "/" + e.UnloadEnded + ")");
                }
            }

            return string.Join(", ", left);
        }

        private static Entry? Latest(object director, string identity)
            => s_entries.FindLast(e => ReferenceEquals(e.Director, director) && e.Identity == identity);
    }
}
