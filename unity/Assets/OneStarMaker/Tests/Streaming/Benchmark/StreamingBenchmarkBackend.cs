#nullable enable

using System;
using System.Collections;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using OneStarMaker.Runtime.Streaming;

namespace OneStarMaker.Tests.Streaming.Benchmark
{
    /// <summary>
    /// Streaming の距離政策を測る後続の測定器が土台にする、test 専用の backend の模型。
    /// 要求の完了とロード済みの状態を Tick の番号だけで決め、照会と要求を数える。
    /// </summary>
    /// <remarks>
    /// <para>
    /// 状態が変わるのは要求と <see cref="AdvanceTick"/> の呼び出しの中だけで、実時間・frame・thread に依らない。
    /// 完了には pool しない <see cref="UniTaskCompletionSource"/> を使う。<c>TrySetResult</c> は継続をその場で
    /// 同期に呼ぶので、継続は <see cref="AdvanceTick"/> から戻る前に走る。pool する版は結果の取得で返却され、
    /// その後に task の状態を読むと例外になるため、継続の後に「task は完了している」を確かめられない。
    /// </para>
    /// <para>
    /// 後続の測定は Controller の Tick の中の <see cref="IsLoaded"/> と要求の受付ごと時間と確保を測る。
    /// そのため受付と照会では候補の全件も保留の全件も走査・整列せず、呼び出しの履歴も溜めない。
    /// 保留ごとの completion source の確保だけは許容している（要求を出さない Tick では走らない）。
    /// </para>
    /// <para>
    /// 失敗・取消・再試行・優先度・要求ごとに違う遅延・乱数は模型に持たない。
    /// </para>
    /// </remarks>
    internal sealed class StreamingBenchmarkBackend : ISceneStreamingBackend
    {
        /// <summary>配送した完了の種別。</summary>
        public enum CompletionKind
        {
            Add,
            Remove,
        }

        /// <summary>1 件の配送した完了（種別と id）。</summary>
        public readonly struct Completion
        {
            public Completion(CompletionKind kind, string cellId)
            {
                Kind = kind;
                CellId = cellId;
            }

            public CompletionKind Kind { get; }
            public string CellId { get; }

            public override string ToString() => $"{Kind}:{CellId}";
        }

        // 期限ごとの保留の列の 1 件。id は構築時の列の添字で持つ。
        private readonly struct PendingEntry
        {
            public PendingEntry(CompletionKind kind, int index)
            {
                Kind = kind;
                Index = index;
            }

            public CompletionKind Kind { get; }
            public int Index { get; }
        }

        private readonly string[] _ids;
        private readonly Dictionary<string, int> _indexById;
        private readonly int _addDelay;
        private readonly int _removeDelay;

        // id ごとの状態。構築時に候補数で確保し、以後は伸ばさない。
        private readonly bool[] _loaded;
        private readonly UniTaskCompletionSource?[] _pendingAddSources;
        private readonly UniTaskCompletionSource?[] _pendingRemoveSources;
        private readonly long[] _pendingAddDeadlines;

        // Remove の期限は要求の順に単調ではない（保留中の Add への Remove は Add の期限まで延びる）。
        // そのため 1 本の列ではなく期限ごとの列にし、各列の中は要求の順に並べる。
        // 空になった列は使い回し、配送のたびに確保しない。
        private readonly Dictionary<long, List<PendingEntry>> _pendingByDeadline = new();
        private readonly Stack<List<PendingEntry>> _spareLists = new();

        // AdvanceTick の戻り値。各 id の保留は Add と Remove が高々 1 件ずつなので、
        // 1 Tick の配送は候補数の 2 倍を超えない。その大きさで確保して伸ばさない。
        private readonly Completion[] _deliveredBuffer;
        private readonly DeliveredView _deliveredView;

        private bool _delivering;

        /// <param name="candidateIds">候補の identity の列。null・空・重複・null か空文字の要素を許さない。</param>
        /// <param name="addDelayTicks">Add の完了までの Tick 数（0 以上）。</param>
        /// <param name="removeDelayTicks">Remove の完了までの Tick 数（0 以上）。</param>
        /// <exception cref="ArgumentException">引数が上の条件を満たさない。</exception>
        public StreamingBenchmarkBackend(IReadOnlyList<string> candidateIds, int addDelayTicks, int removeDelayTicks)
        {
            if (candidateIds == null)
            {
                throw new ArgumentNullException(nameof(candidateIds));
            }

            if (candidateIds.Count == 0)
            {
                throw new ArgumentException("候補の列が空です。", nameof(candidateIds));
            }

            if (addDelayTicks < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(addDelayTicks), addDelayTicks, "Add の遅延は 0 以上です。");
            }

            if (removeDelayTicks < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(removeDelayTicks), removeDelayTicks, "Remove の遅延は 0 以上です。");
            }

