#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;

namespace OneStarMaker.Runtime.BuildContent.Distribution
{
    /// <summary>取得の意図。installed を変えてよいか（追い出し・壊れた entry の隔離）は <see cref="Demand"/> から導く。</summary>
    internal enum ContentAcquisitionIntent
    {
        /// <summary>要求の取得（今の作業が使う）。容量の確保は追い出してよく、着いた entry は利用済みになる。</summary>
        Demand,
        /// <summary>先読みの取得（要求されていない）。installed を 1 つも消さず、公開した entry だけが投機として記録される。</summary>
        Speculative,
    }

    /// <summary>取得が利用の記録（<c>control/usage.json</c>）を書いたか。</summary>
    internal enum ContentUsageRecordOutcome
    {
        /// <summary>書く必要が無かった（先読みが既に在る entry に着いた等）か、書く前に終わった。</summary>
        None,
        Recorded,
        /// <summary>書けなかった（読めない記録、置き換えの失敗、lock）。取得の結果は変えない。保持の保証だけが劣る。</summary>
        Failed,
    }

    /// <summary>単位の組の確認（<see cref="ContentCacheStore.CheckDemandFits"/>）に渡す 1 単位（索引の値）。</summary>
    internal readonly struct ContentDemandUnit
    {
        internal ContentDemandUnit(string identity, string manifestSha256, string target, long contentBytes)
        {
            Identity = identity;
            ManifestSha256 = manifestSha256;
            Target = target;
            ContentBytes = contentBytes;
        }

        internal string Identity { get; }
        internal string ManifestSha256 { get; }
        internal string Target { get; }
        internal long ContentBytes { get; }
    }

    // 保持の記録の読み書き（HANDOFF S4-3c-3 の A1-1〜A1-8・A1-14）。変更理由は「何を保持の記録として書くか・いつ書くか」で、
    // 容量の確保の規則（ContentCacheStore.cs）と片付け（ContentCacheStore.Sweep.cs）とは別に変わる。同じ _root と transaction を使う。
    // 3 つの記録はどれも失っても作り直せる写しで、読めない・書けない時も取得と Play を失敗させない（I4）。
    public sealed partial class ContentCacheStore
    {
        /// <summary>
        /// 期限と最後に使った時刻が読む時計。test だけが差し替える（<see cref="MoveDirectory"/> と同じ形）。
        /// 利用の順は時計を読まない通し番号なので、この時計は順に効かない。
        /// </summary>
        internal Func<DateTime> UtcNow { get; set; } = () => DateTime.UtcNow;

        // ─── 根の公開の口 ───

        /// <summary>
        /// 持ち主の、その contentSet の選択の根（今の pin か、取得で選んだ base）を置き換える。<paramref name="root"/> が null なら外す
        /// （null の宣言も持ち主の活動で、期限を延ばす）。他の contentSet の根と他の持ち主の根は変えない。根は検証しない（cache に無い revision を指してよい）。
        /// </summary>
        /// <param name="owner">持ち主の不透明な名前（空でなく改行を含まない。path の形でもよい）。</param>
        /// <param name="lifetime">持ち主の期限（最後の活動からこの長さで根が外れる）。null なら 14 日。</param>
        /// <returns>引数の誤り以外では投げない。読めない記録は上書きしない。</returns>
        public ContentRootWriteStatus DeclareSelection(string owner, string contentSet, ContentRetentionRoot? root, TimeSpan? lifetime = null)
        {
            RequireOwner(owner);
            ContentOriginQuery.RequireSegment(contentSet, nameof(contentSet));
            if (root != null && !string.Equals(root.ContentSet, contentSet, StringComparison.Ordinal))
                throw new ArgumentException("The root belongs to another content set.", nameof(root));
            var seconds = RequireLifetime(lifetime);
            return WriteRoots(owners =>
            {
                var record = Touch(owners, owner, seconds);
                record.roots = record.roots
                    .Where(x => !(x.kind == nameof(ContentRootKind.Selection) && x.contentSet == contentSet))
                    .Concat(root == null ? Array.Empty<ContentRootRecord>() : new[]
                    {
                        new ContentRootRecord { kind = nameof(ContentRootKind.Selection), contentSet = contentSet, revision = root.Revision, digest = root.Digest },
                    })
                    .ToArray();
            }, null);
        }

