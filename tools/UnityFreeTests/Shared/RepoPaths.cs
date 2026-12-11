#nullable enable

using System;
using System.IO;
using System.Reflection;

namespace OneStarMaker.UnityFreeTests
{
    /// <summary>Repository paths for guards that compare a stand-in with the product source it stands in for.</summary>
    internal static class RepoPaths
    {
        internal static string Root
        {
            get
            {
                foreach (var meta in typeof(RepoPaths).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>())
                    if (meta.Key == "OsmRepoRoot" && !string.IsNullOrEmpty(meta.Value)) return meta.Value!;
                throw new InvalidOperationException("OsmRepoRoot assembly metadata is missing (see tools/UnityFreeTests/Directory.Build.props).");
            }
        }

        internal static string ReadText(string repoRelativePath)
            => File.ReadAllText(Path.Combine(Root, repoRelativePath.Replace('/', Path.DirectorySeparatorChar))).Replace("\r\n", "\n");
    }
}
