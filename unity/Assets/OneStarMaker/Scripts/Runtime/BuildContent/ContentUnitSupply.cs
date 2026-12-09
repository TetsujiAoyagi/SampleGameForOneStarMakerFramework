#nullable enable

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using OneStarMaker.Runtime.BuildContent.Distribution;

namespace OneStarMaker.Runtime.BuildContent
{
    /// <summary>
    /// 単位の列の session の要求の時点の供給: 要求された単位の欠けた組（その単位とまだ登録していない祖先）を取得し、取得の read lease の中で
    /// 検証し、main thread の追加の区間で session に足す。同じ単位への要求は 1 回の取得と登録にまとめる。
    /// </summary>
    /// <remarks>
    /// <para>
    /// 所有と寿命: 起動の配線（今は検証の driver）が作り、<see cref="ContentDirectorySession.AttachUnitSupply"/> で session に 1 回付ける。
    /// session は停止の全ての経路の最初で <see cref="Stop"/> を呼ぶ。供給は resolver も Scene も host も知らない。
    /// </para>
    /// <para>
    /// 合流: 取得と追加は 1 本の worker が 1 組ずつ直列に行う。走っている組に要求の単位が含まれればその組の終わりを待つ。含まれなければ
    /// 待ちの列に入る。次の組は、待ちの列のうち欠けた組が他の要求の欠けた組を真に含まない最も早い要求の欠けた組で作り、その組に含まれる単位
    /// だけを求める待ち手も入れる（祖先だけを求める要求は、先に並んだ子孫の要求より先に祖先だけの組で走る）。独立した要求は 1 つの組にまとめない
    /// （組は all-or-nothing なので、まとめると壊れた単位が関係の無い要求まで失敗させる）。走っている組に後から合流した待ち手は組の失敗を共有する。
    /// </para>
    /// <para>
    /// 取消: 待ち手の token はその待ち手の待ちだけを止める。組の取得を止めるのは <see cref="Stop"/> だけで、待ち手が 0 になっても組は完了まで走る
    /// （取消で半端な install を公開しないのは installer の規則）。
    /// </para>
    /// <para>
    /// 取得の lease の持ち主は組ごとの受け渡しの物が状態で決める。(a) worker の所有（取得・検証・保留点）: 停止を見たら worker が自分の thread で
    /// lease を返す。(b) main thread へ渡した・区間の前（追加の待ちを含む）: 停止の経路がその場で放棄して lease を返す（PlayerLoop が再開しなくても返る。
    /// 後で古い継続が走っても放棄を見て何もしない。継続は自分の session だけを持ち、次の Play の session に作用しない）。(c) 区間の所有: 区間が
    /// 最後まで走り、終わりに lease を返す。状態の移り変わりは全て <c>_sync</c> の中で行う。
    /// </para>
    /// <para>
    /// 先読み: <see cref="StartPrefetch"/> の後、worker は待ちの列に要求が無い時だけ先読みの仕事を 1 つずつ始める。仕事の対象は、始める時点で
    /// まだ登録していない・この供給でまだ試していない最初の単位（索引の順）で、祖先を含めない（祖先は索引の順で先に流れる）。仕事は 1 単位を取得し、
    /// lease の中で単位 1 つとして検証し、lease を worker の thread で返して終わる。session に足さない（受け渡し・追加の待ち・区間に入らず、遊びの
    /// load を止めない。登録は要求の時点のまま）。要求は待ちの列で先読みより先に始まり、走っている先読みの仕事は止めない（要求が待つのはその 1 つの
    /// 終わりまで）。要求は走っている先読みの仕事に合流しない（先読みは登録しないので、要求は次の組で installed を確かめて足す）。
    /// 先読みの仕事が失敗したら以後の先読みを始めない（取得元が落ちている時に同じ失敗を繰り返さない）が、供給・session・要求は止めない。
    /// 先読みの取得は cache の installed の content を追い出さず、予算に収まらなければ何も消さずに失敗する（要求されていない取得に cache を
    /// 減らす権利を持たせない）。要求の組の容量の確保は、この供給の先読みが新しく install した未登録の単位を他の cache より先に回収する
    /// （先読みが空きを使ったせいで、先読みが無ければ残った単位を消さない）。要求の取得が進んだ単位は、組の成否に関わらず先読みの物から外す。
    /// 要求が初めて取った単位（先読みからの昇格を含む）は、壁時計でなくこの session の論理の取得順で、session の前からある entry の後に回収する。
    /// 停止が先読みの仕事の取得の後・検証の前に入ると、その仕事は停止の後に <c>Succeeded</c> で終わりうる（log は書かず、次の仕事は始めず、lease は worker が返す）。
    /// </para>
    /// <para>
    /// 記録と log: 組・仕事ごとに段の所要（注入できる単調時計）と新しく取った bytes を記録し、<c>Succeeded</c>・<c>Failed</c> で終わった時に
    /// main thread で 1 行の log を書く。worker で終わった物は main thread へ渡し、渡した継続は走る時に停止を確かめ直す（停止の後・次の Play で書かない）。
    /// </para>
    /// </remarks>
    internal sealed class ContentUnitSupply
    {
        private readonly object _sync = new();
        private readonly IReadOnlyList<ContentAcquisitionOrigin> _origins;
        private readonly ContentCacheStore _store;
        private readonly long _diskBudgetBytes;
        private readonly Action<Action> _postToMain;
        private readonly Func<long> _clock;
        private readonly CancellationTokenSource _stop = new();
        private readonly List<Request> _queue = new();
        private readonly List<ContentUnitSupplyBatchRecord> _records = new();
        // 先読みで試した単位（成否を問わず、この供給では 2 度試さない）。
        private readonly HashSet<string> _prefetchTried = new(StringComparer.Ordinal);
        // この供給の先読みが新しく install した（取得の状態が Acquired だった）未登録の単位。要求の組の容量の確保が先に回収する。
        // AlreadyInstalled だった単位は入れない（先読みが無くても cache に在った物で、先に消すと先読みが無い時より悪くなる）。
        private readonly HashSet<string> _speculative = new(StringComparer.Ordinal);
        // この session で要求が初めて取った単位の論理の取得順（単位の名前 → 通し番号。時計は使わない）。要求の組の容量の確保は、session の前から
        // ある entry を今の規則で並べた後に、これらを番号の小さい順に並べる（先読みの有無で同じ取得の順なら、同じ回収の順になる）。
        // 番号を付けるのは要求の取得で Acquired だった単位（取り直しは付け直す）と、AlreadyInstalled でその時に先読みの記録にあった単位（昇格）だけ。
        // 既存の entry の再利用では付けず、更新もしない。cache・receipt・store には書かない（この session の memory だけ）。
        private readonly Dictionary<string, long> _acquireOrder = new(StringComparer.Ordinal);
        private long _nextAcquireOrder;
        private Batch? _running;
        private Task _worker = Task.CompletedTask;
        private bool _workerActive;
        private bool _stopped;
        private bool _prefetchStarted;
        private bool _prefetchHalted;
        private Hold? _hold;

