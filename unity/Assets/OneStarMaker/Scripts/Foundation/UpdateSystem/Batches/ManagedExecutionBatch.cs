#nullable enable

using System;
using System.Collections.Generic;

namespace OneStarMaker.Foundation.UpdateSystem
{
    /// <summary>
    /// managed fallback path が backend へ渡す dispatch 単位。
    /// scheduler 時代の「IReadOnlyList をそのまま投げる」設計をやめ、
    /// phase / context / handle / element のまとまりとして境界を固定する。
    /// </summary>
    public readonly struct ManagedExecutionBatch
    {
        private readonly ManagedElementFailureLog _failureLog;

        public ManagedExecutionBatch(
            UpdateExecutionPhase phase,
            IReadOnlyList<UpdateHandle> handles,
            IReadOnlyList<IUpdateElement> elements,
            in UpdateFrameContext context)
            : this(phase, handles, elements, in context, layerId: null, ManagedElementFailureLog.UnityOnly)
        {
        }

        internal ManagedExecutionBatch(
            UpdateExecutionPhase phase,
            IReadOnlyList<UpdateHandle> handles,
            IReadOnlyList<IUpdateElement> elements,
            in UpdateFrameContext context,
            string? layerId,
            ManagedElementFailureLog failureLog)
        {
            Phase = phase;
            Handles = handles ?? throw new ArgumentNullException(nameof(handles));
            Elements = elements ?? throw new ArgumentNullException(nameof(elements));
            Context = context;
            LayerId = layerId;
            _failureLog = failureLog;
        }

        public UpdateExecutionPhase Phase { get; }

        public IReadOnlyList<UpdateHandle> Handles { get; }

        public IReadOnlyList<IUpdateElement> Elements { get; }

        public UpdateFrameContext Context { get; }

        public int Count => Elements.Count;

        /// <summary>この batch を組み立てた Layer の id。公開 ctor で作った batch では null。</summary>
        internal string? LayerId { get; }

        /// <summary>
        /// backend が捕まえた <paramref name="index"/> 番目の Element の例外を記録する。
        /// loop の途中から呼ばれるので、handle が無い batch でも、記録に失敗しても投げない。
        /// </summary>
        internal void ReportElementFailure(int index, Exception exception)
        {
            _failureLog.Report(in this, index, exception);
        }
    }
}
