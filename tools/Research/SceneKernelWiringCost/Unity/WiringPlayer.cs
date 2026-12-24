#nullable enable

using System;
using System.IO;
using System.Text;
using Cysharp.Threading.Tasks;
using OneStarMaker.Foundation.Telemetry;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Runtime.UISystem;
using UnityEngine;
using UnityEngine.Scripting;

namespace OneStarMaker.SceneKernelCost
{
    /// <summary>
    /// Player の入口。-costMode check は口の確認だけ（標本を減らし、所要の値を書かない）、timing は所要の run。
    /// 対照か候補かは、環境変数 OSM_SPIKE_KERNEL だけで決まる。
    /// </summary>
    internal static class WiringPlayer
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Launch()
        {
            if (Application.isEditor) return;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 60;
            Run().Forget();
        }

        private static async UniTaskVoid Run()
        {
            int code = 3;
            try
            {
                string dir = Require("-costOut"), mode = Require("-costMode"), source = Require("-costSource");
                int launch = int.Parse(Require("-costLaunch"));
                bool check = mode == "check";
                if (!check && mode != "timing") throw new ArgumentException("-costMode " + mode);
                bool candidate = KernelWiringSwitch.UseKernel();
                string side = candidate ? "candidate" : "control";
                AppTelemetry.Level = TelemetryLevel.Off;
                var ui = new GameObject("UI").AddComponent<UICommon>();
                var cost = new WiringCost(WiringCost.Scenes(File.ReadAllLines(Require("-costDefs"))), candidate, ui);
                int firstFrame = Time.frameCount;
                double started = Time.realtimeSinceStartupAsDouble;
                await cost.Run(launch - 1, check ? 3 : 0);
                string name = mode + "-" + side + "-" + launch;
                cost.WriteCsv(Path.Combine(dir, name + ".csv"), source, launch, !check);
                int errors = 0;
                foreach (WiringRow row in cost.Rows)
                {
                    if (row.Error.Length > 0) errors++;
                }

                File.WriteAllText(Path.Combine(dir, "runtime-" + name + ".txt"), Describe(source, side, candidate)
                    + "rows=" + cost.Rows.Count + "\nerrors=" + errors + "\nframes=" + (Time.frameCount - firstFrame)
                    + "\nseconds=" + (Time.realtimeSinceStartupAsDouble - started).ToString("F1") + "\nsink=" + WiringCost.Sink + "\n");
                code = 0;
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
            }

            Application.Quit(code);
        }

        private static string Require(string name)
        {
            string[] args = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, name);
            return at >= 0 && at + 1 < args.Length ? args[at + 1] : throw new ArgumentException(name + " が無い");
        }

        private static string Describe(string source, string side, bool candidate)
        {
            var t = new StringBuilder();
            t.Append("source=").Append(source).Append("\nside=").Append(side).Append("\nuseKernel=").Append(candidate);
            t.Append("\nrecordIsOn=").Append(KernelWiringRecord.IsOn).Append("\ntelemetry=").Append(AppTelemetry.Level);
            t.Append("\nunity=").Append(Application.unityVersion).Append("\nplatform=").Append(Application.platform);
            t.Append("\nisDebugBuild=").Append(Debug.isDebugBuild);
#if ENABLE_IL2CPP
            t.Append("\nbackend=IL2CPP");
#else
            t.Append("\nbackend=other");
#endif
            t.Append("\ngcIncremental=").Append(GarbageCollector.isIncremental).Append("\ngraphicsDevice=").Append(SystemInfo.graphicsDeviceType);
            t.Append("\nprocessor=").Append(SystemInfo.processorType).Append('\n');
            return t.ToString();
        }
    }
}