        /// <param name="indexSha256">配線が使うつもりの索引の digest。session の検証済みの値と違えば拒む。</param>
        /// <param name="postToMain">main thread へ継続を渡す口。null なら作った thread（main thread）の SynchronizationContext を使う。</param>
        /// <param name="clockMs">記録の段の時刻を読む単調時計（ms）。null なら <see cref="Stopwatch"/>。test が段の所要を決めるために渡す。</param>
        /// <exception cref="ContentDirectoryException">
        /// session が単位の列でない、store の cache root か索引の digest が session の値と違う（<see cref="ContentDirectoryFailureCode.InvalidConfiguration"/>）。
        /// </exception>
        internal ContentUnitSupply(ContentDirectorySession session, IReadOnlyList<ContentAcquisitionOrigin> origins, ContentCacheStore store,
            string indexSha256, long diskBudgetBytes, Action<Action>? postToMain = null, Func<long>? clockMs = null)
        {
            if (clockMs != null) _clock = clockMs;
            else
            {
                var stopwatch = Stopwatch.StartNew();
                _clock = () => stopwatch.ElapsedMilliseconds;
            }
            Session = session ?? throw new ArgumentNullException(nameof(session));
            _origins = origins == null || origins.Any(x => x == null) ? throw new ArgumentNullException(nameof(origins)) : origins.ToArray();
            _store = store ?? throw new ArgumentNullException(nameof(store));
            if (diskBudgetBytes <= 0) throw new ArgumentOutOfRangeException(nameof(diskBudgetBytes));
            _diskBudgetBytes = diskBudgetBytes;
            var units = session.VerifiedUnits;
            // 2 つの cache root を取り違えた配線で、別の root の単位を足さない。
            if (units == null || !SameRoot(store.RootPath, units.CacheRoot) || !string.Equals(indexSha256, units.IndexSha256, StringComparison.Ordinal))
                throw new ContentDirectoryException(ContentDirectoryFailureCode.InvalidConfiguration,
                    "A unit supply needs a unit session with the same cache root and revision index digest.", session.BuildIdentity, session.Target);
            if (postToMain != null) _postToMain = postToMain;
            else
            {
                var context = SynchronizationContext.Current ?? throw new ContentDirectoryException(ContentDirectoryFailureCode.InvalidConfiguration,
                    "A unit supply must be created on the main thread.", session.BuildIdentity, session.Target);
                _postToMain = action => context.Post(_ => action(), null);
            }
        }

