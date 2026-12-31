#nullable enable

namespace OneStarMaker.Runtime.AssetManagement.Internal
{
    /// <summary>
    /// content の Scene の load の区間を外へ知らせる口。AssetManagement は計測の型も時刻も知らず、起きた事だけを知らせる。
    /// App に 1 つで、AssetManagement の constructor で渡す。渡さなければ何も知らせない。
    /// </summary>
    internal interface IContentSceneLoadObserver
    {
        /// <summary>
        /// load 1 件の始まり。引数の検査の後、gate を待つ前に呼ぶ。null を返した load は観測しない。
        /// 複数の load が同時に gate を待つので、load ごとの状態はここには持たず、返す物に持たせる。
        /// </summary>
        IContentSceneLoadObservation? Begin();
    }

    /// <summary>load 1 件の観測。通らなかった区間の通知は来ない（gate を待つ間の取消なら <see cref="Ended"/> と <see cref="Completed"/> だけ）。</summary>
    internal interface IContentSceneLoadObservation
    {
        void GateAcquired();
        void NativeStarted();
        void NativeEnded();

        /// <summary>load の終わり。gate を返す前に呼ぶ。返した後だと、次の load の開始より遅い時刻を終わりとして記録しうる。</summary>
        void Ended();

        /// <summary>結果。gate を返した後に呼ぶ。記録の書き出しに掛かる時間で、次の load を待たせないため。</summary>
        void Completed(string sceneIdentity, ContentSceneLoadOutcome outcome);
    }

    internal enum ContentSceneLoadOutcome
    {
        Completed,
        AlreadyLoaded,
        Canceled,
        Failed,
    }
}
