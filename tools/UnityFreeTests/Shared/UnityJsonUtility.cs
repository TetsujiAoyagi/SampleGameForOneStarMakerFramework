#nullable enable

using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Text;
using System.Text.Json;

namespace UnityEngine
{
    /// <summary>
    /// Stand-in for <c>UnityEngine.SerializeField</c> so that linked sources compile and
    /// <see cref="JsonUtility"/> below can honour it.
    /// </summary>
    [AttributeUsage(AttributeTargets.Field)]
    public sealed class SerializeField : Attribute { }

    /// <summary>
    /// Stand-in for <c>UnityEngine.JsonUtility</c>, for tests that run outside Unity.
    ///
    /// It follows the rules Unity documents for JsonUtility: only fields are read and written
    /// (public ones, or private ones marked <c>[SerializeField]</c>), in declaration order, base class first;
    /// a null string is written as "", a null array as [], a null [Serializable] object as its default instance;
    /// enums are written as numbers; pretty print uses four spaces and "\n".
    /// On read, a missing field keeps the value its initializer gave it.
    ///
    /// This is an approximation written from the documented behaviour, not Unity's implementation.
    /// The cases most likely to differ are float formatting, how a value of the wrong JSON type is
    /// coerced on read, and which JSON texts the parser rejects. A test that depends on one of those
    /// must keep running inside Unity; the Unity full regression stays the authority.
    /// </summary>
    public static class JsonUtility
    {
        public static string ToJson(object obj) => ToJson(obj, false);

        public static string ToJson(object obj, bool prettyPrint)
        {
            if (obj == null) return "";
            var sb = new StringBuilder();
            WriteObject(sb, obj, prettyPrint, 0);
            return sb.ToString();
        }

        public static T FromJson<T>(string json) => (T)FromJson(json, typeof(T))!;

        public static object? FromJson(string json, Type type)
        {
            if (type == null) throw new ArgumentNullException(nameof(type));
            if (string.IsNullOrEmpty(json)) return null;
            using var doc = Parse(json);
            var instance = CreateInstance(type);
            Populate(instance, doc.RootElement);
            return instance;
        }

        public static void FromJsonOverwrite(string json, object objectToOverwrite)
        {
            if (objectToOverwrite == null) throw new ArgumentNullException(nameof(objectToOverwrite));
            if (string.IsNullOrEmpty(json)) return;
            using var doc = Parse(json);
            Populate(objectToOverwrite, doc.RootElement);
        }

        private static JsonDocument Parse(string json)
        {
            JsonDocument doc;
            try { doc = JsonDocument.Parse(json); }
            catch (JsonException e) { throw new ArgumentException("JSON parse error: " + e.Message); }
            if (doc.RootElement.ValueKind != JsonValueKind.Object)
            {
                doc.Dispose();
                throw new ArgumentException("JSON must represent an object type.");
            }
            return doc;
        }

        // ---- field selection -------------------------------------------------------------------

        private static readonly Dictionary<Type, FieldInfo[]> FieldCache = new();

        private static FieldInfo[] SerializedFields(Type type)
        {
            lock (FieldCache)
            {
                if (FieldCache.TryGetValue(type, out var cached)) return cached;
                var chain = new List<Type>();
                for (var t = type; t != null && t != typeof(object) && t != typeof(ValueType); t = t.BaseType) chain.Add(t);
                chain.Reverse();
                var result = new List<FieldInfo>();
                foreach (var t in chain)
                {
                    var declared = t.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                    Array.Sort(declared, (a, b) => a.MetadataToken.CompareTo(b.MetadataToken));
                    foreach (var f in declared)
                    {
                        if (f.IsStatic || f.IsLiteral || f.IsInitOnly || (f.Attributes & FieldAttributes.NotSerialized) != 0) continue;
                        if (!f.IsPublic && f.GetCustomAttribute<SerializeField>() == null) continue;
                        if (!IsSupported(f.FieldType, 0)) continue;
                        result.Add(f);
                    }
                }
                return FieldCache[type] = result.ToArray();
            }
        }

