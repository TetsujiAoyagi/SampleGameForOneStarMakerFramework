#nullable enable

using System;
using System.IO;
using System.Reflection;
using NUnit.Framework;

namespace OneStarMaker.UnityFreeTests
{
    /// <summary>Repository paths for guards that compare a stand-in with the product source it stands in for.</summary>
    internal static class RepoPaths
    {
        internal static string Root => Metadata("OsmRepoRoot");

        /// <summary>The Assets directory the suite was compiled from (the repository's own, unless overridden at build time).</summary>
        internal static string UnityAssets => Metadata("OsmUnityAssets");

        internal static string ReadText(string repoRelativePath) => Read(Root, repoRelativePath);

        internal static string ReadAssetsText(string assetsRelativePath) => Read(UnityAssets, assetsRelativePath);

        private static string Read(string root, string relativePath)
            => File.ReadAllText(Path.Combine(root, relativePath.Replace('/', Path.DirectorySeparatorChar))).Replace("\r\n", "\n");

        private static string Metadata(string key)
        {
            foreach (var meta in typeof(RepoPaths).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>())
                if (meta.Key == key && !string.IsNullOrEmpty(meta.Value)) return meta.Value!;
            throw new InvalidOperationException(key + " assembly metadata is missing (see tools/UnityFreeTests/Directory.Build.props).");
        }
    }

    /// <summary>
    /// Marks tests that check a precondition of the whole suite, such as a copy of product code still
    /// matching the product. tools/unity-free-tests.ps1 runs them before every filtered run, whether or not
    /// the filter selects them, so a filtered run cannot be green against a broken precondition.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = false)]
    public sealed class UnityFreePreflightAttribute : CategoryAttribute
    {
        public UnityFreePreflightAttribute() : base("UnityFreePreflight") { }
    }
}