        internal ContentDirectorySession Session { get; }

        internal bool IsStopped
        {
            get { lock (_sync) return _stopped; }
        }

        /// <summary>組の記録（番号の順）。観測用で、判定の材料にする。</summary>
        internal IReadOnlyList<ContentUnitSupplyBatchRecord> Records
        {
            get { lock (_sync) return _records.Select(x => x.Snapshot()).ToArray(); }
        }

        /// <summary>
        /// その単位が登録済みなら即座に終わり、そうでなければ欠けた組の追加が終わるまで待つ。main thread から呼ぶと main thread で返る。
        /// </summary>
        /// <exception cref="OperationCanceledException">
        /// <paramref name="waitToken"/> の取消（この待ち手だけ）、または供給の停止（token は供給の停止の token）。
        /// </exception>
        /// <exception cref="ContentUnitSupplyException">取得の失敗（取得の状態と理由）。</exception>
        /// <exception cref="Exception">lease の中の検証の失敗、追加の失敗（追加の区間の例外）。</exception>
        internal async UniTask EnsureRegisteredAsync(string unitName, CancellationToken waitToken)
        {
            if (unitName == null) throw new ArgumentNullException(nameof(unitName));
            if (Session.VerifiedUnits!.Index.FindUnit(unitName) == null)
                throw new ArgumentException("The revision index has no unit named " + unitName + ".", nameof(unitName));
            waitToken.ThrowIfCancellationRequested();
            if (Session.HasUnit(unitName)) return;
            Task task;
            lock (_sync)
            {
                if (_stopped) throw StoppedException();
                // 合流は組がまだ終わっていない時だけ。Finish は状態を _sync の中で先に変え、待ち手の写しはその後に取るので、ここで Running を
                // 見た待ち手は必ず組の結果を受ける。worker が _running を外すのは Finish の後で別の thread なので、終わった組がしばらく _running に
                // 残る。そこへ合流すると誰にも終えられない待ち手になる。終わった組の単位を求める要求は待ちの列に入り、次の組で取り直す。
                // 先読みの仕事には合流しない（先読みは登録しないので、合流すると登録なしに終わる）。要求は列に入り、先読みの仕事の
                // 終わりの後の次の組で installed を確かめて足す。
                if (_running != null && _running.Record.Kind == ContentUnitSupplyBatchKind.Request
                    && _running.Record.State == ContentUnitSupplyBatchState.Running
                    && _running.Units.Contains(unitName, StringComparer.Ordinal))
                    task = _running.AddWaiter(waitToken);
                else
                {
                    var request = new Request(unitName, new Waiter(waitToken), _clock());
                    _queue.Add(request);
                    task = request.Waiter.Task;
                    EnsureWorker();
                }
            }
            await task;
        }

        /// <summary>
        /// 先読みを始める（1 回だけ効く）。止まった後・2 回目は何もしない。投げない（起動の try の中から呼ばれ、先読みの有無で起動を失敗させない）。
        /// 先読みの対象と順は worker が仕事を始める時に選ぶので、ここでは対象を渡さない。
        /// </summary>
        /// <returns>この呼び出しで先読みを始めたか。</returns>
        internal bool StartPrefetch()
        {
            lock (_sync)
            {
                if (_stopped || _prefetchStarted) return false;
                _prefetchStarted = true;
                EnsureWorker();
                return true;
            }
        }

        // _sync の中で呼ぶ。
        private void EnsureWorker()
        {
            if (_workerActive) return;
            _workerActive = true;
            _worker = Task.Run(RunAsync);
        }

        /// <summary>
        /// 止める（何度呼んでもよい）。以後の組を始めず、待ちの列と走っている組の待ち手を停止で失敗させ、取得を取り消す。
        /// main thread へ渡した・区間の前の組は放棄して取得の lease をこの呼び出しの中で返す。worker の終わりは待たない。
        /// </summary>
        internal void Stop()
        {
            List<Request> queued;
            Batch? running;
            var abandon = false;
            var sectionOwned = false;
            lock (_sync)
            {
                if (_stopped) return;
                _stopped = true;
                queued = _queue.ToList();
                _queue.Clear();
                running = _running;
                if (running?.Handoff != null && running.Handoff.State == HandoffState.HandedToMain)
                {
                    running.Handoff.State = HandoffState.Abandoned;
                    abandon = true;
                }
                // 区間が持つ組（区間の中の巻き戻しの失敗が供給を止めた時）は、区間が自分の結果で待ち手を終える。
                sectionOwned = running?.Handoff != null && running.Handoff.State == HandoffState.SectionOwned;
            }
            try { _stop.Cancel(); }
            catch (AggregateException) { /* 取消の callback の例外で停止を止めない（取得の側は取消を見て終わる）。 */ }
            var stopped = StoppedException();
            foreach (var request in queued) request.Waiter.Fail(stopped);
            if (running == null || sectionOwned) return;
            running.FailWaiters(stopped);
            if (abandon)
            {
                running.Handoff!.Acquisition.Dispose();
                Finish(running, ContentUnitSupplyBatchState.Abandoned, stopped);
            }
        }

