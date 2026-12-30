#nullable enable

namespace OneStarMaker.Foundation.UpdateSystem
{
    /// <summary>
    /// Layer が組み立てた batch を実行する backend 境界。
    /// managed path / native path のどちらもここに集約し、
    /// Layer は「誰をこの phase で走らせるか」の決定だけに責務を絞る。
    /// </summary>
    public interface IUpdateExecutionBackend
    {
        /// <summary>
        /// batch の managed Element を順に実行する。
        /// managed Element を実行する backend は、Element ごとに例外を隔離する責任を持つ。
        /// Coordinator と Layer は捕まえないので、ここから出た例外はそのフレームの残りを止める。
        /// </summary>
        void ExecuteManaged(in ManagedExecutionBatch batch);

        void ExecuteNative<TState>(NativeExecutionBatch<TState> batch)
            where TState : unmanaged;
    }
}
