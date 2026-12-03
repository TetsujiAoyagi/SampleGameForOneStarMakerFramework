#nullable enable

using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

// 同じ revision の単位を Play の途中に足すスパイク（docs/handoff/CONTENT_UNIT_APPEND_SPIKE.md）の、fixture の定義、round の操作の列、
// record の JSON、補助の判定の写像。入力は record の行（文字列・数値・真偽）だけで、Unity の型も製品の型も受け取らない。
// 語と判定の表は HANDOFF §2 で実測の前に凍結したもので、ここで意味を変えない。判定 C は record の観測の行から自分で読み、
// この出力は補助である（HANDOFF §2.2 の (k)、§5）。実験の code で、Phase D で git 履歴へ退避して削除する。
namespace OneStarMaker.Tests.Editor.Spikes.UnitAppend
{
    // ───── record の JSON（書くのは round と第 1 process、読むのは判定と単体 test。S4-4a の harness と同じ形） ─────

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

    internal static class UnitJson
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

    /// <summary>Renderer の 1 つの slot の期待: material の名前、その shader の Object の名前、mainTexture の物。</summary>
    internal sealed class MaterialExpectation
    {
        public MaterialExpectation(string material, string shader, string texture) { Material = material; Shader = shader; Texture = texture; }
        public string Material { get; }
        public string Shader { get; }
        public string Texture { get; }
    }

    /// <summary>Scene 1 つの期待（root の GameObject の名前、probe の列、material の列、ProbeBoth の _state が StateSo を指すか）。</summary>
    internal sealed class SceneExpectation
    {
        public SceneExpectation(string rootName, ProbeExpectation[] probes, MaterialExpectation[] materials, bool hasState)
        {
            RootName = rootName; Probes = probes; Materials = materials; HasState = hasState;
        }
        public string RootName { get; }
        public IReadOnlyList<ProbeExpectation> Probes { get; }
        public IReadOnlyList<MaterialExpectation> Materials { get; }
        public bool HasState { get; }
    }

    internal static class UnitExpected
    {
        // 単位（HANDOFF §2.1.1）。O2 は O の出力を bytes のまま写した directory で、root の BuildIdentity は O と同じ。
        public const string U1 = "U1", U1d = "U1d", U2 = "U2", U3 = "U3", K = "K", O = "O", O2 = "O2";
        public static readonly string[] Built = { U1, U1d, U2, U3, K, O };
        public static readonly string[] Directories = { U1, U1d, U2, U3, K, O, O2 };
        public const string BuildPrefix = "unit-";
        public static string BuildName(string directory) => BuildPrefix + directory;
        public static string IdentityOf(string directory) => directory == O2 ? BuildName(O) : BuildName(directory);

        public const string ProbeNamespace = "OneStarMaker.Tests.Spikes.OverlayProbes";
        public const string BaseOnly = ProbeNamespace + ".ProbeBaseOnly", OverlayOnly = ProbeNamespace + ".ProbeOverlayOnly",
            Both = ProbeNamespace + ".ProbeBoth", State = ProbeNamespace + ".ProbeState";
        public static readonly string[] FixedComponents = { "UnityEngine.Transform", "UnityEngine.MeshFilter", "UnityEngine.MeshRenderer" };

        // 物の名前（root の logical key と、Play 中に列挙する Object.name）。shader の Object.name は shader の source の名前。
        public const string SceneU1 = "SceneU1", SceneU2 = "SceneU2", SceneU1d = "SceneU1d", SceneU3 = "SceneU3",
            SharedShader = "SharedShader", U3Shader = "U3Shader", SharedTex = "SharedTex", EditTex = "EditTex", U1Tex = "U1Tex", U2Tex = "U2Tex",
            U3Tex = "U3Tex", KeyTex = "KeyTex", SharedMat = "SharedMat", EditMat = "EditMat", U1Mat = "U1Mat", U2Mat = "U2Mat", U3Mat = "U3Mat",
            StateSo = "StateSo";
        public const string SharedShaderName = "OsmSpikeUnit/SharedShader", U3ShaderName = "OsmSpikeUnit/U3Shader";
        public const string U1Root = "U1Root", U2Root = "U2Root", U1dRoot = "U1dRoot", U3Root = "U3Root";
        public static readonly string[] RootObjectNames = { U1Root, U2Root, U1dRoot, U3Root };
        public static readonly string[] Scenes = { SceneU1, SceneU2, SceneU1d, SceneU3 };
        public static bool IsScene(string item) => Scenes.Contains(item);
        public static readonly string[] Textures = { SharedTex, EditTex, U1Tex, U2Tex, U3Tex, KeyTex };
        public static readonly string[] Materials = { SharedMat, EditMat, U1Mat, U2Mat, U3Mat };

        public const string StateTag = "state";
        public const int StateValue = 700;
        // round の code が L0 の後に 1 回だけ StateSo の _runtime に書く値（HANDOFF §2.2）。
        public const int Written = 41;

        // 版（HANDOFF §2.5 の観測の値）。S / O は EditTex の 2 つの色、他はどの版でもない pixel、読めないは pixel を読めない、
        // 失敗は load が例外か null。EditTex 以外の texture は fixture の色なら Single。
        public const string VS = "S", VO = "O", VOther = "other", VUnreadable = "unreadable", VFailed = "failed", Single = "";

        // 実体を数える物（HANDOFF §2.1「実体の数」、AC2・AC3）。
        public static readonly string[] Counted = { SharedMat, EditMat, U1Mat, U2Mat, U3Mat, SharedTex, EditTex, U1Tex, U2Tex, U3Tex, KeyTex, SharedShader, U3Shader, StateSo };

        public static IReadOnlyList<string> RootEntries(string directory) => directory switch
        {
            U1 => new[] { SceneU1, SharedMat, EditTex, StateSo },
            U2 => new[] { SceneU2, SharedMat, EditTex, StateSo },
            U1d => new[] { SceneU1d },
            U3 => new[] { SceneU3 },
            K => new[] { KeyTex, StateSo },
            O or O2 => new[] { EditTex, SceneU1 },
            _ => throw new ArgumentException("No root entries for " + directory),
        };

        public static SceneExpectation SceneOf(string item)
        {
            MaterialExpectation M(string mat, string tex) => new MaterialExpectation(mat, mat == U3Mat ? U3ShaderName : SharedShaderName, tex);
            ProbeExpectation P(string type, string tag, int value) => new ProbeExpectation(type, tag, value);
            return item switch
            {
                SceneU1 => new SceneExpectation(U1Root, new[] { P(BaseOnly, "u1.baseOnly", 101), P(Both, "u1.both", 102) },
                    new[] { M(SharedMat, SharedTex), M(EditMat, EditTex), M(U1Mat, U1Tex) }, true),
                SceneU2 => new SceneExpectation(U2Root, new[] { P(OverlayOnly, "u2.overlayOnly", 201), P(Both, "u2.both", 202) },
                    new[] { M(SharedMat, SharedTex), M(EditMat, EditTex), M(U2Mat, U2Tex) }, true),
                SceneU1d => new SceneExpectation(U1dRoot, new[] { P(BaseOnly, "u1d.baseOnly", 111), P(Both, "u1d.both", 112) },
                    new[] { M(SharedMat, SharedTex), M(EditMat, EditTex), M(U1Mat, U1Tex) }, false),
                SceneU3 => new SceneExpectation(U3Root, new[] { P(Both, "u3.both", 302) }, new[] { M(U3Mat, U3Tex) }, false),
                _ => throw new ArgumentException("No scene " + item),
            };
        }

        /// <summary>material の mainTexture の物（material の名前から）。</summary>
        public static string TextureOfMaterial(string material) => material switch
        {
            SharedMat => SharedTex, EditMat => EditTex, U1Mat => U1Tex, U2Mat => U2Tex, U3Mat => U3Tex,
            _ => throw new ArgumentException("No material " + material),
        };

        public const int PatternSize = 16, SolidSize = 8;

        /// <summary>8×8 単色の texture の色。EditTex は S の状態と O の状態の 2 つ（HANDOFF §2.1.1）。</summary>
        public static byte[] SolidColor(string texture, string version = VS) => texture switch
        {
            EditTex => version == VO ? new byte[] { 40, 200, 200, 255 } : new byte[] { 200, 40, 40, 255 },
            U1Tex => new byte[] { 40, 200, 40, 255 },
            U2Tex => new byte[] { 40, 40, 200, 255 },
            U3Tex => new byte[] { 200, 200, 40, 255 },
            KeyTex => new byte[] { 120, 120, 120, 255 },
            _ => throw new ArgumentException("No solid texture " + texture),
        };

        // SharedTex は S4-4a と同じ式（variant 1）。pixel (x, y) は (16x, 16y+64, 97, 255) の各成分を 256 で割った余り。
        public static byte[] PatternPixel(int variant, int x, int y) =>
            new[] { (byte)(x * 16), (byte)(y * 16 + variant * 64), (byte)(variant * 97), (byte)255 };

