#nullable enable

using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using OneStarMaker.Runtime.BuildContent;
using OneStarMaker.Runtime.BuildContent.Distribution;

namespace OneStarMaker.Runtime.ContentResolution
{
    /// <summary>その起動に必要な全 content 単位が登録されるまで待つ、アプリ寿命の窓口。</summary>
    public sealed class ContentReadiness
    {
        private readonly Func<ContentDirectorySession?> _readSession;

        // Factory 作成時に session がまだ登録されていない起動もある。
        internal ContentReadiness(Func<ContentDirectorySession?> readSession) => _readSession = readSession;

        /// <summary>待機の結果。</summary>
        public enum Status
        {
            Ready,
            Failed,
            Canceled,
        }

        /// <summary>登録を完了できなかった理由。取得元の分類は既存の取得結果に従う。</summary>
        public enum FailureKind
        {
            None,
            Unreachable,
            NotFound,
            Integrity,
            Stopped,
            Other,
        }

        /// <summary>状態、失敗の分類、元の診断を返す。例外がなければ <see cref="Failure"/> は null。</summary>
        public readonly struct Result
        {
            public Result(Status status, FailureKind failureKind = FailureKind.None, Exception? failure = null)
            {
                Status = status;
                FailureKind = failureKind;
                Failure = failure;
            }

            public Status Status { get; }
            public FailureKind FailureKind { get; }
            public Exception? Failure { get; }
        }

        /// <summary>
        /// Unity の main thread から呼び、現在の単位 session の未登録単位を索引順に要求する。
        /// 単位 session がなければ、登録前や解除後も同期で <see cref="Status.Ready"/> が返る。
        /// 供給停止の <see cref="FailureKind.Stopped"/> は、現存する単位 session で確認する。
        /// </summary>
        /// <remarks>
        /// Ready に必要な予算には、全単位と保持対象を同時に収める余裕が要る。
        /// 呼び手の取消はこの待ちだけに効き、供給へ渡した要求は続く。
        /// Ready の判定は、全単位の登録と供給が受付中であることを確認した時点で行う。
        /// </remarks>
        public async UniTask<Result> EnsureAllAsync(CancellationToken token)
        {
            var session = _readSession();
            var units = session?.VerifiedUnits;
            if (session == null || units == null) return new Result(Status.Ready);

            var supply = session.Supply;
            if (!session.IsAccepting || (supply != null && supply.IsStopped))
                return new Result(Status.Failed, FailureKind.Stopped);
            if (supply == null) return new Result(Status.Failed, FailureKind.Other);

            foreach (var unit in units.Index.Units)
            {
                if (!session.IsAccepting || supply.IsStopped)
                    return new Result(Status.Failed, FailureKind.Stopped);
                if (token.IsCancellationRequested) return new Result(Status.Canceled);
                if (session.HasUnit(unit.Name)) continue;

                try
                {
                    await supply.EnsureRegisteredAsync(unit.Name, token);
                }
                catch (OperationCanceledException failure) when (token.IsCancellationRequested && failure.CancellationToken == token)
                {
                    // 待ち手の取消が先に完了した場合は、直後の供給停止で結果を上書きしない。
                    return new Result(Status.Canceled);
                }
                catch (Exception failure)
                {
                    if (!session.IsAccepting || supply.IsStopped)
                        return new Result(Status.Failed, FailureKind.Stopped, failure);

                    var exhausted = (failure as ContentUnitSupplyException)?.Exhausted;
                    var kind = exhausted switch
                    {
                        ContentExhaustedClass.Unreachable => FailureKind.Unreachable,
                        ContentExhaustedClass.Absent => FailureKind.NotFound,
                        ContentExhaustedClass.Integrity => FailureKind.Integrity,
                        _ => FailureKind.Other,
                    };
                    return new Result(Status.Failed, kind, failure);
                }
            }

            if (!session.IsAccepting || supply.IsStopped)
                return new Result(Status.Failed, FailureKind.Stopped);
            return new Result(token.IsCancellationRequested ? Status.Canceled : Status.Ready);
        }
    }
}
