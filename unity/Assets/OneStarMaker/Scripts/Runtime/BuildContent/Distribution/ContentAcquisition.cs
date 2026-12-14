#nullable enable

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace OneStarMaker.Runtime.BuildContent.Distribution
{
    /// <summary>test だけが使う、取消の順を作る通知。</summary>
    internal sealed class ContentAcquisitionHooks
    {
        /// <summary>guard が installer へ EOF（0 byte の読み）を返す直前に、その相対 path で呼ばれる。通知の後に guard は token を見ない。</summary>
        internal Action<string>? BeforeEndOfFileReturned { get; set; }
    }

    /// <summary>
    /// 取得の調停: 取得元の列と pin から対象の組を 1 回だけ決め、到着点を見て、無ければ取得元を順に当たり、installer で install する
    /// （HANDOFF §2.4 の段と止まる規則。振り分けは <see cref="ContentAcquisitionRules"/>）。
    /// <para>
    /// 到着点（installed cache）へ書くのは installer だけで、調停は cache に書かない。調停が先に読んだ manifest は互換と identity の
    /// 判定と guard の照合にだけ使い、install の根拠にしない（installer は自分で読み直し、期待 digest で照合する）。
    /// 対象の組を決めた後に別の revision へは進まない。取得元の型や id で分岐しない。
    /// </para>
    /// <para>
    /// pin の無い取得で、調停が選んだ head が単位に分けた revision を指す時（<see cref="ContentRevisionForm.Units"/>）は install せず、
    /// <see cref="ContentAcquisitionState.UnitRevision"/>（取得元の id、revision、索引の digest）を返す。組の取得は
    /// <see cref="ContentUnitAcquisition"/> が索引の digest で行う。pin のある取得は head を見ないので、この結果にならない。
    /// </para>
    /// <para>
    /// どの thread から呼んでもよい（Unity の main thread を要らない）。取得元の呼び出しは thread pool の上で行い
    /// （<see cref="ContentOriginCallScope"/>）、呼び手の取消で待たずに打ち切る。同じ cache root に同時に 2 つ呼んでもよい: cache の lock は短い区間
    /// だけ握られ、取る側は上限まで待つ。同じ revision の 2 つの取得は合流し（後の方は先の公開を待って自分で全 hash する）、取得元から読むのは 1 回。
    /// </para>
    /// <para>
    /// 取得が検証した entry（到着点の判定、再利用の判定、公開のどれでも）は、取得の間、revision の読みの lease で守られる。公開の口
    /// （<see cref="AcquireAsync(ContentAcquisitionRequest, IReadOnlyList{ContentAcquisitionOrigin}, ContentCacheStore, CancellationToken)"/>）は
    /// 結果を返す前に lease を返す。host が取得の結果を根の宣言まで守るには <see cref="AcquireHeldAsync"/> を使う。
    /// </para>
    /// </summary>
    public static class ContentAcquisition
    {
        public static Task<ContentAcquisitionResult> AcquireAsync(ContentAcquisitionRequest request,
            IReadOnlyList<ContentAcquisitionOrigin> origins, ContentCacheStore store, CancellationToken cancellationToken)
            => AcquireAsync(request, origins, store, cancellationToken, (IProgress<ContentAcquisitionProgress>?)null, null);

        /// <param name="progress">installer へ渡した content の bytes の報告（<see cref="ContentAcquisitionProgress"/>）を受ける。
        /// 読みの thread から同期に呼ばれる（同期 context へ移さない。表示へ移すのは受け手の仕事）。</param>
        public static Task<ContentAcquisitionResult> AcquireAsync(ContentAcquisitionRequest request,
            IReadOnlyList<ContentAcquisitionOrigin> origins, ContentCacheStore store, CancellationToken cancellationToken,
            IProgress<ContentAcquisitionProgress>? progress)
            => AcquireAsync(request, origins, store, cancellationToken, progress, null);

        internal static Task<ContentAcquisitionResult> AcquireAsync(ContentAcquisitionRequest request,
            IReadOnlyList<ContentAcquisitionOrigin> origins, ContentCacheStore store, CancellationToken cancellationToken,
            ContentAcquisitionHooks? hooks)
            => AcquireAsync(request, origins, store, cancellationToken, null, hooks);

        internal static async Task<ContentAcquisitionResult> AcquireAsync(ContentAcquisitionRequest request,
            IReadOnlyList<ContentAcquisitionOrigin> origins, ContentCacheStore store, CancellationToken cancellationToken,
            IProgress<ContentAcquisitionProgress>? progress, ContentAcquisitionHooks? hooks)
        {
            // 結果を返す前に lease を返す（今の寿命）。
            using var held = await AcquireLeasedAsync(request, origins, store, cancellationToken, progress, hooks);
            return held.Result;
        }

        /// <summary>
        /// 取得して、成功（<see cref="ContentAcquisitionState.Acquired"/>・<see cref="ContentAcquisitionState.AlreadyInstalled"/>）なら検証した entry の
        /// 読みの lease を保持に持たせて返す。保持を <see cref="IDisposable.Dispose"/> するまで、どの process の追い出し・隔離・<see cref="ContentCacheStore.Clear"/>
        /// もその entry を消さない。成功でない結果は lease を持たない（空の保持）。host は根の宣言の後に保持を返す。
        /// </summary>
        public static Task<ContentHeld<ContentAcquisitionResult>> AcquireHeldAsync(ContentAcquisitionRequest request,
            IReadOnlyList<ContentAcquisitionOrigin> origins, ContentCacheStore store, CancellationToken cancellationToken,
            IProgress<ContentAcquisitionProgress>? progress = null)
            => AcquireLeasedAsync(request, origins, store, cancellationToken, progress, null);

        internal static async Task<ContentHeld<ContentAcquisitionResult>> AcquireLeasedAsync(ContentAcquisitionRequest request,
            IReadOnlyList<ContentAcquisitionOrigin> origins, ContentCacheStore store, CancellationToken cancellationToken,
            IProgress<ContentAcquisitionProgress>? progress, ContentAcquisitionHooks? hooks)
        {
            if (request == null) throw new ArgumentNullException(nameof(request));
            if (origins == null || origins.Any(x => x == null)) throw new ArgumentNullException(nameof(origins));
            if (store == null) throw new ArgumentNullException(nameof(store));
            var run = new Run(request, origins, store, hooks, progress, cancellationToken);
            try { return run.Hand(await run.ExecuteAsync(cancellationToken)); }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                // installer は取消を受けて staging と予約を片付けてから投げている。ここでは待つものが無い。
                return run.Hand(run.Finish(ContentAcquisitionState.Canceled, "Canceled by the caller."));
            }
            catch
            {
                run.ReleaseLease();
                throw;
            }
        }

        private sealed class Run
        {
            private readonly ContentAcquisitionRequest _request;
            private readonly IReadOnlyList<ContentAcquisitionOrigin> _origins;
            private readonly ContentCacheStore _store;
            private readonly ContentAcquisitionHooks? _hooks;
            private readonly IProgress<ContentAcquisitionProgress>? _progress;
            private readonly CancellationToken _caller;
            private readonly List<ContentAcquisitionAttempt> _attempts = new();
            private readonly List<string> _diagnostics = new();
            // 取得元の後片付けの失敗。打ち切った task の後片付けは別の thread から来るので、Finish で _diagnostics へ移す。
            private readonly ConcurrentQueue<string> _cleanupFailures = new();
            private ContentOriginGuard? _guard;
            private ContentCacheSnapshot? _before;
            private bool _installerCalled;
            private string? _revision;
            private string? _digest;
            private string? _indexSha256;
            private string? _targetOriginId;
            private ContentDigestAuthority? _authority;
            private bool _repaired;
            private IReadOnlyList<ContentCapacityHolder> _capacityHolders = Array.Empty<ContentCapacityHolder>();
            // 取得元ごとの最後の試行の種類（列の位置で持つ）。取得元が尽きた時の分類だけに使い、attempts の文字列を読み直さない。
            private readonly ContentOriginFailureKind[] _lastKind;
            private ContentExhaustedClass _exhausted;
            // 検証した entry の読みの lease（到着点の判定・再利用・公開のどれか）。成功の結果だけが呼び手へ渡し、それ以外は返す。
            private IDisposable? _lease;

            private void Keep(IDisposable? lease)
            {
                var previous = Interlocked.Exchange(ref _lease, lease);
                previous?.Dispose();
            }

            internal void ReleaseLease() => Keep(null);

            internal ContentHeld<ContentAcquisitionResult> Hand(ContentAcquisitionResult result)
            {
                var lease = Interlocked.Exchange(ref _lease, null);
                if (result.State is ContentAcquisitionState.Acquired or ContentAcquisitionState.AlreadyInstalled && lease != null)
                    return new ContentHeld<ContentAcquisitionResult>(result, new[] { lease });
                lease?.Dispose();
                return new ContentHeld<ContentAcquisitionResult>(result, Array.Empty<IDisposable>());
            }

            internal Run(ContentAcquisitionRequest request, IReadOnlyList<ContentAcquisitionOrigin> origins, ContentCacheStore store,
                ContentAcquisitionHooks? hooks, IProgress<ContentAcquisitionProgress>? progress, CancellationToken caller)
            {
                _request = request;
                _origins = origins;
                _store = store;
                _hooks = hooks;
                _progress = progress;
                _caller = caller;
                _lastKind = new ContentOriginFailureKind[origins.Count];
            }

            // 取得元が尽きた枝で分類の印を置く（状態と理由は今のまま）。
            private ContentAcquisitionResult FinishExhausted(ContentAcquisitionState state, string reason)
            {
                _exhausted = ContentAcquisitionRules.ClassifyExhausted(_lastKind);
                return Finish(state, reason);
            }

            internal async Task<ContentAcquisitionResult> ExecuteAsync(CancellationToken token)
            {
                // ─── 段 1: 対象を決める ───
                var targetIndex = -1;
                ContentOriginEntry? targetEntry = null;
                if (_request.Pin != null)
                {
                    _revision = _request.Pin.Revision;
                    _digest = _request.Pin.ManifestSha256;
                    _authority = ContentDigestAuthority.Pinned;
                }
                else
                {
                    for (var i = 0; i < _origins.Count && targetEntry == null; i++)
                    {
                        token.ThrowIfCancellationRequested();
                        var origin = _origins[i];
                        if (origin.Trust == ContentOriginTrust.PinnedOnly)
                        {
                            Attempt(ContentAcquisitionStage.Target, origin, "PinRequired", "This origin is trusted only with a pin.");
                            _lastKind[i] = ContentOriginFailureKind.Unanswered;
                            continue;
                        }
                        var query = await ContentOriginGuard.FindAsync(origin.Origin, new ContentOriginQuery(_request.ContentSet, _request.Target), token,
                            _cleanupFailures.Enqueue);
                        var outcome = query.Outcome == ContentQueryOutcome.Found && query.Entry!.DeclaredManifestSha256 == null
                            ? ContentQueryOutcome.MissingDigest : query.Outcome;
                        var queried = ContentAcquisitionRules.ForQuery(outcome);
                        if (queried.Action != ContentAcquisitionAction.Proceed)
                        {
                            Attempt(ContentAcquisitionStage.Target, origin, outcome.ToString(),
                                outcome == ContentQueryOutcome.MissingDigest ? "The head declares no digest." : query.Reason);
                            _lastKind[i] = queried.Kind;
                            continue;
                        }
                        targetIndex = i;
                        targetEntry = query.Entry;
                        _revision = targetEntry!.Revision;
                        _digest = targetEntry.DeclaredManifestSha256;
                        _targetOriginId = origin.Origin.Id;
                        _authority = ContentDigestAuthority.Declared;
                        if (targetEntry.Form == ContentRevisionForm.Units)
                        {
                            // 調停で選んだ head が単位の revision を指す。目的 build として install せず、下位の取得元の head へも移らずに
                            // 呼び手へ返す（取得元の順と信頼の規則はこの段の 1 か所に残し、単位の組の取得は呼び手が索引の digest で行う）。
                            Attempt(ContentAcquisitionStage.Target, origin, "UnitRevision", "Head names the unit revision " + _revision + " (index " + _digest + ").");
                            _indexSha256 = _digest;
                            _digest = null;
                            return Finish(ContentAcquisitionState.UnitRevision, "The head of " + origin.Origin.Id + " names the unit revision " + _revision + ".");
                        }
                        Attempt(ContentAcquisitionStage.Target, origin, "Target", "Head names " + _revision + " (" + _digest + ").");
                    }
                    if (targetEntry == null)
                        return FinishExhausted(ContentAcquisitionState.NotFound, "No origin named a target for " + _request.ContentSet + "/" + _request.Target + ".");
                }

                // ─── 段 2: 到着点を見る ───
                token.ThrowIfCancellationRequested();
                var arrival = await ObserveArrivalAsync(recordBefore: true, token);
                var decision = ContentAcquisitionRules.ForArrival(arrival.Observation, _request.Intent);
                if (decision.Action == ContentAcquisitionAction.End) return Finish(decision.State, arrival.Reason, arrival.Install, usageRecord: NoteArrival(arrival));

                // ─── 段 3: 取得元から取る ───
                var installRequest = new ContentInstallRequest(_digest!, _request.ContentSet, _revision!, _request.Target,
                    _request.UnityVersion, _request.RootSchemaVersion, _request.DiskBudgetBytes, _request.ProtectedRevisions)
                { Intent = _request.Intent };
                var anyIntegrity = false;
                for (var i = 0; i < _origins.Count; i++)
                {
                    token.ThrowIfCancellationRequested();
                    var origin = _origins[i];
                    var entry = targetEntry;
                    // 対象を決めた取得元は照会し直さない（同じ答えの entry を使う）。
                    if (i != targetIndex)
                    {
                        var query = await ContentOriginGuard.FindAsync(origin.Origin,
                            new ContentOriginQuery(_request.ContentSet, _request.Target, _revision), token, _cleanupFailures.Enqueue);
                        var queried = ContentAcquisitionRules.ForQuery(query.Outcome);
                        if (queried.Action != ContentAcquisitionAction.Proceed)
                        {
                            Attempt(ContentAcquisitionStage.Fetch, origin, query.Outcome.ToString(), query.Reason);
                            _lastKind[i] = queried.Kind;
                            continue;
                        }
                        entry = query.Entry;
                    }

                    using var guard = new ContentOriginGuard(origin.Origin, entry!, _digest!, _hooks?.BeforeEndOfFileReturned,
                        _cleanupFailures.Enqueue, _progress, _caller);
                    _guard = guard;
                    var pre = await guard.PreReadManifestAsync(token);
                    var preOutcome = pre.Outcome;
                    var reason = pre.Reason;
                    if (preOutcome == ContentPreReadOutcome.Matched)
                    {
                        preOutcome = ValidateManifest(pre.Bytes!, installRequest, out reason, out var files);
                        if (files != null) guard.SetExpectedFiles(files);
                    }
                    decision = ContentAcquisitionRules.ForPreRead(preOutcome);
                    if (decision.Action != ContentAcquisitionAction.Proceed)
                    {
                        Attempt(ContentAcquisitionStage.Fetch, origin, preOutcome.ToString(), reason);
                        if (decision.Action == ContentAcquisitionAction.End) return Finish(decision.State, reason);
                        anyIntegrity |= decision.Kind == ContentOriginFailureKind.Integrity;
                        _lastKind[i] = decision.Kind;
                        continue;
                    }

                    _installerCalled = true;
                    ContentInstallResult installed;
                    try
                    {
                        var leased = await new ContentInstaller(_store).InstallLeasedAsync(installRequest, guard, token);
                        installed = leased.Result;
                        Keep(leased.TakeLease());
                    }
                    catch (OperationCanceledException ex) when (token.IsCancellationRequested)
                    {
                        CollectStagingDiagnostics(ex);
                        Attempt(ContentAcquisitionStage.Fetch, origin, "Canceled", "Canceled while installing.", guard.ManifestRead);
                        throw;
                    }
                    catch (Exception ex)
                    {
                        CollectStagingDiagnostics(ex);
                        _capacityHolders = ContentCapacityHolder.From(ex);
                        var code = (ex as ContentDeliveryException)?.Code;
                        var present = Directory.Exists(_store.RevisionRoot(_request.ContentSet, _revision!));
                        decision = ContentAcquisitionRules.ForInstallFailure(code, guard.SourceFailureObserved, guard.DeliveredMismatch, present);
                        var failure = (code?.ToString() ?? ex.GetType().Name) + ": " + ex.Message
                                      + (guard.DeliveredMismatch ? " (delivered bytes: " + guard.DeliveredMismatchReason + ")"
                                          : guard.SourceFailureObserved ? " (origin: " + guard.SourceFailureReason + ")" : "");
                        if (decision.Action == ContentAcquisitionAction.ReapplyArrival)
                        {
                            Attempt(ContentAcquisitionStage.Fetch, origin, "ArrivedMeanwhile", failure, guard.ManifestRead);
                            var again = await ObserveArrivalAsync(recordBefore: false, token);
                            var final = ContentAcquisitionRules.ForArrival(again.Observation, _request.Intent);
                            // 読み直しの間に消えた時は、帰属を確かめられないので到着点の側の失敗にする。
                            return final.Action == ContentAcquisitionAction.End
                                ? Finish(final.State, again.Reason, again.Install, usageRecord: NoteArrival(again))
                                : Finish(ContentAcquisitionState.ArrivalFailure, "The target appeared and disappeared during the install: " + failure);
                        }
                        var kind = decision.Kind == ContentOriginFailureKind.Integrity ? "Integrity"
                            : decision.Kind == ContentOriginFailureKind.Unreachable ? "Unreachable" : "ArrivalFailure";
                        Attempt(ContentAcquisitionStage.Fetch, origin, kind, failure, guard.ManifestRead);
                        if (decision.Action == ContentAcquisitionAction.End) return Finish(decision.State, "The cache side failed: " + failure);
                        anyIntegrity |= decision.Kind == ContentOriginFailureKind.Integrity;
                        _lastKind[i] = decision.Kind;
                        continue;
                    }
                    // rename が終われば取消は効かない。成功の後に token を見て取消へ変えない。
                    if (installed.Repaired)
                    {
                        _repaired = true;
                        _diagnostics.Add("Quarantined the damaged install of " + _revision + " and acquired it again: " + installed.RepairReason);
                    }
                    decision = ContentAcquisitionRules.ForInstallSuccess(installed.AlreadyInstalled);
                    Attempt(ContentAcquisitionStage.Fetch, origin, installed.AlreadyInstalled ? "AlreadyInstalled" : "Installed",
                        installed.RevisionRoot, guard.ManifestRead);
                    return Finish(decision.State, installed.AlreadyInstalled
                        ? "Another operation installed the target meanwhile; it was re-verified." : "Installed from " + origin.Origin.Id + ".",
                        installed, installed.AlreadyInstalled ? null : origin.Origin.Id, installed.UsageRecord);
                }
                decision = ContentAcquisitionRules.ForExhausted(anyIntegrity);
                return FinishExhausted(decision.State, anyIntegrity
                    ? "No origin delivered bytes matching the target digest."
                    : "No origin could deliver the target " + _revision + ".");
            }

            private readonly struct Arrival
            {
                internal Arrival(ContentArrivalObservation observation, string reason, ContentInstallResult? install, string? receiptMark = null)
                { Observation = observation; Reason = reason; Install = install; ReceiptMark = receiptMark; }
                internal ContentArrivalObservation Observation { get; }
                internal string Reason { get; }
                internal ContentInstallResult? Install { get; }
                /// <summary>正常と判定した entry の receipt の <c>installedUtc</c>（利用の行の印）。</summary>
                internal string? ReceiptMark { get; }
            }

            // 到着点の観測が正常と判定した entry の利用の記録。観測は自分の transaction を閉じてから戻るので、別の transaction で書く。
            // 書けなくても取得の結果は変えない（I4）。結果の欄に出る（I7）。
            private ContentUsageRecordOutcome NoteArrival(Arrival arrival)
                => arrival.Observation == ContentArrivalObservation.SameDigestVerified && arrival.ReceiptMark != null
                    ? _store.NoteArrival(_request.ContentSet, _revision!, arrival.ReceiptMark, _request.Intent)
                    : ContentUsageRecordOutcome.None;

            // 到着点の観測。判定は store の 1 か所（登録の前の検証と同じ ClassifyInstalledUnsafe）で、観測は隔離しない
            // （隔離は installer が修理の所有と削除の lease の中で判定し直してから行う）。全 hash は cache の lock の外で、読みの lease の中で行い、
            // 正常なら lease を持ったまま取得の結果へ渡す（到着点で既に在ると判定した entry も、取得の後まで守る）。
            // 読みの lease が修理の削除で拒まれた時は、修理の予約に合流して観測し直す（JudgeLeasedAsync）。
            // Inspect は観測の前後の差（RemovedInstalls）のためだけに読む。別の entry の壊れや測れない部分木では投げない。
            private async Task<Arrival> ObserveArrivalAsync(bool recordBefore, CancellationToken token)
            {
                ContentCacheSnapshot snapshot;
                try { snapshot = _store.Inspect(); }
                catch (ContentDeliveryException ex)
                {
                    return new Arrival(ContentArrivalObservation.CacheUnreadable, "The content cache cannot be read: " + ex.Message, null);
                }
                if (recordBefore) _before = snapshot;
                var root = _store.RevisionRoot(_request.ContentSet, _revision!);
                // installer の再利用の経路と同じく path で見る（Windows では大小文字だけが違う directory も在ると読む）。
                ContentEntryJudgement? judgement;
                IDisposable? lease;
                try { (judgement, lease) = await _store.JudgeLeasedAsync(_request.ContentSet, _revision!, _digest!, token); }
                catch (ContentDeliveryException ex)
                {
                    return new Arrival(ContentArrivalObservation.CacheUnreadable, "The content cache cannot be read: " + ex.Message, null);
                }
                if (judgement == null) return new Arrival(ContentArrivalObservation.Absent, string.Empty, null);
                switch (judgement.Verdict)
                {
                    case ContentCacheVerdict.Valid:
                        Keep(lease);
                        return new Arrival(ContentArrivalObservation.SameDigestVerified, "The target is already installed and was re-verified.",
                            new ContentInstallResult(root, Path.Combine(root, "content"), judgement.Manifest!, true), judgement.Receipt!.installedUtc);
                    case ContentCacheVerdict.IdentityCollision:
                        return new Arrival(ContentArrivalObservation.DifferentDigest, judgement.Reason, null);
                    case ContentCacheVerdict.Confirmed:
                        return new Arrival(ContentArrivalObservation.ConfirmedCorrupt, "The cache side failed: " + judgement.Reason, null);
                    default:
                        return new Arrival(ContentArrivalObservation.Unverified, "The cache side failed: " + judgement.Reason, null);
                }
            }

            // installer の検査と同じ規則（ContentManifestValidation.Validate）を、digest を照合した bytes に対して先に走らせる。
            // digest が対象と同じなので、ここで落ちる manifest はどの取得元から来ても同じで、次の取得元へは進まない。
            private static ContentPreReadOutcome ValidateManifest(byte[] bytes, ContentInstallRequest request, out string reason,
                out IReadOnlyList<ContentTransportFile>? files)
            {
                files = null;
                try
                {
                    var json = new UTF8Encoding(false, true).GetString(bytes);
                    ContentManifestValidation.ValidateRequiredFields(json);
                    var dto = JsonUtility.FromJson<ContentTransportManifest>(json) ?? throw new FormatException();
                    var manifest = ContentManifestValidation.Validate(dto, request.ManifestSha256, request);
                    files = manifest.Files;
                    reason = string.Empty;
                    return ContentPreReadOutcome.Matched;
                }
                catch (ContentDeliveryException ex)
                {
                    reason = ex.Code + ": " + ex.Message;
                    return ex.Code switch
                    {
                        ContentDeliveryFailureCode.IdentityMismatch => ContentPreReadOutcome.IdentityMismatch,
                        ContentDeliveryFailureCode.TargetMismatch => ContentPreReadOutcome.TargetMismatch,
                        ContentDeliveryFailureCode.CompatibilityMismatch => ContentPreReadOutcome.Incompatible,
                        ContentDeliveryFailureCode.BudgetUnsatisfied => ContentPreReadOutcome.OverBudget,
                        _ => ContentPreReadOutcome.ManifestInvalid,
                    };
                }
                catch (Exception ex) when (ex is ArgumentException or FormatException)
                {
                    reason = "InvalidManifest: " + ex.Message;
                    return ContentPreReadOutcome.ManifestInvalid;
                }
            }

            private void Attempt(ContentAcquisitionStage stage, ContentAcquisitionOrigin origin, string outcome, string reason, bool readManifest = false)
                => _attempts.Add(new ContentAcquisitionAttempt(stage, origin.Origin.Id, outcome, reason, readManifest));

            private void CollectStagingDiagnostics(Exception ex)
            {
                if (ex.Data.Contains("ContentDeliveryQuarantined"))
                    _diagnostics.Add("Quarantined the damaged install of " + _revision + " but could not acquire it again: " + ex.Data["ContentDeliveryQuarantined"]);
                if (ex.Data.Contains("ContentDeliveryStagingPath"))
                    _diagnostics.Add("Staging could not be removed: " + ex.Data["ContentDeliveryStagingPath"]
                                     + " (" + (ex.Data["ContentDeliveryCleanupFailure"] as Exception)?.Message + ")");
            }

            internal ContentAcquisitionResult Finish(ContentAcquisitionState state, string reason, ContentInstallResult? install = null,
                string? bytesOriginId = null, ContentUsageRecordOutcome usageRecord = ContentUsageRecordOutcome.None)
            {
                // 公開・到着点の後のこの観測は取消を見ない（成功した公開を Canceled にせず、lease を捨てない）。
                // 取得元の後片付けを結果を作る前に済ませ、その失敗を診断に入れる（返した結果を後から変えない。遅れた分は入らない）。
                // 破棄の待ちは呼び手の取消で打ち切る（塞いだ破棄で結果を返せなくならない）。
                _guard?.Dispose();
                _guard = null;
                var removed = new List<string>();
                if (_installerCalled && _before != null)
                {
                    try
                    {
                        var after = _store.Inspect();
                        removed.AddRange(_before.Entries
                            .Where(x => !after.Entries.Any(y => SamePath(x.RevisionRoot, y.RevisionRoot)))
                            .Select(x => x.ContentSet + "/" + x.Revision));
                    }
                    catch (ContentDeliveryException ex) { _diagnostics.Add("Removed installs could not be observed: " + ex.Message); }
                }
                while (_cleanupFailures.TryDequeue(out var cleanup)) _diagnostics.Add(cleanup);
                return new ContentAcquisitionResult(state, reason, install, _revision, _digest, _targetOriginId, bytesOriginId, _authority,
                    _attempts.ToArray(), removed, _diagnostics.ToArray(), _indexSha256, _repaired, _capacityHolders, usageRecord, _exhausted);
            }

            private static bool SamePath(string left, string right) =>
                string.Equals(Path.GetFullPath(left).TrimEnd(Path.DirectorySeparatorChar),
                    Path.GetFullPath(right).TrimEnd(Path.DirectorySeparatorChar), StringComparison.OrdinalIgnoreCase);
        }
    }
}
