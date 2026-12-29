#nullable enable

using System;
using System.Collections.Generic;
using System.IO;

namespace OneStarMaker.Runtime.BuildContent
{
    /// <summary>process 内 ledger と user-local OS lease で revision の登録、利用、削除を調停する。</summary>
    public static class ContentRevisionGate
    {
        private static readonly object Sync = new();
        private static Registration? _registration;
        private static readonly List<Deletion> Deletions = new();
        private static readonly List<Registration.Layer> Reads = new();

        // 観測は process 内の台帳だけ。別 path にある同じ identity の競合を、その entry の利用とは区別する。
        internal enum LocalUse { Unknown, Reading, Registered, Deletion, IdentityConflict }

        internal static LocalUse Observe(string identity, string target, string absolutePath)
        {
            if (!TryNormalize(identity, target, absolutePath, out var path)) return LocalUse.Unknown;
            lock (Sync)
            {
                if (Deletions.Exists(x => x.Path == path)) return LocalUse.Deletion;
                if (_registration?.ContainsPath(path) == true) return LocalUse.Registered;
                if (Reads.Exists(x => x.Path == path)) return LocalUse.Reading;
                if (_registration?.Overlaps(identity, target, path) == true
                    || Reads.Exists(x => x.Identity == identity && x.Target == target)
                    || Deletions.Exists(x => x.Identity == identity && x.Target == target))
                    return LocalUse.IdentityConflict;
                return LocalUse.Unknown;
            }
        }

        internal static IDisposable AcquireRead(string buildIdentity, string target, string absolutePath)
        {
            if (!TryNormalize(buildIdentity, target, absolutePath, out var path))
                throw new ContentDirectoryException(ContentDirectoryFailureCode.InvalidConfiguration,
                    "Content read lease input is invalid.", buildIdentity, target);
            lock (Sync)
            {
                if (Deletions.Exists(value => SameRevisionOrPath(value.Identity, value.Target,
                        value.Path, buildIdentity, target, path)))
                    throw new ContentDirectoryException(ContentDirectoryFailureCode.DeletionInProgress,
                        "A content deletion is in progress.", buildIdentity, target);
                var process = AcquireProcessRead(buildIdentity, target, path, "read");
                // 読みの lease は登録とは別の台帳。参照の同一で外すので、同じ revision の読みが重なっても数が合う。
                var value = new Registration.Layer(buildIdentity, target, path);
                Reads.Add(value);
                return new CompositeLease(process, () =>
                {
                    lock (Sync) Reads.Remove(value);
                });
            }
        }

        public static bool TryAcquireDelete(string buildIdentity, string target, string absolutePath,
            out ContentDeletionLease? lease, out ContentDirectoryFailureCode rejection)
        {
            lease = null;
            if (!TryNormalize(buildIdentity, target, absolutePath, out var path))
            { rejection = ContentDirectoryFailureCode.InvalidConfiguration; return false; }
            lock (Sync)
            {
                if (Deletions.Exists(value => SameRevisionOrPath(value.Identity, value.Target, value.Path,
                    buildIdentity, target, path)))
                { rejection = ContentDirectoryFailureCode.DeletionInProgress; return false; }
                if (_registration != null && _registration.Overlaps(buildIdentity, target, path))
                {
                    rejection = _registration.RejectionFor(buildIdentity, target, path);
                    return false;
                }
                if (Reads.Exists(value => SameRevisionOrPath(value.Identity, value.Target, value.Path,
                        buildIdentity, target, path)))
                { rejection = ContentDirectoryFailureCode.RevisionBusy; return false; }
                RevisionProcessLease? process;
                try
                {
                    if (!RevisionProcessLease.TryAcquireDelete(buildIdentity, target, path, out process))
                    { rejection = ContentDirectoryFailureCode.RevisionBusy; return false; }
                }
                catch (ContentDirectoryException exception)
                {
                    rejection = exception.Code;
                    return false;
                }
                var deletion = new Deletion(buildIdentity, target, path);
                Deletions.Add(deletion);
                lease = new ContentDeletionLease(() => { process!.Dispose(); ReleaseDeletion(deletion); });
                rejection = default;
                return true;
            }
        }

