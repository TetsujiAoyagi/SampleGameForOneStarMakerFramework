#nullable enable

using System;
using System.IO;
using System.Text;

namespace OneStarMaker.Runtime.SceneSystem
{
    /// <summary>
    /// K2b の仮配線の記録の file。1 行 1 事実を追記する（tab 区切り）。環境変数 OSM_SPIKE_KERNEL_RECORD が path で、無ければ書かない。
    /// 書くだけで、配線は読まない。行ごとに flush するので、process が落ちても、終わらなかった test までの行が残る。
    /// </summary>
    internal static class KernelWiringRecord
    {
        internal const string Variable = "OSM_SPIKE_KERNEL_RECORD";

        private static StreamWriter? s_writer;
        private static bool s_opened;

        /// <summary>記録するか。呼び手は、引数の文字列を作る前にこれを見る。</summary>
        internal static bool IsOn => Open() != null;

        /// <summary>段を 1 つ始めた。</summary>
        internal static void Stage(long director, string instance, string stage) => Write("STAGE", director, instance, stage);

        /// <summary>候補の時に旧い寿命の手順へ入った。</summary>
        internal static void OldPath(long director, string name) => Write("OLD", director, name);

        /// <summary>中核に対応する事実の無い読み口が呼ばれた。</summary>
        internal static void InternalRead(long director, string name) => Write("INTERNAL", director, name);

        /// <summary>adapter の誤り・遷移の拒否・通知の受け手の例外。</summary>
        internal static void Error(long director, string kind, string detail) => Write("ERROR", director, kind, detail);

        /// <summary>診断の文字列にする。telemetry の組立の検査が、配線の中の文字列化を telemetry の物と区別できないので、ここに寄せる。</summary>
        internal static string Text(object? value) => value?.ToString() ?? string.Empty;

        internal static void Write(string kind, params object[] fields)
        {
            StreamWriter? writer = Open();
            if (writer == null)
            {
                return;
            }

            var line = new StringBuilder(kind);
            foreach (object field in fields)
            {
                line.Append('\t').Append(field.ToString()!.Replace('\t', ' ').Replace("\r", "").Replace('\n', ' '));
            }

            writer.WriteLine(line.ToString());
        }

        private static StreamWriter? Open()
        {
            if (s_opened)
            {
                return s_writer;
            }

            s_opened = true;
            string? path = Environment.GetEnvironmentVariable(Variable);
            if (string.IsNullOrEmpty(path))
            {
                return null;
            }

            var stream = new FileStream(path, FileMode.Append, FileAccess.Write, FileShare.ReadWrite);
            s_writer = new StreamWriter(stream, new UTF8Encoding(false)) { AutoFlush = true };
            s_writer.WriteLine("SWITCH\t" + (Environment.GetEnvironmentVariable(KernelWiringSwitch.Variable) ?? "none"));
            return s_writer;
        }
    }
}