        /// <summary>texture の全 pixel を GetPixels32 の順（index は y×幅+x）に RGBA で並べた bytes の sha256。</summary>
        public static string TextureSha(string texture, string version = VS)
        {
            int size;
            Func<int, int, byte[]> pixel;
            if (texture == SharedTex) { size = PatternSize; pixel = (x, y) => PatternPixel(1, x, y); }
            else { size = SolidSize; var c = SolidColor(texture, version); pixel = (x, y) => c; }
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

        /// <summary>pixel の sha256（または round の code が書いた読めない理由）から、その texture の版を読む。</summary>
        public static string VersionOfPixels(string texture, string pixels)
        {
            if (pixels.Length == 0 || pixels == "null") return VFailed;
            if (pixels.StartsWith("unreadable", StringComparison.Ordinal)) return VUnreadable;
            if (texture == EditTex) return pixels == TextureSha(EditTex, VS) ? VS : pixels == TextureSha(EditTex, VO) ? VO : VOther;
            return pixels == TextureSha(texture) ? Single : VOther;
        }

        // ───── round と操作の列（HANDOFF §2.2 の表。round の code はこの列をそのまま実行し、判定は record の行の順をこの列と照合する） ─────

        public const string AloneU1 = "AloneU1", AloneU2 = "AloneU2", AloneU3 = "AloneU3", PreU = "PreU", LateU = "LateU",
            LateDisjoint = "LateDisjoint", LateOverlay = "LateOverlay", LateOverlayRestack = "LateOverlayRestack";
        public static readonly string[] Rounds = { AloneU1, AloneU2, AloneU3, PreU, LateU, LateDisjoint, LateOverlay, LateOverlayRestack };
        public static readonly string[] MainRounds = { LateU, LateDisjoint, LateOverlay, LateOverlayRestack };
        public const int ProcessesPerRound = 3;

        // 物の載せた時点の区分。preloaded は足す登録の前に載せた物（既載）、afterAdd は足した後（L1・L2）、afterRestack は O2 の後（L3）。
        public const string Base = "base", Preloaded = "preloaded", AfterAdd = "afterAdd", AfterRestack = "afterRestack";

        /// <summary>round で「足す」directory（無い round は空）。</summary>
        public static string AddedOf(string round) => round switch
        {
            LateU or LateOverlay or LateOverlayRestack => U2,
            LateDisjoint => U3,
            _ => "",
        };

        public static IReadOnlyList<RoundStep> Script(string round)
        {
            var s = new List<RoundStep>();
            void Reg(string d) => s.Add(new RoundStep(RoundStep.Register, d, d, "", ""));
            void Unreg(string d) => s.Add(new RoundStep(RoundStep.Unregister, d, d, "", ""));
            void Load(string prefix, string item, string d, string group) =>
                s.Add(new RoundStep(IsScene(item) ? RoundStep.LoadScene : RoundStep.LoadObject, prefix + "." + item + "@" + d, d, item, group));
            void Write(string label) => s.Add(new RoundStep(RoundStep.WriteRuntime, label, "", StateSo, ""));
            void Unload(string label) => s.Add(new RoundStep(RoundStep.UnloadScene, label, "", "", ""));
            void Release(string label) => s.Add(new RoundStep(RoundStep.Release, label, "", "", ""));
            void Drop(string label) => s.Add(new RoundStep(RoundStep.DropAll, label, "", "", ""));
            void Unused(string label) => s.Add(new RoundStep(RoundStep.UnloadUnused, label, "", "", ""));
            void Check(string name) => s.Add(new RoundStep(RoundStep.Checkpoint, name, "", "", ""));
            void Count(string name) => s.Add(new RoundStep(RoundStep.Counts, name, "", "", ""));
            void Alone(string d, string scene)
            {
                Reg(d);
                Load("S", scene, d, Base); Load("S", SharedMat, d, Base); Load("S", EditTex, d, Base); Load("S", StateSo, d, Base);
                Write("S." + StateSo + "@" + d);
                // 単独の基準: 書いた後に同じ root からもう一度 Loadable で引き、別の要求から 41 が読めるか（AC2）。
                Load("R", StateSo, d, Base);
                Check("S1"); Count("S1"); Drop("D1"); Unreg(d);
            }
            // PreU と LateU は、U2 の登録の時点の他は同じ操作の列（HANDOFF §2.2、外部計画レビューの P1-2）。
            void Shared(bool late)
            {
                Reg(U1);
                if (!late) Reg(U2);
                Load("L0", SceneU1, U1, Preloaded); Load("L0", SharedMat, U1, Preloaded); Load("L0", EditTex, U1, Preloaded); Load("L0", StateSo, U1, Preloaded);
                Write("L0." + StateSo + "@" + U1);
                Check("C0");
                if (late) Reg(U2);
                Check("C1");
                Load("L1", SceneU2, U2, AfterAdd); Load("L1", SharedMat, U1, AfterAdd); Load("L1", SharedMat, U2, AfterAdd);
                Load("L1", EditTex, U1, AfterAdd); Load("L1", EditTex, U2, AfterAdd); Load("L1", StateSo, U1, AfterAdd); Load("L1", StateSo, U2, AfterAdd);
                Load("L1", SceneU1, U1, AfterAdd);
                Check("C2"); Count("C2");
                // L2: L1 の物だけを離し（L0 の物は保持したまま）、UnloadUnusedAssets の後に StateSo を U2 の root から引き直す。
                Unload("L1.SceneU2@U2"); Unload("L1.SceneU1@U1");
                foreach (var label in new[] { "L1.SharedMat@U1", "L1.SharedMat@U2", "L1.EditTex@U1", "L1.EditTex@U2", "L1.StateSo@U1", "L1.StateSo@U2" }) Release(label);
                Unused("L2");
                Load("L2", StateSo, U2, AfterAdd);
                Check("C3");
                Drop("D1"); Unreg(U2); Unreg(U1);
            }
            void OverlayFront()
            {
                Reg(U1); Reg(O);
                Load("L0", SceneU1, U1, Preloaded); Load("L0", EditTex, U1, Preloaded); Load("L0", EditTex, O, Preloaded);
                Check("C0");
                Reg(U2);
                Check("C1");
                Load("L1", EditTex, U1, AfterAdd); Load("L1", EditTex, O, AfterAdd); Load("L1", EditTex, U2, AfterAdd);
                Load("L1", SceneU1, U1, AfterAdd); Load("L1", SceneU2, U2, AfterAdd);
                Check("C2");
            }

            switch (round)
            {
                case AloneU1: Alone(U1, SceneU1); break;
                case AloneU2: Alone(U2, SceneU2); break;
                case AloneU3:
                    Reg(U3); Load("S", SceneU3, U3, Base); Check("S1"); Count("S1"); Drop("D1"); Unreg(U3);
                    break;
                case PreU: Shared(false); break;
                case LateU: Shared(true); break;
                case LateDisjoint:
                    Reg(K); Reg(U1d);
                    Load("L0", SceneU1d, U1d, Preloaded); Load("L0", KeyTex, K, Preloaded); Load("L0", StateSo, K, Preloaded);
                    Write("L0." + StateSo + "@" + K);
                    Check("C0");
                    Reg(U3);
                    Check("C1");
                    Load("L1", SceneU3, U3, AfterAdd); Load("L1", SceneU1d, U1d, AfterAdd); Load("L1", KeyTex, K, AfterAdd); Load("L1", StateSo, K, AfterAdd);
                    Check("C2");
                    Drop("D1"); Unreg(U3); Unreg(U1d); Unreg(K);
                    break;
                case LateOverlay:
                    OverlayFront();
                    Drop("D1"); Unreg(U2); Unreg(O); Unreg(U1);
                    break;
                case LateOverlayRestack:
                    OverlayFront();
                    Reg(O2);
                    Check("C4");
                    Load("L3", EditTex, U1, AfterRestack); Load("L3", EditTex, O, AfterRestack); Load("L3", EditTex, U2, AfterRestack);
                    Load("L3", EditTex, O2, AfterRestack); Load("L3", SceneU1, U1, AfterRestack);
                    Check("C5");
                    Drop("D1"); Unreg(O2); Unreg(U2); Unreg(O); Unreg(U1);
                    break;
                default: throw new ArgumentException("Unknown round " + round);
            }
            return s;
        }

        /// <summary>終了行のある record が持たなければならない観測の行の key の列（HANDOFF §2.5 の U2）。</summary>
        public static IReadOnlyList<string> RequiredKeys(string round) => Script(round).SelectMany(x => x.Keys).ToList();

        /// <summary>
        /// 確認点で保持しているはずの物の label（載せた順）。確認点の行の items がこの列と違えば、欠けた値で「無傷」と読まないよう
        /// 未知の値として扱う（HANDOFF §2.5 の U2）。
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

        /// <summary>単独の基準の round で、物ごとに期待する実体の数（AC2: 載せた物ごとに 1、載せていない物は 0）。</summary>
        public static int AloneCount(string round, string item) => round switch
        {
            AloneU1 => new[] { SharedMat, EditMat, U1Mat, SharedTex, EditTex, U1Tex, SharedShader, StateSo }.Contains(item) ? 1 : 0,
            AloneU2 => new[] { SharedMat, EditMat, U2Mat, SharedTex, EditTex, U2Tex, SharedShader, StateSo }.Contains(item) ? 1 : 0,
            AloneU3 => new[] { U3Mat, U3Tex, U3Shader }.Contains(item) ? 1 : 0,
            _ => throw new ArgumentException("No alone counts for " + round),
        };
    }

    /// <summary>round の 1 つの操作か観測。Label は record の key に使う（"L1.EditTex@U2" の形。登録は directory の名前）。</summary>
    internal sealed class RoundStep
    {
        public const string Register = "register", Unregister = "unregister", LoadScene = "load-scene", LoadObject = "load-object",
            WriteRuntime = "write-runtime", UnloadScene = "unload-scene", Release = "release", DropAll = "drop-all", UnloadUnused = "unload-unused",
            Checkpoint = "checkpoint", Counts = "counts";

        public RoundStep(string kind, string label, string directory, string item, string group)
        {
            Kind = kind; Label = label; Directory = directory; Item = item; Group = group;
        }

        public string Kind { get; }
        public string Label { get; }
        public string Directory { get; }
        public string Item { get; }
        public string Group { get; }
        public bool IsOperation => Kind != Checkpoint && Kind != Counts;
        public bool IsLoad => Kind == LoadScene || Kind == LoadObject;
        public string OpKey => "op:" + Kind + ":" + Label;
        public string LoadedKey => "loaded:" + Label;
        public string ObservationKey => (Kind == Checkpoint ? "cp:" : "counts:") + Label;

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

    // ───── 第 1 process の前提（HANDOFF AC1 の P1〜P6）と、外れた時に未判定にする答え（§2.5 の前提の表） ─────

    internal static class UnitPreconditions
    {
        public const string All = "A,D,O,R", AOR = "A,O,R", OR = "O,R", R = "R", D = "D";
        public static readonly string[] P1Items = { UnitExpected.SharedMat, UnitExpected.SharedTex, UnitExpected.SharedShader, UnitExpected.EditTex, UnitExpected.EditMat, UnitExpected.StateSo };

        /// <summary>script をまとめた file の SourceAssets に載るはずの probe の型（HANDOFF §2.1.1 の「版の読み」）。</summary>
        public static IReadOnlyList<string> ProbesOf(string directory) => directory switch
        {
            UnitExpected.U1 => new[] { UnitExpected.BaseOnly, UnitExpected.Both, UnitExpected.State },
            UnitExpected.U1d => new[] { UnitExpected.BaseOnly, UnitExpected.Both },
            UnitExpected.U2 => new[] { UnitExpected.OverlayOnly, UnitExpected.Both, UnitExpected.State },
            UnitExpected.U3 => new[] { UnitExpected.Both },
            UnitExpected.K => new[] { UnitExpected.State },
            _ => Array.Empty<string>(),
        };

        /// <summary>first-facts の生の値から、成り立たない前提を (未判定にする答えの範囲, 理由) で返す（空なら全て成り立つ）。P6 は値の記録で真偽を持たない。</summary>
        public static List<(string scope, string reason)> Check(JsonObject? facts)
        {
            var r = new List<(string, string)>();
            if (facts == null) { r.Add((All, "first facts missing")); return r; }
            if (facts.Bool("buildsSucceeded") != true) r.Add((All, "builds did not succeed"));
            foreach (var p in facts.Strs("problems")) r.Add((All, "problem: " + p));
            if (facts.Strs("digests").Count() != UnitExpected.Directories.Length) r.Add((All, "digests of " + facts.Strs("digests").Count() + " directories"));

            JsonObject? Found(JsonObject? holder, string d) { var o = holder?.Obj(d); return o != null && o.Bool("found") == true ? o : null; }
            JsonObject? FileOf(string item) => facts.Objs("files").FirstOrDefault(x => x.Str("item") == item);

            // P1: 共通の物は U1 と U2 で同じ id・同じ sha256。
            foreach (var item in P1Items)
            {
                var f = FileOf(item);
                var a = Found(f, UnitExpected.U1);
                var b = Found(f, UnitExpected.U2);
                if (a == null || b == null) r.Add((AOR, "P1: " + item + " is not in both U1 and U2"));
                else if (a.Str("id") != b.Str("id") || a.Str("sha") != b.Str("sha")) r.Add((AOR, "P1: " + item + " id or sha256 differs between U1 and U2"));
            }
            // P2: script をまとめた file が U1 と U2 にあり、id が同じで sha256 が違い、probe の型の顔ぶれが定義どおり。
            var scripts = facts.Obj("scriptFile");
            var s1 = Found(scripts, UnitExpected.U1);
            var s2 = Found(scripts, UnitExpected.U2);
            if (s1 == null || s2 == null) r.Add((AOR, "P2: the script file is not in both U1 and U2"));
            else
            {
                if (s1.Str("id") != s2.Str("id")) r.Add((AOR, "P2: the script file ids differ"));
                if (s1.Str("sha") == s2.Str("sha")) r.Add((AOR, "P2: the script files have the same sha256"));
            }
            foreach (var d in new[] { UnitExpected.U1, UnitExpected.U1d, UnitExpected.U2, UnitExpected.U3, UnitExpected.K })
            {
                var probes = (Found(scripts, d)?.Strs("probes") ?? Enumerable.Empty<string>()).OrderBy(x => x, StringComparer.Ordinal).ToList();
                if (!probes.SequenceEqual(ProbesOf(d).OrderBy(x => x, StringComparer.Ordinal))) r.Add((AOR, "P2: " + d + " script sources " + string.Join(",", probes)));
            }
            // P3: O の EditTex は U1 と同じ id で sha256 が違う。
            var edit = FileOf(UnitExpected.EditTex);
            var e1 = Found(edit, UnitExpected.U1);
            var eo = Found(edit, UnitExpected.O);
            if (e1 == null || eo == null) r.Add((OR, "P3: EditTex is not in both U1 and O"));
            else if (e1.Str("id") != eo.Str("id") || e1.Str("sha") == eo.Str("sha")) r.Add((OR, "P3: the O EditTex is not an edit of the same id"));
            // P5: U1 と U2 の EditTex は同じ sha256（後の単位に O の状態が入っていない）。O2 は O と全ての file が名前と sha256 で同じ。
            var e2 = Found(edit, UnitExpected.U2);
            if (e1 == null || e2 == null || e1.Str("sha") != e2.Str("sha")) r.Add((AOR, "P5: U1 and U2 EditTex files differ"));
            if (facts.Bool("o2Matches") != true) r.Add((R, "P5: O2 is not a byte copy of O"));
            // P4: U3・U1d・K の fixture の asset を含む file が（script の file を除いて）重ならず、U3 の file は U1・U2 とも重ならない。
            var p4 = facts.Obj("p4");
            if (p4 == null || p4.Bool("observed") != true) r.Add((D, "P4: not observed"));
            else foreach (var overlap in p4.Strs("overlaps")) r.Add((D, "P4: " + overlap));
            return r;
        }

