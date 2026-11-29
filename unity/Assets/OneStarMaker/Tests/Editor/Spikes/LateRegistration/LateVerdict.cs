#nullable enable

using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

// load の後の Content Directory の登録の実測（docs/handoff/LATE_DIRECTORY_REGISTRATION_SPIKE.md）の、fixture の定義、
// round の操作の列、record の JSON、判定の写像。入力は record の行（文字列・数値・真偽）だけで、Unity の型も製品の型も受け取らない。
// 語と判定の表は HANDOFF §2 で実測の前に凍結したもので、ここで意味を変えない。判定 C は record の観測の行から自分で読み、
// この出力は補助である（HANDOFF §2.5「test の合否と判定は別」、§5）。実験の code で、Phase D で git 履歴へ退避して削除する。
namespace OneStarMaker.Tests.Editor.Spikes.LateRegistration
{
    // ───── record の JSON（書くのは round と第 1 process、読むのは判定と単体 test） ─────

    /// <summary>key の順を保つ JSON の object。record の行と snapshot に使う。</summary>
    internal sealed class JsonObject : IEnumerable<KeyValuePair<string, object?>>
    {
        private readonly List<string> _keys = new List<string>();
        private readonly Dictionary<string, object?> _values = new Dictionary<string, object?>(StringComparer.Ordinal);

        public object? this[string key]
        {
            get => _values.TryGetValue(key, out var v) ? v : null;
            set { if (!_values.ContainsKey(key)) _keys.Add(key); _values[key] = value; }
        }

        public bool Has(string key) => _values.ContainsKey(key);
        public void Add(string key, object? value) => this[key] = value;
        public string Str(string key) => this[key] as string ?? "";
        public bool? Bool(string key) => this[key] as bool?;
        public long? Long(string key) => this[key] is long l ? l : (long?)null;
        // 読んだ record の配列は List<object?>、round の中で組み立てた値は List<string> 等なので、文字列以外の列を全て配列として読む。
        public List<object?> List(string key) => this[key] switch
        {
            List<object?> l => l,
            string => new List<object?>(),
            IEnumerable e => e.Cast<object?>().ToList(),
            _ => new List<object?>(),
        };
        public JsonObject? Obj(string key) => this[key] as JsonObject;
        public IEnumerable<JsonObject> Objs(string key) => List(key).OfType<JsonObject>();
        public IEnumerable<string> Strs(string key) => List(key).OfType<string>();

        public IEnumerator<KeyValuePair<string, object?>> GetEnumerator() =>
            _keys.Select(k => new KeyValuePair<string, object?>(k, _values[k])).GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }

    internal static class LateJson
    {
        public static string Write(object? value)
        {
            var b = new StringBuilder();
            Append(b, value);
            return b.ToString();
        }

        private static void Append(StringBuilder b, object? value)
        {
            switch (value)
            {
                case null: b.Append("null"); break;
                case bool x: b.Append(x ? "true" : "false"); break;
                case string x: AppendString(b, x); break;
                case int or long or ulong or uint:
                    b.Append(Convert.ToString(value, CultureInfo.InvariantCulture)); break;
                case double or float:
                    b.Append(Convert.ToDouble(value, CultureInfo.InvariantCulture).ToString("R", CultureInfo.InvariantCulture)); break;
                case JsonObject o:
                    b.Append('{');
                    var first = true;
                    foreach (var kv in o)
                    {
                        if (!first) b.Append(',');
                        first = false;
                        AppendString(b, kv.Key);
                        b.Append(':');
                        Append(b, kv.Value);
                    }
                    b.Append('}');
                    break;
                case IEnumerable e:
                    b.Append('[');
                    var head = true;
                    foreach (var item in e)
                    {
                        if (!head) b.Append(',');
                        head = false;
                        Append(b, item);
                    }
                    b.Append(']');
                    break;
                default: AppendString(b, value.ToString() ?? ""); break;
            }
        }

        private static void AppendString(StringBuilder b, string s)
        {
            b.Append('"');
            foreach (var c in s)
            {
                switch (c)
                {
                    case '"': b.Append("\\\""); break;
                    case '\\': b.Append("\\\\"); break;
                    case '\n': b.Append("\\n"); break;
                    case '\r': b.Append("\\r"); break;
                    case '\t': b.Append("\\t"); break;
                    default:
                        if (c < 0x20) b.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                        else b.Append(c);
                        break;
                }
            }
            b.Append('"');
        }

        /// <summary>1 つの JSON の値を読む。数は整数なら long、それ以外は double。壊れた入力は FormatException。</summary>
        public static object? Parse(string text)
        {
            var i = 0;
            var value = ParseValue(text, ref i);
            SkipWhite(text, ref i);
            if (i != text.Length) throw new FormatException("Trailing characters at " + i);
            return value;
        }

        private static void SkipWhite(string s, ref int i) { while (i < s.Length && char.IsWhiteSpace(s[i])) i++; }

        private static object? ParseValue(string s, ref int i)
        {
            SkipWhite(s, ref i);
            if (i >= s.Length) throw new FormatException("Unexpected end");
            var c = s[i];
            if (c == '{')
            {
                var o = new JsonObject();
                i++;
                SkipWhite(s, ref i);
                if (i < s.Length && s[i] == '}') { i++; return o; }
                while (true)
                {
                    SkipWhite(s, ref i);
                    var key = ParseString(s, ref i);
                    SkipWhite(s, ref i);
                    Expect(s, ref i, ':');
                    o[key] = ParseValue(s, ref i);
                    SkipWhite(s, ref i);
                    if (i < s.Length && s[i] == ',') { i++; continue; }
                    Expect(s, ref i, '}');
                    return o;
                }
            }
            if (c == '[')
            {
                var list = new List<object?>();
                i++;
                SkipWhite(s, ref i);
                if (i < s.Length && s[i] == ']') { i++; return list; }
                while (true)
                {
                    list.Add(ParseValue(s, ref i));
                    SkipWhite(s, ref i);
                    if (i < s.Length && s[i] == ',') { i++; continue; }
                    Expect(s, ref i, ']');
                    return list;
                }
            }
            if (c == '"') return ParseString(s, ref i);
            if (Word(s, ref i, "true")) return true;
            if (Word(s, ref i, "false")) return false;
            if (Word(s, ref i, "null")) return null;
            var start = i;
            while (i < s.Length && "+-0123456789.eE".IndexOf(s[i]) >= 0) i++;
            var number = s.Substring(start, i - start);
            if (number.Length == 0) throw new FormatException("Unexpected character at " + start);
            if (long.TryParse(number, NumberStyles.Integer, CultureInfo.InvariantCulture, out var l)) return l;
            return double.Parse(number, NumberStyles.Float, CultureInfo.InvariantCulture);
        }

        private static bool Word(string s, ref int i, string word)
        {
            if (string.CompareOrdinal(s, i, word, 0, word.Length) != 0) return false;
            i += word.Length;
            return true;
        }

        private static void Expect(string s, ref int i, char c)
        {
            if (i >= s.Length || s[i] != c) throw new FormatException("Expected '" + c + "' at " + i);
            i++;
        }

        private static string ParseString(string s, ref int i)
        {
            Expect(s, ref i, '"');
            var b = new StringBuilder();
            while (i < s.Length && s[i] != '"')
            {
                if (s[i] != '\\') { b.Append(s[i++]); continue; }
                i++;
                if (i >= s.Length) break;
                var e = s[i++];
                switch (e)
                {
                    case 'n': b.Append('\n'); break;
                    case 'r': b.Append('\r'); break;
                    case 't': b.Append('\t'); break;
                    case 'b': b.Append('\b'); break;
                    case 'f': b.Append('\f'); break;
                    case 'u':
                        b.Append((char)int.Parse(s.Substring(i, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture));
                        i += 4;
                        break;
                    default: b.Append(e); break;
                }
            }
            Expect(s, ref i, '"');
            return b.ToString();
        }

        /// <summary>JSONL を行の object の列にする。読めない行は FormatException（record が壊れている）。</summary>
        public static List<JsonObject> ParseLines(IEnumerable<string> lines) =>
            lines.Where(x => x.Trim().Length != 0).Select(x => Parse(x) as JsonObject ?? throw new FormatException("A record line is not an object.")).ToList();
    }

    // ───── fixture の定義（HANDOFF §2.1.1。判定 C と C' は本書から導き、ここから読まない） ─────

    /// <summary>probe の component 1 つの期待（fixture が付けた順の 1 位置）。</summary>
    internal sealed class ProbeExpectation
    {
        public ProbeExpectation(string fullName, string tag, int value) { FullName = fullName; Tag = tag; Value = value; }
        public string FullName { get; }
        public string Tag { get; }
        public int Value { get; }
    }

    /// <summary>Renderer の 1 つの slot の期待: material の名前と、その mainTexture の物と版。</summary>
    internal sealed class MaterialExpectation
    {
        public MaterialExpectation(string material, string texture, string version) { Material = material; Texture = texture; Version = version; }
        public string Material { get; }
        public string Texture { get; }
        public string Version { get; }
    }

