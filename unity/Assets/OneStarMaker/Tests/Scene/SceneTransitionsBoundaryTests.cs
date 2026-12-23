#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using NUnit.Framework;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Runtime.SceneSystem.Transitions;

namespace OneStarMaker.Tests.SceneSystem
{
    /// <summary>
    /// 遷移の層が寿命の調停（SceneDirector）の internal に触れない事を、型の IL の参照で確かめる（I1）。
    /// 検査器が違反を拾う事も、internal を参照する型と reflection で型を引く型で確かめる。
    /// </summary>
    [TestFixture]
    public sealed class SceneTransitionsBoundaryTests
    {
        private const string TransitionsNamespace = "OneStarMaker.Runtime.SceneSystem.Transitions";

        [Test]
        public void TransitionLayer_ReferencesOnlyPublicSceneContract()
        {
            var types = SceneContractScanner.TypesInNamespace(typeof(SceneTransitions).Assembly, TransitionsNamespace);
            Assert.That(types.Select(t => t.Name), Does.Contain(nameof(SceneTransitions)), "the scan covers the implementation");
            Assert.That(types.Any(t => t.DeclaringType != null), Is.True, "the scan covers nested and compiler-generated types");

            var violations = SceneContractScanner.Scan(types, TransitionsNamespace);

            Assert.That(violations, Is.Empty, string.Join("\n", violations));
        }

        [Test]
        public void Scanner_FlagsInternalReference()
        {
            var violations = SceneContractScanner.Scan(new[] { typeof(InternalProbe) }, "OneStarMaker.Tests.Probe");

            Assert.That(violations, Is.Not.Empty);
            Assert.That(string.Join("\n", violations), Does.Contain(nameof(SceneDirector)));
        }

        [Test]
        public void Scanner_FlagsReflection()
        {
            var violations = SceneContractScanner.Scan(new[] { typeof(ReflectionProbe) }, "OneStarMaker.Tests.Probe");

            Assert.That(violations, Is.Not.Empty);
            var joined = string.Join("\n", violations);
            Assert.That(joined, Does.Contain("GetType"));
            Assert.That(joined, Does.Contain("Activator"));
        }

        /// <summary>検査器の確認用: internal な member を参照する（実行はしない）。</summary>
        private static class InternalProbe
        {
            public static object? Probe(IScenes scenes) => ((SceneDirector)scenes).GetCurrentInstance("A");
        }

        /// <summary>検査器の確認用: 文字列で A の型を引き、作る（実行はしない）。</summary>
        private static class ReflectionProbe
        {
            public static object? Probe()
            {
                var type = Type.GetType("OneStarMaker.Runtime.SceneSystem.SceneDirector, OneStarMaker.Runtime");
                return type != null ? Activator.CreateInstance(type) : null;
            }
        }
    }

    /// <summary>
    /// 型の IL が参照する型・member を解き、Scene System の名前空間（own を除く）に在る物が public である事、寿命の調停の型を参照しない事、
    /// reflection と dynamic を使わない事を検査する。外部の依存を足さず、System.Reflection の MethodBody と Module.ResolveMember で読む。
    /// </summary>
    internal static class SceneContractScanner
    {
        private const string SceneSystemNamespace = "OneStarMaker.Runtime.SceneSystem";

        private static readonly HashSet<string> ForbiddenTypes = new(StringComparer.Ordinal)
        {
            "OneStarMaker.Runtime.SceneSystem.SceneDirector",
            "OneStarMaker.Runtime.SceneSystem.ISceneController",
            "OneStarMaker.Runtime.SceneSystem.ISceneOperations",
            "OneStarMaker.Runtime.SceneSystem.ISceneQuery",
            "OneStarMaker.Runtime.SceneSystem.SceneBase",
            "OneStarMaker.Runtime.SceneSystem.SceneLifecycleManager",
        };

        private static readonly Dictionary<short, OpCode> OneByte = new();
        private static readonly Dictionary<short, OpCode> TwoByte = new();

        static SceneContractScanner()
        {
            foreach (var field in typeof(OpCodes).GetFields(BindingFlags.Public | BindingFlags.Static))
            {
                if (field.GetValue(null) is not OpCode code)
                {
                    continue;
                }

                if (code.Size == 1)
                {
                    OneByte[code.Value] = code;
                }
                else
                {
                    TwoByte[(short)(code.Value & 0xFF)] = code;
                }
            }
        }