        public static bool Covers(string scope, string answer) => scope.Split(',').Contains(answer);
    }

    // ───── 判定の写像（HANDOFF §2.5） ─────

    /// <summary>round の process 1 つの record。Process は "&lt;case&gt;.a&lt;試行&gt;"（case は "LateU-1" の形）。</summary>
    internal sealed class RoundRecord
    {
        public string Process = "";
        public string Round = "";
        public List<JsonObject> Lines = new List<JsonObject>();
    }

    /// <summary>1 つの record を 1 つの答えについて判定の表で読んだ結果。</summary>
    internal sealed class AnswerReading
    {
        public string Answer = "";
        // 答えの値（A1・O-B 等）か "undecided"。Kind は値の出所: "T"（T の行）、"best"（T も U も無い）、"U2"、"U4"。
        public string Value = "";
        public string Kind = "";
        public List<string> Rows = new List<string>();
        public List<string> Reasons = new List<string>();
    }

    internal sealed class RecordReading
    {
        public string Process = "", Round = "", Case = "";
        public int Attempt;
        // "" は読めた record。"U3" は足す登録の前に切れた試行、"premise" は record の前提の外れ（どちらも採らずに 1 回だけ取り直す）。
        public string Exclusion = "";
        public List<string> ExclusionReasons = new List<string>();
        // record の先頭（AC9）の外れ。1 つでもあれば全ての答えが未判定（前提の表の 1 行目）。
        public List<string> HeaderReasons = new List<string>();
        public JsonObject Values = new JsonObject();
        public Dictionary<string, AnswerReading> Answers = new Dictionary<string, AnswerReading>(StringComparer.Ordinal);
    }

    internal sealed class UnitJudgement
    {
        public string Outcome = "";
        public JsonObject Answers = new JsonObject();
        public List<string> Reasons = new List<string>();
        public List<string> Marks = new List<string>();
        public List<RecordReading> Records = new List<RecordReading>();
    }

    internal static class UnitVerdict
    {
        public const string Go = "GO", Undecided = "UNDECIDED", UndecidedValue = "undecided", NotRead = "not-read";
        public const string A = "A", D = "D", O = "O", R = "R";
        public const string Intact = "intact", Broken = "broken", Missing = "missing";
        // Q2 の分類（HANDOFF §2.5）: (i) 既載に寄る、(ii) 新しい 1 つ、(iii) 揺れ、(iv) 不成立。
        public const string ToPreloaded = "(i) to-preloaded", NewOne = "(ii) new-one", Wobble = "(iii) wobble", Nonviable = "(iv) nonviable";
        public const string One = "one", SplitValue = "split";

        // 答えの値を良い順に並べる（record をまたぐ集約で最も悪い値を採る。HANDOFF §2.5）。
        public static readonly IReadOnlyDictionary<string, string[]> Order = new Dictionary<string, string[]>
        {
            [A] = new[] { "A1", "A2", "A3" },
            [D] = new[] { "D1", "D2", "D3" },
            [O] = new[] { "O-A", "O-B", "O-C" },
            [R] = new[] { "returns", "not-returned", "cannot-stack" },
        };

        private static int Severity(string answer, string value) => Array.IndexOf(Order[answer].ToArray(), value);
        private static string Worst(string answer) => Order[answer][2];

        // ───── 「壊れた」（HANDOFF §2.1）: load した直後の snapshot と確認点の snapshot の比較 ─────

        /// <summary>
        /// 壊れた項目の列。空なら無傷。snapshot が無い時は "unknown"（無傷に数えない）。StateSo の _runtime と、_state の参照先の
        /// 実行時の id は比べない（_runtime は round の code が L0 の後に書く値で、参照は名前と _tag で読む。HANDOFF §2.1）。
        /// </summary>
        public static List<string> BrokenItems(JsonObject? loaded, JsonObject? now)
        {
            var b = new List<string>();
            if (loaded == null || now == null) { b.Add("unknown snapshot"); return b; }
            if (now.Bool("null") != false) { b.Add("null"); return b; }
            if (loaded.Bool("null") != false) { b.Add("loaded as null"); return b; }
            switch (loaded.Str("kind"))
            {
                case "texture":
                    if (now.Str("pixels") != loaded.Str("pixels")) b.Add("pixels");
                    return b;
                case "state":
                    if (now.Str("type") != loaded.Str("type")) b.Add("type");
                    if (now.Str("json") != loaded.Str("json")) b.Add("value");
                    return b;
                case "material":
                    CompareMaterial(b, "material", loaded, now);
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
                if (nm[i].Bool("null") != false) { b.Add("materials[" + i + "].null"); continue; }
                if (nm[i].Str("id") != lm[i].Str("id")) b.Add("materials[" + i + "].changed");
                CompareMaterial(b, "materials[" + i + "]", lm[i], nm[i]);
            }
            return b;
        }

        private static void CompareMaterial(List<string> b, string p, JsonObject loaded, JsonObject now)
        {
            if (now.Bool("shaderNull") != false) b.Add(p + ".shader.null");
            else if (now.Str("shaderId") != loaded.Str("shaderId")) b.Add(p + ".shader.changed");
            if (now.Bool("texNull") != false) b.Add(p + ".mainTexture.null");
            else
            {
                if (now.Str("texId") != loaded.Str("texId")) b.Add(p + ".mainTexture.changed");
                if (now.Str("texPixels") != loaded.Str("texPixels")) b.Add(p + ".mainTexture.pixels");
            }
        }

        // ───── 正しい class と値（HANDOFF §2.1、§2.5 の Q4） ─────

        /// <summary>
        /// 物の class と値の誤りの列（空なら正しい）。Scene は GetComponents の列と probe の値（_state は null か、参照先の名前と _tag）、
        /// StateSo は型が ProbeState で _tag・_value が定義どおり、texture と material は型と名前。material の texture の版は含めない。
        /// </summary>
        public static List<string> ClassProblems(string item, JsonObject? snapshot)
        {
            var p = new List<string>();
            if (snapshot == null) { p.Add("no snapshot"); return p; }
            if (snapshot.Bool("null") != false) { p.Add("null"); return p; }
            if (item == UnitExpected.StateSo)
            {
                if (snapshot.Str("kind") != "state" || snapshot.Str("type") != UnitExpected.State) { p.Add("type " + snapshot.Str("type")); return p; }
                var json = JsonValue(snapshot.Str("json"));
                if (json == null || json.Str("_tag") != UnitExpected.StateTag || json.Long("_value") != UnitExpected.StateValue) p.Add("value " + snapshot.Str("json"));
                return p;
            }
            if (UnitExpected.Textures.Contains(item))
            {
                if (snapshot.Str("kind") != "texture" || snapshot.Str("name") != item) p.Add("texture " + snapshot.Str("kind") + " " + snapshot.Str("name"));
                return p;
            }
            if (UnitExpected.Materials.Contains(item))
            {
                if (snapshot.Str("kind") != "material" || snapshot.Str("name") != item || snapshot.Bool("shaderNull") != false) p.Add("material " + snapshot.Str("kind") + " " + snapshot.Str("name"));
                return p;
            }
            var scene = UnitExpected.SceneOf(item);
            if (snapshot.Str("name") != scene.RootName) p.Add("root " + snapshot.Str("name"));
            var components = snapshot.Objs("components").ToList();
            var expected = UnitExpected.FixedComponents.Concat(scene.Probes.Select(x => x.FullName)).ToList();
            if (components.Count != expected.Count) p.Add("components " + components.Count + "/" + expected.Count);
            for (var i = 0; i < Math.Min(components.Count, expected.Count); i++)
            {
                var c = components[i];
                if (c.Bool("missing") != false) { p.Add("position " + i + " missing"); continue; }
                if (c.Str("type") != expected[i]) { p.Add("position " + i + " is " + c.Str("type")); continue; }
                if (i < UnitExpected.FixedComponents.Length) continue;
                var e = scene.Probes[i - UnitExpected.FixedComponents.Length];
                var json = JsonValue(c.Str("json"));
                if (json == null || json.Str("_tag") != e.Tag || json.Long("_value") != e.Value) { p.Add("position " + i + " value " + c.Str("json")); continue; }
                if (e.FullName != UnitExpected.Both) continue;
                var state = json.Obj("_state");
                var stateOk = scene.HasState
                    ? state != null && state.Bool("null") == false && state.Str("name") == UnitExpected.StateSo && state.Str("tag") == UnitExpected.StateTag
                    : state != null && state.Bool("null") == true;
                if (!stateOk) p.Add("position " + i + " _state " + (state == null ? "absent" : UnitJson.Write(state)));
            }
            return p;
        }

        /// <summary>Scene の material の列が fixture のとおりか（名前・shader・mainTexture の pixel）。editVersion が空なら EditMat の版を照合しない。</summary>
        public static List<string> MaterialProblems(string item, JsonObject? snapshot, string editVersion)
        {
            var p = new List<string>();
            if (snapshot == null || snapshot.Bool("null") != false) { p.Add("no snapshot"); return p; }
            var materials = snapshot.Objs("materials").ToList();
            var expected = UnitExpected.SceneOf(item).Materials;
            if (materials.Count != expected.Count) p.Add("materials " + materials.Count + "/" + expected.Count);
            for (var i = 0; i < Math.Min(materials.Count, expected.Count); i++)
            {
                var m = materials[i];
                var e = expected[i];
                if (m.Bool("null") != false) { p.Add("material " + i + " null"); continue; }
                if (m.Str("name") != e.Material) p.Add("material " + i + " is " + m.Str("name"));
                if (m.Bool("shaderNull") != false || m.Str("shader") != e.Shader) p.Add("material " + i + " shader " + m.Str("shader"));
                if (m.Bool("texNull") != false) { p.Add("material " + i + " mainTexture null"); continue; }
                if (e.Texture == UnitExpected.EditTex && editVersion.Length == 0) continue;
                var version = UnitExpected.VersionOfPixels(e.Texture, m.Str("texPixels"));
                var want = e.Texture == UnitExpected.EditTex ? editVersion : UnitExpected.Single;
                if (version != want) p.Add("material " + i + " mainTexture " + (version.Length == 0 ? "fixture" : version));
            }
            return p;
        }

        /// <summary>Loadable の material の snapshot が fixture のとおりか（名前・shader・mainTexture の pixel）。</summary>
        private static List<string> LoadableMaterialProblems(string item, JsonObject? snapshot)
        {
            var p = ClassProblems(item, snapshot);
            if (p.Count != 0) return p;
            if (snapshot!.Str("shader") != UnitExpected.SharedShaderName) p.Add("shader " + snapshot.Str("shader"));
            var tex = UnitExpected.TextureOfMaterial(item);
            var version = UnitExpected.VersionOfPixels(tex, snapshot.Str("texPixels"));
            if (version != (tex == UnitExpected.EditTex ? UnitExpected.VS : UnitExpected.Single)) p.Add("mainTexture " + version);
            return p;
        }

        /// <summary>texture の snapshot の版（load の失敗・null は failed）。</summary>
        public static string TextureVersion(string item, JsonObject? snapshot)
        {
            if (snapshot == null || snapshot.Bool("null") != false || snapshot.Str("kind") != "texture") return UnitExpected.VFailed;
            return UnitExpected.VersionOfPixels(item, snapshot.Str("pixels"));
        }

        /// <summary>Scene の snapshot の EditMat の mainTexture の版。</summary>
        public static string SceneEditVersion(JsonObject? snapshot)
        {
            if (snapshot == null || snapshot.Bool("null") != false) return UnitExpected.VFailed;
            var m = snapshot.Objs("materials").FirstOrDefault(x => x.Str("name") == UnitExpected.EditMat);
            if (m == null || m.Bool("texNull") != false) return UnitExpected.VFailed;
            return UnitExpected.VersionOfPixels(UnitExpected.EditTex, m.Str("texPixels"));
        }