        internal static IDisposable Reserve(string buildIdentity, string target, string absolutePath)
            => Reserve(new[] { new ContentRevisionLayer(buildIdentity, target, absolutePath) });

        /// <summary>
        /// 層（base と任意の上書き）を 1 つの登録として予約する。どの層の (identity, path) への削除の許可も、予約を返すまで拒まれる。
        /// 層ごとに OS の lease を取って合成し、途中で取れなければ取れた分を返して予約 0 件で終える。
        /// 登録の基数は今までどおり process に 1 件で、層を持つ登録の後の別の登録も拒む。
        /// </summary>
        /// <exception cref="ContentDirectoryException">
        /// 入力が不正、または層どうしで path か revision が同じ（<see cref="ContentDirectoryFailureCode.InvalidConfiguration"/>。予約の前に拒む）。
        /// 削除中、既に登録がある、OS の lease が取れない時は単層と同じ値。
        /// </exception>
        internal static IDisposable Reserve(IReadOnlyList<ContentRevisionLayer> layers) => Reserve(layers, false);

        /// <param name="units">
        /// 単位の列の登録か（単位の列の登録の口だけが true を渡す）。<see cref="Extend"/> で層を足せるのは単位の列の登録だけで、
        /// base と上書きの登録は今のまま作った後に層を変えない。
        /// </param>
        internal static IDisposable Reserve(IReadOnlyList<ContentRevisionLayer> layers, bool units)
        {
            if (layers == null || layers.Count == 0) throw new ArgumentException("At least one layer is required.", nameof(layers));
            var normalized = NormalizeLayers(layers);
            lock (Sync)
            {
                RejectDeletions(normalized);
                if (_registration != null)
                {
                    var code = ContentDirectoryFailureCode.RevisionBusy;
                    foreach (var layer in normalized)
                        if (_registration.RejectionFor(layer.Identity, layer.Target, layer.Path) == ContentDirectoryFailureCode.PathInUse)
                            code = ContentDirectoryFailureCode.PathInUse;
                    throw new ContentDirectoryException(code, "A content directory is already registered in this process.", normalized[0].Identity, normalized[0].Target);
                }
                var registration = new Registration(normalized, units);
                var processes = AcquireProcessReads(normalized);
                _registration = registration;
                var leases = new LeaseSet(processes);
                return new ReservationLease(registration, leases);
            }
        }

        /// <summary>
        /// 現役の単位の列の登録に、足す単位の層を加える（登録は process に 1 件のまま）。層ごとに OS の read lease を取り、延長の handle を返す。
        /// handle は <see cref="ContentRegistrationExtension.Commit"/> で本体の lease の集合に併合されて終わりの返却で一緒に返るか、
        /// commit の前の <see cref="ContentRegistrationExtension.Dispose"/> で自分の層を登録から外して自分の lease を返す。
        /// </summary>
        /// <remarks>
        /// 登録の現役の確認と層の追加は lock の中で行い、登録の返却と排他する。返却の後に呼ぶと lease を取らずに拒む
        /// （返却と競って lease を漏らさない）。削除中の revision・path、既に在る層と path か revision が同じ層は、lease を取る前に拒む。
        /// </remarks>
        /// <exception cref="ContentDirectoryException">
        /// 予約が単位の列の登録でない・層が不正・既に在る層と重なる（<see cref="ContentDirectoryFailureCode.InvalidConfiguration"/>）、
        /// 登録が返却済み（<see cref="ContentDirectoryFailureCode.DirectoryNotRegistered"/>）、削除中・OS の lease が取れない時は <see cref="Reserve(IReadOnlyList{ContentRevisionLayer})"/> と同じ値。
        /// </exception>
        internal static ContentRegistrationExtension Extend(IDisposable reservation, IReadOnlyList<ContentRevisionLayer> layers)
        {
            if (layers == null || layers.Count == 0) throw new ArgumentException("At least one layer is required.", nameof(layers));
            if (!(reservation is ReservationLease lease) || !lease.Registration.IsUnits)
                throw new ContentDirectoryException(ContentDirectoryFailureCode.InvalidConfiguration,
                    "Only a registration of a revision divided into units can be extended.", layers[0].BuildIdentity, layers[0].Target);
            var normalized = NormalizeLayers(layers);
            lock (Sync)
            {
                var registration = lease.Registration;
                if (!ReferenceEquals(_registration, registration) || lease.IsReturned)
                    throw new ContentDirectoryException(ContentDirectoryFailureCode.DirectoryNotRegistered,
                        "The content directory registration has already been returned.", normalized[0].Identity, normalized[0].Target);
                RejectDeletions(normalized);
                foreach (var layer in normalized)
                    if (registration.Overlaps(layer.Identity, layer.Target, layer.Path))
                        throw new ContentDirectoryException(ContentDirectoryFailureCode.InvalidConfiguration,
                            "A layer added to a registration must not share a path or a revision with its layers.", layer.Identity, layer.Target);
                var processes = AcquireProcessReads(normalized);
                registration.Add(normalized);
                return new ContentRegistrationExtension(lease, normalized, processes);
            }
        }

