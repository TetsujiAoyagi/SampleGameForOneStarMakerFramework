#nullable enable

using System;
using System.Collections.Generic;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Runtime.SceneSystem.Kernel;

namespace OneStarMaker.Tests.SceneSystem.KernelComparison
{
    // 台本の語彙。系（中核か今の SceneDirector）に依らない入力の列で、Unity・UniTask・test の枠組みに依らない
    // （SceneState と中核の段の語彙だけを使う）。同じ source を tools/SceneKernelOfflineTests が link する。

    internal enum ScriptStepKind
    {
        Add,
        AddChild,
        Remove,
        Withdraw,
        Complete,
        Flow,
        Arm,
        Dispose,
    }

    /// <summary>Arm の契機。L の段 S の開始、L の SceneState の通知 s、L の Added、L の Ready の到達。</summary>
    internal enum ArmTriggerKind
    {
        StageStart,
        StateNotice,
        Added,
        Ready,
    }

    /// <summary>Arm の中で同期に行う事。</summary>
    internal enum ArmActionKind
    {
        Remove,
        Add,
        Dispose,
        /// <summary>契機の段を同期に終える（結果つき）。契機が段の開始の時だけ。</summary>
        CompleteSync,
        /// <summary>Remove(L') を出し、その結果が決着するまで契機の段を終えない（await の地図）。契機が段の開始の時だけ。</summary>
        RemoveAndHold,
    }

    internal sealed class ArmSpec
    {
        internal readonly ArmTriggerKind Trigger;
        internal readonly string Label;
        internal readonly KernelStage Stage;
        internal readonly SceneState State;
        internal readonly ArmActionKind Action;
        /// <summary>Remove・RemoveAndHold の相手の個体、Add の名前。</summary>
        internal readonly string Target;
        internal readonly KernelStageResult Result;

        internal ArmSpec(ArmTriggerKind trigger, string label, KernelStage stage, SceneState state, ArmActionKind action,
            string target, KernelStageResult result)
        {
            Trigger = trigger;
            Label = label;
            Stage = stage;
            State = state;
            Action = action;
            Target = target;
            Result = result;
        }

        internal bool Matches(ArmTriggerKind trigger, string label, KernelStage stage, SceneState state)
            => Trigger == trigger && Label == label
               && (trigger != ArmTriggerKind.StageStart || Stage == stage)
               && (trigger != ArmTriggerKind.StateNotice || State == state);

        internal string Text
        {
            get
            {
                string when = Trigger switch
                {
                    ArmTriggerKind.StageStart => Label + " の " + Stage + " の開始",
                    ArmTriggerKind.StateNotice => Label + " の通知 " + State,
                    ArmTriggerKind.Added => Label + " の Added",
                    _ => Label + " の Ready",
                };
                string what = Action switch
                {
                    ArmActionKind.Remove => "Remove(" + Target + ")",
                    ArmActionKind.Add => "Add(" + Target + ")",
                    ArmActionKind.Dispose => "Dispose",
                    ArmActionKind.CompleteSync => "同期に " + Result,
                    _ => "Remove(" + Target + ") を出して決着まで保持",
                };
                return "Arm(" + when + ", " + what + ")";
            }
        }
    }

    internal sealed class ScriptStep
    {
        internal readonly ScriptStepKind Kind;
        /// <summary>Add・AddChild の名前。</summary>
        internal readonly string Name;
        /// <summary>AddChild の親、Remove・Withdraw・Complete の個体（名前#世代）。</summary>
        internal readonly string Label;
        internal readonly int Index;
        internal readonly KernelStage Stage;
        internal readonly KernelStageResult Result;
        internal readonly ArmSpec? Arm;

        private ScriptStep(ScriptStepKind kind, string name, string label, int index, KernelStage stage, KernelStageResult result,
            ArmSpec? arm)
        {
            Kind = kind;
            Name = name;
            Label = label;
            Index = index;
            Stage = stage;
            Result = result;
            Arm = arm;
        }

        internal static ScriptStep Add(string name) => new ScriptStep(ScriptStepKind.Add, name, "", 0, KernelStage.None, default, null);

        internal static ScriptStep AddChild(string parent, string name)
            => new ScriptStep(ScriptStepKind.AddChild, name, parent, 0, KernelStage.None, default, null);

        internal static ScriptStep Remove(string label) => new ScriptStep(ScriptStepKind.Remove, "", label, 0, KernelStage.None, default, null);

        internal static ScriptStep Withdraw(string label, int k)
            => new ScriptStep(ScriptStepKind.Withdraw, "", label, k, KernelStage.None, default, null);

        internal static ScriptStep Complete(string label, KernelStage stage, KernelStageResult result = KernelStageResult.Succeeded)
            => new ScriptStep(ScriptStepKind.Complete, "", label, 0, stage, result, null);

        internal static readonly ScriptStep Flow = new ScriptStep(ScriptStepKind.Flow, "", "", 0, KernelStage.None, default, null);

        internal static readonly ScriptStep Dispose = new ScriptStep(ScriptStepKind.Dispose, "", "", 0, KernelStage.None, default, null);

        internal static ScriptStep ArmWith(ArmSpec arm) => new ScriptStep(ScriptStepKind.Arm, "", "", 0, KernelStage.None, default, arm);

