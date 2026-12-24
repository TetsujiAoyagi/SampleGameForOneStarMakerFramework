#nullable enable

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;
using UnityEngine;
using UnityEngine.Scripting;

[assembly: InternalsVisibleTo("Assembly-CSharp-Editor")]

namespace OneStarMaker.SceneKernelCost
{
    /// <summary>起動の引数（-costXxx 値）。Editor の入口と Player の入口で同じ物を読む。</summary>
    internal static class CostArguments
    {
        internal static string? Find(string name)
        {
            string[] args = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, name);
            return at >= 0 && at + 1 < args.Length ? args[at + 1] : null;
        }

        internal static string Require(string name) => Find(name) ?? throw new ArgumentException(name + " が無い");

        /// <summary>この process の実行環境の読み戻し。</summary>
        internal static string DescribeRuntime()
        {
            var t = new StringBuilder();
            t.Append("unity=").Append(Application.unityVersion).Append('\n');
            t.Append("platform=").Append(Application.platform).Append('\n');
            t.Append("isDebugBuild=").Append(UnityEngine.Debug.isDebugBuild).Append('\n');
#if ENABLE_IL2CPP
            t.Append("backend=IL2CPP\n");
#elif ENABLE_MONO
            t.Append("backend=Mono\n");
#else
            t.Append("backend=other\n");
#endif
#if OSM_KERNEL_SCAN_PROBE
            t.Append("scanProbe=True\n");
#else
            t.Append("scanProbe=False\n");
#endif
            t.Append("gcIncremental=").Append(GarbageCollector.isIncremental).Append('\n');
            t.Append("graphicsDevice=").Append(SystemInfo.graphicsDeviceType).Append('\n');
            t.Append("processor=").Append(SystemInfo.processorType).Append('\n');
            t.Append("stopwatchFrequency=").Append(Stopwatch.Frequency).Append('\n');
            return t.ToString();
        }
    }

    /// <summary>Player の入口。1 frame に、場面の 1 frame を流す。</summary>
    internal sealed class CostPlayer : MonoBehaviour
    {
        private CostRunner? _runner;
        private string _out = "";
        private int _launch;
        private int _firstFrame;
        private double _started;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Launch()
        {
            if (Application.isEditor) return;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 60;
            new GameObject("Cost").AddComponent<CostPlayer>();
        }

        private void Start()
        {
            try
            {
                _out = CostArguments.Require("-costOut");
                string mode = CostArguments.Require("-costMode");
                string source = CostArguments.Require("-costSource");
                List<CostScene> scenes = CostScenes.All(File.ReadAllLines(CostArguments.Require("-costDefs")));
                if (mode == "correctness")
                {
                    bool ok = CostCorrectness.Run(scenes, source, Path.Combine(_out, "correctness-player.csv"), "");
                    File.WriteAllText(Path.Combine(_out, "runtime-player.txt"), "source=" + source + "\n" + CostArguments.DescribeRuntime());
                    Application.Quit(ok ? 0 : 1);
                    return;
                }

                _launch = int.Parse(CostArguments.Require("-costLaunch"));
                _runner = new CostRunner(scenes, (_launch - 1) * 5 % scenes.Count);
                _firstFrame = Time.frameCount;
                _started = Time.realtimeSinceStartupAsDouble;
            }
            catch (Exception ex)
            {
                UnityEngine.Debug.LogException(ex);
                Application.Quit(3);
            }
        }

        private void Update()
        {
            if (_runner == null || _runner.Step()) return;
            CostRunner runner = _runner;
            _runner = null;
            double seconds = Time.realtimeSinceStartupAsDouble - _started;
            int frames = Time.frameCount - _firstFrame;
            string source = CostArguments.Require("-costSource");
            runner.WriteCsv(Path.Combine(_out, "timing-player-" + _launch + ".csv"), source, "player", _launch);
            File.WriteAllText(Path.Combine(_out, "runtime-player-" + _launch + ".txt"),
                "source=" + source + "\n" + CostArguments.DescribeRuntime() + "frames=" + frames + "\nseconds=" + seconds.ToString("F3")
                + "\ntargetFrameRate=" + Application.targetFrameRate + "\nsink=" + CostRunner.Sink + "\n");
            Application.Quit(0);
        }
    }
}
