#nullable enable

using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using OneStarMaker.Runtime.AssetManagement.Internal;
using UnityEngine;

namespace OneStarMaker.Runtime.AssetManagement
{
    public sealed partial class AssetManagement
    {
        private readonly Dictionary<string, List<PendingAssetRequest>> _inFlight = new(StringComparer.Ordinal);

        private UniTask<IAssetHandle<T>> JoinPendingAssetLoad<T>(AssetKey key, AssetOwner owner, CancellationToken ct)
            where T : UnityEngine.Object
        {
            var request = new PendingAssetRequest<T>(owner, ct);
            if (_inFlight.TryGetValue(key.Canonical, out var requests))
            {
                requests.Add(request);
            }
            else
            {
                requests = new List<PendingAssetRequest> { request };
                // Joiners may arrive inside the backend call, including for synchronous completion.
                _inFlight.Add(key.Canonical, requests);
                CompletePendingAssetLoad<T>(key, _backend, requests).Forget();
            }
            // backend が呼び出しの中で終わっていれば、もう決まっていて登録しない。
            request.WatchCancellation();
            return request.Completion.Task;
        }

        private async UniTaskVoid CompletePendingAssetLoad<T>(AssetKey key, IAssetBackend issuer,
            List<PendingAssetRequest> requests) where T : UnityEngine.Object
        {
            IBackendAsset token;
            try
            {
                // 共有のロードなので、誰か 1 人の取消では止めない。取消は要求ごとに、待ちだけを止める。
                token = await issuer.LoadAssetAsync<T>(key.Address, CancellationToken.None);
            }
            catch (Exception ex)
            {
                _inFlight.Remove(key.Canonical);
                foreach (var request in requests) request.PublishFailure(ex);
                return;
            }

            _inFlight.Remove(key.Canonical);
            // Commit every surviving acquisition before returning a token or resuming any caller.
            // The first continuation can immediately release its own acquisition or request this key again.
            var adopted = false;
            foreach (var request in requests)
                adopted |= request.Commit(this, key, token);

            if (!adopted)
                ReleaseUnusedAddressableToken(issuer, token);

            foreach (var request in requests) request.Publish();
        }

        private static void ReleaseUnusedAddressableToken(IAssetBackend issuer, IBackendAsset token)
        {
            try { issuer.Release(token); }
            catch (Exception ex)
            {
                // The unused token has no ledger entry. A failed release cannot roll back acquisitions.
                try { Debug.LogException(ex); }
                catch (Exception) { }
            }
        }

        /// <summary>
        /// 合流したロードを待つ 1 つの要求。結末（取得・失敗・取消）は、先に来た方で 1 回だけ決まる。取得が決まった後の取消は効かず、
        /// handle が届く（台帳に入った handle を、誰も受け取らない事が無いように）。取消は別の thread から来うるので、決めるのは不可分に
        /// 行い、待ち手の続きは main thread で走らせる。
        /// </summary>
        private abstract class PendingAssetRequest
        {
            private readonly CancellationToken _ct;
            private CancellationTokenRegistration _registration;
            private int _decided;

            protected PendingAssetRequest(CancellationToken ct) => _ct = ct;

            internal abstract bool Commit(AssetManagement assets, AssetKey key, IBackendAsset token);
            internal abstract void Publish();
            internal abstract void PublishFailure(Exception error);
            protected abstract void PublishCanceled(CancellationToken ct);

            internal void WatchCancellation()
            {
                if (!_ct.CanBeCanceled || Volatile.Read(ref _decided) != 0) return;
                _registration = _ct.Register(static state => ((PendingAssetRequest)state!).Cancel(), this);
                // 登録の間に決まっていたら、決めた側は登録を外せていない。
                if (Volatile.Read(ref _decided) != 0) _registration.Dispose();
            }

            /// <summary>結末を自分のものにする。既に決まっていれば偽。</summary>
            protected bool TryDecide()
            {
                if (Interlocked.CompareExchange(ref _decided, 1, 0) != 0) return false;
                _registration.Dispose();
                return true;
            }

            private void Cancel()
            {
                if (TryDecide()) PublishCanceledOnMainThread().Forget();
            }

            private async UniTaskVoid PublishCanceledOnMainThread()
            {
                await UniTask.SwitchToMainThread();
                PublishCanceled(_ct);
            }
        }

        private sealed class PendingAssetRequest<T> : PendingAssetRequest where T : UnityEngine.Object
        {
            private readonly AssetOwner _owner;
            private AssetHandle<T>? _handle;
            private Exception? _error;
            internal readonly UniTaskCompletionSource<IAssetHandle<T>> Completion = new();

            internal PendingAssetRequest(AssetOwner owner, CancellationToken ct) : base(ct) => _owner = owner;

            internal override bool Commit(AssetManagement assets, AssetKey key, IBackendAsset token)
            {
                if (!TryDecide()) return false;
                try
                {
                    _handle = assets.AcquireHandle<T>(key, token, _owner);
                    return ReferenceEquals(_handle.Asset!.Backend, token);
                }
                catch (Exception ex)
                {
                    _error = ex;
                    return false;
                }
            }

            internal override void Publish()
            {
                if (_error != null) Completion.TrySetException(_error);
                else if (_handle != null) Completion.TrySetResult(_handle);
            }

            internal override void PublishFailure(Exception error)
            {
                if (TryDecide()) Completion.TrySetException(error);
            }

            protected override void PublishCanceled(CancellationToken ct) => Completion.TrySetCanceled(ct);
        }
    }
}