        private static Registration.Layer[] NormalizeLayers(IReadOnlyList<ContentRevisionLayer> layers)
        {
            var normalized = new Registration.Layer[layers.Count];
            for (var i = 0; i < layers.Count; i++)
            {
                var layer = layers[i];
                if (!TryNormalize(layer.BuildIdentity, layer.Target, layer.AbsolutePath, out var path))
                    throw new ContentDirectoryException(ContentDirectoryFailureCode.InvalidConfiguration, "Content directory registration input is invalid.", layer.BuildIdentity, layer.Target);
                normalized[i] = new Registration.Layer(layer.BuildIdentity, layer.Target, path);
            }
            // 同じ path か同じ revision を 2 層に持つ登録は、層ごとの照合と解除の順の前提（層は別の directory）を崩す。
            for (var i = 0; i < normalized.Length; i++)
                for (var j = i + 1; j < normalized.Length; j++)
                    if (SameRevisionOrPath(normalized[i].Identity, normalized[i].Target, normalized[i].Path,
                            normalized[j].Identity, normalized[j].Target, normalized[j].Path))
                        throw new ContentDirectoryException(ContentDirectoryFailureCode.InvalidConfiguration,
                            "Layers of one content directory registration must not share a path or a revision.", normalized[j].Identity, normalized[j].Target);
            return normalized;
        }

        // lock の中で呼ぶ。
        private static void RejectDeletions(Registration.Layer[] layers)
        {
            foreach (var layer in layers)
                if (Deletions.Exists(value => SameRevisionOrPath(value.Identity, value.Target, value.Path,
                    layer.Identity, layer.Target, layer.Path)))
                    throw new ContentDirectoryException(ContentDirectoryFailureCode.DeletionInProgress,
                        "A content directory deletion is in progress.", layer.Identity, layer.Target);
        }

        // lock の中で呼ぶ。途中で取れなければ取れた分を返して投げる。
        private static List<IDisposable> AcquireProcessReads(Registration.Layer[] layers)
        {
            var processes = new List<IDisposable>(layers.Length);
            try
            {
                foreach (var layer in layers)
                    processes.Add(AcquireProcessRead(layer.Identity, layer.Target, layer.Path, "registration"));
            }
            catch
            {
                for (var i = processes.Count - 1; i >= 0; i--) processes[i].Dispose();
                throw;
            }
            return processes;
        }

        private static RevisionProcessLease AcquireProcessRead(string buildIdentity, string target,
            string path, string operation)
        {
            try
            {
                return RevisionProcessLease.AcquireRead(buildIdentity, target, path);
            }
            catch (IOException exception) when (RevisionProcessLease.IsSharingViolation(exception))
            {
                // process 内 ledger に見えない別 process の排他削除も busy として扱う。
                throw new ContentDirectoryException(ContentDirectoryFailureCode.DeletionInProgress,
                    $"A content deletion blocks the revision {operation} lock.", buildIdentity, target,
                    innerException: exception);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                throw new ContentDirectoryException(ContentDirectoryFailureCode.RevisionLockUnavailable,
                    $"Revision {operation} lock is unavailable.", buildIdentity, target,
                    innerException: exception);
            }
        }