        /// <summary>
        /// StateSo の _runtime の読み（HANDOFF §2.1 の「状態の共有」）。state は Loadable の StateSo、object は Scene の ProbeBoth の _state。
        /// 型が ProbeState でない時は "wrong-type"（Q4 の誤り）、型が正しいのに読めない時は "missing"（欠落）、読めた時は "value"。
        /// </summary>
        public static (string status, long value) RuntimeOf(JsonObject? snapshot)
        {
            if (snapshot == null || snapshot.Bool("null") != false) return (Missing, 0);
            var holder = snapshot.Str("kind") == "state" ? snapshot : snapshot.Obj("stateRef");
            if (holder == null || holder.Bool("null") != false) return (Missing, 0);
            if (holder.Str("type") != UnitExpected.State) return ("wrong-type", 0);
            var runtime = holder.Obj("runtime");
            if (runtime == null || runtime.Bool("ok") != true || runtime.Long("value") == null) return (Missing, 0);
            return ("value", runtime.Long("value")!.Value);
        }

        private static JsonObject? JsonValue(string json)
        {
            try { return json.Length == 0 ? null : UnitJson.Parse(json) as JsonObject; }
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
            public static bool Observed(JsonObject? line) => line != null && line.Bool("observed") == true;
            public JsonObject? Loaded(string label) => Get("loaded:" + label);
            public JsonObject? LoadedSnapshot(string label) => Loaded(label)?.Obj("snapshot");
            public string EntityOf(string label) => Observed(Loaded(label)) && Loaded(label)!.Bool("succeeded") == true ? Loaded(label)!.Str("entityId") : "";

            /// <summary>確認点で観測した label の物の snapshot。確認点が無い・観測できない・items が保持の列と違う時は null。</summary>
            public JsonObject? At(string checkpoint, string label, out string why)
            {
                var cp = Get("cp:" + checkpoint);
                if (cp == null) { why = checkpoint + " (no line)"; return null; }
                if (cp.Bool("observed") != true) { why = checkpoint + " (after " + cp.Str("unobservedAfter") + ")"; return null; }
                if (!ItemsMatch(cp, Record.Round)) { why = checkpoint + " (items differ from the held set)"; return null; }
                var item = cp.Objs("items").FirstOrDefault(x => x.Str("label") == label);
                why = item == null ? checkpoint + " has no " + label : "";
                return item?.Obj("snapshot");
            }
        }

        private static bool OpFailed(JsonObject op) =>
            op.Bool("observed") == true && (op.Bool("succeeded") != true
                                            || (op.Str("op") == RoundStep.LoadScene && op.Str("outcome") != "new-copy" && op.Str("outcome") != "multiple-new-copies"));

        // 確認点の行の items が、その時点で保持しているはずの物の列と一致するか（欠けた items を「無傷」と読まない）。
        private static bool ItemsMatch(JsonObject cp, string round) =>
            cp.Has("items") && cp.Objs("items").Select(x => x.Str("label")).SequenceEqual(UnitExpected.HeldAt(round, cp.Str("name")));

        /// <summary>record の先頭（AC9）と round の開始（P0、Play の回数）の外れ。</summary>
        private static void HeaderReasons(View v, List<string> reasons)
        {
            var h = v.Line("round-header");
            if (h != null)
                foreach (var key in new[] { "domainReloadDisabled", "targetOk", "runMatched", "headMatched", "digestsMatched" })
                    if (h.Bool(key) != true) reasons.Add("header " + key + " is not true");
            var start = v.Line("round-start");
            if (start != null)
            {
                if (start.Long("playCount") != 1) reasons.Add("play count " + start["playCount"]);
                if (start.Bool("p0") != true) reasons.Add("P0 does not hold");
            }
            var abort = v.Line("round-abort");
            if (abort != null && (h == null || start == null || reasons.Count != 0)) reasons.Add("round aborted: " + abort.Str("reason"));
        }

        // X の数える段（HANDOFF §2.5 の X）。Error・Exception・Assert を数え、Warning は添える。
        private static int CountErrors(View v, int from, int to)
        {
            var n = 0;
            for (var i = Math.Max(0, from); i < Math.Min(to, v.Lines.Count); i++)
            {
                var l = v.Lines[i];
                if (l.Str("type") == "unity-log" && (l.Str("logType") == "Error" || l.Str("logType") == "Exception" || l.Str("logType") == "Assert")) n++;
            }
            return n;
        }

        private static int CountWarnings(View v, int from, int to)
        {
            var n = 0;
            for (var i = Math.Max(0, from); i < Math.Min(to, v.Lines.Count); i++)
                if (v.Lines[i].Str("type") == "unity-log" && v.Lines[i].Str("logType") == "Warning") n++;
            return n;
        }

        private static int FirstRegisterBegin(View v) => v.Lines.FindIndex(x => x.Str("type") == "op-begin" && x.Str("op") == RoundStep.Register);
        private static int EndOrLast(View v) => v.Ended ? v.FirstOf("round-end") : v.Lines.Count;

        /// <summary>
        /// record の最後の round の行（落ちた・止めた record の止まった所）。test の Timeout で止まった時は、round の後に Finish が
        /// log の捕捉の終わり（溜まった unity-log と log-capture）、process-aftercare、process-end を書くので、それらを飛ばす。
        /// </summary>
        private static int LastRoundLine(View v)
        {
            var i = v.Lines.Count - 1;
            while (i >= 0 && (v.Lines[i].Str("type") == "process-end" || v.Lines[i].Str("type") == "process-aftercare")) i--;
            if (i >= 0 && v.Lines[i].Str("type") == "log-capture" && v.Lines[i].Bool("subscribed") == false)
            {
                i--;
                while (i >= 0 && v.Lines[i].Str("type") == "unity-log") i--;
            }
            return i;
        }

        private static string StoppedWhere(View v)
        {
            var i = LastRoundLine(v);
            if (i < 0) return "indistinguishable";
            var last = v.Lines[i];
            return last.Str("type") switch
            {
                "op-begin" => "inside the native call " + last.Str("op") + ":" + last.Str("label"),
                "native-begin" => "inside the native call " + last.Str("call") + " (in " + last.Str("in") + ")",
                "read-begin" => "in a harness wait or a checkpoint read (read " + last.Str("read") + ":" + last.Str("name") + ")",
                "" => "indistinguishable",
                _ => "in a harness wait or a checkpoint read (" + last.Str("type") + ")",
            };
        }

        // 実体の数。参照をたどった数と列挙の数の多い方と、どの経路にも対応付けられない EntityId。
        private static (int count, List<string> unmapped)? Count(JsonObject? countsLine, string item)
        {
            var entry = countsLine?.Objs("items").FirstOrDefault(x => x.Str("item") == item);
            if (entry == null) return null;
            var reached = entry.Objs("reached").Select(x => x.Str("id")).Where(x => x.Length != 0 && x != "null").Distinct().ToList();
            var enumerated = entry.Strs("enumerated").Distinct().ToList();
            return (Math.Max(reached.Count, enumerated.Count), enumerated.Where(x => !reached.Contains(x)).ToList());
        }

        private static int StepIndex(string round, Func<RoundStep, bool> match) => UnitExpected.Script(round).ToList().FindIndex(x => match(x));

        /// <summary>
        /// 操作の失敗（HANDOFF §2.5 の T1）。script の from から to の前までの操作。終わりの解除の後の一覧が 0 件でない時も解除の失敗。
        /// 1 つの load から 2 つ以上の新しい Scene の copy が出た時は帰属できない（U2）ので、ここには入れない。
        /// </summary>
        private static List<string> OperationFailures(View v, string round, int from, int to)
        {
            var script = UnitExpected.Script(round).ToList();
            var lastUnregister = script.FindLastIndex(x => x.Kind == RoundStep.Unregister);
            var r = new List<string>();
            for (var i = Math.Max(0, from); i < Math.Min(to, script.Count); i++)
            {
                var step = script[i];
                if (!step.IsOperation) continue;
                var op = v.Get(step.OpKey);
                if (op == null) continue;
                if (OpFailed(op)) r.Add(step.OpKey + " " + op.Str("outcome") + " " + op.Str("error"));
                else if (step.IsLoad && op.Bool("observed") == true)
                {
                    var loaded = v.Get(step.LoadedKey);
                    if (loaded != null && loaded.Bool("observed") == true && loaded.Bool("succeeded") != true) r.Add(step.LoadedKey + " returned no object");
                }
                else if (i == lastUnregister && op.Bool("observed") == true && op.Long("listingCount") != 0) r.Add(step.OpKey + " left " + op["listingCount"] + " directories");
            }
            return r;
        }

        // ───── 単独の基準（AC2）と対照（AC3） ─────

        /// <summary>単独の基準の 1 つの record が成り立つか（成り立たない理由を返す）。</summary>
        public static List<string> Baseline(RoundRecord r)
        {
            var v = new View(r);
            var reasons = new List<string>();
            HeaderReasons(v, reasons);
            if (v.Line("round-header") == null || v.Line("round-start") == null) reasons.Add("no start line");
            if (!v.Ended) reasons.Add("no end line");
            CompletenessReasons(v, r.Round, reasons, requireUnobservedCause: false);
            foreach (var step in UnitExpected.Script(r.Round))
            {
                if (step.IsOperation)
                {
                    var op = v.Get(step.OpKey);
                    if (op == null) continue;
                    if (op.Bool("observed") != true || OpFailed(op) || op.Str("outcome") == "multiple-new-copies") reasons.Add("operation " + step.OpKey + " " + op.Str("outcome") + " " + op.Str("error"));
                    if (step.Kind == RoundStep.Register && op.Bool("identityMatched") != true) reasons.Add("identity " + step.Label);
                    if (!step.IsLoad) continue;
                    var loaded = v.Get(step.LoadedKey);
                    if (!View.Observed(loaded) || loaded!.Bool("succeeded") != true) { reasons.Add("not loaded " + step.Label); continue; }
                    foreach (var p in FixtureProblems(step.Item, loaded.Obj("snapshot"), UnitExpected.VS)) reasons.Add(step.Label + " " + p);
                }
                else if (step.Kind == RoundStep.Checkpoint)
                {
                    var cp = v.Get(step.ObservationKey);
                    if (cp == null) continue;
                    if (cp.Bool("observed") != true) { reasons.Add(step.Label + " not observed"); continue; }
                    if (!ItemsMatch(cp, r.Round)) { reasons.Add(step.Label + " items differ from the held set"); continue; }
                    foreach (var item in cp.Objs("items"))
                    {
                        var broken = BrokenItems(v.LoadedSnapshot(item.Str("label")), item.Obj("snapshot"));
                        if (broken.Count != 0) reasons.Add(step.Label + " " + item.Str("label") + " broken " + string.Join(",", broken));
                    }
                    if (r.Round == UnitExpected.AloneU3) continue;
                    // AC2: 書いた _runtime が、同じ root からのもう一度の Loadable の要求から 41 と読める（読めなければ読みが成り立たない）。
                    var d = r.Round == UnitExpected.AloneU1 ? UnitExpected.U1 : UnitExpected.U2;
                    var again = RuntimeOf(v.At(step.Label, "R.StateSo@" + d, out _));
                    if (again.status != "value" || again.value != UnitExpected.Written) reasons.Add("the written _runtime is not read from another Loadable request (" + again.status + " " + again.value + ")");
                }
                else if (step.Kind == RoundStep.Counts)
                {
                    var line = v.Get(step.ObservationKey);
                    if (line == null) continue;
                    if (line.Bool("observed") != true) { reasons.Add(step.Label + " counts not observed"); continue; }
                    foreach (var item in UnitExpected.Counted)
                    {
                        var c = Count(line, item);
                        var expected = UnitExpected.AloneCount(r.Round, item);
                        if (c == null) { reasons.Add(step.Label + " count of " + item + " missing"); continue; }
                        if (c.Value.count != expected || c.Value.unmapped.Count != 0) reasons.Add(step.Label + " " + item + " count " + c.Value.count + " unmapped " + c.Value.unmapped.Count + ", expected " + expected);
                    }
                }
            }
            var errors = CountErrors(v, FirstRegisterBegin(v), EndOrLast(v));
            if (errors != 0) reasons.Add("errors " + errors);
            return reasons;
        }