        /// <summary>
        /// 持ち主の、その contentSet の起動の根（最後に起動に成功した revision）を置き換え、起動に使った単位を根の行に名指しする（同じ 1 回の置き換え）。
        /// 書けた後に、根の revision の目的 build の entry（digest が合う物）と名指しした単位を利用済みにして利用の順を進める
        /// （別の書き込みで、失敗しても戻り値は <see cref="ContentRootWriteStatus.Written"/>。名指しが単位を守る）。
        /// </summary>
        /// <param name="launchedUnits">起動に使った単位の名前（単位の revision の時）。省略できる。</param>
        public ContentRootWriteStatus MarkLaunched(string owner, ContentRetentionRoot root, IEnumerable<string>? launchedUnits = null, TimeSpan? lifetime = null)
        {
            RequireOwner(owner);
            if (root == null) throw new ArgumentNullException(nameof(root));
            var units = (launchedUnits ?? Array.Empty<string>()).Distinct(StringComparer.Ordinal).ToArray();
            if (units.Any(x => !ContentRevisionIndex.IsValidUnitName(x)))
                throw new ArgumentException("Launched units must be unit names.", nameof(launchedUnits));
            var seconds = RequireLifetime(lifetime);
            return WriteRoots(owners =>
            {
                var record = Touch(owners, owner, seconds);
                record.roots = record.roots
                    .Where(x => !(x.kind == nameof(ContentRootKind.Launch) && x.contentSet == root.ContentSet))
                    .Concat(new[]
                    {
                        new ContentRootRecord
                        {
                            kind = nameof(ContentRootKind.Launch), contentSet = root.ContentSet, revision = root.Revision, digest = root.Digest, units = units,
                        },
                    })
                    .ToArray();
            }, () => RecordUsesUnsafe(LaunchedEntriesUnsafe(root, units), ContentAcquisitionIntent.Demand, published: false));
        }

        /// <summary>持ち主の根を全て外し、持ち主を記録から消す。他の持ち主の根は変えない。</summary>
        public ContentRootWriteStatus ReleaseOwner(string owner)
        {
            RequireOwner(owner);
            return WriteRoots(owners => owners.RemoveAll(x => x.owner == owner), null);
        }

        /// <summary>明示操作で対象 owner の行だけを外す。他 owner の記録の整理は通常の書き込みに任せる。</summary>
        public ContentRootWriteStatus ReleaseOwnerOnly(string owner)
            => ReleaseOwnerOnly(owner, CancellationToken.None);

        /// <summary>明示操作で対象 owner の行だけを外す。他 owner の行は保持する。</summary>
        /// <exception cref="OperationCanceledException">transaction の待機中または書込開始前に操作が取り消された。</exception>
        public ContentRootWriteStatus ReleaseOwnerOnly(string owner, CancellationToken cancellationToken)
        {
            RequireOwner(owner);
            return WriteRecord(() =>
            {
                var read = ReadRootsFile();
                if (read.Verdict != ContentCacheVerdict.Valid)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    return ContentRootWriteStatus.RecordUnreadable;
                }
                var previous = read.Value?.owners ?? Array.Empty<ContentRootOwnerRecord>();
                var remaining = previous.Where(x => x.owner != owner).ToArray();
                if (remaining.Length != previous.Length)
                    ReplaceExplicitRecord(ContentRetentionRecords.RootsName, new ContentRootsFile { owners = remaining }, cancellationToken);
                else
                    cancellationToken.ThrowIfCancellationRequested();
                return ContentRootWriteStatus.Written;
            }, cancellationToken);
        }

        /// <summary>
        /// cache root の予算の記録（<c>control/budget.json</c>）を書く。記録が在る間、容量の確保は呼び手が渡した予算でなくこの値を使う
        /// （<see cref="Evict"/> の目標は除く）。Framework は自分では書かない（最初に書くのは host）。読めない記録は上書きしない。
        /// </summary>
        public ContentRootWriteStatus SetBudget(long bytes)
            => SetBudget(bytes, CancellationToken.None);

