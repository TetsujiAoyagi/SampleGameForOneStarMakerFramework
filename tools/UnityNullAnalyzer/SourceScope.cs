#nullable enable

using System;

namespace OSM.UnityNullAnalyzer
{
    internal static class SourceScope
    {
        private static readonly string[] ProjectBoundaries = { "/unity/Assets/", "/unity/Packages/", "/unity/Library/" };

        internal static bool Contains(string path)
        {
            path = path.Replace('\\', '/');
            if (!path.EndsWith(".cs", StringComparison.Ordinal) ||
                Array.IndexOf(path.Split('/'), "..") >= 0)
            {
                return false;
            }

            if (path[0] == '/' || (path.Length >= 3 && path[1] == ':' && path[2] == '/'))
            {
                var projectStart = -1;
                foreach (var boundary in ProjectBoundaries)
                {
                    var index = path.IndexOf(boundary, StringComparison.Ordinal);
                    if (index < 0)
                        continue;

                    if (projectStart >= 0 || path.IndexOf(boundary, index + 1, StringComparison.Ordinal) >= 0)
                        return false;

                    projectStart = index + "/unity/".Length;
                }

                if (projectStart < 0)
                    return false;

                path = path.Substring(projectStart);
            }

            return path.StartsWith("Assets/OneStarMaker/", StringComparison.Ordinal) ||
                   path.StartsWith("Assets/SampleGame/", StringComparison.Ordinal);
        }
    }
}
