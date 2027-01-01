#nullable enable

using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using UnityEngine;

namespace OneStarMaker.Editor.Build.Content
{
    /// <summary>
    /// 出力先の印（<c>osm-build-output.mark</c>）: その folder の中を build が消してよい事と、どの project の出力先かを示す。
    /// 利用者が選んだ出力先を使ってよいかの判定（読むだけ）と、印を置く操作を持つ。印の file は出力先が所有し、ここは状態を持たない。
    /// </summary>
    /// <remarks>
    /// build は出力先の中の workspace を空にするので、印の無い中身の在る folder は使わない。OSM の規約の出力先は印なしで使い、印も置かないが、
    /// 別の project がその中を選ぶ事は在りうるので、別の project の印の検査（<see cref="RejectForeignMark"/>）はどの出力先にも掛ける。
    /// 所有を調べてから最初に書くまでの間に他の project が割り込むと検査が無意味になるので、その 2 つは <see cref="Exclusively"/> の中で続けて行う。
    /// その後の掃除・Unity の build・複写の間は排他を持たない。代わりに、build の workspace の中を出力先に選ぶ事を、使用中かに依らず拒む。
    /// </remarks>
    internal static class BuildOutputRoot
    {
        // 中身は JSON だが、名前を .json にしない。規約の出力先の overlay folder を別の project が選ぶと、印と再利用の記録（<contentSet>.json と
        // 別名の .json.tmp）が同じ folder に並ぶ。contentSet の名前に依らず重ならない名前なら、記録の置き換えが印を消さない。
        internal const string MarkFileName = "osm-build-output.mark";
        private const int MarkVersion = 1;
        // 出力先ごとの名前にしない。上の階層と下の階層を別々に選んだ 2 つの build も、互いの印と書き込みを見落とさないようにする。
        private const string ExclusionName = @"Global\OneStarMaker.BuildOutputRoot";
        internal static readonly TimeSpan ExclusionTimeout = TimeSpan.FromSeconds(60);
        private const string Remedy = " Choose another folder, or empty that folder yourself.";

        // Unity が所有・管理する project の folder。Assets などへ書くと import が走り、Library などは Unity が断りなく消す。
        private static readonly string[] ManagedFolders =
            { "Assets", "Packages", "ProjectSettings", "Library", "Temp", "Logs", "UserSettings", "obj" };

        /// <summary>
        /// 出力先の所有の確認と最初の書き込みを、この PC の全ての project の間で 1 つずつ行う。短く終わる事だけを中で行い、掃除や Unity の build は入れない。
        /// <paramref name="timeout"/> の間に順番が来なければ、何もせずに <see cref="IOException"/>。
        /// </summary>
        internal static void Exclusively(TimeSpan timeout, Action action)
        {
            Mutex mutex;
            try { mutex = new Mutex(false, ExclusionName); }
            catch (UnauthorizedAccessException ex) { throw new IOException("The build output lock is held by another user.", ex); }
            using (mutex)
            {
                bool held;
                // 持ち主の process が途中で落ちた。所有の確認は中でやり直すので、そのまま続けてよい。
                try { held = mutex.WaitOne(timeout); }
                catch (AbandonedMutexException) { held = true; }
                if (!held) throw new IOException("Another build is still claiming its output folder. This build did not start and wrote nothing; try again.");
                try { action(); }
                finally { mutex.ReleaseMutex(); }
            }
        }

        /// <summary>規約の外の出力先を使ってよいかを、何も書かずに調べる。使えなければ理由を持つ <see cref="ArgumentException"/>。</summary>
        internal static void RequireUsable(string projectRoot, string root)
        {
            foreach (var name in ManagedFolders)
            {
                var managed = Path.Combine(projectRoot, name);
                if (BuildContentCoordinator.SamePath(managed, root) || BuildContentCoordinator.Contained(managed, root))
                    throw new ArgumentException("Output root '" + root + "' is inside the project's " + name + " folder. Choose a folder outside it.");
            }
            for (var folder = root; folder != null; folder = Path.GetDirectoryName(folder))
                if (IsLink(folder))
                    throw new ArgumentException("Output root '" + root + "' goes through a link: " + folder + ". Choose a folder that is not behind a link.");
            // 上の階層の印は、自分の project の物でも拒む。外側の build が空にする workspace の中を選べてしまうので。
            var outer = NearestMark(Path.GetDirectoryName(root));
            if (outer != null)
                throw new ArgumentException("Output root '" + root + "' is inside another build output (mark: '" + outer + "')." + Remedy);
            // 規約の出力先は印を持たないので、その workspace の中は印では見分けられない。空に見えても、build が空にして Unity に書かせ、
            // 丸ごと成果物へ写す場所なので、path の形で拒む。
            if (IsInsideWorkspace(root))
                throw new ArgumentException("Output root '" + root + "' is inside a build workspace (work/" + BuildContentCoordinator.TargetName +
                                            "), which builds clear and copy. Choose a folder outside it.");
            if (File.Exists(MarkPath(root)))
            {
                RejectForeignMark(projectRoot, root);
                return;
            }
            if (File.Exists(root)) throw new ArgumentException("Output root '" + root + "' is a file. Choose a folder.");
            if (Directory.Exists(root) && Directory.EnumerateFileSystemEntries(root).Any())
                throw new ArgumentException("Output root '" + root + "' is not empty and has no build output mark (" + MarkFileName + ")." + Remedy);
        }

