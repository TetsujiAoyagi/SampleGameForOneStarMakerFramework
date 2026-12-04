#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.BuildContent.Distribution;
using UnityEngine;
using UnityEngine.TestTools;

namespace OneStarMaker.Tests.Editor.ContentUnits
{
    /// <summary>
    /// 単位の build の Play の検証の 1 process（docs/unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md「製品の経路で単位を作って載せる」）。driver（tools/s44b1-content-units.ps1）が
    /// 環境変数で run の外部 root（S44B1_ROOT）・run の id（S44B1_RUN_ID）・process の名前（S44B1_PROCESS）を渡す。
    /// 外部 root の下に、取得元（o）・cache root A（a）・cache root B（b）・record（rec/&lt;case&gt;.json）を置く。名前を短くするのは、
    /// 単位の identity と content の file 名が重なる cache の path を Mono の上限の内に収めるため。
    /// </summary>
    internal sealed class ContentUnitRun
    {
        internal const string ContentSet = "s44b1";
        internal const string Representation = "Full";
        internal const int RootSchemaVersion = 2;

        private ContentUnitRun(string root, string runId, string process) { Root = root; RunId = runId; Process = process; }

        internal string Root { get; }
        internal string RunId { get; }
        internal string Process { get; }
        internal string Origin => Path.Combine(Root, "o");
        internal string CacheA => Path.Combine(Root, "a");
        internal string CacheB => Path.Combine(Root, "b");
        internal string Records => Path.Combine(Root, "rec");

        internal static ContentUnitRun FromEnvironment()
        {
            var root = Environment.GetEnvironmentVariable("S44B1_ROOT");
            if (string.IsNullOrWhiteSpace(root)) Assert.Ignore("S44B1_ROOT is not set; this case runs only from tools/s44b1-content-units.ps1.");
            if (!Path.IsPathRooted(root)) throw new InvalidOperationException("S44B1_ROOT must be an absolute path: " + root);
            return new ContentUnitRun(Path.GetFullPath(root), Environment.GetEnvironmentVariable("S44B1_RUN_ID") ?? "",
                Environment.GetEnvironmentVariable("S44B1_PROCESS") ?? "");
        }

        internal string RecordPath(string name) => Path.Combine(Records, name + ".json");

        /// <summary>record を一時 file に書いてから置き換える（書きかけを読ませない）。</summary>
        internal void Write(string name, object record)
        {
            Directory.CreateDirectory(Records);
            var path = RecordPath(name);
            var temporary = path + ".tmp";
            File.WriteAllText(temporary, JsonUtility.ToJson(record, true));
            if (File.Exists(path)) File.Delete(path);
            File.Move(temporary, path);
        }

        internal T Read<T>(string name)
        {
            var path = RecordPath(name);
            if (!File.Exists(path)) throw new InvalidOperationException("The record " + name + " is not written: " + path);
            return JsonUtility.FromJson<T>(File.ReadAllText(path));
        }

        /// <summary>cache の installed の下の、この contentSet の単位の identity（名前の順）。</summary>
        internal static string[] InstalledIdentities(string cacheRoot)
        {
            var set = Path.Combine(cacheRoot, "installed", ContentSet);
            return Directory.Exists(set)
                ? Directory.GetDirectories(set).Select(Path.GetFileName).OrderBy(x => x, StringComparer.Ordinal).ToArray()!
                : Array.Empty<string>();
        }

        /// <summary>単位の identity（`&lt;revision&gt;.u.&lt;unit&gt;`）の単位の名前。単位の形でなければ identity のまま。</summary>
        internal static string UnitOf(string identity)
        {
            var at = identity.LastIndexOf(ContentRevisionIndex.UnitSeparator, StringComparison.Ordinal);
            return at < 0 ? identity : identity.Substring(at + ContentRevisionIndex.UnitSeparator.Length);
        }

        internal static long DirectoryBytes(string path, out int files)
        {
            files = 0;
            if (!Directory.Exists(path)) return 0;
            long bytes = 0;
            foreach (var file in Directory.GetFiles(path, "*", SearchOption.AllDirectories)) { bytes += new FileInfo(file).Length; files++; }
            return bytes;
        }
    }

    /// <summary>
    /// Unity の log の Error・Exception・Assert を数える（AC-P4 の (d)）。数える間は、log の Error で test を失敗にしない（観測を record に残し、
    /// 合否は判定の担当が record で読む）。<see cref="Stop"/> で元に戻す。
    /// </summary>
    internal sealed class ContentUnitLogCapture
    {
        private readonly List<string> _messages = new();
        private readonly bool _ignoredBefore;
        private int _errors;
        private int _exceptions;
        private bool _stopped;

        private ContentUnitLogCapture()
        {
            _ignoredBefore = LogAssert.ignoreFailingMessages;
            LogAssert.ignoreFailingMessages = true;
            Application.logMessageReceivedThreaded += OnLog;
        }

        internal static ContentUnitLogCapture Start() => new();

        internal int Errors { get { lock (_messages) return _errors; } }
        internal int Exceptions { get { lock (_messages) return _exceptions; } }
        internal string[] Messages { get { lock (_messages) return _messages.ToArray(); } }

        internal void Stop()
        {
            if (_stopped) return;
            _stopped = true;
            Application.logMessageReceivedThreaded -= OnLog;
            LogAssert.ignoreFailingMessages = _ignoredBefore;
        }

        private void OnLog(string condition, string stackTrace, LogType type)
        {
            if (type is not (LogType.Error or LogType.Exception or LogType.Assert)) return;
            lock (_messages)
            {
                if (type == LogType.Exception) _exceptions++;
                else _errors++;
                if (_messages.Count < 50) _messages.Add(type + ": " + condition);
            }
        }
    }

    /// <summary>取得元の照会（単位の identity）と bytes の口が開いた相対 path を記録する包み（AC-P3a）。</summary>
    internal sealed class ContentUnitRecordingOrigin : IContentOrigin
    {
        private readonly IContentOrigin _inner;
        internal ContentUnitRecordingOrigin(IContentOrigin inner) => _inner = inner;

        public string Id => _inner.Id;
        internal List<string> Queries { get; } = new();
        internal List<string> Opened { get; } = new();

        public Task<ContentOriginAnswer> FindAsync(ContentOriginQuery query, CancellationToken cancellationToken)
        {
            lock (Queries) Queries.Add(query.Revision ?? "(head)");
            return _inner.FindAsync(query, cancellationToken);
        }

        public IContentArtifactSource OpenArtifacts(ContentOriginEntry entry) => new Source(this, entry.Revision, _inner.OpenArtifacts(entry));

        /// <summary>索引の読みの口（取得元の root からの相対 path を同じ記録に書く）。</summary>
        internal IContentArtifactSource IndexSource(string originRoot) => new Source(this, null, new LocalContentArtifactSource(originRoot));

        private sealed class Source : IContentArtifactSource
        {
            private readonly ContentUnitRecordingOrigin _owner;
            private readonly string? _prefix;
            private readonly IContentArtifactSource _inner;
            internal Source(ContentUnitRecordingOrigin owner, string? prefix, IContentArtifactSource inner) { _owner = owner; _prefix = prefix; _inner = inner; }

            public Task<Stream> OpenReadAsync(string relativePath, CancellationToken cancellationToken)
            {
                lock (_owner.Opened) _owner.Opened.Add(_prefix == null ? relativePath : _prefix + "/" + relativePath);
                return _inner.OpenReadAsync(relativePath, cancellationToken);
            }

            public void Dispose() => _inner.Dispose();
        }
    }
}
