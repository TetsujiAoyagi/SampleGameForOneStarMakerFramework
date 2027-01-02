#nullable enable

namespace DebugStudio.Export.Tests.Elastic;

/// <summary>
/// Windows で書いた期待 path を、検査を実行する OS の区切りで読み替える。
/// </summary>
internal static class HostPathExpectation
{
    /// <summary>
    /// 製品は渡された root を書き換えず、足す部分だけを実行 OS の区切りでつなぐ。
    /// そのため Windows 以外でも root の中の <c>\</c> は残し、root より後ろだけを <c>/</c> にする。
    /// 製品と同じ Path.Combine で組み直すと誤りも一緒に写すので、期待は literal から作る。
    /// </summary>
    public static string FromWindows(string root, string windowsPath)
    {
        Assert.StartsWith(root + @"\", windowsPath, StringComparison.Ordinal);

        return OperatingSystem.IsWindows()
            ? windowsPath
            : root + windowsPath[root.Length..].Replace('\\', '/');
    }
}