        /// <summary>worker が走っているか（観測用）。</summary>
        internal bool IsWorkerRunning
        {
            get { lock (_sync) return _workerActive; }
        }

        /// <summary>worker の終わり（明示 close が停止の後に待つ）。例外を投げない。</summary>
        internal UniTask WhenWorkerDoneAsync()
        {
            Task worker;
            lock (_sync) worker = _worker;
            return worker.AsUniTask();
        }

        /// <summary>
        /// test だけが使う口: 取得の後・lease の中の検証の前に、組の単位の名前で呼ぶ（cache を書き換えて検証の失敗を作るため）。
        /// 製品の配線は設定しない。
        /// </summary>
        internal Action<IReadOnlyList<string>>? AfterAcquiredForTest { get; set; }

        /// <summary>
        /// test だけが使う保留点を置く。取得と lease の中の検証の後、受け渡しの前で、<see cref="ContentUnitSupplyHold.Release"/> だけで抜ける
        /// （供給の停止では抜けない）。製品の配線は置かない（置かなければ待たない）。
        /// </summary>
        internal ContentUnitSupplyHold InstallHoldForTest()
        {
            var hold = new Hold();
            lock (_sync) _hold = hold;
            return hold;
        }

        private async Task RunAsync()
        {
            while (true)
            {
                Batch? batch;
                List<Waiter> satisfied;
                lock (_sync)
                {
                    if (_stopped)
                    {
                        _workerActive = false;
                        _running = null;
                        return;
                    }
                    // 要求を先にする。待ちの列が空の時だけ次の先読みの仕事を始める（先読みは列に入れない）。
                    batch = NextBatch(out satisfied) ?? NextPrefetch();
                    _running = batch;
                    if (batch == null) _workerActive = false;
                }
                foreach (var waiter in satisfied) waiter.Succeed();
                if (batch == null) return;
                try
                {
                    if (batch.Record.Kind == ContentUnitSupplyBatchKind.Prefetch) await RunPrefetchAsync(batch);
                    else await RunBatchAsync(batch);
                }
                catch (Exception ex) { Finish(batch, ContentUnitSupplyBatchState.Failed, ex); }
                lock (_sync) _running = null;
            }
        }

        // _sync の中で呼ぶ。索引の順で、登録していない・まだ試していない最初の単位を 1 つ選ぶ（祖先を含めない）。
        // 対象を仕事を始める時に選ぶので、先読みの途中で要求が登録した単位は記録を作らずに飛ばす。
        private Batch? NextPrefetch()
        {
            if (!_prefetchStarted || _prefetchHalted) return null;
            var units = Session.VerifiedUnits!;
            var registered = new HashSet<string>(units.UnitNames, StringComparer.Ordinal);
            var next = units.Index.Units.Select(x => x.Name).FirstOrDefault(x => !registered.Contains(x) && !_prefetchTried.Contains(x));
            if (next == null) return null;
            _prefetchTried.Add(next);
            var record = new ContentUnitSupplyBatchRecord(_records.Count + 1, new[] { next }, ContentUnitSupplyBatchKind.Prefetch);
            var now = _clock();
            record.Begin(now);
            record.Enter(ContentUnitSupplyStage.Acquire, now);
            _records.Add(record);
            return new Batch(record.Units, record, Array.Empty<Waiter>());
        }

        // _sync の中で呼ぶ。
        private Batch? NextBatch(out List<Waiter> satisfied)
        {
            satisfied = new List<Waiter>();
            var units = Session.VerifiedUnits!;
            var index = units.Index;
            var registered = new HashSet<string>(units.UnitNames, StringComparer.Ordinal);
            var missing = new Dictionary<Request, HashSet<string>>();
            foreach (var request in _queue.ToList())
            {
                var set = new HashSet<string>(index.WithAncestors(new[] { request.Unit }).Where(x => !registered.Contains(x)), StringComparer.Ordinal);
                if (set.Count == 0) { satisfied.Add(request.Waiter); _queue.Remove(request); }
                else missing[request] = set;
            }
            if (_queue.Count == 0) return null;
            var chosen = _queue.First(request => !_queue.Any(other => other != request && missing[other].IsProperSubsetOf(missing[request])));
            var batchUnits = missing[chosen];
            var members = _queue.Where(x => missing[x].IsSubsetOf(batchUnits)).ToList();
            foreach (var member in members) _queue.Remove(member);
            var ordered = index.Units.Select(x => x.Name).Where(batchUnits.Contains).ToArray();
            var record = new ContentUnitSupplyBatchRecord(_records.Count + 1, ordered);
            // 列の待ちは組の待ち手のうち最も早い要求を受けた時から（走っている組に後から合流した待ち手は数えない）。
            var requestedAt = members.Min(x => x.RequestedAt);
            record.Begin(requestedAt);
            record.Enter(ContentUnitSupplyStage.Queue, requestedAt);
            record.Enter(ContentUnitSupplyStage.Acquire, _clock());
            _records.Add(record);
            return new Batch(ordered, record, members.Select(x => x.Waiter));
        }