    internal static class LateExpected
    {
        public const string A = "A", B = "B";
        public static string BuildName(string directory) => "late-" + directory;

        public const string ProbeNamespace = "OneStarMaker.Tests.Spikes.OverlayProbes";
        public const string BaseOnly = ProbeNamespace + ".ProbeBaseOnly", OverlayOnly = ProbeNamespace + ".ProbeOverlayOnly", Both = ProbeNamespace + ".ProbeBoth";
        public static readonly string[] FixedComponents = { "UnityEngine.Transform", "UnityEngine.MeshFilter", "UnityEngine.MeshRenderer" };

        // 物の名前（root の logical key と、Play 中に列挙する Object.name）。shader の Object.name は shader の source の名前。
        public const string SceneKeep = "SceneKeep", SceneEdit = "SceneEdit", SceneLate = "SceneLate", SharedPrefab = "SharedPrefab", EditedTex = "EditedTex",
            SharedTex = "SharedTex", SharedMat = "SharedMat", SharedShader = "SharedShader", EditedMat = "EditedMat", KeepTex = "KeepTex", KeepMat = "KeepMat";
        public const string ShaderObjectName = "OsmSpikeOvl/SharedShader";
        public const string Keeper = "Keeper", MarkerV1 = "Marker_v1", MarkerV2 = "Marker_v2", LateRootName = "Late_v2";
        public const string V1 = "v1", V2 = "v2", NoVersion = "none", Single = "";
        public static readonly string[] RootObjectNames = { Keeper, MarkerV1, MarkerV2, LateRootName };

        public static readonly string[] Scenes = { SceneKeep, SceneEdit, SceneLate };
        public static bool IsScene(string item) => Scenes.Contains(item);

        // 実体を数える物（HANDOFF §2.5 の Q4、AC2、AC3）。
        public static readonly string[] Counted = { SharedTex, SharedMat, SharedShader, EditedMat, EditedTex, KeepTex, SharedPrefab };

        // directory の root の entry（HANDOFF §2.1.1）。
        public static IReadOnlyList<string> RootEntries(string directory) => directory == A
            ? new[] { SceneKeep, SceneEdit, SharedPrefab, EditedTex }
            : new[] { SceneEdit, EditedTex, SceneLate };

        public const int PatternSize = 16, EditedTexSize = 8;
        public static byte[] EditedColor(string version) => version == V1 ? new byte[] { 200, 40, 40, 255 } : new byte[] { 40, 40, 200, 255 };

        // SharedTex は variant 1、KeepTex は variant 2。pixel (x, y) は (16x, 16y+64·variant, 97·variant, 255) の各成分を 256 で割った余り。
        public static byte[] PatternPixel(int variant, int x, int y) =>
            new[] { (byte)(x * 16), (byte)(y * 16 + variant * 64), (byte)(variant * 97), (byte)255 };

        /// <summary>texture の全 pixel を GetPixels32 の順（index は y×幅+x）に RGBA で並べた bytes の sha256。</summary>
        public static string TextureSha(string texture, string version)
        {
            int size;
            Func<int, int, byte[]> pixel;
            switch (texture)
            {
                case SharedTex: size = PatternSize; pixel = (x, y) => PatternPixel(1, x, y); break;
                case KeepTex: size = PatternSize; pixel = (x, y) => PatternPixel(2, x, y); break;
                case EditedTex: size = EditedTexSize; var c = EditedColor(version); pixel = (x, y) => c; break;
                default: throw new ArgumentException("No texture " + texture);
            }
            var bytes = new byte[size * size * 4];
            for (var y = 0; y < size; y++)
            for (var x = 0; x < size; x++)
                Array.Copy(pixel(x, y), 0, bytes, (y * size + x) * 4, 4);
            return Sha256(bytes);
        }

        public static string Sha256(byte[] bytes)
        {
            using var sha = SHA256.Create();
            return string.Concat(sha.ComputeHash(bytes).Select(x => x.ToString("x2")));
        }

        public static string VersionOfPixels(string sha) => sha == TextureSha(EditedTex, V1) ? V1 : sha == TextureSha(EditedTex, V2) ? V2 : NoVersion;

        /// <summary>root の GameObject の名前から読む版（SceneEdit は Marker_v1 / Marker_v2、SceneLate は Late_v2）。</summary>
        public static string VersionOfRoot(string item, string objectName) => item switch
        {
            SceneEdit => objectName == MarkerV1 ? V1 : objectName == MarkerV2 ? V2 : NoVersion,
            SceneLate => objectName == LateRootName ? V2 : NoVersion,
            _ => Single,
        };

        public static string RootName(string item, string version) => item switch
        {
            SceneKeep => Keeper,
            SceneEdit => version == V1 ? MarkerV1 : MarkerV2,
            SceneLate => LateRootName,
            SharedPrefab => SharedPrefab,
            _ => throw new ArgumentException("No root object for " + item),
        };

        // probe の値は fixture の全ての component で互いに違える。並びは fixture が付けた順。
        public static IReadOnlyList<ProbeExpectation> Probes(string item, string version) => (item, version) switch
        {
            (SceneKeep, _) => new[] { new ProbeExpectation(BaseOnly, "keep.baseOnly", 101), new ProbeExpectation(Both, "keep.both", 102) },
            (SharedPrefab, _) => new[] { new ProbeExpectation(BaseOnly, "prefab.baseOnly", 401), new ProbeExpectation(Both, "prefab.both", 402) },
            (SceneEdit, V1) => new[] { new ProbeExpectation(BaseOnly, "edit.v1.baseOnly", 201), new ProbeExpectation(Both, "edit.v1.both", 202) },
            (SceneEdit, V2) => new[] { new ProbeExpectation(OverlayOnly, "edit.v2.overlayOnly", 301), new ProbeExpectation(Both, "edit.v2.both", 302) },
            (SceneLate, _) => new[] { new ProbeExpectation(OverlayOnly, "late.overlayOnly", 501), new ProbeExpectation(Both, "late.both", 502) },
            _ => throw new ArgumentException("No probes are defined for " + item + " " + version),
        };

        // Renderer の sharedMaterials の期待（HANDOFF §2.1.1 の参照の図）。EditedMat の mainTexture の版は、その Scene の版。
        public static IReadOnlyList<MaterialExpectation> Materials(string item, string version) => item switch
        {
            SceneKeep => new[] { new MaterialExpectation(SharedMat, SharedTex, Single), new MaterialExpectation(EditedMat, EditedTex, V1), new MaterialExpectation(KeepMat, KeepTex, Single) },
            SharedPrefab => new[] { new MaterialExpectation(SharedMat, SharedTex, Single) },
            SceneEdit => new[] { new MaterialExpectation(SharedMat, SharedTex, Single), new MaterialExpectation(EditedMat, EditedTex, version) },
            SceneLate => new[] { new MaterialExpectation(SharedMat, SharedTex, Single), new MaterialExpectation(EditedMat, EditedTex, V2) },
            _ => throw new ArgumentException("No materials are defined for " + item),
        };

        // ───── round と操作の列（HANDOFF §2.2 の表。round の code はこの列をそのまま実行し、判定は record の行の順をこの列と照合する） ─────

        public const string AloneA = "AloneA", AloneB = "AloneB", Control = "Control", LateKeep = "LateKeep", LateDrop = "LateDrop";
        public static readonly string[] Rounds = { AloneA, AloneB, Control, LateKeep, LateDrop };
        public static readonly string[] BaselineRounds = { AloneA, AloneB, Control };
        public static readonly string[] MainRounds = { LateKeep, LateDrop };
        public const int ProcessesPerRound = 3;

        // 物の載せた時点の区分。preloaded は後の登録の round で B を登録する前に A から載せた物（既載の物）、
        // afterB は B の登録の後・B の解除の前に載せた物、afterUnregister は LateDrop の途中の B の解除の後に載せた物。
        public const string Base = "base", Preloaded = "preloaded", AfterB = "afterB", AfterUnregister = "afterUnregister";