        /// <summary>物の snapshot が fixture の定義のとおりか（class と値、material、texture の版）。editVersion は EditTex と EditMat の期待（空なら照合しない）。</summary>
        private static List<string> FixtureProblems(string item, JsonObject? snapshot, string editVersion)
        {
            var p = ClassProblems(item, snapshot);
            if (p.Count != 0) return p;
            if (UnitExpected.IsScene(item)) return MaterialProblems(item, snapshot, editVersion);
            if (UnitExpected.Materials.Contains(item)) return LoadableMaterialProblems(item, snapshot);
            if (UnitExpected.Textures.Contains(item))
            {
                var version = TextureVersion(item, snapshot);
                var want = item == UnitExpected.EditTex ? editVersion : UnitExpected.Single;
                if (item == UnitExpected.EditTex && editVersion.Length == 0) return p;
                if (version != want) p.Add("version " + (version.Length == 0 ? "fixture" : version) + ", expected " + (want.Length == 0 ? "fixture" : want));
            }
            return p;
        }

        /// <summary>対照（PreU）の 1 つの record の AC3 の外れ（class の誤りは T13 に回し、ここに入れない）。</summary>
        public static List<string> Control(RoundRecord r, out List<string> classErrors)
        {
            var v = new View(r);
            var reasons = new List<string>();
            classErrors = new List<string>();
            HeaderReasons(v, reasons);
            if (v.Line("round-header") == null || v.Line("round-start") == null) reasons.Add("no start line");
            if (!v.Ended) reasons.Add("no end line");
            // 操作の列は LateU と U2 の登録の時点の他は同じ（script が同じ形を持つ）。record の行の順が script と違えば外れ（S-36）。
            CompletenessReasons(v, r.Round, reasons, requireUnobservedCause: false);
            foreach (var step in UnitExpected.Script(r.Round))
            {
                if (!step.IsOperation) continue;
                var op = v.Get(step.OpKey);
                if (op == null) continue;
                if (op.Bool("observed") != true || OpFailed(op) || op.Str("outcome") == "multiple-new-copies") reasons.Add("operation " + step.OpKey + " " + op.Str("outcome") + " " + op.Str("error"));
                if (step.Kind == RoundStep.Register && op.Bool("identityMatched") != true) reasons.Add("identity " + step.Label);
                if (!step.IsLoad) continue;
                var loaded = v.Get(step.LoadedKey);
                if (!View.Observed(loaded) || loaded!.Bool("succeeded") != true) { reasons.Add("not loaded " + step.Label); continue; }
                var snapshot = loaded.Obj("snapshot");
                if (step.Item == UnitExpected.SceneU1 || step.Item == UnitExpected.SceneU2)
                {
                    // class の誤りは未判定にせず T13 で読む（AC3）。material は fixture のとおりかを AC3 で見る。
                    var cls = ClassProblems(step.Item, snapshot);
                    if (cls.Count != 0) { classErrors.Add(step.Label + " " + string.Join("; ", cls)); continue; }
                }
                foreach (var p in FixtureProblems(step.Item, snapshot, UnitExpected.VS)) reasons.Add(step.Label + " " + p);
            }
            // C2: Loadable の共通の物が、U1 の id と U2 の id から同じ実体（実測の事実「同じ file を持つ 2 つの directory の登録」）。
            foreach (var item in new[] { UnitExpected.SharedMat, UnitExpected.EditTex, UnitExpected.StateSo })
            {
                var a = v.EntityOf("L1." + item + "@U1");
                var b = v.EntityOf("L1." + item + "@U2");
                if (a.Length == 0 || a != b) reasons.Add("C2 " + item + " from the U1 id and the U2 id are not the same entity");
            }
            var errors = CountErrors(v, FirstRegisterBegin(v), EndOrLast(v));
            if (errors != 0) reasons.Add("errors " + errors);
            return reasons;
        }

        /// <summary>
        /// 終了行のある record の行の過不足（HANDOFF §2.5 の U2）: 必須の行の欠落・重複・未知の行・順が逆、確認点の items が保持の列と違う、
        /// 計数の行の欠け、1 つの load から 2 つ以上の新しい copy。requireUnobservedCause は「観測できなかった」に前の失敗の行を求めるか。
        /// </summary>
        private static void CompletenessReasons(View v, string round, List<string> reasons, bool requireUnobservedCause)
        {
            if (!v.Ended) return;
            var required = UnitExpected.RequiredKeys(round);
            foreach (var key in required) if (!v.Index.ContainsKey(key)) reasons.Add("missing " + key);
            foreach (var key in v.Duplicates) reasons.Add("duplicate " + key);
            foreach (var key in v.Index.Keys.Where(k => !required.Contains(k))) reasons.Add("unknown line " + key);
            var positions = required.Where(v.Index.ContainsKey).Select(v.At).ToList();
            for (var i = 1; i < positions.Count; i++) if (positions[i] < positions[i - 1]) { reasons.Add("lines out of order at " + v.Lines[positions[i]].Str("key")); break; }
            foreach (var m in v.Lines.Where(x => x.Str("type") == "op-end" && x.Str("outcome") == "multiple-new-copies")) reasons.Add("more than one new scene copy: " + m.Str("key"));
            foreach (var cp in v.Lines.Where(x => x.Str("type") == "checkpoint" && x.Bool("observed") == true && !ItemsMatch(x, round)))
                reasons.Add("checkpoint " + cp.Str("key") + " items differ from the held set");
            foreach (var counts in v.Lines.Where(x => x.Str("type") == "counts" && x.Bool("observed") == true))
                foreach (var item in UnitExpected.Counted.Where(i => Count(counts, i) == null))
                    reasons.Add("count of " + item + " missing at " + counts.Str("key"));
            if (!requireUnobservedCause) return;
            // 「観測できなかった」は、それより前に操作の失敗の行がある時だけ正しい値である（HANDOFF §2.5 の観測の値）。
            var failedBefore = false;
            foreach (var line in v.Lines.Where(x => x.Str("key").Length != 0))
            {
                var observed = line.Bool("observed");
                if (observed == null) reasons.Add("no observed value in " + line.Str("key"));
                else if (observed == false && !failedBefore) reasons.Add("unobserved without a preceding failure: " + line.Str("key"));
                if (line.Str("type") == "op-end" && OpFailed(line)) failedBefore = true;
                if (line.Str("type") == "loaded" && observed == true && line.Bool("succeeded") != true) failedBefore = true;
            }
        }

        private static string Signature(RoundRecord r, bool control)
        {
            var v = new View(r);
            var parts = new List<string>();
            foreach (var step in UnitExpected.Script(r.Round))
            {
                if (step.IsOperation)
                {
                    var op = v.Get(step.OpKey);
                    parts.Add(step.OpKey + "=" + (op == null ? "-" : op.Str("outcome") + "/" + op.Bool("succeeded")));
                    if (!step.IsLoad) continue;
                    var snap = v.LoadedSnapshot(step.Label);
                    parts.Add(step.Label + "=" + string.Join(";", ClassProblems(step.Item, snap)) + "/" + string.Join(";", FixtureProblems(step.Item, snap, UnitExpected.VS)));
                }
                else if (step.Kind == RoundStep.Counts)
                {
                    var line = v.Get(step.ObservationKey);
                    parts.Add(step.Label + "=" + string.Join(",", UnitExpected.Counted.Select(i => i + ":" + (Count(line, i)?.count.ToString(CultureInfo.InvariantCulture) ?? "-"))));
                }
                else if (step.Kind == RoundStep.Checkpoint)
                {
                    var cp = v.Get(step.ObservationKey);
                    parts.Add(step.Label + "=" + (cp == null ? "-" : string.Join(",", cp.Objs("items").Select(x => x.Str("label") + ":" + string.Join("+", BrokenItems(v.LoadedSnapshot(x.Str("label")), x.Obj("snapshot")))))));
                    // 単独の基準では Loadable の別の要求の _runtime（基準の値）も比べる。直接参照の _runtime と対照の _runtime は比べない。
                    if (!control && r.Round != UnitExpected.AloneU3)
                    {
                        var d = r.Round == UnitExpected.AloneU1 ? UnitExpected.U1 : UnitExpected.U2;
                        var again = RuntimeOf(v.At(step.Label, "R.StateSo@" + d, out _));
                        parts.Add("runtime=" + again.status + ":" + again.value);
                    }
                }
            }
            parts.Add("X=" + CountErrors(v, FirstRegisterBegin(v), EndOrLast(v)));
            return string.Join("|", parts);
        }

        // Q3 の経路（HANDOFF §2.5 の Q3）。名前、確認点、label。PreU と LateU は同じ名前どうしで対応する。
        public static readonly (string path, string checkpoint, string label)[] Q3Paths =
        {
            ("loadable.U1@C2", "C2", "L1.StateSo@U1"), ("loadable.U2@C2", "C2", "L1.StateSo@U2"),
            ("direct.SceneU1#1@C2", "C2", "L0.SceneU1@U1"), ("direct.SceneU1#2@C2", "C2", "L1.SceneU1@U1"), ("direct.SceneU2@C2", "C2", "L1.SceneU2@U2"),
            ("loadable.L2.U2@C3", "C3", "L2.StateSo@U2"), ("direct.SceneU1#1@C3", "C3", "L0.SceneU1@U1"),
        };

        /// <summary>Q3 の経路ごとの _runtime（読めない経路は値が無い）。</summary>
        public static Dictionary<string, long?> Q3Values(RoundRecord r)
        {
            var v = new View(r);
            var values = new Dictionary<string, long?>(StringComparer.Ordinal);
            foreach (var (path, cp, label) in Q3Paths)
            {
                var rt = RuntimeOf(v.At(cp, label, out _));
                values[path] = rt.status == "value" ? rt.value : (long?)null;
            }
            return values;
        }

        // ───── 主の round の 1 つの record（判定の表。U1 → T → U2〜U4 の順） ─────

        // T の 1 行。strong は「欠落に依らずに当たる T」で、同じ答えの U2・U4 を抑える（HANDOFF §2.5 の判定の表の前の段落）。
        private sealed class TRow
        {
            public TRow(string row, string answer, string value, bool strong, string why) { Row = row; Answer = answer; Value = value; Strong = strong; Why = why; }
            public string Row { get; }
            public string Answer { get; }
            public string Value { get; }
            public bool Strong { get; }
            public string Why { get; }
        }