        // worker の thread。先読みの仕事: 1 単位の取得（追い出さない）→ lease の中で単位 1 つの検証 → lease を返して終わる。
        // session に足さない（受け渡し・追加の待ち・区間・native の登録に入らない）。lease の持ち主は常に worker で、停止は取得の token で届く。
        private async Task RunPrefetchAsync(Batch batch)
        {
            var registered = Session.VerifiedUnits!;
            var index = registered.Index;
            var unit = index.FindUnit(batch.Units[0])!;
            // 保護の列は要求の組と同じ規則（登録した単位 ∪ 仕事の単位）。追い出さないので、ここでは予算の確保が消す物は無い。
            var protectedRevisions = registered.UnitNames.Concat(batch.Units).Select(x => index.FindUnit(x)!.Identity).ToArray();
            var acquisition = await ContentUnitAcquisition.AcquireLeasedAsync(index, batch.Units, index.UnityVersion,
                ContentManifestValidation.SupportedRootSchemaVersion, _diskBudgetBytes, protectedRevisions, _origins, _store, _stop.Token,
                evict: false, reclaimFirst: Array.Empty<string>());
            var result = acquisition.Result;
            lock (_sync)
            {
                // 新しく install した単位は、この後の検証が失敗しても cache に在るので、先に回収する列に入れる。
                Count(batch.Record, index, result, _speculative);
                // 取得で終わった仕事は取得の段が終わりまでを持つ（検証の段に入らない）。
                if (result.IsSuccess) batch.Record.Enter(ContentUnitSupplyStage.Verify, _clock());
            }
            if (!result.IsSuccess)
            {
                if (result.State == ContentUnitAcquisitionState.Canceled && _stop.IsCancellationRequested)
                    Finish(batch, ContentUnitSupplyBatchState.Stopped, StoppedException());
                else Finish(batch, ContentUnitSupplyBatchState.Failed, new ContentUnitSupplyException(result.State,
                    "Prefetch of unit " + unit.Name + " was not acquired (" + result.State + "): " + result.Reason));
                return;
            }
            try
            {
                AfterAcquiredForTest?.Invoke(batch.Units);
                // 単位 1 つの検証（索引の digest と単位の identity）。祖先と登録は見ない（祖先が未登録でも、登録済みの単位でもよい）。
                InstalledRevisionVerifier.VerifyInsideLease(Path.Combine(registered.CacheRoot, "installed", registered.ContentSet, unit.Identity),
                    unit.ManifestSha256, registered.ContentSet, unit.Identity, registered.Target);
            }
            catch (Exception ex)
            {
                acquisition.Dispose();
                Finish(batch, ContentUnitSupplyBatchState.Failed, ex);
                return;
            }
            acquisition.Dispose();
            Finish(batch, ContentUnitSupplyBatchState.Succeeded, null);
        }

        // _sync の中で呼ぶ。始めた単位ごとの取得の状態から、新しく取った bytes と AlreadyInstalled の数と、修理した単位の数を記録する。
        private static void Count(ContentUnitSupplyBatchRecord record, ContentRevisionIndex index, ContentUnitAcquisitionResult result,
            HashSet<string>? acquired)
        {
            foreach (var started in result.Units)
            {
                if (started.Result.Repaired) record.Repaired++;
                if (started.Result.State == ContentAcquisitionState.Acquired)
                {
                    record.DeliveredBytes += index.FindUnit(started.Unit)!.ContentBytes;
                    acquired?.Add(started.Unit);
                }
                else if (started.Result.State == ContentAcquisitionState.AlreadyInstalled) record.AlreadyInstalled++;
            }
        }

