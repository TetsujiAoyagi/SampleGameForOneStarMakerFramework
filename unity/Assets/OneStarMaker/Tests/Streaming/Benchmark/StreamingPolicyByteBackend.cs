#nullable enable

using Cysharp.Threading.Tasks;
using OneStarMaker.Runtime.Streaming;
using static OneStarMaker.Tests.Streaming.Benchmark.StreamingPolicyByteRecords;

namespace OneStarMaker.Tests.Streaming.Benchmark
{
    internal sealed class StreamingPolicyByteBackend : ISceneStreamingBackend
    {
        private readonly ISceneStreamingBackend _inner;
        private readonly StreamingPolicyByteProbe _probe;

        internal StreamingPolicyByteBackend(ISceneStreamingBackend inner, StreamingPolicyByteProbe probe)
        {
            _inner = inner;
            _probe = probe;
        }

        public bool IsLoaded(string cellId) => _inner.IsLoaded(cellId);

        public UniTask RequestAdd(string cellId, int priority)
        {
            _probe.BeginRequest(Kind.Add);
            try
            {
                return _inner.RequestAdd(cellId, priority);
            }
            finally
            {
                _probe.EndRequest(Kind.Add);
            }
        }

        public UniTask RequestRemove(string cellId)
        {
            _probe.BeginRequest(Kind.Remove);
            try
            {
                return _inner.RequestRemove(cellId);
            }
            finally
            {
                _probe.EndRequest(Kind.Remove);
            }
        }
    }
}
