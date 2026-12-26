#nullable enable

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Text.RegularExpressions;
using Cysharp.Text;
using OneStarMaker.Foundation.DebugSocket;
using OneStarMaker.Foundation.Telemetry;
using OneStarMaker.Runtime;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Runtime.Telemetry;
using OneStarMaker.Runtime.UpdateSystem.Hosting;
using OneStarMaker.Runtime.AssetManagement.Internal;

namespace OneStarMaker.Tests.SceneSystem
{
    /// <summary>
    /// 観測の primitive（時計・record・payload・memory の分類・stage の文字列化など）が IL に現れる位置と回数を数える。
    /// 見るのは位置と回数だけで、guard と呼び出しの順序は動的な spy（SceneTelemetryOffTests・SceneTransitionsTests）が見る。
    /// </summary>
    internal static class SceneTelemetryAssemblyScanner
    {
        private static readonly HashSet<string> Primitives = new(StringComparer.Ordinal)
        {
            Key(typeof(TelemetryRecord), ".ctor"),
            Key(typeof(LoadProbeFields), ".ctor"),
            Key(typeof(Metadata), ".ctor"),
            Key(typeof(TelemetryPayload), nameof(TelemetryPayload.ForStableBoundary)),
            Key(typeof(TelemetryPayload), nameof(TelemetryPayload.ForLifecycle)),
            Key(typeof(TelemetryPayload), nameof(TelemetryPayload.ForSceneRequest)),
            Key(typeof(TelemetryPayload), nameof(TelemetryPayload.ForLoadProbe)),
            Key(typeof(TelemetryPayload), nameof(TelemetryPayload.WithInstanceSequence)),
            Key(typeof(AppTelemetry), nameof(AppTelemetry.GenerateId)),
            Key(typeof(AppTelemetry), nameof(AppTelemetry.WriteRecord)),
            Key(typeof(AppTelemetry), "get_" + nameof(AppTelemetry.IsEnabled)),
            Key(typeof(AppTelemetry), nameof(AppTelemetry.NotifyBottleneck)),
            Key(typeof(AppTelemetry), "get_" + nameof(AppTelemetry.Thresholds)),
            Key(typeof(SceneTelemetry), nameof(SceneTelemetry.ObservationMicroseconds)),
            Key(typeof(SceneTelemetry), nameof(SceneTelemetry.WriteRequest)),
            Key(typeof(SceneTelemetry), nameof(SceneTelemetry.BuildRequestStart)),
            Key(typeof(LoadProbeTelemetry), nameof(LoadProbeTelemetry.Capture)),
            Key(typeof(LoadProbeTelemetry), nameof(LoadProbeTelemetry.CaptureFrame)),
            Key(typeof(SceneTelemetry.Builders), "get_LoadProbeCapture"),
            Key(typeof(SceneTelemetry.Builders), "get_LoadProbeClosingClock"),
            Key(typeof(LoadProbeTelemetry), nameof(LoadProbeTelemetry.Write)),
            Key(typeof(LoadProbeTelemetry), nameof(LoadProbeTelemetry.ObservationMicroseconds)),
            Key(typeof(UnitySessionCorrelationContext), "get_" + nameof(UnitySessionCorrelationContext.SessionId)),
            Key(typeof(UnitySessionCorrelationContext), nameof(UnitySessionCorrelationContext.NextProducerSequence)),
            Key(typeof(UnityPlayerLoopFrameObservation), nameof(UnityPlayerLoopFrameObservation.TryGetCurrentFrame)),
            Key(typeof(SceneLifecycleManager), "set_" + nameof(SceneLifecycleManager.PhaseObserver)),
            Key(typeof(SceneLifecycleManager), nameof(SceneLifecycleManager.CloseCurrentPhase)),
            Key(typeof(Stopwatch), nameof(Stopwatch.GetTimestamp)),
            Key(typeof(Stopwatch), nameof(Stopwatch.StartNew)),
            Key(typeof(Stopwatch), "get_" + nameof(Stopwatch.Elapsed)),
            Key(typeof(DateTime), "get_" + nameof(DateTime.UtcNow)),
            Key(typeof(TimeSpan), "get_" + nameof(TimeSpan.TotalMilliseconds)),
            Key(typeof(RuntimeTelemetryMetadataFactory), nameof(RuntimeTelemetryMetadataFactory.CaptureMemorySnapshot)),
            Key(typeof(RuntimeTelemetryMetadataFactory), nameof(RuntimeTelemetryMetadataFactory.ClassifyMemoryDelta)),
            Key(typeof(RuntimeTelemetryMetadataFactory), nameof(RuntimeTelemetryMetadataFactory.CreateTimingMemoryTelemetry)),
            Key(typeof(RuntimeTelemetryMetadataFactory), nameof(RuntimeTelemetryMetadataFactory.GetManagedDeltaMb)),
            Key(typeof(RuntimeTelemetryMetadataFactory), nameof(RuntimeTelemetryMetadataFactory.GetNativeDeltaMb)),
            Key(typeof(ZString), nameof(ZString.Format)),
        };