        // worker の thread。取得 → lease の中の検証 → 保留点 → main thread へ渡し、区間の終わりか放棄を待つ。
        private async Task RunBatchAsync(Batch batch)
        {
            var registered = Session.VerifiedUnits!;
            var index = registered.Index;
            var protectedRevisions = registered.UnitNames.Concat(batch.Units).Select(x => index.FindUnit(x)!.Identity).ToArray();
            string[] reclaimFirst;
            string[] acquireOrder;
            lock (_sync)
            {
                // 登録した単位はもう先読みの物ではない。組の単位は保護するので回収の列に入れない。
                _speculative.RemoveWhere(x => registered.UnitNames.Contains(x, StringComparer.Ordinal));
                reclaimFirst = _speculative.Where(x => !batch.Units.Contains(x, StringComparer.Ordinal)).Select(x => index.FindUnit(x)!.Identity).ToArray();
                acquireOrder = _acquireOrder.OrderBy(x => x.Value).Select(x => index.FindUnit(x.Key)!.Identity).ToArray();
            }
            var acquisition = await ContentUnitAcquisition.AcquireLeasedAsync(index, batch.Units, index.UnityVersion,
                ContentManifestValidation.SupportedRootSchemaVersion, _diskBudgetBytes, protectedRevisions, _origins, _store, _stop.Token,
                evict: true, reclaimFirst: reclaimFirst, acquireOrder: acquireOrder);
            var result = acquisition.Result;
            lock (_sync)
            {
                Count(batch.Record, index, result, null);
                // 論理の取得順: 取得の結果の単位の並び（単位を取得した順）で番号を付ける。組が後の単位で失敗しても、取得に着いた単位は番号を持つ
                // （先読みが無くても、この要求がその単位を cache に置いた）。昇格の判定は、下で先読みの記録から外す前に行う。
                foreach (var started in result.Units)
                {
                    if (started.Result.State == ContentAcquisitionState.Acquired
                        || (started.Result.State == ContentAcquisitionState.AlreadyInstalled && _speculative.Contains(started.Unit)))
                        _acquireOrder[started.Unit] = ++_nextAcquireOrder;
                }
                // 要求の取得が進んだ（Acquired・AlreadyInstalled だった）単位は、この後に組が成功・失敗・停止のどれで終わっても、もう先読みの物で
                // ない（先読みが無くても、この要求がその単位を cache に置いた）。組が失敗した後も先に回収すると、先読みが無い時なら残った単位を
                // 後の要求の確保が消し、その単位の取得元が使えない時に要求を失敗させる。取得に着いていない単位は外さない。組が終わるまで次の組・
                // 仕事は始まらない（worker は 1 本）ので、取得の直後に外すのは組の終わりに外すのと同じ。
                foreach (var started in result.Units)
                    if (started.Result.State is ContentAcquisitionState.Acquired or ContentAcquisitionState.AlreadyInstalled) _speculative.Remove(started.Unit);
                // 回収した（もう installed でない）単位を先読みの記録と論理の取得順から外す（次の要求はそれを取り直し、取り直しは新しい番号を持つ）。
                var cache = result.Cache;
                if (cache != null)
                {
                    _speculative.RemoveWhere(x => !cache.IsInstalled(x));
                    foreach (var gone in _acquireOrder.Keys.Where(x => !cache.IsInstalled(x)).ToArray()) _acquireOrder.Remove(gone);
                }
                if (result.IsSuccess) batch.Record.Enter(ContentUnitSupplyStage.Verify, _clock());
            }
            if (!result.IsSuccess)
            {
                if (result.State == ContentUnitAcquisitionState.Canceled && _stop.IsCancellationRequested)
                    Finish(batch, ContentUnitSupplyBatchState.Stopped, StoppedException());
                else Finish(batch, ContentUnitSupplyBatchState.Failed, new ContentUnitSupplyException(result.State,
                    "Units " + string.Join(", ", batch.Units) + " were not acquired (" + result.State + "): " + result.Reason));
                return;
            }
            var handoff = new Handoff(acquisition);
            VerifiedRevisionUnits appended;
            try
            {
                AfterAcquiredForTest?.Invoke(batch.Units);
                appended = InstalledRevisionUnits.VerifyAppendInsideLease(registered, batch.Units);
            }
            catch (Exception ex)
            {
                acquisition.Dispose();
                Finish(batch, ContentUnitSupplyBatchState.Failed, ex);
                return;
            }
            // 受け渡しの段は検証の終わりから main thread の継続が追加の待ちに入るまで（test の保留点の待ちを含む）。
            lock (_sync) batch.Record.Enter(ContentUnitSupplyStage.Handoff, _clock());
            Hold? hold;
            lock (_sync) hold = _hold;
            if (hold != null) await hold.WaitAsync();
            var handed = false;
            lock (_sync)
            {
                if (!_stopped)
                {
                    handoff.State = HandoffState.HandedToMain;
                    batch.Handoff = handoff;
                    handed = true;
                }
            }
            if (!handed)
            {
                // (a) の終わり方: worker が自分の thread で lease を返す。
                acquisition.Dispose();
                Finish(batch, ContentUnitSupplyBatchState.Stopped, StoppedException());
                return;
            }
            try { _postToMain(() => RunSectionAsync(batch, handoff, appended).Forget()); }
            catch (Exception ex)
            {
                // 渡す口が例外で終わると、継続が走る保証が無い。ここで lease を返さなければ、この後の停止も _running が外れた組を
                // 見つけられず、lease の持ち主が消える。持ち主は受け渡しの物の状態で決める: HandedToMain から Abandoned へ替えられた
                // 時だけ worker が返す。既に停止が放棄した（Abandoned）か、口が継続を同期に走らせて区間が持った（SectionOwned）なら、
                // その側が lease を返して組を終えるので奪わない。口が継続を保存してから投げた場合、後で走る継続は Abandoned を見て何もしない。
                var reclaimed = false;
                lock (_sync)
                {
                    if (handoff.State == HandoffState.HandedToMain)
                    {
                        handoff.State = HandoffState.Abandoned;
                        reclaimed = true;
                    }
                }
                if (reclaimed)
                {
                    handoff.Acquisition.Dispose();
                    Finish(batch, ContentUnitSupplyBatchState.Failed, ex);
                    return;
                }
            }
            await batch.Done.Task;
        }