        /// <summary>
        /// 主の round の 1 つの record を読む。control は PreU の 3 つの record で一致した Q3 の経路の値（揺れた経路は含まない）。
        /// record の前提の外れと U3 は Exclusion に書き、答えは読まない（取り直しの決め方は <see cref="Judge"/>）。
        /// </summary>
        public static RecordReading Main(RoundRecord r, IReadOnlyDictionary<string, long> control)
        {
            var v = new View(r);
            var round = r.Round;
            var rd = new RecordReading { Process = r.Process, Round = round, Case = CaseOf(r.Process), Attempt = AttemptOf(r.Process) };
            HeaderReasons(v, rd.HeaderReasons);
            var added = UnitExpected.AddedOf(round);
            var restack = round == UnitExpected.LateOverlayRestack;
            var addBegin = v.OpBegin(RoundStep.Register, added);
            var restackBegin = restack ? v.OpBegin(RoundStep.Register, UnitExpected.O2) : -1;
            var last = LastRoundLine(v);

            // ── U3: 終了行が無く、最後の行が足す登録の開始行より前 ──
            if (!v.Ended && (addBegin < 0 || last < addBegin))
            {
                rd.Exclusion = "U3";
                rd.ExclusionReasons.Add("cut before the " + added + " registration started; stopped " + StoppedWhere(v));
                return rd;
            }
            // ── record の前提（§2.5 の前提の表の最後の行） ──
            var premise = Premise(v, round, addBegin);
            if (premise.Count != 0) { rd.Exclusion = "premise"; rd.ExclusionReasons.AddRange(premise); return rd; }

            var script = UnitExpected.Script(round).ToList();
            var addStep = script.FindIndex(x => x.Kind == RoundStep.Register && x.Directory == added);
            var restackStep = restack ? script.FindIndex(x => x.Kind == RoundStep.Register && x.Directory == UnitExpected.O2) : script.Count;
            var main = round switch { UnitExpected.LateU => A, UnitExpected.LateDisjoint => D, _ => O };
            var rows = new List<TRow>();
            var u2 = new Dictionary<string, List<string>> { [main] = new List<string>() };
            if (restack) u2[R] = new List<string>();
            var u4 = new List<string>();
            var values = rd.Values;

            // 前段（Restack 以外は全体）の T1・T2・T6。
            var frontEnd = restack && restackBegin >= 0 ? restackBegin : EndOrLast(v);
            foreach (var f in OperationFailures(v, round, addStep, restackStep)) rows.Add(new TRow("T1", main, Worst(main), true, f));
            var cutInFront = !v.Ended && (!restack || restackBegin < 0 || last < restackBegin);
            if (cutInFront) rows.Add(new TRow("T2", main, Worst(main), true, "no end line; stopped " + StoppedWhere(v)));
            var errors = CountErrors(v, addBegin, frontEnd);
            values["X"] = (long)errors;
            values["X.warnings"] = (long)CountWarnings(v, addBegin, frontEnd);
            if (errors >= 1) rows.Add(new TRow("T6", main, Worst(main), true, "errors " + errors));

            // U2 の行の過不足は、key の位置で前段と後段に分ける（後段だけの欠落は R だけを未判定にする）。
            var completeness = new List<string>();
            CompletenessReasons(v, round, completeness, requireUnobservedCause: true);
            var backKeys = restack ? script.Skip(restackStep).SelectMany(s => s.Keys).ToList() : new List<string>();
            foreach (var reason in completeness)
                u2[restack && backKeys.Any(k => reason.IndexOf(k, StringComparison.Ordinal) >= 0) ? R : main].Add(reason);

            // Q1・Q4（前段）。
            var frontCheckpoints = round switch { UnitExpected.LateU => new[] { "C1", "C2", "C3" }, _ => new[] { "C1", "C2" } };
            var q1 = ReadQ1(v, frontCheckpoints, new[] { UnitExpected.Preloaded });
            values["Q1"] = q1.value;
            if (q1.value.StartsWith(Broken, StringComparison.Ordinal)) rows.Add(new TRow("T3", main, Worst(main), true, q1.value));
            else if (q1.value == Missing) u2[main].Add("Q1 has no value: " + string.Join(", ", q1.missing));
            var q4 = ReadQ4(v, script.Where(s => s.IsLoad && s.Group == UnitExpected.AfterAdd).Select(s => s.Label));
            values["Q4"] = q4.value;
            if (q4.value.StartsWith("wrong", StringComparison.Ordinal)) rows.Add(new TRow("T4", main, Worst(main), true, q4.value));
            else if (q4.value == Missing) u2[main].Add("Q4 has no value: " + string.Join(", ", q4.missing));

            switch (round)
            {
                case UnitExpected.LateU:
                    ReadLateU(v, values, rows, u2[A], u4, control);
                    break;
                case UnitExpected.LateDisjoint:
                    var q3d = ReadQ3d(v);
                    values["Q3d"] = q3d;
                    if (q3d == SplitValue) rows.Add(new TRow("T8", D, "D2", false, "the StateSo from the K root is not the preloaded entity with the written _runtime"));
                    else if (q3d == Missing) u2[D].Add("Q3d has no value");
                    break;
                default:
                    var q5 = ReadVersions(v, "C2", new[] { "L1.EditTex@U1", "L1.EditTex@O", "L1.EditTex@U2" }, "L1.SceneU1@U1", values, "Q5");
                    values["Q5"] = q5.value;
                    if (q5.value == "O-C") rows.Add(new TRow("T10", O, "O-C", true, "a version is other, unreadable or failed: " + string.Join(", ", q5.items)));
                    else if (q5.value == "O-B") rows.Add(new TRow("T9", O, "O-B", false, string.Join(", ", q5.items)));
                    else if (q5.value == Missing) u2[O].Add("Q5 has no value: " + string.Join(", ", q5.missing));
                    if (!restack) break;
                    rd.Values["restack"] = true;
                    // 後段（O2 の登録の開始から）。前段の Q5 が O-B の record だけ R を読む（HANDOFF §2.5 の答え R）。
                    if (q5.value != "O-B") { rd.Answers[R] = new AnswerReading { Answer = R, Value = NotRead, Kind = NotRead }; break; }
                    ReadRestack(v, values, rows, u2[R], restackStep, restackBegin, last);
                    break;
            }

            foreach (var answer in u2.Keys)
            {
                if (rd.Answers.ContainsKey(answer)) continue;
                rd.Answers[answer] = Decide(answer, rows.Where(t => t.Answer == answer).ToList(), u2[answer], answer == A ? u4 : new List<string>());
            }
            return rd;
        }

        /// <summary>record の前提（§2.5 の前提の表）。開始行、登録の順、最初の登録、L0 の操作、L0 と C0 の観測、足す登録の前の X。</summary>
        private static List<string> Premise(View v, string round, int addBegin)
        {
            var p = new List<string>();
            if (v.Line("round-header") == null || v.Line("round-start") == null) { p.Add("no start line"); return p; }
            var script = UnitExpected.Script(round).ToList();
            var added = UnitExpected.AddedOf(round);
            var firstLoad = v.Lines.FindIndex(x => x.Str("type") == "op-begin" && (x.Str("op") == RoundStep.LoadScene || x.Str("op") == RoundStep.LoadObject));
            var c0 = v.At("cp:C0");
            var addStep = script.FindIndex(x => x.Kind == RoundStep.Register && x.Directory == added);
            foreach (var step in script.Take(addStep).Where(x => x.Kind == RoundStep.Register))
            {
                var begin = v.OpBegin(RoundStep.Register, step.Directory);
                if (begin < 0 || (firstLoad >= 0 && begin > firstLoad)) p.Add(step.Directory + " was not registered before the first load");
                var op = v.Get(step.OpKey);
                if (!View.Observed(op) || op!.Bool("succeeded") != true) p.Add(step.Directory + " registration did not succeed");
                else if (op.Bool("identityMatched") != true) p.Add(step.Directory + " root identity differs");
            }
            if (addBegin >= 0 && (c0 < 0 || addBegin < c0)) p.Add(added + " registration started before C0");
            foreach (var step in script.Take(addStep).Where(x => x.IsOperation && x.Kind != RoundStep.Register))
            {
                var op = v.Get(step.OpKey);
                if (!View.Observed(op) || OpFailed(op!) || op!.Str("outcome") == "multiple-new-copies") p.Add("L0 operation " + step.OpKey + " did not succeed");
                if (step.IsLoad && !(View.Observed(v.Get(step.LoadedKey)) && v.Get(step.LoadedKey)!.Bool("succeeded") == true)) p.Add("L0 " + step.Label + " was not loaded");
            }
            var overlay = round == UnitExpected.LateOverlay || round == UnitExpected.LateOverlayRestack;
            var cp = c0 >= 0 ? v.Lines[c0] : null;
            if (cp == null || cp.Bool("observed") != true) p.Add("C0 was not observed");
            else if (!ItemsMatch(cp, round)) p.Add("C0 items differ from the held set");
            else foreach (var item in cp.Objs("items"))
            {
                var name = item.Str("item");
                var snap = item.Obj("snapshot");
                // 上書きの round の C0 は root からの EditTex が O の版。Scene の copy の mainTexture は記録だけで照合しない（§2.5 の前提の表）。
                var problems = FixtureProblems(name, snap, overlay ? (UnitExpected.IsScene(name) ? "" : UnitExpected.VO) : UnitExpected.VS);
                if (problems.Count != 0) p.Add("C0 " + item.Str("label") + " differs from the fixture: " + string.Join("; ", problems));
            }
            var before = CountErrors(v, FirstRegisterBegin(v), addBegin >= 0 ? addBegin : LastRoundLine(v) + 1);
            if (before != 0) p.Add("errors before the " + added + " registration: " + before);
            return p;
        }

        private static AnswerReading Decide(string answer, List<TRow> rows, List<string> u2, List<string> u4)
        {
            var a = new AnswerReading { Answer = answer };
            var strong = rows.Where(t => t.Strong).ToList();
            var weak = rows.Where(t => !t.Strong).ToList();
            AnswerReading FromT(IEnumerable<TRow> ts)
            {
                var list = ts.ToList();
                a.Value = list.OrderByDescending(t => Severity(answer, t.Value)).First().Value;
                a.Kind = "T";
                a.Rows.AddRange(list.Select(t => t.Row).Distinct());
                a.Reasons.AddRange(list.Select(t => t.Row + ": " + t.Why));
                a.Reasons.AddRange(u2.Select(y => "(U2 suppressed) " + y));
                return a;
            }
            if (strong.Count != 0) return FromT(rows);
            // 欠落に依る T（T7・T8・T9・T12）は、同じ答えの別の Q の U2 を抑えない。T7 は U4 だけを抑える。
            if (u2.Count != 0)
            {
                a.Value = UndecidedValue; a.Kind = "U2"; a.Rows.Add("U2"); a.Reasons.AddRange(u2);
                a.Reasons.AddRange(weak.Select(t => "(not taken over U2) " + t.Row + ": " + t.Why));
                return a;
            }
            if (u4.Count != 0 && !weak.Any(t => t.Row == "T7"))
            {
                a.Value = UndecidedValue; a.Kind = "U4"; a.Rows.Add("U4"); a.Reasons.AddRange(u4);
                return a;
            }
            if (weak.Count != 0) return FromT(weak);
            a.Value = Order[answer][0];
            a.Kind = "best";
            return a;
        }

        private static (string value, List<string> missing) ReadQ1(View v, IEnumerable<string> checkpoints, string[] groups)
        {
            var broken = new List<string>();
            var missing = new List<string>();
            foreach (var name in checkpoints)
            {
                var cp = v.Get("cp:" + name);
                if (cp == null || cp.Bool("observed") != true) { missing.Add(name + (cp == null ? " (no line)" : " (after " + cp.Str("unobservedAfter") + ")")); continue; }
                if (!ItemsMatch(cp, v.Record.Round)) { missing.Add(name + " (items differ from the held set)"); continue; }
                foreach (var item in cp.Objs("items").Where(i => groups.Contains(i.Str("group"))))
                {
                    var b = BrokenItems(v.LoadedSnapshot(item.Str("label")), item.Obj("snapshot"));
                    if (b.Count != 0) broken.Add(name + " " + item.Str("label") + " " + string.Join(",", b));
                }
            }
            if (broken.Count != 0) return (Broken + ": " + string.Join("; ", broken), missing);
            return (missing.Count != 0 ? Missing : Intact, missing);
        }

        private static (string value, List<string> missing) ReadQ4(View v, IEnumerable<string> labels)
        {
            var wrong = new List<string>();
            var missing = new List<string>();
            foreach (var label in labels)
            {
                var l = v.Loaded(label);
                if (!View.Observed(l)) { missing.Add(label); continue; }
                if (l!.Bool("succeeded") != true) continue; // load の失敗は T1 が扱う
                var p = ClassProblems(l.Str("item"), l.Obj("snapshot"));
                if (p.Count != 0) wrong.Add(label + " " + string.Join("; ", p));
            }
            if (wrong.Count != 0) return ("wrong: " + string.Join("; ", wrong), missing);
            return (missing.Count != 0 ? Missing : "correct", missing);
        }

        private static void ReadLateU(View v, JsonObject values, List<TRow> rows, List<string> u2, List<string> u4, IReadOnlyDictionary<string, long> control)
        {
            // Q2: 共通の物ごとに、U1 の root と U2 の root から引いた 2 回の要求を既載と比べる。
            var q2Missing = false;
            foreach (var item in new[] { UnitExpected.SharedMat, UnitExpected.EditTex, UnitExpected.StateSo })
            {
                var q2 = ReadQ2(v, item);
                values["Q2." + item] = q2;
                if (q2 == Nonviable) rows.Add(new TRow("T5", A, "A3", true, "Q2 " + item + " nonviable"));
                else if (q2 == Wobble) u4.Add("Q2 " + item + " wobbles");
                else if (q2 == Missing) q2Missing = true;
            }
            if (q2Missing) u2.Add("Q2 has no value");
            // Q3: 経路ごとの _runtime を対照と比べる。対照が 41 で LateU が 0 の経路が「足したことで分かれた」（T7）。
            var q3 = new JsonObject();
            var split = new List<string>();
            var q3Missing = new List<string>();
            foreach (var (path, cp, label) in Q3Paths)
            {
                var rt = RuntimeOf(v.At(cp, label, out var why));
                if (rt.status != "value") { q3Missing.Add(path + " " + rt.status + (why.Length != 0 ? " " + why : "")); q3[path] = rt.status; continue; }
                var note = !control.TryGetValue(path, out var c) ? "control wobbles" : c == UnitExpected.Written && rt.value == 0 ? "split by adding"
                    : c == 0 && rt.value == UnitExpected.Written ? "joined by adding" : c == 0 ? "split in the control too" : "same as the control";
                q3[path] = rt.value + " (" + note + ")";
                if (note == "split by adding") split.Add(path);
            }
            values["Q3"] = q3;
            if (q3Missing.Count != 0) u2.Add("Q3 has no value: " + string.Join(", ", q3Missing));
            else if (split.Count != 0) rows.Add(new TRow("T7", A, "A2", false, "split by adding: " + string.Join(", ", split)));
        }

