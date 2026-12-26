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
            var request = new PendingAssetRequest<T>(owner);
            if (_inFlight.TryGetValue(key.Canonical, out var requests))
            {
                requests.Add(request);
            }
            else
            {
                requests = new List<PendingAssetRequest> { request };
                // Joiners may arrive inside the backend call, including for synchronous completion.
                _inFlight.Add(key.Canonical, requests);
                CompletePendingAssetLoad<T>(key, _backend, requests, ct).Forget();
            }
            return request.Completion.Task;
        }

        private async UniTaskVoid CompletePendingAssetLoad<T>(AssetKey key, IAssetBackend issuer,
            List<PendingAssetRequest> requests, CancellationToken ct) where T : UnityEngine.Object
        {
            IBackendAsset token;
            try
            {
                // The first caller's cancellation still belongs to this shared backend request.
                token = await issuer.LoadAssetAsync<T>(key.Address, ct);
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

        private abstract class PendingAssetRequest
        {
            internal abstract bool Commit(AssetManagement assets, AssetKey key, IBackendAsset token);
            internal abstract void Publish();
            internal abstract void PublishFailure(Exception error);
        }

        private sealed class PendingAssetRequest<T> : PendingAssetRequest where T : UnityEngine.Object
        {
            private readonly AssetOwner _owner;
            private AssetHandle<T>? _handle;
            private Exception? _error;
            internal readonly UniTaskCompletionSource<IAssetHandle<T>> Completion = new();

            internal PendingAssetRequest(AssetOwner owner) => _owner = owner;

            internal override bool Commit(AssetManagement assets, AssetKey key, IBackendAsset token)
            {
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
                if (_error != null) PublishFailure(_error);
                else Completion.TrySetResult(_handle!);
            }

            internal override void PublishFailure(Exception error) => Completion.TrySetException(error);
        }
    }
}