        public static IReadOnlyList<RoundStep> Script(string round)
        {
            var s = new List<RoundStep>();
            void Reg(string d) => s.Add(new RoundStep(RoundStep.Register, d, d, "", ""));
            void Unreg(string d) => s.Add(new RoundStep(RoundStep.Unregister, d, d, "", ""));
            void Load(string prefix, string item, string d, string group) =>
                s.Add(new RoundStep(IsScene(item) ? RoundStep.LoadScene : RoundStep.LoadObject, prefix + "." + item + "@" + d, d, item, group));
            void Unload(string label) => s.Add(new RoundStep(RoundStep.UnloadScene, label, "", "", ""));
            void Release(string label) => s.Add(new RoundStep(RoundStep.Release, label, "", "", ""));
            void Drop(string label) => s.Add(new RoundStep(RoundStep.DropAll, label, "", "", ""));
            void Unused(string label) => s.Add(new RoundStep(RoundStep.UnloadUnused, label, "", "", ""));
            void Check(string name) => s.Add(new RoundStep(RoundStep.Checkpoint, name, "", "", ""));
            void Count(string name) => s.Add(new RoundStep(RoundStep.Counts, name, "", "", ""));
            void Ids(string name) => s.Add(new RoundStep(RoundStep.Ids, name, "", "", ""));
            void L0(string prefix, string group)
            {
                Load(prefix, SceneKeep, A, group); Load(prefix, SceneEdit, A, group); Load(prefix, EditedTex, A, group); Load(prefix, SharedPrefab, A, group);
            }

            switch (round)
            {
                case AloneA:
                    Reg(A); L0("S", Base); Check("S1"); Count("S1");
                    Drop("D1"); Unused("U1"); L0("R", Base); Check("S2"); Count("S2");
                    Drop("D2"); Unreg(A);
                    break;
                case AloneB:
                    Reg(B); Load("S", SceneEdit, B, Base); Load("S", SceneLate, B, Base); Load("S", EditedTex, B, Base); Check("S1"); Count("S1");
                    Drop("D1"); Unreg(B);
                    break;
                case Control:
                    Reg(A); Reg(B);
                    Load("K", SceneKeep, A, Base); Load("K", SceneEdit, A, Base); Load("K", SharedPrefab, A, Base); Load("K", EditedTex, A, Base); Load("K", EditedTex, B, Base);
                    Ids("K1"); Check("K1"); Count("K1");
                    Load("K", SceneEdit, B, Base); Check("K2");
                    Load("K", SceneLate, B, Base); Check("K3"); Count("K3");
                    Drop("D1"); Unused("U1");
                    Load("R", SceneKeep, A, Base); Load("R", SceneEdit, A, Base); Load("R", SharedPrefab, A, Base); Load("R", EditedTex, A, Base); Load("R", EditedTex, B, Base);
                    Load("R", SceneEdit, B, Base); Load("R", SceneLate, B, Base);
                    Check("K4");
                    Drop("D2"); Unreg(B); Unreg(A);
                    break;
                case LateKeep:
                    Reg(A); L0("L0", Preloaded); Check("C0");
                    Reg(B); Check("C1");
                    Load("L3", EditedTex, A, AfterB); Load("L3", EditedTex, B, AfterB); Load("L3", SceneEdit, A, AfterB); Load("L3", SceneEdit, B, AfterB); Load("L3", SceneLate, B, AfterB);
                    Check("C2"); Count("C2");
                    Unload("L0.SceneEdit@A"); Unload("L3.SceneEdit@A"); Unload("L3.SceneEdit@B"); Release("L3.EditedTex@A"); Release("L3.EditedTex@B"); Unused("L5");
                    Load("L5", EditedTex, A, AfterB);
                    Check("C3");
                    Drop("D1"); Unreg(B); Unreg(A);
                    break;
                case LateDrop:
                    Reg(A); L0("L0", Preloaded); Check("C0");
                    Reg(B); Check("C1");
                    Load("M", EditedTex, A, AfterB); Load("M", SceneLate, B, AfterB); Load("M", EditedTex, B, AfterB);
                    Check("C5");
                    Unload("M.SceneLate@B"); Release("M.EditedTex@B");
                    Check("C6");
                    Unreg(B);
                    Check("C4");
                    Load("P", SceneEdit, A, AfterUnregister); Load("P", EditedTex, A, AfterUnregister);
                    Check("C7");
                    Drop("D1"); Unreg(A);
                    break;
                default: throw new ArgumentException("Unknown round " + round);
            }
            return s;
        }

        /// <summary>終了行のある record が持たなければならない観測の行の key の列（HANDOFF §2.5 の U2）。</summary>
        public static IReadOnlyList<string> RequiredKeys(string round) => Script(round).SelectMany(x => x.Keys).ToList();

        /// <summary>
        /// 確認点で保持しているはずの物の label（載せた順）。確認点の行の items がこの列と違えば、欠けた値で「無傷」と読まないよう
        /// 未知の値として扱う（HANDOFF §2.5 の U2、AC6）。
        /// </summary>
        public static IReadOnlyList<string> HeldAt(string round, string checkpoint)
        {
            var held = new List<string>();
            foreach (var s in Script(round))
            {
                if (s.Kind == RoundStep.Checkpoint && s.Label == checkpoint) return held;
                if (s.IsLoad) held.Add(s.Label);
                else if (s.Kind == RoundStep.UnloadScene || s.Kind == RoundStep.Release) held.Remove(s.Label);
                else if (s.Kind == RoundStep.DropAll) held.Clear();
            }
            throw new ArgumentException("No checkpoint " + checkpoint + " in " + round);
        }
    }

    /// <summary>round の 1 つの操作か観測。Label は record の key に使う（"L3.EditedTex@A" の形。登録は directory の名前）。</summary>
    internal sealed class RoundStep
    {
        public const string Register = "register", Unregister = "unregister", LoadScene = "load-scene", LoadObject = "load-object",
            UnloadScene = "unload-scene", Release = "release", DropAll = "drop-all", UnloadUnused = "unload-unused",
            Checkpoint = "checkpoint", Counts = "counts", Ids = "ids";

        public RoundStep(string kind, string label, string directory, string item, string group)
        {
            Kind = kind; Label = label; Directory = directory; Item = item; Group = group;
        }

        public string Kind { get; }
        public string Label { get; }
        public string Directory { get; }
        public string Item { get; }
        public string Group { get; }
        public bool IsOperation => Kind != Checkpoint && Kind != Counts && Kind != Ids;
        public bool IsLoad => Kind == LoadScene || Kind == LoadObject;
        public string OpKey => "op:" + Kind + ":" + Label;
        public string LoadedKey => "loaded:" + Label;
        public string ObservationKey => (Kind == Checkpoint ? "cp:" : Kind == Counts ? "counts:" : "ids:") + Label;

        public IEnumerable<string> Keys
        {
            get
            {
                if (!IsOperation) { yield return ObservationKey; yield break; }
                yield return OpKey;
                if (IsLoad) yield return LoadedKey;
            }
        }
    }

    // ───── 第 1 process の前提（HANDOFF AC1 の P1〜P3・P5） ─────

    internal static class LatePreconditions
    {
        /// <summary>first-facts の生の値から、成り立たない前提の理由を返す（空なら全て成り立つ）。</summary>
        public static List<string> Check(JsonObject? facts)
        {
            var r = new List<string>();
            if (facts == null) { r.Add("first facts missing"); return r; }
            if (facts.Bool("buildsSucceeded") != true) r.Add("builds did not succeed");
            foreach (var p in facts.Strs("problems")) r.Add("problem: " + p);
            var script = facts.Obj("scriptFile");
            if (script == null || script.Bool("foundA") != true || script.Bool("foundB") != true) r.Add("P1: the script file is not in both directories");
            else
            {
                if (script.Str("idA") != script.Str("idB")) r.Add("P1: the script file ids differ");
                if (script.Str("shaA") == script.Str("shaB")) r.Add("P1: the script files have the same sha256");
            }
            var sa = facts.Strs("scriptSourcesA").ToList();
            var sb = facts.Strs("scriptSourcesB").ToList();
            if (!sa.Contains(LateExpected.BaseOnly) || !sa.Contains(LateExpected.Both) || sa.Contains(LateExpected.OverlayOnly)) r.Add("P1: A script sources " + string.Join(",", sa));
            if (!sb.Contains(LateExpected.OverlayOnly) || !sb.Contains(LateExpected.Both) || sb.Contains(LateExpected.BaseOnly)) r.Add("P1: B script sources " + string.Join(",", sb));
            JsonObject? File(string item) => facts.Objs("files").FirstOrDefault(x => x.Str("item") == item);
            foreach (var item in new[] { LateExpected.SceneEdit, LateExpected.EditedTex })
            {
                var f = File(item);
                if (f == null || f.Bool("foundA") != true || f.Bool("foundB") != true) r.Add("P2: " + item + " is not in both directories");
                else if (f.Str("idA") != f.Str("idB") || f.Str("shaA") == f.Str("shaB")) r.Add("P2: " + item + " ids or contents do not differ as required");
            }
            foreach (var item in new[] { LateExpected.SharedTex, LateExpected.SharedMat, LateExpected.SharedShader, LateExpected.EditedMat })
            {
                var f = File(item);
                if (f == null || f.Bool("foundA") != true || f.Bool("foundB") != true) r.Add("P3: " + item + " is not in both directories");
                else if (f.Str("nameA") != f.Str("nameB") || f.Str("shaA") != f.Str("shaB")) r.Add("P3: " + item + " differs between the directories");
            }
            var late = File(LateExpected.SceneLate);
            if (late == null || late.Bool("foundB") != true || late.Bool("foundA") != false) r.Add("P5: SceneLate is not only in B");
            if (facts.Bool("sceneLateInLayoutA") != false) r.Add("P5: the A layout names SceneLate");
            return r;
        }
    }

    // ───── 判定の写像（HANDOFF §2.5） ─────

    /// <summary>round の process 1 つの record。Stop は実行の担当が止めた記録（補助の判定は持たない。単体 test が U4 を固定する）。</summary>
    internal sealed class RoundRecord
    {
        public string Process = "";
        public string Round = "";
        public List<JsonObject> Lines = new List<JsonObject>();
        public bool? StoppedWhileGrowing;
    }