        /// <summary>その名前空間の型（nested・compiler の生成した型を含む）。</summary>
        public static IReadOnlyList<Type> TypesInNamespace(Assembly assembly, string ns)
            => assembly.GetTypes().Where(t => t.Namespace == ns).ToArray();

        public static IReadOnlyList<string> Scan(IEnumerable<Type> types, string ownNamespace)
        {
            var violations = new List<string>();
            foreach (var type in types)
            {
                foreach (var nested in Expand(type))
                {
                    ScanType(nested, ownNamespace, violations);
                }
            }

            return violations.Distinct().ToArray();
        }

        internal static IEnumerable<Type> Expand(Type type)
        {
            yield return type;
            foreach (var nested in type.GetNestedTypes(BindingFlags.Public | BindingFlags.NonPublic))
            {
                foreach (var inner in Expand(nested))
                {
                    yield return inner;
                }
            }
        }

        private static void ScanType(Type type, string ownNamespace, List<string> violations)
        {
            const BindingFlags all = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
            var where = type.FullName ?? type.Name;
            if (type.BaseType != null)
            {
                CheckType(type.BaseType, ownNamespace, where + " (base)", violations);
            }

            foreach (var implemented in type.GetInterfaces())
            {
                CheckType(implemented, ownNamespace, where + " (interface)", violations);
            }

            foreach (var field in type.GetFields(all))
            {
                CheckType(field.FieldType, ownNamespace, where + "." + field.Name, violations);
            }

            foreach (var method in type.GetMethods(all).Cast<MethodBase>().Concat(type.GetConstructors(all)))
            {
                var at = where + "." + method.Name;
                if (method is MethodInfo info)
                {
                    CheckType(info.ReturnType, ownNamespace, at, violations);
                }

                foreach (var parameter in method.GetParameters())
                {
                    CheckType(parameter.ParameterType, ownNamespace, at, violations);
                }

                ScanBody(method, ownNamespace, at, violations);
            }
        }

        private static void ScanBody(MethodBase method, string ownNamespace, string at, List<string> violations)
        {
            foreach (var instruction in ReadInstructions(method))
            {
                if (instruction.Error != null)
                {
                    violations.Add(at + ": " + instruction.Error);
                }
                else if (instruction.Member != null)
                {
                    CheckToken(instruction.Member, ownNamespace, at, violations);
                }
            }
        }

        /// <summary>IL の命令 1 つ。member の token を持つ命令は解いた Member か、解けなかった理由の Error を持つ。</summary>
        internal readonly struct IlInstruction
        {
            public readonly OpCode Code;
            public readonly MemberInfo? Member;
            public readonly string? Error;

            public IlInstruction(OpCode code, MemberInfo? member, string? error)
            {
                Code = code;
                Member = member;
                Error = error;
            }
        }

        /// <summary>method の本体の命令を順に返す。本体が無い method（abstract・delegate など）は空。</summary>
        internal static IReadOnlyList<IlInstruction> ReadInstructions(MethodBase method)
        {
            var instructions = new List<IlInstruction>();
            var body = method.GetMethodBody();
            var il = body?.GetILAsByteArray();
            if (il == null)
            {
                return instructions;
            }

            var typeArgs = method.DeclaringType is { IsGenericType: true } declaring ? declaring.GetGenericArguments() : null;
            var methodArgs = method.IsGenericMethod ? method.GetGenericArguments() : null;
            var position = 0;
            while (position < il.Length)
            {
                OpCode code;
                if (il[position] == 0xFE)
                {
                    code = TwoByte[il[position + 1]];
                    position += 2;
                }
                else
                {
                    code = OneByte[il[position]];
                    position += 1;
                }

                MemberInfo? member = null;
                string? error = null;
                switch (code.OperandType)
                {
                    case OperandType.InlineField:
                    case OperandType.InlineMethod:
                    case OperandType.InlineType:
                    case OperandType.InlineTok:
                        var token = BitConverter.ToInt32(il, position);
                        try
                        {
                            member = method.Module.ResolveMember(token, typeArgs, methodArgs);
                            error = member == null ? "unresolved token 0x" + token.ToString("X8") : null;
                        }
                        catch (Exception ex)
                        {
                            error = "unresolved token 0x" + token.ToString("X8") + " (" + ex.GetType().Name + ")";
                        }

                        position += 4;
                        break;
                    case OperandType.InlineNone:
                        break;
                    case OperandType.ShortInlineBrTarget:
                    case OperandType.ShortInlineI:
                    case OperandType.ShortInlineVar:
                        position += 1;
                        break;
                    case OperandType.InlineVar:
                        position += 2;
                        break;
                    case OperandType.InlineI8:
                    case OperandType.InlineR:
                        position += 8;
                        break;
                    case OperandType.InlineSwitch:
                        var count = BitConverter.ToInt32(il, position);
                        position += 4 + count * 4;
                        break;
                    default:
                        position += 4;
                        break;
                }

                instructions.Add(new IlInstruction(code, member, error));
            }

            return instructions;
        }

