#nullable enable

using System;
using System.Text.RegularExpressions;
using NUnit.Framework;
using OneStarMaker.Runtime.BuildContent;

namespace OneStarMaker.UnityFreeTests.ContentDistribution
{
    /// <summary>
    /// ContentEntryTableCopy.cs copies product code that cannot be linked into a plain .NET build.
    /// These tests go red when the product text changes, so the suite never passes against a stale copy.
    /// </summary>
    public sealed class ProductCopyDriftTests
    {
        private const string ProductIndex = "unity/Assets/OneStarMaker/Scripts/Runtime/BuildContent/ContentDirectoryIndex.cs";
        private const string ProductRoot = "unity/Assets/OneStarMaker/Scripts/Runtime/BuildContent/BuildContentRoot.cs";
        private const string Copy = "tools/UnityFreeTests/ContentDistribution/ContentEntryTableCopy.cs";
        private const string Anchor = "    internal static class ContentEntryMatch";

        [Test]
        public void ContentEntryMatchAndTable_CopyEqualsProductText()
        {
            var product = FromAnchor(RepoPaths.ReadText(ProductIndex), ProductIndex);
            var copy = FromAnchor(RepoPaths.ReadText(Copy), Copy);
            Assert.That(copy, Is.EqualTo(product),
                "ContentEntryMatch / ContentEntryTable<T> changed in " + ProductIndex + ". Copy the text again into " + Copy + ".");
        }

        [Test]
        public void BuildContentKind_CopyEqualsProductEnum()
        {
            var match = Regex.Match(RepoPaths.ReadText(ProductRoot), @"public\s+enum\s+BuildContentKind\s*\{([^}]*)\}");
            Assert.That(match.Success, Is.True, "BuildContentKind is no longer declared in " + ProductRoot + ".");
            var productNames = Array.ConvertAll(match.Groups[1].Value.Split(',', StringSplitOptions.RemoveEmptyEntries), name => name.Trim());
            Assert.That(Enum.GetNames(typeof(BuildContentKind)), Is.EqualTo(productNames),
                "BuildContentKind changed in " + ProductRoot + ". Update the copy in " + Copy + ".");
        }

        private static string FromAnchor(string text, string path)
        {
            var start = text.IndexOf(Anchor, StringComparison.Ordinal);
            Assert.That(start, Is.GreaterThanOrEqualTo(0), "The anchor line was not found in " + path + ".");
            return text.Substring(start).TrimEnd();
        }
    }
}