    internal sealed class RecordVerdict
    {
        public string Process = "", Round = "";
        // "1" / "2" / "3" / "undecided" / "retake"（U3・U4。採らずに取り直す）。
        public string Answer = "";
        public List<string> Rows = new List<string>();
        public List<string> Reasons = new List<string>();
        public JsonObject Answers = new JsonObject();
        public string Signature = "";
    }

    internal sealed class LateJudgement
    {
        public string Outcome = "";
        public string Spike = "";
        public List<string> Reasons = new List<string>();
        public List<string> Marks = new List<string>();
        public List<RecordVerdict> Records = new List<RecordVerdict>();
    }

    internal static class LateVerdict
    {
        public const string Go = "GO", Undecided = "UNDECIDED", Retake = "retake", UndecidedAnswer = "undecided";
        public const string Intact = "intact", Broken = "broken", Correct = "correct", Wrong = "wrong", Fits = "fits", Exceeds = "exceeds";
        public const string Unobserved = "unobserved";
        public const string Nonviable = "nonviable", PreloadedReturned = "preloaded-returned", LaterWins = "later-wins", Split = "split-by-request";
        public const string ResolvedToPreloaded = "resolved-to-preloaded";
        public const string CannotUnregister = "cannot-unregister", NotBackToA = "not-back-to-A", NotRead = "not-read";

        // ───── 「壊れた」（HANDOFF §2.1）: load した直後の snapshot と確認点の snapshot の比較 ─────

        /// <summary>壊れた項目の列。空なら無傷。snapshot が無い時は "unknown"（無傷に数えない）。</summary>
        public static List<string> BrokenItems(JsonObject? loaded, JsonObject? now)
        {
            var b = new List<string>();
            if (loaded == null || now == null) { b.Add("unknown snapshot"); return b; }
            if (now.Bool("null") != false) { b.Add("null"); return b; }
            if (loaded.Bool("null") != false) { b.Add("loaded as null"); return b; }
            if (loaded.Str("kind") == "texture")
            {
                if (now.Str("pixels") != loaded.Str("pixels")) b.Add("pixels");
                return b;
            }
            var lc = loaded.Objs("components").ToList();
            var nc = now.Objs("components").ToList();
            if (lc.Count != nc.Count) b.Add("components.count " + lc.Count + "->" + nc.Count);
            for (var i = 0; i < Math.Min(lc.Count, nc.Count); i++)
            {
                if (nc[i].Bool("missing") == true && lc[i].Bool("missing") != true) b.Add("components[" + i + "].missing");
                else if (nc[i].Str("type") != lc[i].Str("type") || nc[i].Str("json") != lc[i].Str("json")) b.Add("components[" + i + "].changed");
            }
            var lm = loaded.Objs("materials").ToList();
            var nm = now.Objs("materials").ToList();
            if (lm.Count != nm.Count) b.Add("materials.count " + lm.Count + "->" + nm.Count);
            for (var i = 0; i < Math.Min(lm.Count, nm.Count); i++)
            {
                var p = "materials[" + i + "]";
                if (nm[i].Bool("null") != false) { b.Add(p + ".null"); continue; }
                if (nm[i].Str("id") != lm[i].Str("id")) b.Add(p + ".changed");
                if (nm[i].Bool("shaderNull") != false) b.Add(p + ".shader.null");
                else if (nm[i].Str("shaderId") != lm[i].Str("shaderId")) b.Add(p + ".shader.changed");
                if (nm[i].Bool("texNull") != false) b.Add(p + ".mainTexture.null");
                else
                {
                    if (nm[i].Str("texId") != lm[i].Str("texId")) b.Add(p + ".mainTexture.changed");
                    if (nm[i].Str("texPixels") != lm[i].Str("texPixels")) b.Add(p + ".mainTexture.pixels");
                }
            }
            return b;
        }

        // ───── 版と中身（HANDOFF §2.1 の「版」「正しい class」、§2.5 の Q3） ─────

        public static string VersionOf(string item, JsonObject? snapshot)
        {
            if (snapshot == null || snapshot.Bool("null") != false) return LateExpected.NoVersion;
            if (item == LateExpected.EditedTex) return LateExpected.VersionOfPixels(snapshot.Str("pixels"));
            return LateExpected.VersionOfRoot(item, snapshot.Str("name"));
        }

        /// <summary>
        /// 実際に載った版から導く期待との照合。Correct、ResolvedToPreloaded（EditedMat の mainTexture が既載の v1 の EditedTex と同じ実体）、
        /// または "wrong: 理由"。preloadedEditedTexId は既載の v1 の EditedTex の EntityId（無ければ空）。
        /// </summary>
        public static string Content(string item, JsonObject? snapshot, string preloadedEditedTexId, out bool overlayOnlyMissingOnly)
        {
            overlayOnlyMissingOnly = false;
            if (snapshot == null) return Wrong + ": no snapshot";
            if (snapshot.Bool("null") != false) return Wrong + ": null";
            var version = VersionOf(item, snapshot);
            if (item == LateExpected.EditedTex) return version == LateExpected.NoVersion ? Wrong + ": no version" : Correct;
            if ((item == LateExpected.SceneEdit || item == LateExpected.SceneLate) && version == LateExpected.NoVersion) return Wrong + ": no version (" + snapshot.Str("name") + ")";
            var problems = new List<string>();
            var components = snapshot.Objs("components").ToList();
            var probes = LateExpected.Probes(item, version);
            var expectedTypes = LateExpected.FixedComponents.Concat(probes.Select(p => p.FullName)).ToList();
            var missingPositions = new List<int>();
            if (components.Count != expectedTypes.Count) problems.Add("components " + components.Count + "/" + expectedTypes.Count);
            for (var i = 0; i < Math.Min(components.Count, expectedTypes.Count); i++)
            {
                var c = components[i];
                if (c.Bool("missing") != false) { missingPositions.Add(i); problems.Add("position " + i + " missing"); continue; }
                if (c.Str("type") != expectedTypes[i]) { problems.Add("position " + i + " is " + c.Str("type")); continue; }
                if (i < LateExpected.FixedComponents.Length) continue;
                var e = probes[i - LateExpected.FixedComponents.Length];
                var json = JsonValue(c.Str("json"));
                if (json == null || json.Str("_tag") != e.Tag || json.Long("_value") != e.Value) problems.Add("position " + i + " value " + c.Str("json"));
            }
            var resolved = false;
            var materials = snapshot.Objs("materials").ToList();
            var expectedMaterials = LateExpected.Materials(item, version);
            if (materials.Count != expectedMaterials.Count) problems.Add("materials " + materials.Count + "/" + expectedMaterials.Count);
            for (var i = 0; i < Math.Min(materials.Count, expectedMaterials.Count); i++)
            {
                var m = materials[i];
                var e = expectedMaterials[i];
                if (m.Bool("null") != false) { problems.Add("material " + i + " null"); continue; }
                if (m.Str("name") != e.Material) problems.Add("material " + i + " is " + m.Str("name"));
                if (m.Bool("shaderNull") != false || m.Str("shader") != LateExpected.ShaderObjectName) problems.Add("material " + i + " shader " + m.Str("shader"));
                if (m.Bool("texNull") != false) { problems.Add("material " + i + " mainTexture null"); continue; }
                if (m.Str("texPixels") == LateExpected.TextureSha(e.Texture, e.Version)) continue;
                // 参照の版の違いのうち、既載の v1 の EditedTex と同じ実体に解決した物は誤りにしない（Q2 の既載が返ると同じ扱い）。
                if (e.Texture == LateExpected.EditedTex && e.Version == LateExpected.V2 && preloadedEditedTexId.Length != 0
                    && m.Str("texId") == preloadedEditedTexId && m.Str("texPixels") == LateExpected.TextureSha(LateExpected.EditedTex, LateExpected.V1))
                { resolved = true; continue; }
                problems.Add("material " + i + " mainTexture pixels");
            }
            if (problems.Count == 0) return resolved ? ResolvedToPreloaded : Correct;
            // ProbeOverlayOnly の位置だけが Missing か（写しの表の Q3 の行を分けるため）。
            var overlayIndex = expectedTypes.IndexOf(LateExpected.OverlayOnly);
            overlayOnlyMissingOnly = overlayIndex >= 0 && missingPositions.Count == 1 && missingPositions[0] == overlayIndex && problems.Count == 1;
            return Wrong + ": " + string.Join("; ", problems);
        }

        private static JsonObject? JsonValue(string json)
        {
            try { return json.Length == 0 ? null : LateJson.Parse(json) as JsonObject; }
            catch (FormatException) { return null; }
        }

        // ───── record の読み方 ─────

        private sealed class View
        {
            public View(RoundRecord r)
            {
                Record = r;
                Lines = r.Lines;
                for (var i = 0; i < Lines.Count; i++)
                {
                    var key = Lines[i].Str("key");
                    if (key.Length == 0) continue;
                    if (!Index.ContainsKey(key)) Index[key] = i;
                    else Duplicates.Add(key);
                }
            }