        private static bool IsSupported(Type type, int depth)
        {
            if (depth > 10) return false;
            if (type == typeof(string) || type.IsPrimitive || type.IsEnum) return true;
            if (type.IsArray) return type.GetArrayRank() == 1 && IsElementSupported(type.GetElementType()!, depth);
            if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(List<>))
                return IsElementSupported(type.GetGenericArguments()[0], depth);
            if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(Nullable<>)) return false;
            if (typeof(Delegate).IsAssignableFrom(type) || type.IsInterface || type.IsAbstract || type.IsPointer) return false;
            if (typeof(IDictionary).IsAssignableFrom(type)) return false;
            return (type.Attributes & TypeAttributes.Serializable) != 0 && (type.IsClass || type.IsValueType);
        }

        // Unity does not serialize arrays of arrays or lists of lists.
        private static bool IsElementSupported(Type element, int depth)
            => !element.IsArray
               && !(element.IsGenericType && element.GetGenericTypeDefinition() == typeof(List<>))
               && IsSupported(element, depth + 1);

        private static object CreateInstance(Type type)
        {
            if (type == typeof(string)) return "";
            try { return Activator.CreateInstance(type, true)!; }
            catch (MissingMethodException) { return System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(type); }
        }

        // ---- write -----------------------------------------------------------------------------

        private static void WriteObject(StringBuilder sb, object obj, bool pretty, int indent)
        {
            var fields = SerializedFields(obj.GetType());
            if (fields.Length == 0) { sb.Append("{}"); return; }
            sb.Append('{');
            for (var i = 0; i < fields.Length; i++)
            {
                if (i > 0) sb.Append(',');
                NewLine(sb, pretty, indent + 1);
                WriteString(sb, fields[i].Name);
                sb.Append(pretty ? ": " : ":");
                WriteValue(sb, fields[i].GetValue(obj), fields[i].FieldType, pretty, indent + 1);
            }
            NewLine(sb, pretty, indent);
            sb.Append('}');
        }

        private static void WriteValue(StringBuilder sb, object? value, Type type, bool pretty, int indent)
        {
            if (type == typeof(string)) { WriteString(sb, (string?)value ?? ""); return; }
            if (type == typeof(bool)) { sb.Append((bool)value! ? "true" : "false"); return; }
            if (type.IsEnum) { sb.Append(Convert.ToInt64(value, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture)); return; }
            if (type == typeof(char)) { sb.Append(((int)(char)value!).ToString(CultureInfo.InvariantCulture)); return; }
            if (type == typeof(float)) { sb.Append(FormatFloat((float)value!)); return; }
            if (type == typeof(double)) { sb.Append(FormatFloat((double)value!)); return; }
            if (type.IsPrimitive) { sb.Append(Convert.ToString(value, CultureInfo.InvariantCulture)); return; }

            if (type.IsArray || (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(List<>)))
            {
                var elementType = type.IsArray ? type.GetElementType()! : type.GetGenericArguments()[0];
                var list = (IList?)value;
                if (list == null || list.Count == 0) { sb.Append("[]"); return; }
                sb.Append('[');
                for (var i = 0; i < list.Count; i++)
                {
                    if (i > 0) sb.Append(',');
                    NewLine(sb, pretty, indent + 1);
                    WriteValue(sb, list[i], elementType, pretty, indent + 1);
                }
                NewLine(sb, pretty, indent);
                sb.Append(']');
                return;
            }

            WriteObject(sb, value ?? CreateInstance(type), pretty, indent);
        }

        private static string FormatFloat(double value)
        {
            if (double.IsNaN(value) || double.IsInfinity(value)) return "0.0";
            var text = value.ToString("R", CultureInfo.InvariantCulture);
            return text.IndexOfAny(new[] { '.', 'E', 'e' }) < 0 ? text + ".0" : text;
        }

        private static void NewLine(StringBuilder sb, bool pretty, int indent)
        {
            if (!pretty) return;
            sb.Append('\n');
            sb.Append(' ', indent * 4);
        }

        private static void WriteString(StringBuilder sb, string value)
        {
            sb.Append('"');
            foreach (var c in value)
            {
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    case '\b': sb.Append("\\b"); break;
                    case '\f': sb.Append("\\f"); break;
                    default:
                        if (c < 0x20) sb.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                        else sb.Append(c);
                        break;
                }
            }
            sb.Append('"');
        }

        // ---- read ------------------------------------------------------------------------------

        private static void Populate(object target, JsonElement json)
        {
            foreach (var field in SerializedFields(target.GetType()))
            {
                // First member with the name wins when a key is repeated.
                JsonElement member = default;
                var found = false;
                foreach (var property in json.EnumerateObject())
                {
                    if (!property.NameEquals(field.Name)) continue;
                    member = property.Value;
                    found = true;
                    break;
                }
                if (!found) continue;
                field.SetValue(target, ReadValue(member, field.FieldType, field.GetValue(target)));
            }
        }

        private static object? ReadValue(JsonElement json, Type type, object? current)
        {
            if (type == typeof(string))
            {
                return json.ValueKind switch
                {
                    JsonValueKind.String => json.GetString() ?? "",
                    JsonValueKind.Number => json.GetRawText(),
                    JsonValueKind.True => "true",
                    JsonValueKind.False => "false",
                    _ => "",
                };
            }
            if (type == typeof(bool))
            {
                return json.ValueKind switch
                {
                    JsonValueKind.True => true,
                    JsonValueKind.False => false,
                    JsonValueKind.Number => json.TryGetDouble(out var d) && d != 0,
                    JsonValueKind.String => string.Equals(json.GetString(), "true", StringComparison.OrdinalIgnoreCase),
                    _ => false,
                };
            }
            if (type.IsEnum) return Enum.ToObject(type, ReadInteger(json, Enum.GetUnderlyingType(type)));
            if (type == typeof(float)) return (float)ReadDouble(json);
            if (type == typeof(double)) return ReadDouble(json);
            if (type == typeof(char)) return (char)(ushort)Convert.ToInt64(ReadInteger(json, typeof(ushort)), CultureInfo.InvariantCulture);
            if (type.IsPrimitive) return ReadInteger(json, type);

            if (type.IsArray || (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(List<>)))
            {
                var elementType = type.IsArray ? type.GetElementType()! : type.GetGenericArguments()[0];
                var items = new List<object?>();
                if (json.ValueKind == JsonValueKind.Array)
                    foreach (var item in json.EnumerateArray())
                        items.Add(ReadValue(item, elementType, null));
                if (type.IsArray)
                {
                    var array = Array.CreateInstance(elementType, items.Count);
                    for (var i = 0; i < items.Count; i++) array.SetValue(items[i], i);
                    return array;
                }
                var list = (IList)Activator.CreateInstance(type)!;
                foreach (var item in items) list.Add(item);
                return list;
            }

            var instance = current != null && type.IsClass ? current : CreateInstance(type);
            if (json.ValueKind == JsonValueKind.Object) Populate(instance, json);
            return instance;
        }

        private static double ReadDouble(JsonElement json)
        {
            switch (json.ValueKind)
            {
                case JsonValueKind.Number: return json.TryGetDouble(out var d) ? d : 0;
                case JsonValueKind.String:
                    return double.TryParse(json.GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed) ? parsed : 0;
                case JsonValueKind.True: return 1;
                default: return 0;
            }
        }

        private static object ReadInteger(JsonElement json, Type type)
        {
            decimal value = 0;
            switch (json.ValueKind)
            {
                case JsonValueKind.Number:
                    if (!json.TryGetDecimal(out value)) value = json.TryGetDouble(out var d) && !double.IsNaN(d) && !double.IsInfinity(d) ? ClampToDecimal(d) : 0;
                    break;
                case JsonValueKind.String:
                    decimal.TryParse(json.GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out value);
                    break;
                case JsonValueKind.True:
                    value = 1;
                    break;
            }
            value = decimal.Truncate(value);
            try { return Convert.ChangeType(value, type, CultureInfo.InvariantCulture); }
            catch (OverflowException) { return Activator.CreateInstance(type)!; }
        }

        private static decimal ClampToDecimal(double value)
            => value >= (double)decimal.MaxValue ? decimal.MaxValue
             : value <= (double)decimal.MinValue ? decimal.MinValue
             : (decimal)value;
    }
}
