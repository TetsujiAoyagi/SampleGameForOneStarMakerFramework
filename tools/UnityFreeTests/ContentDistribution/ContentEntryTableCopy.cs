#nullable enable

// COPY of the two types at the end of
// unity/Assets/OneStarMaker/Scripts/Runtime/BuildContent/ContentDirectoryIndex.cs.
//
// That file also holds ContentDirectoryIndex, which needs Unity.Loading and BuildContentRoot, so it cannot be
// linked into a plain .NET build as a whole. Until these two types live in a file of their own, this copy stands
// in for them. ProductCopyDriftTests fails as soon as the product text and this copy differ, so a change to the
// product code is never tested against a stale copy without anyone noticing.
//
// Do not edit by hand: copy the product text again from "internal static class ContentEntryMatch" to the end.

using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Text;

namespace OneStarMaker.Runtime.BuildContent
{
    // COPY of the enum declared in BuildContentRoot.cs (a ScriptableObject file). Guarded by ProductCopyDriftTests.
    public enum BuildContentKind { Scene, Object }

    // 「要求 (logical key, kind, 表現) を entry の表が含むか」の唯一の規則。登録した directory の索引（ContentDirectoryIndex）と、
    // publish した manifest の索引（ContentPurposeIndex）の両方がこれを使う。規則を 2 箇所に書くと、manifest の索引が
    // 「含む」と答えた build を登録すると解決できない、という食い違いが起きうるため、片方だけを変えない。
    internal static class ContentEntryMatch
    {
        internal const string Full = "Full";

        // 旧 build の未タグ entry と、表現を指定しない要求は空文字。どちらも Full として扱う。
        internal static string EffectiveRepresentation(string? value) => string.IsNullOrEmpty(value) ? Full : value!;

        internal static string Key(string logicalKey, string? representation, BuildContentKind kind)
            // 入力に区切り文字を含めても組キーが別組と衝突しない形式にする。
            => string.Concat(Part(logicalKey), ":", Part(EffectiveRepresentation(representation)), ":", kind);

        internal static string Part(string? value) => Convert.ToBase64String(Encoding.UTF8.GetBytes(value ?? string.Empty));
    }

    // key は (logical key, 実効表現, kind)。同じ key の 2 件目は TryAdd が false を返し、呼び手が曖昧として拒む。
    internal sealed class ContentEntryTable<T>
    {
        private readonly Dictionary<string, T> _entries = new(StringComparer.Ordinal);

        internal bool TryAdd(string logicalKey, string? representation, BuildContentKind kind, T value)
            => _entries.TryAdd(ContentEntryMatch.Key(logicalKey, representation, kind), value);

        // 実効表現の完全一致だけを引き、Full へ fallback しない。上書きを重ねた session の層の解決は、
        // 要求の表現を両方の層で引いてから Full を両方の層で引くので、fallback を層ごとに行うと順が崩れる。
        internal bool TryGetExact(string logicalKey, string? representation, BuildContentKind kind, [MaybeNullWhen(false)] out T value)
            => _entries.TryGetValue(ContentEntryMatch.Key(logicalKey, representation, kind), out value);

        // 要求した表現の entry が無いときだけ Full の entry へ fallback する（Scene も Object も同じ）。
        // Object も fallback するのは、付随 asset（VFX の source、共有 material）は Full だけを宣言するのが普通で、
        // Whitebox の Play で読めなければ Scene は載るのに演出だけが欠けるため。
        // 表現を指定しない要求は Full だけに当たり、Whitebox だけの entry には当たらない。
        internal bool TryResolve(string logicalKey, string? representation, BuildContentKind kind, [MaybeNullWhen(false)] out T value)
        {
            var requested = ContentEntryMatch.EffectiveRepresentation(representation);
            if (_entries.TryGetValue(ContentEntryMatch.Key(logicalKey, requested, kind), out value)) return true;
            if (!string.Equals(requested, ContentEntryMatch.Full, StringComparison.Ordinal)
                && _entries.TryGetValue(ContentEntryMatch.Key(logicalKey, ContentEntryMatch.Full, kind), out value)) return true;
            value = default;
            return false;
        }
    }
}