            public RoundRecord Record { get; }
            public List<JsonObject> Lines { get; }
            public Dictionary<string, int> Index { get; } = new Dictionary<string, int>(StringComparer.Ordinal);
            public List<string> Duplicates { get; } = new List<string>();
            public JsonObject? Get(string key) => Index.TryGetValue(key, out var i) ? Lines[i] : null;
            public int At(string key) => Index.TryGetValue(key, out var i) ? i : -1;
            public int FirstOf(string type) => Lines.FindIndex(x => x.Str("type") == type);
            public JsonObject? Line(string type) { var i = FirstOf(type); return i < 0 ? null : Lines[i]; }
            public int OpBegin(string op, string label) => Lines.FindIndex(x => x.Str("type") == "op-begin" && x.Str("op") == op && x.Str("label") == label);
            public bool Ended => FirstOf("round-end") >= 0;
            public bool Observed(JsonObject? line) => line != null && line.Bool("observed") == true;
            public JsonObject? Snapshot(string loadedLabel) => Get("loaded:" + loadedLabel)?.Obj("snapshot");
            public string EntityOf(string loadedLabel) => Observed(Get("loaded:" + loadedLabel)) ? Get("loaded:" + loadedLabel)!.Str("entityId") : "";
        }

        private static bool OpFailed(JsonObject op) =>
            op.Bool("observed") == true && (op.Bool("succeeded") != true
                                            || (op.Str("op") == RoundStep.LoadScene && op.Str("outcome") != "new-copy"));

        private static bool HeaderHolds(View v, List<string> reasons)
        {
            var h = v.Line("round-header");
            if (h == null) { reasons.Add("no round header"); return false; }
            var ok = true;
            foreach (var key in new[] { "domainReloadDisabled", "targetOk", "runMatched", "headMatched", "digestsMatched" })
                if (h.Bool(key) != true) { reasons.Add("header " + key + " is not true"); ok = false; }
            var start = v.Line("round-start");
            if (start == null) { reasons.Add("no round start"); return false; }
            if (start.Long("playCount") != 1) { reasons.Add("play count " + start["playCount"]); ok = false; }
            if (start.Bool("p0") != true) { reasons.Add("P0 does not hold"); ok = false; }
            if (v.FirstOf("round-abort") >= 0) { reasons.Add("round aborted: " + v.Line("round-abort")!.Str("reason")); ok = false; }
            return ok;
        }

        private static int CountErrors(View v, int from, int to)
        {
            var n = 0;
            for (var i = Math.Max(0, from); i < Math.Min(to, v.Lines.Count); i++)
            {
                var l = v.Lines[i];
                if (l.Str("type") == "unity-log" && (l.Str("logType") == "Error" || l.Str("logType") == "Exception")) n++;
            }
            return n;
        }

        private static int FirstRegisterBegin(View v) => v.Lines.FindIndex(x => x.Str("type") == "op-begin" && x.Str("op") == RoundStep.Register);
        private static int EndOrLast(View v) => v.Ended ? v.FirstOf("round-end") : v.Lines.Count;

        // 確認点の行の items が、その時点で保持しているはずの物の列と一致するか（欠けた items を「無傷」と読まない）。
        private static bool ItemsMatch(JsonObject cp, string round) =>
            cp.Has("items") && cp.Objs("items").Select(x => x.Str("label")).SequenceEqual(LateExpected.HeldAt(round, cp.Str("name")));

        // 実体の数。参照をたどった数と列挙の数の多い方と、どの経路にも対応付けられない EntityId。
        private static (int count, List<string> unmapped)? Count(JsonObject? countsLine, string item)
        {
            var entry = countsLine?.Objs("items").FirstOrDefault(x => x.Str("item") == item);
            if (entry == null) return null;
            var reached = entry.Objs("reached").Select(x => x.Str("id")).Where(x => x.Length != 0 && x != "null").Distinct().ToList();
            var enumerated = entry.Strs("enumerated").Distinct().ToList();
            return (Math.Max(reached.Count, enumerated.Count), enumerated.Where(x => !reached.Contains(x)).ToList());
        }

        // ───── 単独の基準と対照（AC2・AC3） ─────

        private static string ExpectedVersion(string round, string label, string item)
        {
            if (item == LateExpected.SceneKeep || item == LateExpected.SharedPrefab) return LateExpected.Single;
            if (item == LateExpected.SceneLate) return LateExpected.V2;
            return round switch
            {
                LateExpected.AloneA => LateExpected.V1,
                LateExpected.AloneB => LateExpected.V2,
                LateExpected.Control => LateExpected.V2, // 実測の事実 :56-60（対照の順では、どちらの root の id からも上書きの版）
                _ => LateExpected.V1,                    // 主の round の C0・C7（AloneA の期待）
            };
        }

        /// <summary>単独の基準か対照の 1 つの record が成り立つか（成り立たない理由を返す）。</summary>
        public static List<string> Baseline(RoundRecord r)
        {
            var v = new View(r);
            var reasons = new List<string>();
            HeaderHolds(v, reasons);
            if (!v.Ended) reasons.Add("no end line");
            var required = LateExpected.RequiredKeys(r.Round);
            foreach (var key in required) if (!v.Index.ContainsKey(key)) reasons.Add("missing " + key);
            foreach (var key in v.Duplicates) reasons.Add("duplicate " + key);
            foreach (var step in LateExpected.Script(r.Round))
            {
                if (step.IsOperation)
                {
                    var op = v.Get(step.OpKey);
                    if (op == null) continue;
                    if (op.Bool("observed") != true || OpFailed(op)) reasons.Add("operation " + step.OpKey + " " + op.Str("outcome") + " " + op.Str("error"));
                    if (step.Kind == RoundStep.Register && op.Bool("identityMatched") != true) reasons.Add("identity " + step.Label);
                    if (!step.IsLoad) continue;
                    var loaded = v.Get(step.LoadedKey);
                    if (loaded == null || loaded.Bool("observed") != true) { reasons.Add("not observed " + step.Label); continue; }
                    var snapshot = loaded.Obj("snapshot");
                    var version = VersionOf(step.Item, snapshot);
                    var expected = ExpectedVersion(r.Round, step.Label, step.Item);
                    if (version != expected) reasons.Add(step.Label + " version " + version + ", expected " + expected);
                    var content = Content(step.Item, snapshot, "", out _);
                    if (content != Correct) reasons.Add(step.Label + " " + content);
                }
                else if (step.Kind == RoundStep.Checkpoint)
                {
                    var cp = v.Get(step.ObservationKey);
                    if (cp == null) continue;
                    if (cp.Bool("observed") != true) { reasons.Add(step.Label + " not observed"); continue; }
                    if (!ItemsMatch(cp, r.Round)) reasons.Add(step.Label + " items differ from the held set");
                    foreach (var item in cp.Objs("items"))
                    {
                        var broken = BrokenItems(v.Snapshot(item.Str("label")), item.Obj("snapshot"));
                        if (broken.Count != 0) reasons.Add(step.Label + " " + item.Str("label") + " broken " + string.Join(",", broken));
                    }
                }
                else if (step.Kind == RoundStep.Counts)
                {
                    var line = v.Get(step.ObservationKey);
                    if (line == null) continue;
                    if (line.Bool("observed") != true) { reasons.Add(step.Label + " counts not observed"); continue; }
                    if (r.Round == LateExpected.Control && step.Label == "K3") continue; // K3 の数は record に残すだけ（AC3）
                    foreach (var item in LateExpected.Counted)
                    {
                        var c = Count(line, item);
                        var expected = BaselineCount(r.Round, item);
                        if (c == null) { reasons.Add(step.Label + " count of " + item + " missing"); continue; }
                        if (c.Value.count != expected || c.Value.unmapped.Count != 0) reasons.Add(step.Label + " " + item + " count " + c.Value.count + " unmapped " + c.Value.unmapped.Count + ", expected " + expected);
                    }
                }
                else if (step.Kind == RoundStep.Ids)
                {
                    var ids = v.Get(step.ObservationKey);
                    if (ids == null || ids.Bool("observed") != true || ids.Bool("sceneIdsEqual") != true || ids.Bool("loadableIdsEqual") != true) reasons.Add("ids " + step.Label + " are not equal");
                }
            }
            if (r.Round == LateExpected.Control)
            {
                // K1: EditedTex は A の id からも B の id からも同じ実体（実測の事実 :56-60）。
                if (v.EntityOf("K.EditedTex@A") != v.EntityOf("K.EditedTex@B") || v.EntityOf("K.EditedTex@A").Length == 0) reasons.Add("K1 EditedTex entities differ");
            }
            var last = LastUnregister(v, r.Round);
            if (last != null && last.Long("listingCount") != 0) reasons.Add("directories remain after the final unregister");
            var errors = CountErrors(v, FirstRegisterBegin(v), EndOrLast(v));
            if (errors != 0) reasons.Add("errors " + errors);
            return reasons;
        }

        private static int BaselineCount(string round, string item) => round switch
        {
            LateExpected.AloneA => 1,
            LateExpected.AloneB => item == LateExpected.KeepTex || item == LateExpected.SharedPrefab ? 0 : 1,
            _ => item == LateExpected.KeepTex || item == LateExpected.SharedPrefab ? 1 : 2, // AC3 の K1
        };