        /// <summary>共有予算の記録を書き換える。回収は別の操作で行う。</summary>
        /// <exception cref="OperationCanceledException">transaction の待機中または書込開始前に操作が取り消された。</exception>
        public ContentRootWriteStatus SetBudget(long bytes, CancellationToken cancellationToken)
        {
            if (bytes <= 0) throw new ArgumentOutOfRangeException(nameof(bytes));
            return WriteRecord(() =>
            {
                var read = ReadBudgetFile();
                if (read.Verdict is ContentCacheVerdict.Undetermined or ContentCacheVerdict.Foreign)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    return ContentRootWriteStatus.RecordUnreadable;
                }
                ReplaceExplicitRecord(ContentRetentionRecords.BudgetName, new ContentBudgetFile { bytes = bytes }, cancellationToken);
                return ContentRootWriteStatus.Written;
            }, cancellationToken);
        }

        /// <summary>通常の選択評価で予算の初期値を記録し、適用される共有予算を返す。</summary>
        public long? SeedBudgetIfAbsent(long bytes)
        {
            if (bytes <= 0) throw new ArgumentOutOfRangeException(nameof(bytes));
            return Execute<long?>(() =>
            {
                // 明示更新と同じ transaction の中で確かめる。先に更新された予算を checkout の値で戻さない。
                var read = ReadBudgetFile();
                if (read.Value != null) return read.Value.bytes;
                if (read.Verdict is ContentCacheVerdict.Undetermined or ContentCacheVerdict.Foreign) return null;
                try { ReplaceControlFile(ContentRetentionRecords.BudgetName, new ContentBudgetFile { bytes = bytes }); }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ContentDeliveryException)
                {
                    // A failed budget seed has never invalidated an already recorded selection root.
                    return null;
                }
                return bytes;
            });
        }

        /// <summary>
        /// 予算の記録（<c>control/budget.json</c>）だけを読む。<see cref="Inspect"/> の <see cref="ContentCacheSnapshot.BudgetBytes"/> と同じ値を返し、
        /// installed を歩かない（host が Play の押下ごとに予算を照合するための口）。記録が無い・読めない（判定できない）・別の版・確定した破損の
        /// どれでも null（どれも「使える記録が無い」で、区別しない）。cache の lock が取れない時は <see cref="Inspect"/> と同じ例外で投げる
        /// （null を返さない: null は host が設定の値で記録を作る合図になる）。
        /// </summary>
        public long? ReadBudget() => Execute(() => ReadBudgetFile().Value?.bytes);

        private static void RequireOwner(string owner)
        {
            if (!ContentRetentionRecords.OwnerNameValid(owner))
                throw new ArgumentException("The owner name must be non-empty and contain no line break.", nameof(owner));
        }

        private static long RequireLifetime(TimeSpan? lifetime)
        {
            var value = lifetime ?? ContentRetentionRecords.DefaultLifetime;
            if (value < TimeSpan.FromSeconds(1)) throw new ArgumentOutOfRangeException(nameof(lifetime));
            return (long)value.TotalSeconds;
        }

        // 持ち主の行を取り（無ければ足し）、最後の活動を今にして期限を書いた人の値にする。
        private ContentRootOwnerRecord Touch(List<ContentRootOwnerRecord> owners, string owner, long lifetimeSeconds)
        {
            var record = owners.FirstOrDefault(x => x.owner == owner);
            if (record == null)
            {
                record = new ContentRootOwnerRecord { owner = owner };
                owners.Add(record);
            }
            record.lastActivityUtc = ContentRetentionRecords.FormatUtc(UtcNow());
            record.lifetimeSeconds = lifetimeSeconds;
            return record;
        }

        // 根の記録の 1 回の置き換え: 読めない（判定できない・別の版）なら上書きしない。確定した破損は保護の意思を表さないので空から書く。
        // 書くたびに、未来の最後の活動を今へ丸め（進みすぎた時計で書いた根が、時計を戻した後に切れなくなるのを防ぐ）、期限の 2 倍を過ぎた持ち主を落とす。
        private ContentRootWriteStatus WriteRoots(Action<List<ContentRootOwnerRecord>> edit, Action? afterWritten) => WriteRecord(() =>
        {
            var read = ReadRootsFile();
            if (read.Verdict is ContentCacheVerdict.Undetermined or ContentCacheVerdict.Foreign) return ContentRootWriteStatus.RecordUnreadable;
            var now = UtcNow();
            var owners = (read.Value?.owners ?? Array.Empty<ContentRootOwnerRecord>()).ToList();
            foreach (var owner in owners)
                if (ContentRetentionRecords.TryParseUtc(owner.lastActivityUtc, out var last) && last > now)
                    owner.lastActivityUtc = ContentRetentionRecords.FormatUtc(now);
            edit(owners);
            owners.RemoveAll(x => ContentRetentionRecords.TryParseUtc(x.lastActivityUtc, out var last)
                                  && ContentRetentionRecords.IsDroppable(last, TimeSpan.FromSeconds(x.lifetimeSeconds), now));
            ReplaceControlFile(ContentRetentionRecords.RootsName, new ContentRootsFile { owners = owners.ToArray() });
            try { afterWritten?.Invoke(); }
            catch (Exception ex) when (ex is not OutOfMemoryException) { /* 利用の記録の失敗は根の書き込みの結果を変えない（I7） */ }
            return ContentRootWriteStatus.Written;
        });

        // Once replacement starts, it owns the temporary file through cleanup.
        private void ReplaceExplicitRecord<T>(string name, T value, CancellationToken cancellationToken)
        {
            BeforeExplicitRecordWrite?.Invoke(name);
            cancellationToken.ThrowIfCancellationRequested();
            ReplaceControlFile(name, value, ExplicitRecordTemporaryWritten);
        }

        internal Action<string>? BeforeExplicitRecordWrite { get; set; }
        internal Action<string>? ExplicitRecordTemporaryWritten { get; set; }

        private ContentRootWriteStatus WriteRecord(Func<ContentRootWriteStatus> write, CancellationToken cancellationToken = default)
        {
            try
            {
                using var section = ContentCacheLock.Acquire(_root, WaitingOrDefault, cancellationToken);
                cancellationToken.ThrowIfCancellationRequested();
                return write();
            }
            catch (OperationCanceledException ex) when (cancellationToken.IsCancellationRequested && ex.CancellationToken == cancellationToken)
            {
                throw;
            }
            catch (ContentDeliveryException ex) when (ex.Code is ContentDeliveryFailureCode.Busy or ContentDeliveryFailureCode.LockUnavailable)
            {
                return ContentRootWriteStatus.Busy;
            }
            catch (Exception ex) when (ex is not OutOfMemoryException) { return ContentRootWriteStatus.RecordUnreadable; }
        }

        // 起動の根の revision の entry: 目的 build の entry（receipt の digest が根と同じ）と、名指しした単位の entry。
        private IEnumerable<(string Set, string Name, string Mark)> LaunchedEntriesUnsafe(ContentRetentionRoot root, IEnumerable<string> units)
        {
            var found = new List<(string, string, string)>();
            foreach (var name in new[] { root.Revision }.Concat(units.Select(x => root.Revision + ContentRevisionIndex.UnitSeparator + x)))
            {
                var judgement = ClassifyInstalledUnsafe(root.ContentSet, name, null, verifyContent: false, takeReadLease: false);
                if (judgement.Verdict != ContentCacheVerdict.Valid) continue;
                if (name == root.Revision && judgement.Receipt!.manifestSha256 != root.Digest) continue;
                found.Add((root.ContentSet, name, judgement.Receipt!.installedUtc));
            }
            return found;
        }

        // ─── 利用の記録（control/usage.json） ───

        /// <summary>
        /// 取得が entry に着いた時の利用の記録（呼び手が transaction を持つ）。要求の取得は、新しく入れた時も既に在った時も、利用済みと新しい番号を書く。
        /// 先読みの取得は、公開した時だけ投機と新しい番号を書く（既に在る entry に着いても分類と順を変えない）。投げない。
        /// </summary>
        /// <param name="mark">entry の receipt の <c>installedUtc</c>（行の印）。</param>
        internal ContentUsageRecordOutcome NoteUseUnsafe(string set, string name, string mark, ContentAcquisitionIntent intent, bool published)
        {
            if (intent == ContentAcquisitionIntent.Speculative && !published) return ContentUsageRecordOutcome.None;
            return RecordUsesUnsafe(new[] { (set, name, mark) }, intent, published);
        }

        /// <summary>
        /// 到着点の観測が正常と判定した entry の利用の記録。観測（<see cref="JudgeInstalled"/>）は読み取りの口なので、別に transaction を取って書く。
        /// 2 つの transaction の間に entry が取り直されても、行の印が新しい receipt と合わないので無害。投げない（lock が取れなければ失敗を返す）。
        /// </summary>
        internal ContentUsageRecordOutcome NoteArrival(string set, string name, string mark, ContentAcquisitionIntent intent)
        {
            if (intent == ContentAcquisitionIntent.Speculative) return ContentUsageRecordOutcome.None;
            try
            {
                using (AcquireTransaction()) return NoteUseUnsafe(set, name, mark, intent, published: false);
            }
            catch (Exception ex) when (ex is not OutOfMemoryException) { return ContentUsageRecordOutcome.Failed; }
        }

        private ContentUsageRecordOutcome RecordUsesUnsafe(IEnumerable<(string Set, string Name, string Mark)> uses, ContentAcquisitionIntent intent, bool published)
        {
            try
            {
                var items = uses.ToArray();
                if (items.Length == 0) return ContentUsageRecordOutcome.None;
                var read = ReadUsageFile();
                // 判定できない・別の版の記録は、記録が無い時と同じに読み、書き換えない。確定した破損は空から書き直す。
                if (read.Verdict is ContentCacheVerdict.Undetermined or ContentCacheVerdict.Foreign) return ContentUsageRecordOutcome.Failed;
                var file = read.Value ?? new ContentUsageFile();
                var rows = file.rows.ToList();
                var now = ContentRetentionRecords.FormatUtc(UtcNow());
                foreach (var (set, name, mark) in items)
                {
                    // 同じ名前の行は、分類も番号も引き継がずに置き換える（取り直した entry は、その取得の意図から分類が決まる）。
                    rows.RemoveAll(x => x.contentSet == set && x.name == name);
                    rows.Add(new ContentUsageRow
                    {
                        contentSet = set, name = name, installedUtc = mark, speculative = intent == ContentAcquisitionIntent.Speculative,
                        order = file.next, lastUsedUtc = intent == ContentAcquisitionIntent.Speculative ? "" : now,
                    });
                    file.next = checked(file.next + 1);
                }
                file.rows = rows.ToArray();
                ReplaceControlFile(ContentRetentionRecords.UsageName, file);
                return ContentUsageRecordOutcome.Recorded;
            }
            catch (Exception ex) when (ex is not OutOfMemoryException) { return ContentUsageRecordOutcome.Failed; }
        }

        // entry を回収・隔離した同じ transaction で、その行を消す。失敗しても削除は進める（残った行は印が合わなくなり、容量の確保が落とす）。
        private void ForgetUsageRowUnsafe(string set, string name)
        {
            try
            {
                var read = ReadUsageFile();
                if (read.Verdict != ContentCacheVerdict.Valid || read.Value == null) return;
                var rows = read.Value.rows.Where(x => !(x.contentSet == set && x.name == name)).ToArray();
                if (rows.Length == read.Value.rows.Length) return;
                read.Value.rows = rows;
                ReplaceControlFile(ContentRetentionRecords.UsageName, read.Value);
            }
            catch (Exception ex) when (ex is not OutOfMemoryException) { /* 行が残っても、印が合わなければ読まれない */ }
        }

        // 容量の確保の snapshot の後に、installed に無い entry の行と印の合わない行を落とす（判定できない entry の行は残す）。
        private void PruneUsageRowsUnsafe(IReadOnlyList<ContentCacheEntry> entries)
        {
            try
            {
                var read = ReadUsageFile();
                if (read.Verdict != ContentCacheVerdict.Valid || read.Value == null) return;
                var byKey = entries.ToDictionary(x => x.ContentSet + "\n" + x.Revision, StringComparer.Ordinal);
                var rows = read.Value.rows.Where(row => byKey.TryGetValue(row.contentSet + "\n" + row.name, out var entry)
                    ? ContentRetentionRecords.RowApplies(row, entry.InstalledMark)
                    : Directory.Exists(RevisionRoot(row.contentSet, row.name))).ToArray();
                if (rows.Length == read.Value.rows.Length) return;
                read.Value.rows = rows;
                ReplaceControlFile(ContentRetentionRecords.UsageName, read.Value);
            }
            catch (Exception ex) when (ex is not OutOfMemoryException) { /* 写しの掃除で確保を失敗させない */ }
        }

        // ─── 読み ───

        /// <summary>1 回の確保・観測で使う保持の記録の読み（投げない）。</summary>
        private sealed class RetentionState
        {
            internal ContentCacheVerdict RootsVerdict { get; set; }
            internal ContentRootsFile? Roots { get; set; }
            internal ContentUsageFile? Usage { get; set; }
            internal ContentCacheVerdict UsageVerdict { get; set; }
            internal long? BudgetBytes { get; set; }
            internal ContentCacheVerdict BudgetVerdict { get; set; }
            internal DateTime Now { get; set; }
            /// <summary>根の記録が判定できない・別の版。保護の意思が読めないので、正常な entry を 1 つも追い出さない。</summary>
            internal bool RootsUnreadable => RootsVerdict is ContentCacheVerdict.Undetermined or ContentCacheVerdict.Foreign;
        }

        private RetentionState ReadRetentionUnsafe(bool readRoots)
        {
            var roots = readRoots ? ReadRootsFile() : (Verdict: ContentCacheVerdict.Valid, Value: (ContentRootsFile?)null);
            var usage = ReadUsageFile();
            var budget = ReadBudgetFile();
            return new RetentionState
            {
                RootsVerdict = roots.Verdict,
                Roots = roots.Value,
                Usage = usage.Value,
                UsageVerdict = usage.Verdict,
                BudgetBytes = budget.Value?.bytes,
                BudgetVerdict = budget.Verdict,
                Now = UtcNow(),
            };
        }

        private (ContentCacheVerdict Verdict, ContentRootsFile? Value) ReadRootsFile()
            => ReadControlRecord<ContentRootsFile>(ContentRetentionRecords.RootsName, x => x.version, ContentRetentionRecords.RootsContentValid);

        private (ContentCacheVerdict Verdict, ContentUsageFile? Value) ReadUsageFile()
            => ReadControlRecord<ContentUsageFile>(ContentRetentionRecords.UsageName, x => x.version, ContentRetentionRecords.UsageContentValid);

        private (ContentCacheVerdict Verdict, ContentBudgetFile? Value) ReadBudgetFile()
            => ReadControlRecord<ContentBudgetFile>(ContentRetentionRecords.BudgetName, x => x.version, ContentRetentionRecords.BudgetContentValid);

        /// <summary>
        /// <c>control/</c> の版つきの記録の読み（HANDOFF S4-3c-2 の A1-8 の形）。投げずに分類を返す: 無い・正しい → <see cref="ContentCacheVerdict.Valid"/>
        /// （無い時は null）、中身の誤り → 確定した破損、読めない → 判定できない、版 2 以上 → 別の版。「無い」は親の列挙で確かめた時だけ
        /// （<see cref="ControlRecordPresence"/>）。読めない記録を「記録なし」として扱わない。
        /// </summary>
        private (ContentCacheVerdict Verdict, T? Value) ReadControlRecord<T>(string name, Func<T, int> version, Func<T, bool> contentValid) where T : class
        {
            var directory = Path.Combine(_root, "control");
            var path = Path.Combine(directory, name);
            switch (ControlRecordPresence(directory, name))
            {
                case false: return (ContentCacheVerdict.Valid, null);
                case null: return (ContentCacheVerdict.Undetermined, null);
            }
            T value;
            try { value = ContentDeliveryFiles.ReadJson<T>(path); }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                // 列挙の後、読みの間に消えたと列挙で確かめ直した時だけ記録なし。それ以外は分類のとおり（確定した破損は中身の誤り）。
                var vanished = false;
                var verdict = ContentCacheDamage.ClassifyFailure(ex, () => vanished = ContentCacheDamage.AbsentByListing(directory, name));
                return vanished ? (ContentCacheVerdict.Valid, null) : (verdict, null);
            }
            bool valid;
            try { valid = contentValid(value); }
            catch (Exception ex) when (ex is not OutOfMemoryException) { valid = false; }
            var classified = ContentCacheDamage.ClassifyRecord(version(value), valid);
            return (classified, classified == ContentCacheVerdict.Valid ? value : null);
        }

        // entry に分類・利用の順・最後に使った時刻・根の持ち主を当てる。
        private IReadOnlyList<ContentCacheEntry> AnnotateUnsafe(IReadOnlyList<ContentCacheEntry> entries, RetentionState retention)
        {
            var rows = new Dictionary<string, ContentUsageRow>(StringComparer.Ordinal);
            foreach (var row in retention.Usage?.rows ?? Array.Empty<ContentUsageRow>()) rows[row.contentSet + "\n" + row.name] = row;
            var active = ActiveRoots(retention).ToArray();
            return entries.Select(entry =>
            {
                var retentionClass = ContentRetentionClass.Used;
                long order = 0;
                DateTime? lastUsed = null;
                if (rows.TryGetValue(entry.ContentSet + "\n" + entry.Revision, out var row) && ContentRetentionRecords.RowApplies(row, entry.InstalledMark))
                {
                    retentionClass = row.speculative ? ContentRetentionClass.Speculative : ContentRetentionClass.Used;
                    order = row.order;
                    if (ContentRetentionRecords.TryParseUtc(row.lastUsedUtc, out var used)) lastUsed = used;
                }
                var owners = active.Where(x => ContentRetentionRecords.Protects(x.Kind, x.Root.contentSet, x.Root.revision, x.Root.digest, x.Root.units,
                        entry.ContentSet, entry.Revision, entry.ManifestSha256, retentionClass))
                    .Select(x => x.Owner).Distinct(StringComparer.Ordinal).OrderBy(x => x, StringComparer.Ordinal).ToArray();
                return entry.With(retentionClass, order, lastUsed, owners);
            }).ToArray();
        }

        private static IEnumerable<(string Owner, ContentRootKind Kind, ContentRootRecord Root)> ActiveRoots(RetentionState retention)
        {
            foreach (var owner in retention.Roots?.owners ?? Array.Empty<ContentRootOwnerRecord>())
            {
                if (!ContentRetentionRecords.TryParseUtc(owner.lastActivityUtc, out var last)
                    || !ContentRetentionRecords.IsActive(last, TimeSpan.FromSeconds(owner.lifetimeSeconds), retention.Now)) continue;
                foreach (var root in owner.roots)
                    yield return (owner.owner, (ContentRootKind)Enum.Parse(typeof(ContentRootKind), root.kind), root);
            }
        }

        private static IReadOnlyList<ContentCacheRootInfo> RootInfos(RetentionState retention)
        {
            var infos = new List<ContentCacheRootInfo>();
            foreach (var owner in retention.Roots?.owners ?? Array.Empty<ContentRootOwnerRecord>())
            {
                if (!ContentRetentionRecords.TryParseUtc(owner.lastActivityUtc, out var last)) continue;
                var lifetime = TimeSpan.FromSeconds(owner.lifetimeSeconds);
                var active = ContentRetentionRecords.IsActive(last, lifetime, retention.Now);
                foreach (var root in owner.roots)
                    infos.Add(new ContentCacheRootInfo(owner.owner, (ContentRootKind)Enum.Parse(typeof(ContentRootKind), root.kind), root.contentSet,
                        root.revision, root.digest, Array.AsReadOnly(root.units.ToArray()), last, lifetime, active));
            }
            return infos;
        }

        // 回収できる量（§2.1）。写しの数え方は ContentEvictionPolicy.Reclaimable。読めない置き場は写しを数えない側に倒す。
        // keptCopy は、組の確認が「残る」と数えて予約を 0 にした写しの revision（contentSet と revision）。同じ写しを「消える（回収できる）」
        // 側にも数えると、写しを消してから索引を書き直す予約が要る組を、入ると読んでしまう（追い出してから失敗する）ので、その revision の写しは数えない。
        private long ReclaimableUnsafe(IReadOnlyCollection<ContentCacheEntry> candidates, (string Set, string Revision)? keptCopy = null)
            => ContentEvictionPolicy.Reclaimable(candidates,
                (set, revision) =>
                {
                    try { return InstalledUnitsUnsafe(set, revision).ToArray(); }
                    catch (Exception ex) when (ex is not OutOfMemoryException) { return new[] { "\n" }; }
                },
                (set, revision) =>
                {
                    if (keptCopy is { } kept && string.Equals(kept.Set, set, StringComparison.Ordinal)
                                             && string.Equals(kept.Revision, revision, StringComparison.Ordinal)) return 0;
                    try { return checked(Measure(RevisionIndexPath(set, revision)).Bytes + Measure(UnitRecordsDirectory(set, revision)).Bytes); }
                    catch (Exception ex) when (ex is not OutOfMemoryException) { return 0; }
                });

        // WriteRevisionIndex と同じ規則: 同じ bytes の写しが在れば予約は 0。
        private bool SameIndexCopyUnsafe(string set, string revision, byte[] bytes)
        {
            try
            {
                var path = RevisionIndexPath(set, revision);
                return File.Exists(path) && new FileInfo(path).Length == bytes.LongLength && File.ReadAllBytes(path).SequenceEqual(bytes);
            }
            catch (Exception ex) when (ex is not OutOfMemoryException) { return false; }
        }
    }
}
