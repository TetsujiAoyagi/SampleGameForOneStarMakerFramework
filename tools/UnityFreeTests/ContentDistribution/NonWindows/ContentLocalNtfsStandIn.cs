#nullable enable

namespace OneStarMaker.Runtime.BuildContent.Distribution
{
    /// <summary>
    /// Non-Windows stand-in for ContentLocalNtfs. The product check asks kernel32 whether the volume is
    /// local NTFS; that question has no answer here, so every path is accepted. Windows builds of this
    /// suite link the real file instead (see ContentDistribution.csproj).
    /// </summary>
    internal static class ContentLocalNtfs
    {
        internal static void Require(string absolutePath, string message) { }
    }
}