        internal static bool TryNormalize(string identity, string target, string path, out string normalized)
        {
            normalized = string.Empty;
            return !string.IsNullOrWhiteSpace(identity) && !string.IsNullOrWhiteSpace(target) &&
                TryNormalizePath(path, out normalized);
        }

        internal static bool TryNormalizePath(string path, out string normalized)
        {
            normalized = string.Empty;
            if (string.IsNullOrWhiteSpace(path)) return false;
            try
            {
                if (!Path.IsPathRooted(path)) return false;
                var full = Path.GetFullPath(path);
                var root = Path.GetPathRoot(full)!;
                // 同じ物理 directory の末尾 separator・Windows 大小文字 alias を一つの
                // revision path に畳む。root 自体の separator は落とさない。
                full = full.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                if (full.Length < root.Length) full = root;
                normalized = Path.DirectorySeparatorChar == '\\' ? full.ToUpperInvariant() : full;
                return true;
            }
            catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
            { return false; }
        }

        private static void ReleaseDeletion(Deletion deletion)
        {
            lock (Sync)
            {
                Deletions.Remove(deletion);
            }
        }

        // 単一の active session 制約は、無関係な revision の物理削除まで止める理由にならない。
        // identity または実 path が同じ場合だけ利用と削除を排他し、別 identity で同じ path を削る抜け道も塞ぐ。
        private static bool SameRevisionOrPath(string identity, string target, string path,
            string otherIdentity, string otherTarget, string otherPath)
            => (identity == otherIdentity && target == otherTarget) || path == otherPath;

        // 1 件の登録。層（base と任意の上書き）の (identity, target, path) を全て持ち、利用・削除の調停はどれかの層に当たれば当たったとする。
        internal sealed class Registration
        {
            // 単位の列の登録だけが Extend で伸びる。読み書きは全て gate の lock の中。
            private readonly List<Layer> _layers;
            internal Registration(Layer[] layers, bool units) { _layers = new List<Layer>(layers); IsUnits = units; }

            internal bool IsUnits { get; }

            internal void Add(Layer[] layers) => _layers.AddRange(layers);

            internal void Remove(Layer[] layers)
            {
                foreach (var layer in layers) _layers.Remove(layer);
            }

            internal bool ContainsPath(string path) => _layers.Exists(x => x.Path == path);

            internal bool Overlaps(string identity, string target, string path)
            {
                foreach (var layer in _layers)
                    if (SameRevisionOrPath(layer.Identity, layer.Target, layer.Path, identity, target, path)) return true;
                return false;
            }

            // 拒否の値の優先: どれかの層と path が同じで revision が違えば PathInUse（別 revision で同じ path を削る抜け道）、それ以外は RevisionBusy。
            internal ContentDirectoryFailureCode RejectionFor(string identity, string target, string path)
            {
                foreach (var layer in _layers)
                    if (layer.Path == path && (layer.Identity != identity || layer.Target != target))
                        return ContentDirectoryFailureCode.PathInUse;
                return ContentDirectoryFailureCode.RevisionBusy;
            }

            internal sealed class Layer
            {
                internal Layer(string identity, string target, string path)
                { Identity = identity; Target = target; Path = path; }
                internal string Identity { get; }
                internal string Target { get; }
                internal string Path { get; }
            }
        }

        internal sealed class Deletion
        {
            internal Deletion(string identity, string target, string path)
            { Identity = identity; Target = target; Path = path; }
            internal string Identity { get; }
            internal string Target { get; }
            internal string Path { get; }
        }

        // 登録の予約。返却は gate の台帳から登録を外し（lock の中）、その後に層ごとの OS の lease を返す。
        // 延長の lease は commit で同じ集合に入り、ここで一緒に返る。
        internal sealed class ReservationLease : IDisposable
        {
            private readonly LeaseSet _leases;
            internal ReservationLease(Registration registration, LeaseSet leases) { Registration = registration; _leases = leases; }