        /// <summary>観測の stage の文字列になる enum。stage に使う enum を増やす時はここへ足す。</summary>
        private static readonly HashSet<Type> StageEnums = new()
        {
            typeof(SceneState),
            typeof(SceneLoadOutcome),
            typeof(SceneUnloadOutcome),
        };

        /// <summary>
        /// 型と全部の入れ子型の、宣言された全 method を走査する。返すのは「宣言 method | 使い方 | 署名」ごとの出現回数。
        /// 解けない token と、型の分からない ToString は errors に入れる（成功として数えない）。
        /// </summary>
        public static SortedDictionary<string, int> Scan(IEnumerable<Type> roots, List<string> errors)
        {
            const BindingFlags all = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
            var found = new SortedDictionary<string, int>(StringComparer.Ordinal);
            foreach (var type in roots.SelectMany(SceneContractScanner.Expand))
            {
                foreach (var method in type.GetMethods(all).Cast<MethodBase>().Concat(type.GetConstructors(all)))
                {
                    ScanMethod(method, found, errors);
                }
            }

            return found;
        }

        private static void ScanMethod(MethodBase method, SortedDictionary<string, int> found, List<string> errors)
        {
            var where = MethodName(method);
            var instructions = SceneContractScanner.ReadInstructions(method);
            for (var i = 0; i < instructions.Count; i++)
            {
                var instruction = instructions[i];
                if (instruction.Error != null)
                {
                    errors.Add(where + ": " + instruction.Error);
                    continue;
                }

                if (instruction.Member is not MethodBase target)
                {
                    continue;
                }

                string signature;
                if (IsVirtualToString(target))
                {
                    // enum の ToString は「constrained. enum 型」の直後の callvirt Object.ToString() だけを認める。
                    // box を含む他の形は、stage の文字列化でないと決められないので失敗にする。
                    var receiver = i > 0 && instructions[i - 1].Code == OpCodes.Constrained ? instructions[i - 1].Member as Type : null;
                    if (instruction.Code != OpCodes.Callvirt || target.DeclaringType != typeof(object) || receiver is not { IsEnum: true })
                    {
                        errors.Add(where + ": unrecognized ToString: " + instruction.Code.Name + " " + Signature(target)
                            + " after " + (i > 0 ? instructions[i - 1].Code.Name : "(start)"));
                        continue;
                    }

                    // 型が解けて stage でないと分かった enum の文字列化（例外の文面など）は、観測の primitive ではない。
                    if (!StageEnums.Contains(receiver))
                    {
                        continue;
                    }

                    signature = "constrained " + TypeName(receiver) + " " + Signature(target);
                }
                else if (target.DeclaringType is { } declaring && Primitives.Contains(Key(declaring, target.Name)))
                {
                    signature = Signature(target);
                }
                else
                {
                    continue;
                }

                var entry = where + " | " + Usage(instruction.Code) + " | " + signature;
                found.TryGetValue(entry, out var count);
                found[entry] = count + 1;
            }
        }

        private static bool IsVirtualToString(MethodBase target)
            => target.Name == nameof(ToString) && target.GetParameters().Length == 0
                && (target.DeclaringType == typeof(object) || target.DeclaringType == typeof(ValueType) || target.DeclaringType == typeof(Enum));

        /// <summary>直接の呼び出しと method-group の参照を分ける。それ以外の使い方は opcode の名前のまま返す（許可表に無いので失敗になる）。</summary>
        private static string Usage(OpCode code)
            => code == OpCodes.Call || code == OpCodes.Callvirt || code == OpCodes.Newobj ? "call"
                : code == OpCodes.Ldftn ? "ldftn"
                : code.Name;

        /// <summary>宣言型・名前・引数の数。compiler の付ける連番は、他の method の増減で変わるので落とす。</summary>
        private static string MethodName(MethodBase method)
            => Regex.Replace(TypeName(method.DeclaringType!), "d__[0-9]+", "d__") + "." + Regex.Replace(method.Name, @"\|[0-9]+_[0-9]+$", "") + "/" + method.GetParameters().Length;

        private static string Signature(MethodBase method)
        {
            var generic = method is MethodInfo { IsGenericMethod: true }
                ? "<" + string.Join(",", method.GetGenericArguments().Select(TypeName)) + ">"
                : string.Empty;
            return TypeName(method.DeclaringType!) + "." + method.Name + generic
                + "(" + string.Join(",", method.GetParameters().Select(p => TypeName(p.ParameterType))) + ")";
        }

        private static string TypeName(Type type)
        {
            if (type.IsByRef)
            {
                return TypeName(type.GetElementType()!) + "&";
            }

            var name = type.IsNested && !type.IsGenericParameter ? TypeName(type.DeclaringType!) + "+" + type.Name : type.Name;
            return type.IsGenericType ? name + "<" + string.Join(",", type.GetGenericArguments().Select(TypeName)) + ">" : name;
        }

        private static string Key(Type type, string member) => type.FullName + "::" + member;
    }
}