        /// <summary>出力先自身か上の階層に別の project の印が在れば <see cref="ArgumentException"/>。読めない印・未知の版の印も別の project の物として扱う。</summary>
        internal static void RejectForeignMark(string projectRoot, string root)
        {
            for (var mark = NearestMark(root); mark != null; mark = NearestMark(Path.GetDirectoryName(Path.GetDirectoryName(mark))))
                if (!IsOwn(projectRoot, mark))
                    throw new ArgumentException("Output root '" + root + "' belongs to the build output of another project (mark: '" + mark + "')." + Remedy);
        }

        /// <summary>
        /// 自分の project の印を置く（既に在ればそのまま使う）。<see cref="Exclusively"/> が届かない所（別の PC の共有 folder）から
        /// 同じ空の folder を同時に選んでも、作れるのは 1 つだけで、負けた側は読み直した印が自分の物でないので失敗する。
        /// </summary>
        internal static void PlaceMark(string projectRoot, string root)
        {
            Directory.CreateDirectory(root);
            var path = MarkPath(root);
            try
            {
                using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
                var bytes = new UTF8Encoding(false).GetBytes(JsonUtility.ToJson(
                    new Mark { version = MarkVersion, projectRoot = Path.GetFullPath(projectRoot) }, true));
                stream.Write(bytes, 0, bytes.Length);
            }
            catch (IOException) when (File.Exists(path))
            {
                // 既に在る。誰の印かは下で読み直して決める。
            }
            RejectForeignMark(projectRoot, root);
        }

        /// <summary>
        /// 出力先より下の、workspace までの階層に印が在れば失敗する。workspace の外側に在っても、<c>work</c> の下を別の出力先に選んだ物の
        /// 配置（<c>content</c> など）と contentSet の名前が重なると、その出力先の成果物を workspace として空にしてしまう。
        /// </summary>
        internal static void RejectMarkOnWorkspacePath(string root, string workspace)
        {
            for (var folder = workspace; folder != null && BuildContentCoordinator.Contained(root, folder); folder = Path.GetDirectoryName(folder))
                RejectMark(MarkPath(folder));
        }

        /// <summary>workspace の中の file が別の出力先の印なら失敗する。</summary>
        internal static void RejectMark(string file)
        {
            if (string.Equals(Path.GetFileName(file), MarkFileName, StringComparison.OrdinalIgnoreCase) && File.Exists(file))
                throw new IOException("The workspace holds another build output and is not used (mark: '" + file + "')." + Remedy);
        }

        /// <summary>path 自身がリンク（junction・symbolic link などの reparse point）か。無い path は false。リンク先が無いリンクは true。</summary>
        internal static bool IsLink(string path)
        {
            try { return (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0; }
            catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException) { return false; }
        }

        // どの出力先の build も、workspace を work/<target> か work/<target>.units の下に置く。
        private static bool IsInsideWorkspace(string root)
        {
            for (var folder = root; folder != null; folder = Path.GetDirectoryName(folder))
            {
                var name = Path.GetFileName(folder);
                if ((IsName(name, BuildContentCoordinator.TargetName) || IsName(name, BuildContentCoordinator.TargetName + BuildContentUnits.UnitWorkspaceSuffix)) &&
                    IsName(Path.GetFileName(Path.GetDirectoryName(folder)), "work"))
                    return true;
            }
            return false;
        }

        private static bool IsName(string? name, string expected) => string.Equals(name, expected, StringComparison.OrdinalIgnoreCase);

        private static string MarkPath(string folder) => Path.Combine(folder, MarkFileName);

        private static string? NearestMark(string? folder)
        {
            for (; folder != null; folder = Path.GetDirectoryName(folder))
                if (File.Exists(MarkPath(folder))) return MarkPath(folder);
            return null;
        }

        private static bool IsOwn(string projectRoot, string mark)
        {
            try
            {
                var value = JsonUtility.FromJson<Mark>(File.ReadAllText(mark));
                // 印を書く側は正規化した絶対 path を書く。相対 path や drive 相対の path は、読む側の作業 directory で指す物が変わるので根拠にしない。
                return value != null && value.version == MarkVersion && Path.IsPathFullyQualified(value.projectRoot)
                       && string.Equals(Path.GetFullPath(value.projectRoot), value.projectRoot, StringComparison.Ordinal)
                       && BuildContentCoordinator.SamePath(value.projectRoot, projectRoot);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException) { return false; }
        }

        [Serializable] private sealed class Mark
        {
            public int version;
            public string projectRoot = "";
        }
    }
}