        // Q2 の分類（HANDOFF §2.5）。どちらかが失敗か EditTex の版が S 以外なら不成立、どちらも既載と同じなら (i)、2 回が同じで既載と別なら (ii)、2 回が別なら (iii)。
        private static string ReadQ2(View v, string item)
        {
            var pre = v.EntityOf("L0." + item + "@U1");
            var lines = new[] { v.Loaded("L1." + item + "@U1"), v.Loaded("L1." + item + "@U2") };
            if (lines.Any(l => View.Observed(l) && (l!.Bool("succeeded") != true
                                                     || (item == UnitExpected.EditTex && TextureVersion(item, l.Obj("snapshot")) != UnitExpected.VS)))) return Nonviable;
            if (lines.Any(l => !View.Observed(l))) return Missing;
            var a = lines[0]!.Str("entityId");
            var b = lines[1]!.Str("entityId");
            if (a.Length == 0 || b.Length == 0) return Missing;
            if (a != b) return Wobble;
            return a == pre ? ToPreloaded : NewOne;
        }

        // Q3d（HANDOFF §2.5）: K の root から引き直した StateSo が既載と同じ実体で、_runtime が 41 なら 1 つ。
        private static string ReadQ3d(View v)
        {
            var l = v.Loaded("L1.StateSo@K");
            if (!View.Observed(l) || l!.Bool("succeeded") != true) return Missing;
            var rt = RuntimeOf(v.At("C2", "L1.StateSo@K", out _));
            if (rt.status != "value") return Missing;
            return l.Str("entityId") == v.EntityOf("L0.StateSo@K") && rt.value == UnitExpected.Written ? One : SplitValue;
        }

        /// <summary>
        /// Q5・Q6 の版の読み（HANDOFF §2.5）。checkpoint で観測した root からの EditTex と、Scene の copy の EditMat の mainTexture。
        /// C0 で 1 つ目の copy の mainTexture が既に S なら Scene の copy の経路を除く。全て O なら O-A、S を含めば O-B、
        /// 他・読めない・失敗を含めば O-C、欠落があれば値を持たない（missing）。各要求が L0 で保持する EditTex と同じ実体かを添える。
        /// </summary>
        private static (string value, List<string> items, List<string> missing) ReadVersions(View v, string checkpoint, string[] texLabels, string sceneLabel, JsonObject values, string q)
        {
            var items = new List<string>();
            var missing = new List<string>();
            var versions = new List<string>();
            var held = new[] { v.EntityOf("L0.EditTex@U1"), v.EntityOf("L0.EditTex@O") }.Where(x => x.Length != 0).ToList();
            var sameAsHeld = new JsonObject();
            foreach (var label in texLabels)
            {
                var l = v.Loaded(label);
                if (View.Observed(l) && l!.Bool("succeeded") != true) { versions.Add(UnitExpected.VFailed); items.Add(label + "=" + UnitExpected.VFailed); continue; }
                var snap = v.At(checkpoint, label, out var why);
                if (!View.Observed(l) || snap == null) { missing.Add(label + (why.Length != 0 ? " " + why : "")); continue; }
                var version = TextureVersion(UnitExpected.EditTex, snap);
                versions.Add(version);
                items.Add(label + "=" + version);
                sameAsHeld[label] = held.Contains(l.Str("entityId"));
            }
            var c0First = SceneEditVersion(v.At("C0", "L0.SceneU1@U1", out _));
            if (c0First == UnitExpected.VS) values[q + ".note"] = "the direct reference was S before the overlay; the scene copy path is excluded";
            else
            {
                var sl = v.Loaded(sceneLabel);
                if (View.Observed(sl) && sl!.Bool("succeeded") != true) { versions.Add(UnitExpected.VFailed); items.Add(sceneLabel + "=" + UnitExpected.VFailed); }
                else
                {
                    var snap = v.At(checkpoint, sceneLabel, out var why);
                    if (!View.Observed(sl) || snap == null) missing.Add(sceneLabel + (why.Length != 0 ? " " + why : ""));
                    else { var version = SceneEditVersion(snap); versions.Add(version); items.Add(sceneLabel + ".EditMat=" + version); }
                }
            }
            values[q + ".items"] = items;
            values[q + ".sameAsHeld"] = sameAsHeld;
            var u2Scene = v.At(checkpoint, "L1.SceneU2@U2", out _);
            if (u2Scene != null) values[q + ".SceneU2.EditMat"] = SceneEditVersion(u2Scene);
            if (versions.Any(x => x != UnitExpected.VS && x != UnitExpected.VO)) return ("O-C", items, missing);
            if (missing.Count != 0) return (Missing, items, missing);
            return (versions.All(x => x == UnitExpected.VO) ? "O-A" : "O-B", items, missing);
        }

        private static void ReadRestack(View v, JsonObject values, List<TRow> rows, List<string> u2, int restackStep, int restackBegin, int last)
        {
            var round = v.Record.Round;
            void Cannot(string why) => rows.Add(new TRow("T11", R, "cannot-stack", true, why));
            var o2 = v.Get("op:register:O2");
            if (o2 != null && o2.Bool("observed") == true)
            {
                values["O2.registration"] = new JsonObject { ["succeeded"] = o2.Bool("succeeded"), ["error"] = o2.Str("error"),
                    ["sameIdentityRejected"] = o2.Str("error").IndexOf("already", StringComparison.OrdinalIgnoreCase) >= 0 };
            }
            foreach (var f in OperationFailures(v, round, restackStep, int.MaxValue)) Cannot(f);
            if (!v.Ended && restackBegin >= 0 && last >= restackBegin) Cannot("cut after the O2 registration started; stopped " + StoppedWhere(v));
            var xr = restackBegin >= 0 ? CountErrors(v, restackBegin, EndOrLast(v)) : 0;
            values["X-R"] = (long)xr;
            if (xr >= 1) Cannot("errors after the O2 registration: " + xr);
            var q1 = ReadQ1(v, new[] { "C4", "C5" }, new[] { UnitExpected.Preloaded, UnitExpected.AfterAdd });
            values["Q1.back"] = q1.value;
            if (q1.value.StartsWith(Broken, StringComparison.Ordinal)) Cannot(q1.value);
            else if (q1.value == Missing) u2.Add("Q1 (back) has no value: " + string.Join(", ", q1.missing));
            var script = UnitExpected.Script(round);
            var q4 = ReadQ4(v, script.Where(s => s.IsLoad && s.Group == UnitExpected.AfterRestack).Select(s => s.Label));
            values["Q4.back"] = q4.value;
            if (q4.value.StartsWith("wrong", StringComparison.Ordinal)) Cannot(q4.value);
            else if (q4.value == Missing) u2.Add("Q4 (back) has no value: " + string.Join(", ", q4.missing));
            var q6 = ReadVersions(v, "C5", new[] { "L3.EditTex@U1", "L3.EditTex@O", "L3.EditTex@U2", "L3.EditTex@O2" }, "L3.SceneU1@U1", values, "Q6");
            var q6Value = q6.value switch { "O-A" => "returns", "O-B" => "not-returned", "O-C" => "cannot-stack", _ => Missing };
            values["Q6"] = q6Value;
            if (q6Value == "cannot-stack") Cannot("a version is other, unreadable or failed: " + string.Join(", ", q6.items));
            else if (q6Value == "not-returned") rows.Add(new TRow("T12", R, "not-returned", false, string.Join(", ", q6.items)));
            else if (q6Value == Missing) u2.Add("Q6 has no value: " + string.Join(", ", q6.missing));
        }

        // ───── record をまたぐ集約と判定定義（HANDOFF §2.5） ─────

        public static string CaseOf(string process) { var i = process.LastIndexOf(".a", StringComparison.Ordinal); return i < 0 ? process : process.Substring(0, i); }

        public static int AttemptOf(string process)
        {
            var i = process.LastIndexOf(".a", StringComparison.Ordinal);
            return i >= 0 && int.TryParse(process.Substring(i + 2), NumberStyles.Integer, CultureInfo.InvariantCulture, out var n) ? n : 0;
        }

        private static string CaseName(string round, int n) => round + "-" + n.ToString(CultureInfo.InvariantCulture);

        // 1 つの case の試行の読み。Adopted は採った record（U3・前提の外れの 1 回の取り直しの後）、Excluded は取り直しも外れた case、
        // Later は採った record の後の試行（印の取り直し）。
        private sealed class CaseReading
        {
            public string Case = "";
            public RecordReading? Adopted;
            public bool Excluded;
            public string ExcludedAs = "";
            public bool Missing;
            public List<RecordReading> Later = new List<RecordReading>();
        }

        private static CaseReading ReadCase(string name, List<RoundRecord> attempts, IReadOnlyDictionary<string, long> control, List<RecordReading> all)
        {
            var c = new CaseReading { Case = name };
            if (attempts.Count == 0) { c.Missing = true; return c; }
            var i = 0;
            var first = Main(attempts[i++], control);
            all.Add(first);
            if (first.Exclusion.Length == 0) c.Adopted = first;
            else if (i < attempts.Count)
            {
                var retake = Main(attempts[i++], control);
                all.Add(retake);
                if (retake.Exclusion.Length == 0) c.Adopted = retake;
                else { c.Excluded = true; c.ExcludedAs = retake.Exclusion; }
            }
            else { c.Excluded = true; c.ExcludedAs = first.Exclusion + " (not retaken yet)"; }
            for (; i < attempts.Count; i++)
            {
                var later = Main(attempts[i], control);
                all.Add(later);
                c.Later.Add(later);
            }
            return c;
        }