        // main thread。追加の待ち → 区間（同期）→ 取得の lease の返却。
        private async UniTaskVoid RunSectionAsync(Batch batch, Handoff handoff, VerifiedRevisionUnits appended)
        {
            lock (_sync)
            {
                if (handoff.State != HandoffState.HandedToMain) return;
                batch.Record.Enter(ContentUnitSupplyStage.AppendWait, _clock());
            }
            Session.BeginAppendWait();
            try
            {
                await Session.WaitForOperationsDrainedAsync();
                lock (_sync)
                {
                    if (handoff.State != HandoffState.HandedToMain) return;
                    handoff.State = HandoffState.SectionOwned;
                    batch.Record.SectionEntries++;
                    batch.Record.Enter(ContentUnitSupplyStage.Section, _clock());
                }
                Exception? failure;
                try
                {
                    var result = Session.AppendUnitsInSection(appended);
                    lock (_sync) batch.Record.RegisterCalls += result.RegisterCalls;
                    failure = result.Failure;
                }
                catch (Exception ex) { failure = ex; }
                finally
                {
                    // 延長が足す単位の登録の lease を取った後（または何も登録しなかった後）に、取得の lease を返す。
                    handoff.Acquisition.Dispose();
                }
                // 区間の結果で終わる組は main thread に居るので、log をその場で書く（巻き戻しの失敗で供給が止まった後でも、その Play の結果なので書く）。
                if (failure == null) Finish(batch, ContentUnitSupplyBatchState.Succeeded, null, onMainThread: true);
                else Finish(batch, ContentUnitSupplyBatchState.Failed, failure, onMainThread: true);
            }
            catch (Exception ex) { Finish(batch, ContentUnitSupplyBatchState.Failed, ex, onMainThread: true); }
            finally { Session.EndAppendWait(); }
        }

        // 状態 → 待ち手 → Done → log の順。投げない（待ち手と Done を必ず終える。log の渡しは最後で、渡す口の例外は飲み込む）。
        // onMainThread は呼び手が main thread に居る時だけ真（区間の結果で終わる要求の組）。それ以外は worker か停止の経路で、log を main thread へ渡す。
        private void Finish(Batch batch, ContentUnitSupplyBatchState state, Exception? failure, bool onMainThread = false)
        {
            ContentUnitSupplyBatchRecord? logged;
            lock (_sync)
            {
                if (batch.Record.State != ContentUnitSupplyBatchState.Running) return;
                batch.Record.State = state;
                batch.Record.Failure = failure?.Message;
                batch.Record.Close(_clock());
                // 先読みの仕事が成功以外で終わったら以後の先読みを始めない（停止の後は worker が終わるので、ここでは失敗の時だけ効く）。
                if (batch.Record.Kind == ContentUnitSupplyBatchKind.Prefetch && state != ContentUnitSupplyBatchState.Succeeded) _prefetchHalted = true;
                logged = state is ContentUnitSupplyBatchState.Succeeded or ContentUnitSupplyBatchState.Failed ? batch.Record.Snapshot() : null;
            }
            if (failure == null) batch.SucceedWaiters();
            else batch.FailWaiters(failure);
            batch.Done.TrySetResult(true);
            if (logged != null) WriteLog(logged, onMainThread);
        }

        // log は常に main thread で書く。渡した継続は走る時に停止を確かめ直す（停止の前に渡した継続が、停止の後・次の Play で走っても書かない）。
        private void WriteLog(ContentUnitSupplyBatchRecord record, bool onMainThread)
        {
            if (onMainThread)
            {
                Emit(record);
                return;
            }
            try
            {
                _postToMain(() =>
                {
                    lock (_sync)
                        if (_stopped) return;
                    Emit(record);
                });
            }
            catch (Exception) { /* 渡す口の失敗でこの行は失われる。log は観測の土台で、組の結果を変えない。 */ }
        }

