#nullable enable

using System;
using System.Collections.Generic;
using UnityEngine;

namespace OneStarMaker.Runtime.BuildContent.Distribution
{
    // All destructive transaction bodies are synchronous. An outer scope defers delivery across a deletion lease that
    // also covers work before the transaction. No scope is held across an await.
    internal sealed class ContentCacheLog : IDisposable
    {
        [ThreadStatic] private static ContentCacheLog? _active;
        private readonly string _operation;
        private readonly List<string> _events = new();

        internal static Action<string> Sink { get; set; } = message => Debug.LogFormat(LogType.Log, LogOption.NoStacktrace, null, "{0}", message);

        private ContentCacheLog(string operation) => _operation = operation;

        internal static ContentCacheLog? Begin(string operation)
        {
            if (_active != null) return null;
            return _active = new ContentCacheLog(operation);
        }

        internal static void Add(string path, string reason, bool renamed, bool removed)
        {
            var scope = _active;
            if (scope == null) return;
            scope._events.Add("[ContentCache] operation=" + scope._operation + " path=" + SingleLine(path)
                + " reason=" + SingleLine(reason) + " renamed=" + renamed + " removed=" + removed);
        }

        public void Dispose()
        {
            _active = null;
            foreach (var line in _events)
            {
                try { Sink(line); }
                catch (Exception ex) when (ex is not OutOfMemoryException) { /* The cache change is already committed. */ }
            }
        }

        private static string SingleLine(string value) => value.Replace("\r", "\\r").Replace("\n", "\\n");
    }
}