        internal string Text => Kind switch
        {
            ScriptStepKind.Add => "Add(" + Name + ")",
            ScriptStepKind.AddChild => "AddChild(" + Label + ", " + Name + ")",
            ScriptStepKind.Remove => "Remove(" + Label + ")",
            ScriptStepKind.Withdraw => "Withdraw(" + Label + ", " + Index + ")",
            ScriptStepKind.Complete => "Complete(" + Label + ", " + Stage + ", " + Result + ")",
            ScriptStepKind.Flow => "Flow",
            ScriptStepKind.Dispose => "Dispose",
            _ => Arm!.Text,
        };
    }

    /// <summary>台本の定義の 1 行（名前、親、子の種類）。中核の KernelDefinition と同じ値で、Director の SceneResource も作る。</summary>
    internal readonly struct ScriptDefinition
    {
        internal readonly string Name;
        internal readonly string? Parent;
        internal readonly KernelChildKind Kind;

        internal ScriptDefinition(string name, string? parent, KernelChildKind kind)
        {
            Name = name;
            Parent = parent;
            Kind = kind;
        }
    }

    /// <summary>
    /// 台本 1 本。歩、到達点（問いに答えたと言える歩の番号。0 から。その歩を両方の系で出し、静まった所）、UI の有無、
    /// Δ の印（答えの表の読み物で、規則の判定には使わない）。期待は持たない（写した K1a の期待は ComparisonCases の側）。
    /// </summary>
    internal sealed class ComparisonScript
    {
        internal readonly string Id;
        internal readonly ScriptDefinition[] Definitions;
        internal readonly ScriptStep[] Steps;
        internal readonly int Reach;
        internal readonly bool WithUi;
        internal readonly string DeltaMark;
        /// <summary>生成した台本か（.NET の gen-reach が狙った遷移の記号）。手で書いた台本は null。</summary>
        internal readonly string? GeneratedTarget;
        /// <summary>await の地図の台本か。静まった時の「止まった」を script の観測に記録する。</summary>
        internal readonly bool AwaitMap;

        internal ComparisonScript(string id, ScriptDefinition[] definitions, ScriptStep[] steps, int reach, bool withUi, string deltaMark,
            string? generatedTarget = null, bool awaitMap = false)
        {
            AwaitMap = awaitMap;
            if (reach < 0 || reach >= steps.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(reach), id + ": 到達点が歩の外");
            }

            Id = id;
            Definitions = definitions;
            Steps = steps;
            Reach = reach;
            WithUi = withUi;
            DeltaMark = deltaMark;
            GeneratedTarget = generatedTarget;
        }

        internal KernelDefinitions KernelDefinitions()
        {
            var list = new List<KernelDefinition>();
            foreach (ScriptDefinition d in Definitions)
            {
                list.Add(new KernelDefinition(d.Name, d.Parent, d.Kind));
            }

            return new KernelDefinitions(list);
        }

        internal int DefinitionIndex(string name)
        {
            for (int i = 0; i < Definitions.Length; i++)
            {
                if (Definitions[i].Name == name)
                {
                    return i;
                }
            }

            return -1;
        }
    }

    /// <summary>台本を書く道具。定義は "名前"（根）か "名前:親:req|inc|dem"。</summary>
    internal static class ScriptText
    {
        internal static ScriptDefinition[] Defs(params string[] specs)
        {
            var list = new List<ScriptDefinition>();
            foreach (string s in specs)
            {
                string[] p = s.Split(':');
                if (p.Length == 1)
                {
                    list.Add(new ScriptDefinition(p[0], null, KernelChildKind.Root));
                    continue;
                }

                KernelChildKind kind = p[2] switch
                {
                    "req" => KernelChildKind.Required,
                    "inc" => KernelChildKind.Incremental,
                    "dem" => KernelChildKind.OnDemand,
                    _ => throw new ArgumentException("定義の種類が無い: " + s),
                };
                list.Add(new ScriptDefinition(p[0], p[1], kind));
            }

            return list.ToArray();
        }

        internal static ArmSpec OnStage(string label, KernelStage stage, ArmActionKind action, string target = "",
            KernelStageResult result = KernelStageResult.Succeeded)
            => new ArmSpec(ArmTriggerKind.StageStart, label, stage, SceneState.None, action, target, result);

        internal static ArmSpec OnNotice(string label, SceneState state, ArmActionKind action, string target = "")
            => new ArmSpec(ArmTriggerKind.StateNotice, label, KernelStage.None, state, action, target, KernelStageResult.Succeeded);

        internal static ArmSpec OnAdded(string label, ArmActionKind action, string target = "")
            => new ArmSpec(ArmTriggerKind.Added, label, KernelStage.None, SceneState.None, action, target, KernelStageResult.Succeeded);

        internal static ArmSpec OnReady(string label, ArmActionKind action, string target = "")
            => new ArmSpec(ArmTriggerKind.Ready, label, KernelStage.None, SceneState.None, action, target, KernelStageResult.Succeeded);

        /// <summary>歩の列を平らにする（ScriptStep と ScriptStep[] を混ぜて書ける）。</summary>
        internal static ScriptStep[] Steps(params object[] parts)
        {
            var list = new List<ScriptStep>();
            foreach (object p in parts)
            {
                switch (p)
                {
                    case ScriptStep s:
                        list.Add(s);
                        break;
                    case ScriptStep[] a:
                        list.AddRange(a);
                        break;
                    case ArmSpec arm:
                        list.Add(ScriptStep.ArmWith(arm));
                        break;
                    default:
                        throw new ArgumentException("歩でない物: " + p);
                }
            }

            return list.ToArray();
        }
    }
}