            internal Registration Registration { get; }

            // gate の lock の中で読み書きする。
            internal bool IsReturned { get; private set; }

            internal void Merge(List<IDisposable> processes) => _leases.Add(processes);

            public void Dispose()
            {
                lock (Sync)
                {
                    if (!IsReturned && ReferenceEquals(_registration, Registration)) _registration = null;
                    IsReturned = true;
                }
                _leases.Dispose();
            }
        }

        // 層ごとの OS の lease を逆順に返す。1 つの Dispose の例外で残りを返し損ねない。返した後に足された lease はその場で返す。
        internal sealed class LeaseSet : IDisposable
        {
            private readonly object _sync = new();
            private List<IDisposable>? _leases;
            internal LeaseSet(List<IDisposable> leases) => _leases = leases;

            internal void Add(List<IDisposable> leases)
            {
                lock (_sync)
                {
                    if (_leases != null) { _leases.AddRange(leases); return; }
                }
                Release(leases);
            }

            public void Dispose()
            {
                List<IDisposable>? leases;
                lock (_sync) { leases = _leases; _leases = null; }
                if (leases != null) Release(leases);
            }

            internal static void Release(List<IDisposable> leases)
            {
                Exception? failure = null;
                for (var i = leases.Count - 1; i >= 0; i--)
                {
                    try { leases[i].Dispose(); }
                    catch (Exception ex) { failure ??= ex; }
                }
                if (failure != null) throw failure;
            }
        }

        /// <summary>
        /// <see cref="Extend"/> の延長の handle。commit の前の <see cref="Dispose"/> は自分の層を登録から外して自分の lease を返す。
        /// commit の後の <see cref="Dispose"/> は何もしない（lease は登録の返却で一緒に返る）。
        /// </summary>
        /// <remarks>
        /// 呼び手は、延長の全ての層の native の登録が無い（一度も登録していないか、解除に成功した）時だけ commit の前に Dispose する。
        /// 解除に失敗した層が残る時は commit する（native が生きたまま lease を返すと、削除の許可が通る）。
        /// </remarks>
        internal sealed class ContentRegistrationExtension : IDisposable
        {
            private readonly ReservationLease _reservation;
            private readonly Registration.Layer[] _layers;
            private List<IDisposable>? _processes;

            internal ContentRegistrationExtension(ReservationLease reservation, Registration.Layer[] layers, List<IDisposable> processes)
            {
                _reservation = reservation;
                _layers = layers;
                _processes = processes;
            }

            internal void Commit()
            {
                var processes = _processes;
                _processes = null;
                if (processes != null) _reservation.Merge(processes);
            }

            public void Dispose()
            {
                var processes = _processes;
                _processes = null;
                if (processes == null) return;
                lock (Sync) _reservation.Registration.Remove(_layers);
                LeaseSet.Release(processes);
            }
        }

        private sealed class CompositeLease : IDisposable
        {
            private IDisposable? _inner;
            private Action? _release;
            internal CompositeLease(IDisposable inner, Action release)
            { _inner = inner; _release = release; }
            public void Dispose()
            {
                var release = _release;
                _release = null;
                try { release?.Invoke(); }
                finally { _inner?.Dispose(); _inner = null; }
            }
        }
    }

    /// <summary>登録の予約の 1 層（base か上書き）の入力。</summary>
    internal readonly struct ContentRevisionLayer
    {
        internal ContentRevisionLayer(string buildIdentity, string target, string absolutePath)
        { BuildIdentity = buildIdentity; Target = target; AbsolutePath = absolutePath; }
        internal string BuildIdentity { get; }
        internal string Target { get; }
        internal string AbsolutePath { get; }
    }

    /// <summary>物理削除そのものは行わず、DIST が finally まで保持する process 内 delete lease。</summary>
    public sealed class ContentDeletionLease : IDisposable
    {
        private Action? _release;
        internal ContentDeletionLease(Action release) => _release = release;
        public void Dispose() { var release = _release; _release = null; release?.Invoke(); }
    }
}