        private static void CheckToken(MemberInfo member, string ownNamespace, string at, List<string> violations)
        {
            switch (member)
            {
                case Type type:
                    CheckType(type, ownNamespace, at, violations);
                    break;
                case MethodBase method:
                    CheckMember(method, method.IsPublic, ownNamespace, at, violations);
                    if (method is MethodInfo { IsGenericMethod: true } generic)
                    {
                        foreach (var argument in generic.GetGenericArguments())
                        {
                            CheckType(argument, ownNamespace, at, violations);
                        }
                    }

                    break;
                case FieldInfo field:
                    CheckMember(field, field.IsPublic, ownNamespace, at, violations);
                    CheckType(field.FieldType, ownNamespace, at, violations);
                    break;
            }
        }

        private static void CheckMember(MemberInfo member, bool isPublic, string ownNamespace, string at, List<string> violations)
        {
            var declaring = member.DeclaringType;
            if (declaring == null)
            {
                return;
            }

            CheckType(declaring, ownNamespace, at, violations);
            var name = (declaring.FullName ?? declaring.Name) + "." + member.Name;
            if (IsReflection(declaring, member.Name))
            {
                violations.Add(at + ": reflection " + name);
            }

            if (IsSceneSystem(declaring, ownNamespace) && !isPublic)
            {
                violations.Add(at + ": non-public member " + name);
            }
        }

        private static void CheckType(Type type, string ownNamespace, string at, List<string> violations)
        {
            if (type.HasElementType)
            {
                CheckType(type.GetElementType()!, ownNamespace, at, violations);
                return;
            }

            if (type.IsGenericParameter)
            {
                return;
            }

            if (type.IsGenericType)
            {
                foreach (var argument in type.GetGenericArguments())
                {
                    CheckType(argument, ownNamespace, at, violations);
                }

                type = type.GetGenericTypeDefinition();
            }

            var name = type.FullName ?? type.Name;
            if (ForbiddenTypes.Contains(name))
            {
                violations.Add(at + ": references " + name);
            }

            if (IsReflection(type, null))
            {
                violations.Add(at + ": reflection " + name);
            }

            if (IsSceneSystem(type, ownNamespace) && !IsVisible(type))
            {
                violations.Add(at + ": non-public type " + name);
            }
        }

        private static bool IsSceneSystem(Type type, string ownNamespace)
        {
            var ns = Outermost(type).Namespace ?? string.Empty;
            if (ns == ownNamespace || ns.StartsWith(ownNamespace + ".", StringComparison.Ordinal))
            {
                return false;
            }

            return ns == SceneSystemNamespace || ns.StartsWith(SceneSystemNamespace + ".", StringComparison.Ordinal);
        }

        private static bool IsReflection(Type type, string? memberName)
        {
            var ns = Outermost(type).Namespace ?? string.Empty;
            if (ns == "System.Reflection" || ns.StartsWith("System.Reflection.", StringComparison.Ordinal)
                || ns == "Microsoft.CSharp.RuntimeBinder" || type == typeof(Activator))
            {
                return true;
            }

            return type == typeof(Type) && memberName == nameof(Type.GetType);
        }

        private static Type Outermost(Type type)
        {
            while (type.DeclaringType != null)
            {
                type = type.DeclaringType;
            }

            return type;
        }

        private static bool IsVisible(Type type)
        {
            for (var current = type; current != null; current = current.DeclaringType)
            {
                if (!(current.IsPublic || current.IsNestedPublic))
                {
                    return false;
                }
            }

            return true;
        }
    }
}