            var count = candidateIds.Count;
            _ids = new string[count];
            _indexById = new Dictionary<string, int>(count, StringComparer.Ordinal);
            for (var i = 0; i < count; i++)
            {
                var id = candidateIds[i];
                if (string.IsNullOrEmpty(id))
                {
                    throw new ArgumentException($"候補の列の {i} 番目が null か空文字です。", nameof(candidateIds));
                }

                if (!_indexById.TryAdd(id, i))
                {
                    throw new ArgumentException($"候補の列に重複した id '{id}' があります。", nameof(candidateIds));
                }

                _ids[i] = id;
            }

            _addDelay = addDelayTicks;
            _removeDelay = removeDelayTicks;
            _loaded = new bool[count];
            _pendingAddSources = new UniTaskCompletionSource?[count];
            _pendingRemoveSources = new UniTaskCompletionSource?[count];
            _pendingAddDeadlines = new long[count];
            _deliveredBuffer = new Completion[count * 2];
            _deliveredView = new DeliveredView(_deliveredBuffer);
        }

        /// <summary>現在の Tick。0 から始まり、<see cref="AdvanceTick"/> で 1 だけ進む。</summary>
        public long CurrentTick { get; private set; }

        /// <summary>保留中の Add の数。</summary>
        public int PendingAddCount { get; private set; }

        /// <summary>保留中の Remove の数。</summary>
        public int PendingRemoveCount { get; private set; }

        /// <summary>ロード済みの id の数。</summary>
        public int LoadedCount { get; private set; }

        /// <summary><see cref="IsLoaded"/> の呼び出しの累計。読み口の呼び出しは数えない。</summary>
        public long IsLoadedCallCount { get; private set; }

        /// <summary><see cref="RequestAdd"/> の呼び出しの累計（duplicate を含む）。</summary>
        public long AddRequestCount { get; private set; }

        /// <summary><see cref="RequestRemove"/> の呼び出しの累計（duplicate を含む）。</summary>
        public long RemoveRequestCount { get; private set; }

        /// <summary>duplicate (1): 保留中の Add がある id、またはロード済みの id への Add。</summary>
        public long DuplicateAddCount { get; private set; }

        /// <summary>duplicate (2): 保留中の Remove がある id への Remove。</summary>
        public long DuplicateRemoveOnPendingRemoveCount { get; private set; }

        /// <summary>duplicate (3): 未ロードで保留中の Add も無い id への Remove。</summary>
        public long DuplicateRemoveOnUnloadedCount { get; private set; }

        /// <summary>id がロード済みか。<see cref="IsLoaded"/> と違い計数に入らない。</summary>
        public bool PeekLoaded(string cellId) => _loaded[IndexOf(cellId)];

        /// <summary>id に保留中の Add があるか。</summary>
        public bool HasPendingAdd(string cellId) => _pendingAddSources[IndexOf(cellId)] != null;

        /// <summary>id に保留中の Remove があるか。</summary>
        public bool HasPendingRemove(string cellId) => _pendingRemoveSources[IndexOf(cellId)] != null;

        /// <inheritdoc />
        public bool IsLoaded(string cellId)
        {
            var index = IndexOf(cellId);
            IsLoadedCallCount++;
            return _loaded[index];
        }

        /// <inheritdoc />
        /// <remarks><paramref name="priority"/> は模型に持たないので読まない。</remarks>
        public UniTask RequestAdd(string cellId, int priority)
        {
            // 再入の検査を id の検査より先に行う（列に無い id での再入も再入として拒否する）。
            ThrowIfDelivering(nameof(RequestAdd));
            var index = IndexOf(cellId);
            AddRequestCount++;

            // duplicate の判定は即時の完了より先に行う（ロード済みの id への遅延 0 の Add も duplicate）。
            // Remove の保留中の id はまだロード済みなので、ここで duplicate になる。
            if (_pendingAddSources[index] != null || _loaded[index])
            {
                DuplicateAddCount++;
                return UniTask.CompletedTask;
            }

            if (_addDelay == 0)
            {
                SetLoaded(index, true);
                return UniTask.CompletedTask;
            }

            var deadline = CurrentTick + _addDelay;
            var source = new UniTaskCompletionSource();
            _pendingAddSources[index] = source;
            _pendingAddDeadlines[index] = deadline;
            PendingAddCount++;
            Enqueue(deadline, new PendingEntry(CompletionKind.Add, index));
            return source.Task;
        }

        /// <inheritdoc />
        public UniTask RequestRemove(string cellId)
        {
            ThrowIfDelivering(nameof(RequestRemove));
            var index = IndexOf(cellId);
            RemoveRequestCount++;

            // (2) を先に見る。保留中の Add と Remove の両方がある id への Remove は (2) である。
            if (_pendingRemoveSources[index] != null)
            {
                DuplicateRemoveOnPendingRemoveCount++;
                return UniTask.CompletedTask;
            }

            var hasPendingAdd = _pendingAddSources[index] != null;
            if (!_loaded[index] && !hasPendingAdd)
            {
                DuplicateRemoveOnUnloadedCount++;
                return UniTask.CompletedTask;
            }

            long deadline;
            if (hasPendingAdd)
            {
                // 保留中の Add は元の期限で完了させ、Remove はその後に完了させる。
                // 遅延 0 でも即時には完了しない。同じ Tick なら Add が先に列へ入っているので Add、Remove の順になる。
                deadline = Math.Max(_pendingAddDeadlines[index], CurrentTick + _removeDelay);
            }
            else if (_removeDelay == 0)
            {
                SetLoaded(index, false);
                return UniTask.CompletedTask;
            }
            else
            {
                deadline = CurrentTick + _removeDelay;
            }

            var source = new UniTaskCompletionSource();
            _pendingRemoveSources[index] = source;
            PendingRemoveCount++;
            Enqueue(deadline, new PendingEntry(CompletionKind.Remove, index));
            return source.Task;
        }

        /// <summary>
        /// Tick を 1 進め、進めた後の Tick が期限の完了を要求の順に 1 件ずつ配送する。
        /// 1 件の配送は「状態の反映 → task の完了」の順で、task の継続は戻る前に走る。
        /// </summary>
        /// <returns>
        /// この呼び出しで配送した完了だけの列。backend が持つ buffer の読み取り専用の view で、
        /// 次の <see cref="AdvanceTick"/> までだけ有効（その後の内容は保証しない）。
        /// </returns>
        /// <exception cref="InvalidOperationException">配送の最中（task の継続の中）から呼ばれた。</exception>
        public IReadOnlyList<Completion> AdvanceTick()
        {
            ThrowIfDelivering(nameof(AdvanceTick));
            CurrentTick++;
            _deliveredView.Count = 0;

            if (!_pendingByDeadline.Remove(CurrentTick, out var entries))
            {
                return _deliveredView;
            }

            // 配送中は要求と AdvanceTick を拒否するので、この列は走査中に変わらない。
            // 継続が自分で捕まえなかった例外は UniTask の未観測例外として扱われ、ここへは戻らない。
            // それでも配送中の印が残ると以後の要求を全て拒否するので、finally で必ず外す。
            _delivering = true;
            try
            {
                for (var i = 0; i < entries.Count; i++)
                {
                    Deliver(entries[i]);
                }
            }
            finally
            {
                _delivering = false;
                entries.Clear();
                _spareLists.Push(entries);
            }

            return _deliveredView;
        }

        private void Deliver(PendingEntry entry)
        {
            var index = entry.Index;
            UniTaskCompletionSource source;
            if (entry.Kind == CompletionKind.Add)
            {
                source = _pendingAddSources[index]!;
                _pendingAddSources[index] = null;
                PendingAddCount--;
                SetLoaded(index, true);
            }
            else
            {
                source = _pendingRemoveSources[index]!;
                _pendingRemoveSources[index] = null;
                PendingRemoveCount--;
                SetLoaded(index, false);
            }

            _deliveredBuffer[_deliveredView.Count] = new Completion(entry.Kind, _ids[index]);
            _deliveredView.Count++;

            // 状態を反映してから完了させる。継続はこの呼び出しの中で同期に走り、反映後の状態を読む。
            source.TrySetResult();
        }

        private void SetLoaded(int index, bool loaded)
        {
            if (_loaded[index] == loaded)
            {
                return;
            }

            _loaded[index] = loaded;
            LoadedCount += loaded ? 1 : -1;
        }

        private void Enqueue(long deadline, PendingEntry entry)
        {
            if (!_pendingByDeadline.TryGetValue(deadline, out var entries))
            {
                entries = _spareLists.Count > 0 ? _spareLists.Pop() : new List<PendingEntry>();
                _pendingByDeadline.Add(deadline, entries);
            }

            entries.Add(entry);
        }

        private int IndexOf(string cellId)
        {
            // 列に無い id は test の誤用であり duplicate ではない。計数と状態を変える前に拒否する。
            if (cellId == null || !_indexById.TryGetValue(cellId, out var index))
            {
                throw new ArgumentException($"id '{cellId}' は構築時の候補の列にありません。", nameof(cellId));
            }

            return index;
        }

        private void ThrowIfDelivering(string operation)
        {
            if (_delivering)
            {
                throw new InvalidOperationException(
                    $"配送の最中（task の継続の中）から {operation} は呼べません。");
            }
        }

        // 配送 buffer の読み取り専用の view。AdvanceTick のたびに同じ instance を返し、確保しない。
        private sealed class DeliveredView : IReadOnlyList<Completion>
        {
            private readonly Completion[] _buffer;

            public DeliveredView(Completion[] buffer)
            {
                _buffer = buffer;
            }

            public int Count { get; set; }

            public Completion this[int index]
            {
                get
                {
                    if ((uint)index >= (uint)Count)
                    {
                        throw new ArgumentOutOfRangeException(nameof(index));
                    }

                    return _buffer[index];
                }
            }

            public IEnumerator<Completion> GetEnumerator()
            {
                for (var i = 0; i < Count; i++)
                {
                    yield return _buffer[i];
                }
            }

            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
        }
    }
}