        private static JsonObject? LastUnregister(View v, string round)
        {
            var last = LateExpected.Script(round).Last(x => x.Kind == RoundStep.Unregister);
            return v.Get(last.OpKey);
        }

        // 単独の基準と対照の process の間の一致に使う観測（EntityId の値・時刻・pid を含めない）。
        private static string BaselineSignature(RoundRecord r)
        {
            var v = new View(r);
            var parts = new List<string>();
            foreach (var step in LateExpected.Script(r.Round))
            {
                if (step.IsOperation)
                {
                    var op = v.Get(step.OpKey);
                    parts.Add(step.OpKey + "=" + (op == null ? "-" : op.Str("outcome") + "/" + op.Bool("succeeded")));
                    if (step.IsLoad)
                    {
                        var snap = v.Snapshot(step.Label);
                        parts.Add(step.Label + "=" + VersionOf(step.Item, snap) + "/" + Content(step.Item, snap, "", out _));
                    }
                }
                else if (step.Kind == RoundStep.Counts)
                {
                    var line = v.Get(step.ObservationKey);
                    parts.Add(step.Label + "=" + string.Join(",", LateExpected.Counted.Select(i => i + ":" + (Count(line, i)?.count.ToString(CultureInfo.InvariantCulture) ?? "-"))));
                }
                else if (step.Kind == RoundStep.Checkpoint)
                {
                    var cp = v.Get(step.ObservationKey);
                    parts.Add(step.Label + "=" + (cp == null ? "-" : string.Join(",", cp.Objs("items").Select(x => x.Str("label") + ":" + string.Join("+", BrokenItems(v.Snapshot(x.Str("label")), x.Obj("snapshot")))))));
                }
            }
            parts.Add("X=" + CountErrors(v, FirstRegisterBegin(v), EndOrLast(v)));
            return string.Join("|", parts);
        }

        // ───── 主の round の 1 つの record（判定の表） ─────

        /// <summary>主の round の 1 つの record を判定の表で読む。baselinesHold は単独の基準と対照、preconditionsHold は P1〜P3・P5 と digest。</summary>
        public static RecordVerdict Main(RoundRecord r, bool preconditionsHold, bool baselinesHold)
        {
            var v = new View(r);
            var verdict = new RecordVerdict { Process = r.Process, Round = r.Round };
            var keep = r.Round == LateExpected.LateKeep;
            var a = verdict.Answers;

            // ── U1 ──
            var u1 = new List<string>();
            if (!preconditionsHold) u1.Add("preconditions or first-process digests do not hold");
            HeaderHolds(v, u1);
            var regA = v.Get("op:register:A");
            var firstLoad = v.Lines.FindIndex(x => x.Str("type") == "op-begin" && (x.Str("op") == RoundStep.LoadScene || x.Str("op") == RoundStep.LoadObject));
            var regBBegin = v.OpBegin(RoundStep.Register, LateExpected.B);
            var c0 = v.At("cp:C0");
            if (regA != null && firstLoad >= 0 && v.At("op:register:A") > firstLoad) u1.Add("A was registered after the first load");
            if (regBBegin >= 0 && (c0 < 0 || regBBegin < c0)) u1.Add("B registration started before C0");
            if (regA == null || regA.Bool("observed") != true || regA.Bool("succeeded") != true) u1.Add("A registration did not succeed");
            else if (regA.Bool("identityMatched") != true) u1.Add("A root identity differs");
            var regB = v.Get("op:register:B");
            if (regB != null && regB.Bool("succeeded") == true && regB.Bool("identityMatched") != true) u1.Add("B root identity differs");
            if (!baselinesHold) u1.Add("baselines (AC2) or control (AC3) do not hold");
            if (c0 >= 0)
            {
                var cp = v.Lines[c0];
                if (cp.Bool("observed") != true) u1.Add("C0 was not observed");
                else if (!ItemsMatch(cp, r.Round)) u1.Add("C0 items differ from the held set");
                else foreach (var item in cp.Objs("items"))
                {
                    var name = item.Str("item");
                    var snap = item.Obj("snapshot");
                    var version = VersionOf(name, snap);
                    if (version != ExpectedVersion("", item.Str("label"), name) || Content(name, snap, "", out _) != Correct)
                        u1.Add("C0 " + item.Str("label") + " differs from the fixture (" + version + ")");
                }
            }
            if (u1.Count != 0) return Done(verdict, UndecidedAnswer, "U1", u1);

            // ── U2 ──
            var u2 = new List<string>();
            var multiple = v.Lines.Where(x => x.Str("type") == "op-end" && x.Str("outcome") == "multiple-new-copies").Select(x => x.Str("key")).ToList();
            foreach (var m in multiple) u2.Add("more than one new scene copy: " + m);
            if (v.Ended)
            {
                var required = LateExpected.RequiredKeys(r.Round);
                foreach (var key in required) if (!v.Index.ContainsKey(key)) u2.Add("missing " + key);
                foreach (var key in v.Duplicates) u2.Add("duplicate " + key);
                foreach (var key in v.Index.Keys.Where(k => !required.Contains(k))) u2.Add("unknown line " + key);
                var positions = required.Where(v.Index.ContainsKey).Select(v.At).ToList();
                for (var i = 1; i < positions.Count; i++) if (positions[i] < positions[i - 1]) { u2.Add("lines out of order"); break; }
                // 「観測できなかった」は、それより前に操作の失敗の行がある時だけ正しい値である。
                var failedBefore = false;
                foreach (var line in v.Lines.Where(x => x.Str("key").Length != 0))
                {
                    var observed = line.Bool("observed");
                    if (observed == null) u2.Add("no observed value in " + line.Str("key"));
                    else if (observed == false && !failedBefore) u2.Add("unobserved without a preceding failure: " + line.Str("key"));
                    if (line.Str("type") == "op-end" && OpFailed(line)) failedBefore = true;
                    if (line.Str("type") == "loaded" && observed == true && line.Bool("succeeded") != true) failedBefore = true;
                }
                foreach (var cp in v.Lines.Where(x => x.Str("type") == "checkpoint" && x.Bool("observed") == true && !ItemsMatch(x, r.Round)))
                    u2.Add("checkpoint " + cp.Str("name") + " items differ from the held set");
                foreach (var counts in v.Lines.Where(x => x.Str("type") == "counts" && x.Bool("observed") == true))
                    foreach (var item in LateExpected.Counted.Where(i => Count(counts, i) == null))
                        u2.Add("count of " + item + " missing at " + counts.Str("name"));
                var allLoadsSucceeded = v.Lines.Where(x => x.Str("type") == "op-end" && (x.Str("op") == RoundStep.LoadScene || x.Str("op") == RoundStep.LoadObject)).All(x => x.Bool("observed") == true && !OpFailed(x));
                if (allLoadsSucceeded)
                    foreach (var counts in v.Lines.Where(x => x.Str("type") == "counts" && x.Bool("observed") == true))
                        foreach (var item in LateExpected.Counted)
                            if (Count(counts, item)?.count == 0) u2.Add("count of " + item + " is 0 at " + counts.Str("key"));
            }
            if (u2.Count != 0) return Done(verdict, UndecidedAnswer, "U2", u2);

            // ── U3・U4 ──
            if (!v.Ended)
            {
                var lastLine = v.Lines.Count - 1;
                if (regBBegin < 0 || lastLine < regBBegin) return Done(verdict, Retake, "U3", new List<string> { "cut before the B registration started" });
                if (r.StoppedWhileGrowing == true) return Done(verdict, Retake, "U4", new List<string> { "stopped while the record was growing" });
            }

            // ── 各問 ──
            var preloadedTexId = v.EntityOf("L0.EditedTex@A");
            var checkpoints = keep ? new[] { "C1", "C2", "C3" } : new[] { "C1", "C5", "C6" };
            var q1 = ReadQ1(v, checkpoints);
            a["Q1"] = q1;
            var q1Intact = q1 == Intact;

            if (keep)
            {
                a["Q2.EditedTex"] = Q2(v, LateExpected.EditedTex, "L3", preloadedTexId);
                a["Q2.SceneEdit"] = Q2(v, LateExpected.SceneEdit, "L3", preloadedTexId);
                var l5 = v.Get("loaded:L5.EditedTex@A");
                a["L5.version"] = v.Observed(l5) && l5!.Bool("succeeded") == true ? VersionOf(LateExpected.EditedTex, l5.Obj("snapshot")) : Unobserved;
            }

            var q3Labels = LateExpected.Script(r.Round).Where(x => x.IsLoad && x.Group == LateExpected.AfterB).Select(x => x.Label).ToList();
            a["Q3"] = ReadQ3(v, q3Labels, keep ? new[] { "C1", "C2" } : new[] { "C1" }, preloadedTexId, out var q3Overlay, out var q3Resolved);
            if (q3Resolved) a["Q3.note"] = ResolvedToPreloaded;
            if (q3Overlay) a["Q3.overlayOnlyMissingOnly"] = true;
            if (keep) a["Q4"] = ReadQ4(v);

            List<string>? q5 = null;
            if (!keep)
            {
                q5 = q1Intact ? ReadQ5(v) : new List<string> { NotRead };
                a["Q5"] = q5.Cast<object?>().ToList();
            }
            var q5Intact = q5 != null && q5.Count == 1 && q5[0] == Intact;

            // X の数える段。
            var from = FirstRegisterBegin(v);
            var to = EndOrLast(v);
            var midUnregister = keep ? -1 : v.OpBegin(RoundStep.Unregister, LateExpected.B);
            if (!keep && !q5Intact && midUnregister >= 0) to = midUnregister;
            var x = CountErrors(v, from, to);
            a["X"] = (long)x;
            a["X.all"] = (long)CountErrors(v, 0, v.Lines.Count);

            // ── T ──
            var rows = new List<(string row, int answer, string why)>();
            foreach (var failure in OperationFailures(v, r.Round, q5Intact)) rows.Add(("T1", 3, failure));
            if (!v.Ended) rows.Add(("T2", 3, "no end line; stopped " + StoppedWhere(v)));
            if (q1 is string s1 && s1.StartsWith(Broken, StringComparison.Ordinal)) rows.Add(("T3", 3, s1));
            if (keep && (a.Str("Q2.EditedTex") == Nonviable || a.Str("Q2.SceneEdit") == Nonviable)) rows.Add(("T4", 3, "Q2 nonviable"));
            if (a.Str("Q3").StartsWith(Wrong, StringComparison.Ordinal)) rows.Add(("T5", 3, a.Str("Q3")));
            if (keep && a.Str("Q4").StartsWith(Exceeds, StringComparison.Ordinal)) rows.Add(("T6", 3, a.Str("Q4")));
            if (x >= 1) rows.Add(("T7", 3, "errors " + x));
            if (!keep && q1Intact && q5 != null && q5.Any(y => y.StartsWith(Broken, StringComparison.Ordinal) || y.StartsWith(CannotUnregister, StringComparison.Ordinal) || y.StartsWith(NotBackToA, StringComparison.Ordinal)))
                rows.Add(("T8", 2, string.Join("; ", q5)));
            verdict.Signature = MainSignature(v, r.Round, a);
            if (rows.Count == 0) return Done(verdict, "1", "", new List<string>());
            var worst = rows.Max(y => y.answer);
            verdict.Rows.AddRange(rows.Select(y => y.row));
            return Done(verdict, worst.ToString(CultureInfo.InvariantCulture), "", rows.Select(y => y.row + ": " + y.why).ToList());
        }

