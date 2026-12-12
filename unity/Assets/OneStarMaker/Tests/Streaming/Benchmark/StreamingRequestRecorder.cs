#nullable enable

using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using OneStarMaker.Runtime.Streaming;

namespace OneStarMaker.Tests.Streaming.Benchmark
{
    // Controller への要求だけを記録し、戻り値と実行順は元の模型のままにする。
    internal sealed class StreamingRequestRecorder : ISceneStreamingBackend
    {
        internal readonly struct Request
        {
            public Request(string id, int priority, bool add) { Id = id; Priority = priority; Add = add; }
            public string Id { get; }
            public int Priority { get; }
            public bool Add { get; }
        }
        private readonly ISceneStreamingBackend _inner;
        public readonly List<Request> Requests = new();
        public StreamingRequestRecorder(ISceneStreamingBackend inner) { _inner = inner; }
        public bool IsLoaded(string cellId) => _inner.IsLoaded(cellId);
        public UniTask RequestAdd(string cellId, int priority)
        {
            Requests.Add(new Request(cellId, priority, true));
            return _inner.RequestAdd(cellId, priority);
        }
        public UniTask RequestRemove(string cellId)
        {
            Requests.Add(new Request(cellId, 0, false));
            return _inner.RequestRemove(cellId);
        }
    }
}
