#nullable enable

using System;
using UnityEngine;

namespace OneStarMaker.Runtime.AssetManagement.Internal
{
    /// <summary>
    /// 観測の例外を load に届かせない包み。load 1 件ごとに作り、連携部分へもこれを渡す。
    /// </summary>
    /// <remarks>
    /// どの通知の例外も、届くと load を壊す。native の成功の後で投げれば、読み終えた Scene の token を返す所が無くなり、
    /// 後の close が失敗する。終わりの通知で投げれば、台帳に入った Scene の handle が呼出側へ届かない。
    /// 最初の例外を 1 度だけ log に出し、その load の観測をやめる（区間の欠けた記録を残さない）。
    /// </remarks>
    internal sealed class GuardedContentSceneLoadObservation : IContentSceneLoadObservation
    {
        private IContentSceneLoadObservation? _inner;

        private GuardedContentSceneLoadObservation(IContentSceneLoadObservation inner) => _inner = inner;

        internal static GuardedContentSceneLoadObservation? Begin(IContentSceneLoadObserver? observer)
        {
            if (observer == null) return null;
            try
            {
                var inner = observer.Begin();
                return inner == null ? null : new GuardedContentSceneLoadObservation(inner);
            }
            catch (Exception ex)
            {
                Report(ex);
                return null;
            }
        }

        public void GateAcquired()
        {
            try { _inner?.GateAcquired(); }
            catch (Exception ex) { Stop(ex); }
        }

        public void NativeStarted()
        {
            try { _inner?.NativeStarted(); }
            catch (Exception ex) { Stop(ex); }
        }

        public void NativeEnded()
        {
            try { _inner?.NativeEnded(); }
            catch (Exception ex) { Stop(ex); }
        }

        public void Ended()
        {
            try { _inner?.Ended(); }
            catch (Exception ex) { Stop(ex); }
        }

        public void Completed(string sceneIdentity, ContentSceneLoadOutcome outcome)
        {
            try { _inner?.Completed(sceneIdentity, outcome); }
            catch (Exception ex) { Stop(ex); }
        }

        private void Stop(Exception ex)
        {
            _inner = null;
            Report(ex);
        }

        private static void Report(Exception ex)
        {
            // 出し先の ILogHandler は利用側が差し替えられ、投げうる。報告の失敗も load に届かせない。
            try { Debug.LogException(ex); }
            catch (Exception) { }
        }
    }
}