        /// <summary>
        /// first-facts と全ての record から、答え A・D・O・R と判定（GO / UNDECIDED）を決める補助。取り直しは決めない（§5）:
        /// 1 つの case の試行のうち、最初の試行が U3 か前提の外れなら次の試行を取り直しとして読み、採った record の後の試行は印の取り直しとして読む。
        /// </summary>
        public static UnitJudgement Judge(JsonObject? facts, IReadOnlyList<RoundRecord> records)
        {
            var j = new UnitJudgement();
            var u1 = new Dictionary<string, List<string>>(StringComparer.Ordinal) { [A] = new List<string>(), [D] = new List<string>(), [O] = new List<string>(), [R] = new List<string>() };
            void Out(string scope, string reason) { foreach (var a in scope.Split(',')) u1[a].Add(reason); }

            foreach (var (scope, reason) in UnitPreconditions.Check(facts)) Out(scope, reason);
            foreach (var r in records)
            {
                var h = new List<string>();
                HeaderReasons(new View(r), h);
                foreach (var x in h) Out(UnitPreconditions.All, r.Process + ": " + x);
            }
            var byCase = records.GroupBy(r => CaseOf(r.Process), StringComparer.Ordinal)
                .ToDictionary(g => g.Key, g => g.OrderBy(r => AttemptOf(r.Process)).ToList(), StringComparer.Ordinal);
            List<RoundRecord> Attempts(string round, int n) => byCase.TryGetValue(CaseName(round, n), out var list) ? list.Where(x => x.Round == round).ToList() : new List<RoundRecord>();

            // 単独の基準（AC2）。全ての試行が成り立ち、process の間で一致の集合が同じ。
            foreach (var (round, scope) in new[] { (UnitExpected.AloneU1, UnitPreconditions.AOR), (UnitExpected.AloneU2, UnitPreconditions.AOR), (UnitExpected.AloneU3, UnitPreconditions.D) })
            {
                var signatures = new List<string>();
                for (var n = 1; n <= UnitExpected.ProcessesPerRound; n++)
                {
                    var attempts = Attempts(round, n);
                    if (attempts.Count == 0) { Out(scope, "AC2: " + CaseName(round, n) + " has no record"); continue; }
                    foreach (var r in attempts)
                    {
                        foreach (var reason in Baseline(r)) Out(scope, "AC2: " + r.Process + " " + reason);
                        signatures.Add(Signature(r, control: false));
                    }
                }
                if (signatures.Distinct().Count() > 1) Out(scope, "AC2: " + round + " observations differ between processes");
            }

            // 対照（AC3）。終了行の無い試行は 1 回だけ取り直す。class の誤りは T13 として答え A に入れる。
            var controlReasons = new List<string>();
            var controlRecords = new List<RoundRecord>();
            var t13 = new List<RecordReading>();
            for (var n = 1; n <= UnitExpected.ProcessesPerRound; n++)
            {
                var attempts = Attempts(UnitExpected.PreU, n);
                var name = CaseName(UnitExpected.PreU, n);
                if (attempts.Count == 0) { controlReasons.Add("AC3: " + name + " has no record"); continue; }
                var taken = attempts[0];
                if (!new View(taken).Ended)
                {
                    if (attempts.Count < 2) { controlReasons.Add("AC3: " + taken.Process + " has no end line (not retaken yet)"); continue; }
                    taken = attempts[1];
                    if (!new View(taken).Ended) { controlReasons.Add("AC3: " + name + " has no end line twice"); continue; }
                }
                controlRecords.Add(taken);
                var controlProblems = Control(taken, out var classErrors);
                foreach (var reason in controlProblems) controlReasons.Add("AC3: " + taken.Process + " " + reason);
                if (classErrors.Count == 0) continue;
                var rd = new RecordReading { Process = taken.Process, Round = taken.Round, Case = name, Attempt = AttemptOf(taken.Process) };
                rd.Answers[A] = new AnswerReading { Answer = A, Value = "A3", Kind = "T", Rows = { "T13" }, Reasons = classErrors.Select(x => "T13: " + x + " (broken in the control too; not caused by adding)").ToList() };
                t13.Add(rd);
                j.Records.Add(rd);
            }
            if (controlRecords.Select(r => Signature(r, control: true)).Distinct().Count() > 1) controlReasons.Add("AC3: PreU observations differ between processes");
            // Q3 の対照の値: 採った PreU の record の全てで一致した経路だけ（揺れた経路は含めない）。
            var control = new Dictionary<string, long>(StringComparer.Ordinal);
            var controlNotes = new JsonObject();
            var controlValues = controlRecords.Select(Q3Values).ToList();
            foreach (var (path, _, _) in Q3Paths)
            {
                var vs = controlValues.Select(x => x[path]).ToList();
                if (vs.Count != 0 && vs.All(x => x != null) && vs.Distinct().Count() == 1) { control[path] = vs[0]!.Value; controlNotes[path] = vs[0]!.Value; }
                else controlNotes[path] = "wobbles or missing: " + string.Join(",", vs.Select(x => x?.ToString(CultureInfo.InvariantCulture) ?? "-"));
            }

            // 主の round。
            var cases = new Dictionary<string, List<CaseReading>>(StringComparer.Ordinal);
            foreach (var round in UnitExpected.MainRounds)
            {
                cases[round] = new List<CaseReading>();
                for (var n = 1; n <= UnitExpected.ProcessesPerRound; n++) cases[round].Add(ReadCase(CaseName(round, n), Attempts(round, n), control, j.Records));
            }

            // 印（答え A の Q2 の (i) と (ii) の不一致）と取り直し。
            var lateU = cases[UnitExpected.LateU];
            var batch1 = lateU.Where(c => c.Adopted != null).Select(c => c.Adopted!).ToList();
            var batch2 = lateU.SelectMany(c => c.Later).ToList();
            var markPersists = false;
            var mark = Q2Mark(batch1);
            if (mark.Length != 0)
            {
                j.Marks.Add("Q2 differs between processes: " + mark);
                var retakeComplete = lateU.All(c => c.Later.Count != 0) && batch2.All(x => x.Exclusion.Length == 0);
                var again = retakeComplete ? Q2Mark(batch2, requireAll: true) : "the retake of 3 processes is not complete";
                if (again.Length != 0) { markPersists = true; j.Marks.Add("the mark remains after the retake: " + again); }
                else j.Marks.Add("Q2 is read from the retake; the values before the retake are " + mark);
            }

            var preconditionNotes = new JsonObject
            {
                ["P6"] = facts?.Obj("p6") is JsonObject p6 ? p6 : (object?)"not recorded",
                ["control.Q3"] = controlNotes,
            };

            string Aggregate(string answer, IEnumerable<RecordReading> readings, IEnumerable<CaseReading> caseReadings)
            {
                var o = new JsonObject();
                j.Answers[answer] = o;
                var read = readings.Where(x => x.Answers.TryGetValue(answer, out var a) && a.Value != NotRead).ToList();
                var excluded = caseReadings.Count(c => c.Excluded);
                var missing = caseReadings.Count(c => c.Missing);
                var ts = read.Where(x => x.Answers[answer].Kind == "T").ToList();
                var us = read.Where(x => x.Answers[answer].Kind == "U2" || x.Answers[answer].Kind == "U4").ToList();
                o["total"] = (long)read.Count;
                o["undecidedRecords"] = (long)us.Count;
                o["excludedRecords"] = (long)excluded;
                o["excludedAs"] = caseReadings.Where(c => c.Excluded).Select(c => c.Case + " " + c.ExcludedAs).ToList();
                o["missingCases"] = (long)missing;
                string Undecided(string why) { o["value"] = UndecidedValue; o["reason"] = why; return UndecidedValue; }

                if (u1[answer].Count != 0) { o["u1"] = u1[answer].ToList(); return Undecided("U1: a precondition does not hold"); }
                if (answer == A)
                {
                    if (controlReasons.Count != 0)
                    {
                        o["u1"] = controlReasons.ToList();
                        if (!ts.Any(x => x.Answers[A].Rows.Contains("T13"))) return Undecided("U1: the control PreU does not hold (AC3)");
                    }
                    if (markPersists) return Undecided("the mark remains after the retake (U4 across processes)");
                }
                if (ts.Count != 0)
                {
                    var worst = ts.Select(x => x.Answers[answer].Value).OrderByDescending(x => Severity(answer, x)).First();
                    var hit = ts.Where(x => x.Answers[answer].Value == worst).ToList();
                    o["value"] = worst;
                    o["count"] = hit.Count + " of " + read.Count;
                    o["rows"] = hit.SelectMany(x => x.Answers[answer].Rows).Distinct().ToList();
                    o["records"] = hit.Select(x => x.Process).ToList();
                    return worst;
                }
                if (us.Count != 0) { o["records"] = us.Select(x => x.Process + " " + x.Answers[answer].Kind).ToList(); return Undecided("U2/U4 records and no T"); }
                if (excluded != 0) return Undecided("excluded records (U3 or record premise twice) and no T");
                if (missing != 0) return Undecided("cases without a record");
                if (read.Count == 0) return Undecided("no record to read");
                o["value"] = Order[answer][0];
                o["count"] = read.Count + " of " + read.Count;
                return Order[answer][0];
            }

            var aReadings = batch1.Concat(mark.Length != 0 ? batch2 : Enumerable.Empty<RecordReading>()).Concat(t13).ToList();
            var aValue = Aggregate(A, aReadings, lateU);
            var dValue = Aggregate(D, Adopted(cases[UnitExpected.LateDisjoint]), cases[UnitExpected.LateDisjoint]);
            var oCases = cases[UnitExpected.LateOverlay].Concat(cases[UnitExpected.LateOverlayRestack]).ToList();
            var oValue = Aggregate(O, Adopted(oCases), oCases);
            var restackCases = cases[UnitExpected.LateOverlayRestack];
            var restackRead = Adopted(restackCases).Where(x => x.Answers.TryGetValue(R, out var ra) && ra.Value != NotRead).ToList();
            string rValue;
            if (oValue == UndecidedValue && u1[R].Count == 0)
            {
                rValue = UndecidedValue;
                j.Answers[R] = new JsonObject { ["value"] = UndecidedValue, ["reason"] = "answer O is undecided" };
            }
            else if (oValue != "O-B" && oValue != UndecidedValue)
            {
                rValue = NotRead;
                j.Answers[R] = new JsonObject { ["value"] = NotRead, ["reason"] = "answer O is " + oValue + "; R is read only when O is O-B" };
            }
            else if (restackRead.Count == 0 && u1[R].Count == 0)
            {
                rValue = UndecidedValue;
                j.Answers[R] = new JsonObject { ["value"] = UndecidedValue, ["reason"] = "no LateOverlayRestack record has Q5 = O-B in the front part" };
            }
            else rValue = Aggregate(R, Adopted(restackCases), restackCases.Where(c => c.Excluded || c.Missing || (c.Adopted != null && c.Adopted.Answers.TryGetValue(R, out var ra) && ra.Value != NotRead)));

            // 添える値（Q2、Q3 の経路、Q5・Q6 の同じ実体か、Warning）。
            (j.Answers[A] as JsonObject)!["notes"] = Notes(aReadings, new[] { "Q2.SharedMat", "Q2.EditTex", "Q2.StateSo", "Q3", "X.warnings" });
            (j.Answers[D] as JsonObject)!["notes"] = Notes(Adopted(cases[UnitExpected.LateDisjoint]), new[] { "Q3d", "X.warnings" });
            (j.Answers[O] as JsonObject)!["notes"] = Notes(Adopted(oCases), new[] { "Q5.items", "Q5.sameAsHeld", "Q5.note", "Q5.SceneU2.EditMat", "X.warnings" });
            (j.Answers[R] as JsonObject)!["notes"] = Notes(Adopted(restackCases), new[] { "O2.registration", "Q6.items", "Q6.sameAsHeld", "Q6.note", "X-R" });
            j.Answers["preconditions"] = preconditionNotes;
            j.Answers["rendering"] = "not measured";

            var decided = aValue != UndecidedValue && dValue != UndecidedValue && oValue != UndecidedValue && (oValue != "O-B" || rValue != UndecidedValue);
            j.Outcome = decided ? Go : Undecided;
            foreach (var answer in new[] { A, D, O, R })
                if ((j.Answers[answer] as JsonObject)?.Str("value") == UndecidedValue) j.Reasons.Add(answer + ": " + (j.Answers[answer] as JsonObject)!.Str("reason"));
            return j;
        }

        private static List<RecordReading> Adopted(IEnumerable<CaseReading> cases) => cases.Where(c => c.Adopted != null).Select(c => c.Adopted!).ToList();

        private static JsonObject Notes(IEnumerable<RecordReading> readings, string[] keys)
        {
            var n = new JsonObject();
            foreach (var r in readings)
            {
                var o = new JsonObject();
                foreach (var key in keys) if (r.Values.Has(key)) o[key] = r.Values[key];
                n[r.Process] = o;
            }
            return n;
        }

        /// <summary>
        /// 印（HANDOFF §2.5）: Q2 が値を持つ record（T2 を除く）の間で、物ごとの (i) と (ii) の値が一致しない時の値の列。空なら印は無い。
        /// requireAll は取り直しの読み（3 つの全てで Q2 が同じ値であること。値を持たない record があれば一致としない）。
        /// </summary>
        private static string Q2Mark(IEnumerable<RecordReading> readings, bool requireAll = false)
        {
            var list = readings.Where(x => !(x.Answers.TryGetValue(A, out var a) && a.Rows.Contains("T2"))).ToList();
            var diffs = new List<string>();
            foreach (var item in new[] { UnitExpected.SharedMat, UnitExpected.EditTex, UnitExpected.StateSo })
            {
                var values = list.Select(x => x.Values.Str("Q2." + item)).ToList();
                var classified = values.Where(x => x == ToPreloaded || x == NewOne).ToList();
                if (requireAll ? values.Distinct().Count() != 1 || classified.Count != values.Count : classified.Distinct().Count() > 1)
                    diffs.Add(item + " " + string.Join("/", values.Select(x => x.Length == 0 ? "-" : x)));
            }
            return string.Join("; ", diffs);
        }
    }
}