        private static RecordVerdict Done(RecordVerdict v, string answer, string row, List<string> reasons)
        {
            v.Answer = answer;
            if (row.Length != 0) v.Rows.Add(row);
            v.Reasons.AddRange(reasons);
            return v;
        }

        // T2 の止まった所（HANDOFF §2.5 の T2 の段落）。round の code は操作の前に op-begin、確認点・計数・id の読みの前に read-begin、
        // 読みの中の native の root の取得の前後に native-begin と native-end を書く（LateRounds）。最後の行が op-begin か native-begin なら
        // native の呼び出しの中、それ以外の行なら harness の待ちか確認点の読みの中と読む。
        // round の test の Timeout で止まった時は、round の後に Finish が log の捕捉の終わり（溜まった unity-log と log-capture）、
        // process-aftercare、process-end を書くので、それらを飛ばした最後の行で読む。
        private static string StoppedWhere(View v)
        {
            var i = v.Lines.Count - 1;
            while (i >= 0 && (v.Lines[i].Str("type") == "process-end" || v.Lines[i].Str("type") == "process-aftercare")) i--;
            if (i >= 0 && v.Lines[i].Str("type") == "log-capture" && v.Lines[i].Bool("subscribed") == false)
            {
                i--;
                while (i >= 0 && v.Lines[i].Str("type") == "unity-log") i--;
            }
            if (i < 0) return "indistinguishable";
            var last = v.Lines[i];
            switch (last.Str("type"))
            {
                case "op-begin": return "inside the native call " + last.Str("op") + ":" + last.Str("label");
                case "native-begin": return "inside the native call " + last.Str("call") + " (in " + last.Str("in") + ")";
                case "read-begin": return "in a harness wait or a checkpoint read (read " + last.Str("read") + ":" + last.Str("name") + ")";
                case "": return "indistinguishable";
                default: return "in a harness wait or a checkpoint read (" + last.Str("type") + ")";
            }
        }

        private static object ReadQ1(View v, IEnumerable<string> checkpoints)
        {
            var broken = new List<string>();
            var unobserved = new List<string>();
            foreach (var name in checkpoints)
            {
                var cp = v.Get("cp:" + name);
                if (cp == null || cp.Bool("observed") != true) { unobserved.Add(name + (cp == null ? " (no line)" : " (after " + cp.Str("unobservedAfter") + ")")); continue; }
                if (!ItemsMatch(cp, v.Record.Round)) { unobserved.Add(name + " (items differ from the held set)"); continue; }
                foreach (var item in cp.Objs("items").Where(i => i.Str("group") == LateExpected.Preloaded))
                {
                    var b = BrokenItems(v.Snapshot(item.Str("label")), item.Obj("snapshot"));
                    if (b.Count != 0) broken.Add(name + " " + item.Str("label") + " " + string.Join(",", b));
                }
            }
            if (broken.Count != 0) return Broken + ": " + string.Join("; ", broken);
            if (unobserved.Count != 0) return Unobserved + ": " + string.Join("; ", unobserved);
            return Intact;
        }

        // Q2 の分類（HANDOFF §2.5）。A の root → B の root の固定の順の観測。
        private static string Q2(View v, string item, string prefix, string preloadedTexId)
        {
            var aLine = v.Get("loaded:" + prefix + "." + item + "@A");
            var bLine = v.Get("loaded:" + prefix + "." + item + "@B");
            (bool observed, bool ok, string version, bool preloaded) Read(JsonObject? l)
            {
                if (l == null || l.Bool("observed") != true) return (false, false, "", false);
                if (l.Bool("succeeded") != true) return (true, false, LateExpected.NoVersion, false);
                var version = VersionOf(item, l.Obj("snapshot"));
                var preloaded = item == LateExpected.EditedTex ? version == LateExpected.V1 && l.Str("entityId") == preloadedTexId && preloadedTexId.Length != 0 : version == LateExpected.V1;
                return (true, true, version, preloaded);
            }
            var av = Read(aLine);
            var bv = Read(bLine);
            bool BNonviable() => !bv.ok || bv.version == LateExpected.NoVersion || (item == LateExpected.EditedTex && bv.version == LateExpected.V1 && !bv.preloaded);
            if (!av.observed || !bv.observed) return bv.observed && BNonviable() ? Nonviable : Unobserved;
            if (BNonviable()) return Nonviable;
            if (bv.version == LateExpected.V1) return PreloadedReturned;
            if (!av.ok || av.version == LateExpected.NoVersion) return Nonviable;
            if (av.version == LateExpected.V2) return LaterWins;
            return Split + (item == LateExpected.EditedTex ? (av.preloaded ? " (A: preloaded)" : " (A: new entity)") : "");
        }

        private static string ReadQ3(View v, IEnumerable<string> labels, IEnumerable<string> prefabCheckpoints, string preloadedTexId, out bool overlayOnly, out bool resolved)
        {
            overlayOnly = false;
            var anyResolved = false;
            var wrong = new List<string>();
            var unobserved = new List<string>();
            var overlayCount = 0;
            void Read(string label, string item, JsonObject? snapshot)
            {
                var c = Content(item, snapshot, preloadedTexId, out var oo);
                if (c == ResolvedToPreloaded) { anyResolved = true; return; }
                if (c == Correct) return;
                wrong.Add(label + " " + c);
                if (oo) overlayCount++;
            }
            foreach (var label in labels)
            {
                var l = v.Get("loaded:" + label);
                if (l == null || l.Bool("observed") != true) { unobserved.Add(label); continue; }
                if (l.Bool("succeeded") != true) continue; // load の失敗は T1 が扱う
                Read(label, l.Str("item"), l.Obj("snapshot"));
            }
            foreach (var name in prefabCheckpoints)
            {
                var cp = v.Get("cp:" + name);
                if (cp == null || cp.Bool("observed") != true || !ItemsMatch(cp, v.Record.Round)) { unobserved.Add(name); continue; }
                foreach (var item in cp.Objs("items").Where(i => i.Str("item") == LateExpected.SharedPrefab))
                    Read(name + " " + item.Str("label"), LateExpected.SharedPrefab, item.Obj("snapshot"));
            }
            resolved = anyResolved;
            if (wrong.Count != 0)
            {
                overlayOnly = overlayCount == wrong.Count;
                return Wrong + ": " + string.Join("; ", wrong);
            }
            return unobserved.Count != 0 ? Unobserved + ": " + string.Join(", ", unobserved) : Correct;
        }

        // Q4 の上限（HANDOFF §2.5。LateKeep の C2 の操作の列を正とする）。
        private static int Limit(string item) => item switch
        {
            LateExpected.EditedTex => 3,
            LateExpected.KeepTex or LateExpected.SharedPrefab => 1,
            _ => 2,
        };