        private static void Emit(ContentUnitSupplyBatchRecord record)
        {
            try
            {
                if (record.State == ContentUnitSupplyBatchState.Failed) UnityEngine.Debug.LogWarning(record.FormatLog());
                else UnityEngine.Debug.Log(record.FormatLog());
            }
            catch (Exception) { /* log の受け手の例外で組の終わりを変えない（Finish は投げない）。 */ }
        }

        private OperationCanceledException StoppedException()
            => new("The unit supply of the content directory session has stopped.", _stop.Token);

        private static bool SameRoot(string a, string b)
        {
            static string Normalize(string path) => Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            return string.Equals(Normalize(a), Normalize(b), Path.DirectorySeparatorChar == '\\' ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal);
        }

        private enum HandoffState { WorkerOwned, HandedToMain, SectionOwned, Abandoned }

        // 組ごとの受け渡しの物。State は _sync の中で読み書きする。
        private sealed class Handoff
        {
            internal Handoff(ContentUnitLeasedAcquisition acquisition) => Acquisition = acquisition;
            internal ContentUnitLeasedAcquisition Acquisition { get; }
            internal HandoffState State { get; set; }
        }

        private sealed class Request
        {
            internal Request(string unit, Waiter waiter, long requestedAt) { Unit = unit; Waiter = waiter; RequestedAt = requestedAt; }
            internal string Unit { get; }
            internal Waiter Waiter { get; }
            // 要求を受けた時の供給の時計の値（列の待ちの起点）。
            internal long RequestedAt { get; }
        }

        // 待ち手 1 人。token の取消はこの待ち手だけを止める。結果は最初の 1 回だけ。
        private sealed class Waiter
        {
            private readonly TaskCompletionSource<bool> _completion = new(TaskCreationOptions.RunContinuationsAsynchronously);
            private readonly CancellationTokenRegistration _registration;

            internal Waiter(CancellationToken token)
            {
                if (token.CanBeCanceled) _registration = token.Register(() => _completion.TrySetCanceled(token));
            }

            internal Task Task => _completion.Task;
            internal void Succeed() { _completion.TrySetResult(true); _registration.Dispose(); }
            internal void Fail(Exception failure) { _completion.TrySetException(failure); _registration.Dispose(); }
        }

        private sealed class Batch
        {
            private readonly List<Waiter> _waiters;

            internal Batch(IReadOnlyList<string> units, ContentUnitSupplyBatchRecord record, IEnumerable<Waiter> waiters)
            { Units = units; Record = record; _waiters = waiters.ToList(); }

            internal IReadOnlyList<string> Units { get; }
            internal ContentUnitSupplyBatchRecord Record { get; }
            internal Handoff? Handoff { get; set; }
            internal TaskCompletionSource<bool> Done { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

            // 供給の _sync の中で呼ぶ。
            internal Task AddWaiter(CancellationToken token)
            {
                var waiter = new Waiter(token);
                lock (_waiters) _waiters.Add(waiter);
                return waiter.Task;
            }

            internal void SucceedWaiters() { foreach (var waiter in Snapshot()) waiter.Succeed(); }
            internal void FailWaiters(Exception failure) { foreach (var waiter in Snapshot()) waiter.Fail(failure); }

            private Waiter[] Snapshot() { lock (_waiters) return _waiters.ToArray(); }
        }

        private sealed class Hold : ContentUnitSupplyHold
        {
            private readonly TaskCompletionSource<bool> _reached = new(TaskCreationOptions.RunContinuationsAsynchronously);
            private readonly TaskCompletionSource<bool> _release = new(TaskCreationOptions.RunContinuationsAsynchronously);

            public override Task Reached => _reached.Task;
            public override void Release() => _release.TrySetResult(true);

            internal Task WaitAsync()
            {
                _reached.TrySetResult(true);
                return _release.Task;
            }
        }
    }

    /// <summary>test の保留点。<see cref="Reached"/> は worker が保留点に来た時に終わり、<see cref="Release"/> だけが worker を進める。</summary>
    internal abstract class ContentUnitSupplyHold
    {
        public abstract Task Reached { get; }
        public abstract void Release();
    }

    /// <summary>要求の時点の取得の失敗。取得の結果の状態と理由を持つ。</summary>
    internal sealed class ContentUnitSupplyException : Exception
    {
        internal ContentUnitSupplyException(ContentUnitAcquisitionState state, string message) : base(message) => State = state;

        internal ContentUnitAcquisitionState State { get; }
    }
}
