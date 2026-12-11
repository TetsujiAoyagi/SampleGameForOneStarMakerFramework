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
    /// They are preflight tests: a filtered run executes them first even when the filter does not select them.
    /// </summary>
    [UnityFreePreflight]
    public sealed class ProductCopyDriftTests
    {
        private const string ProductIndex = "OneStarMaker/Scripts/Runtime/BuildContent/ContentDirectoryIndex.cs";
        private const string ProductRoot = "OneStarMaker/Scripts/Runtime/BuildContent/BuildContentRoot.cs";
        private const string Copy = "tools/UnityFreeTests/ContentDistribution/ContentEntryTableCopy.cs";
        private const string Anchor = "    internal static class ContentEntryMatch";

        [Test]
        public void ContentEntryMatchAndTable_CopyEqualsProductText()
        {
            var product = FromAnchor(RepoPaths.ReadAssetsText(ProductIndex), ProductIndex);
            var copy = FromAnchor(RepoPaths.ReadText(Copy), Copy);
            Assert.That(copy, Is.EqualTo(product),
                "ContentEntryMatch / ContentEntryTable<T> changed in unity/Assets/" + ProductIndex + ". Copy the text again into " + Copy + ".");
        }

        [Test]
        public void BuildContentKind_CopyEqualsProductEnum()
        {
            var match = Regex.Match(RepoPaths.ReadAssetsText(ProductRoot), @"public\s+enum\s+BuildContentKind\s*\{([^}]*)\}");
            Assert.That(match.Success, Is.True, "BuildContentKind is no longer declared in unity/Assets/" + ProductRoot + ".");
            var productNames = Array.ConvertAll(match.Groups[1].Value.Split(',', StringSplitOptions.RemoveEmptyEntries), name => name.Trim());
            Assert.That(Enum.GetNames(typeof(BuildContentKind)), Is.EqualTo(productNames),
                "BuildContentKind changed in unity/Assets/" + ProductRoot + ". Update the copy in " + Copy + ".");
        }

        private static string FromAnchor(string text, string path)
        {
            var start = text.IndexOf(Anchor, StringComparison.Ordinal);
            Assert.That(start, Is.GreaterThanOrEqualTo(0), "The anchor line was not found in " + path + ".");
            return text.Substring(start).TrimEnd();
        }
    }
}