        private static string ReadQ4(View v)
        {
            var line = v.Get("counts:C2");
            if (line == null || line.Bool("observed") != true) return Unobserved;
            var over = new List<string>();
            foreach (var item in LateExpected.Counted)
            {
                var c = Count(line, item);
                if (c == null) return Unobserved + ": no count of " + item;
                if (c.Value.unmapped.Count != 0 || c.Value.count > Limit(item)) over.Add(item + "=" + c.Value.count + (c.Value.unmapped.Count != 0 ? " unmapped " + c.Value.unmapped.Count : ""));
            }
            return over.Count == 0 ? Fits : Exceeds + ": " + string.Join(", ", over);
        }

        private static List<string> ReadQ5(View v)
        {
            var r = new List<string>();
            var unregister = v.Get("op:unregister:B");
            var unobserved = false;
            if (unregister == null || unregister.Bool("observed") != true) return new List<string> { Unobserved + ": the B unregister" };
            if (unregister.Bool("succeeded") != true) r.Add(CannotUnregister + ": " + unregister.Str("error"));
            else
            {
                var listing = unregister.Objs("listing").ToList();
                if (listing.Any(x => x.Str("buildName") == LateExpected.BuildName(LateExpected.B) || x.Strs("roots").Contains(LateExpected.BuildName(LateExpected.B))))
                    r.Add(CannotUnregister + ": the B handle remains listed");
                var aHandles = listing.Where(x => x.Str("buildName") == LateExpected.BuildName(LateExpected.A)).ToList();
                if (aHandles.Count != 1 || !aHandles[0].Strs("roots").SequenceEqual(new[] { LateExpected.BuildName(LateExpected.A) }))
                    r.Add(NotBackToA + ": the A handle is missing or has another root");
            }
            var c4 = v.Get("cp:C4");
            if (c4 == null || c4.Bool("observed") != true || !ItemsMatch(c4, v.Record.Round)) unobserved = true;
            else
            {
                foreach (var group in new[] { LateExpected.Preloaded, LateExpected.AfterB })
                {
                    var broken = c4.Objs("items").Where(i => i.Str("group") == group)
                        .Select(i => (i.Str("label"), BrokenItems(v.Snapshot(i.Str("label")), i.Obj("snapshot")))).Where(x => x.Item2.Count != 0)
                        .Select(x => x.Item1 + " " + string.Join(",", x.Item2)).ToList();
                    if (broken.Count != 0) r.Add(Broken + " (" + group + "): " + string.Join("; ", broken));
                }
            }
            foreach (var (label, item) in new[] { ("P.SceneEdit@A", LateExpected.SceneEdit), ("P.EditedTex@A", LateExpected.EditedTex) })
            {
                var l = v.Get("loaded:" + label);
                if (l == null || l.Bool("observed") != true) { unobserved = true; continue; }
                if (l.Bool("succeeded") != true) { r.Add(NotBackToA + ": " + label + " load failed"); continue; }
                var snapshot = l.Obj("snapshot");
                var version = VersionOf(item, snapshot);
                if (version != LateExpected.V1) { r.Add(NotBackToA + ": " + label + " is " + version); continue; }
                var content = Content(item, snapshot, "", out _);
                if (content != Correct) r.Add(NotBackToA + ": " + label + " " + content);
            }
            // 観測できなかった物は無傷・正しいに数えず、外れと並べて書く（HANDOFF §5 の S-3）。
            if (unobserved) r.Add(Unobserved + " (after the B unregister)");
            return r.Count != 0 ? r : new List<string> { Intact };
        }

        // T1 の操作の失敗（HANDOFF §2.5 の T1）。B の登録とその後の操作。LateDrop の途中の B の解除そのもの・C7 の load し直しと、
        // Q5 が無傷でない時の途中の B の解除より後の操作は除く。終わりの解除の後の一覧が 0 件でない時も解除の失敗。
        private static IEnumerable<string> OperationFailures(View v, string round, bool q5Intact)
        {
            var script = LateExpected.Script(round);
            var registerB = script.ToList().FindIndex(x => x.Kind == RoundStep.Register && x.Directory == LateExpected.B);
            var midUnregister = round == LateExpected.LateDrop ? script.ToList().FindIndex(x => x.Kind == RoundStep.Unregister && x.Directory == LateExpected.B) : -1;
            var lastUnregister = script.ToList().FindLastIndex(x => x.Kind == RoundStep.Unregister);
            if (registerB < 0) yield break;
            for (var i = registerB; i < script.Count; i++)
            {
                var step = script[i];
                if (!step.IsOperation) continue;
                if (i == midUnregister || step.Group == LateExpected.AfterUnregister) continue;
                if (midUnregister >= 0 && i > midUnregister && !q5Intact) continue;
                var op = v.Get(step.OpKey);
                if (op == null) continue;
                if (OpFailed(op)) yield return step.OpKey + " " + op.Str("outcome") + " " + op.Str("error");
                else if (i == lastUnregister && op.Bool("observed") == true && op.Long("listingCount") != 0) yield return step.OpKey + " left " + op["listingCount"] + " directories";
            }
        }

        private static string MainSignature(View v, string round, JsonObject answers)
        {
            var parts = new List<string>();
            foreach (var key in new[] { "Q1", "Q2.EditedTex", "Q2.SceneEdit", "L5.version", "Q3", "Q4", "Q5", "X" })
                if (answers.Has(key)) parts.Add(key + "=" + LateJson.Write(answers[key]));
            parts.Add(BaselineSignature(v.Record));
            return string.Join("|", parts);
        }

        // ───── 全体（スパイクの答え） ─────

        /// <summary>
        /// 第 1 process の facts と全ての round の record から、スパイクの答えを決める。process の名前は "&lt;case&gt;.a&lt;試行&gt;" の形で、
        /// 同じ case の試行は U3・U4 の時だけ 1 回取り直す（HANDOFF §2.5 の「試行の採否」のうち、record から読める部分だけ）。
        /// </summary>
        public static LateJudgement Judge(JsonObject? firstFacts, IReadOnlyList<RoundRecord> records)
        {
            var j = new LateJudgement();
            var pre = LatePreconditions.Check(firstFacts);
            j.Reasons.AddRange(pre);
            var preconditionsHold = pre.Count == 0;

            var byCase = records.GroupBy(r => CaseOf(r.Process)).ToDictionary(g => g.Key, g => g.OrderBy(r => AttemptOf(r.Process)).ToList());
            var baselinesHold = true;
            foreach (var round in LateExpected.BaselineRounds)
            {
                var chosen = byCase.Where(x => x.Value[0].Round == round).Select(x => x.Value[0]).ToList();
                if (chosen.Count != LateExpected.ProcessesPerRound) { baselinesHold = false; j.Reasons.Add(round + ": " + chosen.Count + " processes"); }
                foreach (var r in chosen)
                {
                    var reasons = Baseline(r);
                    if (reasons.Count != 0) { baselinesHold = false; j.Reasons.Add(r.Process + ": " + string.Join("; ", reasons)); }
                }
                if (chosen.Select(BaselineSignature).Distinct().Count() > 1) { baselinesHold = false; j.Reasons.Add(round + ": observations differ between processes"); }
            }

            var undecided = false;
            foreach (var round in LateExpected.MainRounds)
            {
                var adopted = new List<RecordVerdict>();
                foreach (var attempts in byCase.Values.Where(x => x[0].Round == round))
                {
                    RecordVerdict? taken = null;
                    foreach (var r in attempts.Take(2))
                    {
                        var verdict = Main(r, preconditionsHold, baselinesHold);
                        j.Records.Add(verdict);
                        if (verdict.Answer == Retake) continue;
                        taken = verdict;
                        break;
                    }
                    if (taken == null) { undecided = true; j.Reasons.Add(CaseOf(attempts[0].Process) + ": no adoptable attempt (U3/U4 twice)"); continue; }
                    adopted.Add(taken);
                }
                if (adopted.Count != LateExpected.ProcessesPerRound) { undecided = true; j.Reasons.Add(round + ": " + adopted.Count + " adopted records"); }
                if (adopted.Any(x => x.Answer == UndecidedAnswer)) undecided = true;
                if (adopted.Select(x => x.Signature).Distinct().Count() > 1)
                    j.Marks.Add(round + ": observations differ between processes: " + string.Join(" || ", adopted.Select(x => x.Process + " " + x.Signature)));
                if (!undecided && adopted.Count > 0)
                    j.Spike = new[] { j.Spike }.Concat(adopted.Select(x => x.Answer)).Where(x => x.Length != 0).Max() ?? "";
            }
            j.Outcome = undecided ? Undecided : Go;
            if (undecided) j.Spike = "";
            return j;
        }

        public static string CaseOf(string process) { var i = process.LastIndexOf(".a", StringComparison.Ordinal); return i < 0 ? process : process.Substring(0, i); }

        public static int AttemptOf(string process)
        {
            var i = process.LastIndexOf(".a", StringComparison.Ordinal);
            return i >= 0 && int.TryParse(process.Substring(i + 2), NumberStyles.Integer, CultureInfo.InvariantCulture, out var n) ? n : 0;
        }
    }
}
