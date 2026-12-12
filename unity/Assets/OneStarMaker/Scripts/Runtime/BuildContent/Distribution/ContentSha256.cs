#nullable enable

using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Threading;

namespace OneStarMaker.Runtime.BuildContent.Distribution
{
    /// <summary>
    /// SHA-256 を計算できなかった（native の呼び出しが失敗の状態を返した、呼び出しが投げた）。<see cref="IOException"/> の派生なので、
    /// cache の判定（<see cref="ContentCacheDamage.ClassifyFailure"/>）は「判定できない」に分類する。hash の失敗を content の破損と読まない
    /// （有効な entry を隔離しない）ための型で、<see cref="ContentDeliveryException"/> の <c>IntegrityMismatch</c> に包んではいけない。
    /// </summary>
    internal sealed class ContentHashUnavailableException : IOException
    {
        internal ContentHashUnavailableException(string message, Exception? inner = null) : base(message, inner) { }
    }

    internal enum ContentSha256Implementation { Unselected, Native, Managed }

    /// <summary>hash の口のどれから native の hash を作ったか（test の差し替えが、失敗させる口を選ぶため）。</summary>
    internal enum ContentSha256Entry { Bytes, File, Incremental }

    /// <summary>
    /// native の hash の呼び出し（Windows の CNG）を表す delegate の組。製品は <see cref="ContentSha256.DefaultNativeCalls"/> を使い、
    /// test は状態の値を返す偽物や数える包みに替える（失敗の注入を、managed で計算した後でなく native の呼び出しの層で行うため）。
    /// 戻り値は NTSTATUS（負が失敗）。
    /// </summary>
    internal sealed class ContentSha256NativeCalls
    {
        internal delegate int CreateHashCall(ContentSha256Entry entry, out IntPtr hash);
        internal delegate int HashDataCall(IntPtr hash, byte[] input, int offset, int count);
        internal delegate int FinishHashCall(IntPtr hash, byte[] output);
        internal delegate int DestroyHashCall(IntPtr hash);

        internal ContentSha256NativeCalls(CreateHashCall createHash, HashDataCall hashData, FinishHashCall finishHash, DestroyHashCall destroyHash)
        {
            CreateHash = createHash;
            HashData = hashData;
            FinishHash = finishHash;
            DestroyHash = destroyHash;
        }

        internal CreateHashCall CreateHash { get; }
        internal HashDataCall HashData { get; }
        internal FinishHashCall FinishHash { get; }
        internal DestroyHashCall DestroyHash { get; }
    }

    /// <summary>
    /// content の検証が使う SHA-256 の唯一の口（bytes・file・受信の途中の増分）。
    /// <para>
    /// Windows の Editor では CNG（<c>bcrypt.dll</c>）を SHA-256 の pseudo handle で呼ぶ。Mono の <see cref="SHA256"/> は全て managed の実装で、
    /// 同じ algorithm・同じ digest のまま数倍遅いため（HANDOFF S4-3c-4 §1 の実測 2）。Player と他の platform は managed のままにする
    /// （Player（IL2CPP）から <c>bcrypt.dll</c> を呼ぶ経路は確かめていない）。
    /// </para>
    /// <para>
    /// 選択と失敗の規則: native か managed かは process の中で最初の hash の時に 1 回だけ決める。<c>bcrypt.dll</c> が読めない
    /// （<see cref="DllNotFoundException"/>・<see cref="EntryPointNotFoundException"/>）時だけ managed を選ぶ。native を選んだ後の呼び出しの失敗は
    /// managed で計算し直さず <see cref="ContentHashUnavailableException"/> で投げる（失敗の原因を別の実装で黙って埋めない）。
    /// </para>
    /// <para>
    /// 寿命: algorithm の handle は開かない（pseudo handle なので domain reload で漏れない）。hash の handle は呼び出しごと（bytes・file）か
    /// 増分の口ごとに作り、static に共有しない（並行の hash が互いの状態を壊さない）。hash の object の memory は CNG に任せる
    /// （managed の配列を渡すと、呼び出しの後に GC が動かして CNG の使う memory を壊す）。
    /// </para>
    /// </summary>
    internal static class ContentSha256
    {
        /// <summary>file を読む 1 回の大きさで、1 回の native の呼び出しに渡す長さの上限（ULONG の桁あふれを作らない）。</summary>
        internal const int ChunkBytes = 1 << 20;

        private const int Unselected = 0, Native = 1, Managed = 2;
        private static int _selected;
        private static ContentSha256NativeCalls? _calls = DefaultNativeCalls;

        [ThreadStatic] private static byte[]? _fileBuffer;

        /// <summary>製品の native の呼び出し。native を使わない platform では null（常に managed）。</summary>
        internal static ContentSha256NativeCalls? DefaultNativeCalls
        {
            get
            {
#if UNITY_EDITOR_WIN
                return Cng.Calls;
#else
                return null;
#endif
            }
        }

        /// <summary>選んだ実装（まだ hash していなければ <see cref="ContentSha256Implementation.Unselected"/>）。</summary>
        internal static ContentSha256Implementation Selected => Volatile.Read(ref _selected) switch
        {
            Native => ContentSha256Implementation.Native,
            Managed => ContentSha256Implementation.Managed,
            _ => ContentSha256Implementation.Unselected,
        };

        /// <summary>
        /// test だけが使う: native の呼び出しを替え、実装の選択を未選択に戻す。破棄で前の呼び出しと選択の状態へ戻す
        /// （他の test に差し替えと選択を残さない）。
        /// </summary>
        internal static IDisposable OverrideNativeForTests(ContentSha256NativeCalls? calls)
        {
            var previousCalls = Volatile.Read(ref _calls);
            var previousSelected = Volatile.Read(ref _selected);
            Volatile.Write(ref _calls, calls);
            Volatile.Write(ref _selected, Unselected);
            return new Restore(() =>
            {
                Volatile.Write(ref _calls, previousCalls);
                Volatile.Write(ref _selected, previousSelected);
            });
        }

        internal static string Bytes(byte[] bytes)
        {
            if (bytes == null) throw new ArgumentNullException(nameof(bytes));
            using var state = Create(ContentSha256Entry.Bytes);
            state.Append(bytes, 0, bytes.Length);
            return Hex(state.Finish());
        }

        /// <summary>
        /// file を EOF まで読んで hash し、digest と実際に読んだ bytes の数を返す（size の照合を digest と同じ読みの bytes で行うため）。
        /// file を開けない時は今の <see cref="File.OpenRead"/> と同じ例外を投げる。
        /// </summary>
        internal static (string Digest, long Length) File(string path)
        {
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 4096, FileOptions.SequentialScan);
            using var state = Create(ContentSha256Entry.File);
            var buffer = _fileBuffer ??= new byte[ChunkBytes];
            long length = 0;
            while (true)
            {
                var read = stream.Read(buffer, 0, buffer.Length);
                if (read <= 0) break;
                state.Append(buffer, 0, read);
                length += read;
            }
            return (Hex(state.Finish()), length);
        }

        /// <summary>受信の途中の hash（native の hash の handle を今作る。作れなければここで投げる）。</summary>
        internal static Incremental CreateIncremental() => new(Create(ContentSha256Entry.Incremental));

        /// <summary>
        /// 分けて渡した bytes の hash。<see cref="Finish"/> は値を返して状態を空に戻す（<see cref="IncrementalHash.GetHashAndReset"/> の意味）。
        /// native では終えた handle を閉じ、次に使う時に新しい handle を作る（CNG の終えた hash は再利用できない）。
        /// </summary>
        internal sealed class Incremental : IDisposable
        {
            private State? _state;
            private bool _disposed;

            internal Incremental(State state) => _state = state;

            internal void Append(byte[] data, int offset, int count)
            {
                if (_disposed) throw new ObjectDisposedException(nameof(Incremental));
                if (count == 0) return;
                (_state ??= Create(ContentSha256Entry.Incremental)).Append(data, offset, count);
            }

            internal string Finish()
            {
                if (_disposed) throw new ObjectDisposedException(nameof(Incremental));
                var state = _state ?? Create(ContentSha256Entry.Incremental);
                _state = null;
                try { return Hex(state.Finish()); }
                finally { state.Dispose(); }
            }

            public void Dispose()
            {
                if (_disposed) return;
                _disposed = true;
                _state?.Dispose();
                _state = null;
            }
        }

        // ─── 実装 ───

        internal abstract class State : IDisposable
        {
            internal abstract void Append(byte[] data, int offset, int count);
            internal abstract byte[] Finish();
            public abstract void Dispose();
        }

        private static State Create(ContentSha256Entry entry)
        {
            var calls = Volatile.Read(ref _calls);
            if (calls == null || Volatile.Read(ref _selected) == Managed)
            {
                if (calls == null) Interlocked.CompareExchange(ref _selected, Managed, Unselected);
                return new ManagedState();
            }
            IntPtr value;
            int status;
            try { status = calls.CreateHash(entry, out value); }
            catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException)
            {
                // 読めない環境だけ managed を選ぶ。native を選んだ後に同じ例外が出たら、落とさずに投げる。
                if (Interlocked.CompareExchange(ref _selected, Managed, Unselected) == Unselected
                    || Volatile.Read(ref _selected) == Managed) return new ManagedState();
                throw new ContentHashUnavailableException("The native SHA-256 could not be loaded after it was selected.", ex);
            }
            catch (Exception ex) when (ex is not ContentHashUnavailableException and not OutOfMemoryException)
            {
                throw new ContentHashUnavailableException("The native SHA-256 could not be created: " + ex.Message, ex);
            }
            // 呼び出しが返った（dll は読めた）時点で native を選ぶ。失敗の状態でも managed へ落とさない。
            Interlocked.CompareExchange(ref _selected, Native, Unselected);
            if (status < 0)
            {
                if (value != IntPtr.Zero) TryDestroy(calls, value);
                throw Failed("BCryptCreateHash", status);
            }
            if (value == IntPtr.Zero) throw new ContentHashUnavailableException("BCryptCreateHash returned no handle.");
            return new NativeState(calls, new NativeHash(calls, value));
        }

        private static ContentHashUnavailableException Failed(string call, int status)
            => new(call + " failed with NTSTATUS 0x" + status.ToString("X8") + ".");

        private static void TryDestroy(ContentSha256NativeCalls calls, IntPtr value)
        {
            try { calls.DestroyHash(value); }
            catch (Exception ex) when (ex is not OutOfMemoryException) { /* 作りかけの handle の破棄の失敗で元の失敗を上書きしない */ }
        }

        private sealed class NativeHash : SafeHandle
        {
            private readonly ContentSha256NativeCalls _calls;

            internal NativeHash(ContentSha256NativeCalls calls, IntPtr value) : base(IntPtr.Zero, true)
            {
                _calls = calls;
                SetHandle(value);
            }

            public override bool IsInvalid => handle == IntPtr.Zero;

            protected override bool ReleaseHandle()
            {
                try { return _calls.DestroyHash(handle) >= 0; }
                catch (Exception) { return false; }
            }
        }

        private sealed class NativeState : State
        {
            private readonly ContentSha256NativeCalls _calls;
            private readonly NativeHash _hash;

            internal NativeState(ContentSha256NativeCalls calls, NativeHash hash)
            {
                _calls = calls;
                _hash = hash;
            }

            internal override void Append(byte[] data, int offset, int count)
            {
                if (data == null) throw new ArgumentNullException(nameof(data));
                if (offset < 0 || count < 0 || offset > data.Length - count) throw new ArgumentOutOfRangeException(nameof(count));
                while (count > 0)
                {
                    var part = Math.Min(count, ChunkBytes);
                    int status;
                    try { status = _calls.HashData(_hash.DangerousGetHandle(), data, offset, part); }
                    catch (Exception ex) when (ex is not OutOfMemoryException)
                    {
                        throw new ContentHashUnavailableException("BCryptHashData threw: " + ex.Message, ex);
                    }
                    if (status < 0) throw Failed("BCryptHashData", status);
                    offset += part;
                    count -= part;
                }
            }

            internal override byte[] Finish()
            {
                var output = new byte[32];
                int status;
                try { status = _calls.FinishHash(_hash.DangerousGetHandle(), output); }
                catch (Exception ex) when (ex is not OutOfMemoryException)
                {
                    throw new ContentHashUnavailableException("BCryptFinishHash threw: " + ex.Message, ex);
                }
                // 失敗の時の出力（0 埋め）を digest として返さない。
                if (status < 0) throw Failed("BCryptFinishHash", status);
                return output;
            }

            public override void Dispose() => _hash.Dispose();
        }

        private sealed class ManagedState : State
        {
            private readonly IncrementalHash _hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            internal override void Append(byte[] data, int offset, int count) => _hash.AppendData(data, offset, count);
            internal override byte[] Finish() => _hash.GetHashAndReset();
            public override void Dispose() => _hash.Dispose();
        }

        internal static string Hex(byte[] bytes)
        {
            const string digits = "0123456789abcdef";
            var chars = new char[bytes.Length * 2];
            for (var i = 0; i < bytes.Length; i++)
            {
                chars[i * 2] = digits[bytes[i] >> 4];
                chars[i * 2 + 1] = digits[bytes[i] & 15];
            }
            return new string(chars);
        }

        private sealed class Restore : IDisposable
        {
            private Action? _action;
            internal Restore(Action action) => _action = action;
            public void Dispose() => Interlocked.Exchange(ref _action, null)?.Invoke();
        }

#if UNITY_EDITOR_WIN
        // CNG の P/Invoke。入力は呼び出しの間だけ固定する byte[]、出力は呼び出しの間だけ書かれる byte[] で、呼び出しの後も CNG が使う
        // memory（hash の object）には managed の配列を渡さない（pbHashObject = NULL で CNG に確保させる）。
        private static class Cng
        {
            // BCRYPT_SHA256_ALG_HANDLE（Windows 10 以降の pseudo handle）。
            private static readonly IntPtr Sha256Algorithm = new(0x41);

            internal static readonly ContentSha256NativeCalls Calls = new(CreateHash, HashData, FinishHash, DestroyHash);

            private static int CreateHash(ContentSha256Entry entry, out IntPtr hash)
                => BCryptCreateHash(Sha256Algorithm, out hash, IntPtr.Zero, 0, IntPtr.Zero, 0, 0);

            private static int HashData(IntPtr hash, byte[] input, int offset, int count)
            {
                var pin = GCHandle.Alloc(input, GCHandleType.Pinned);
                try { return BCryptHashData(hash, IntPtr.Add(pin.AddrOfPinnedObject(), offset), (uint)count, 0); }
                finally { pin.Free(); }
            }

            private static int FinishHash(IntPtr hash, byte[] output) => BCryptFinishHash(hash, output, (uint)output.Length, 0);

            private static int DestroyHash(IntPtr hash) => BCryptDestroyHash(hash);

            [DllImport("bcrypt.dll")]
            private static extern int BCryptCreateHash(IntPtr hAlgorithm, out IntPtr phHash, IntPtr pbHashObject, uint cbHashObject,
                IntPtr pbSecret, uint cbSecret, uint dwFlags);

            [DllImport("bcrypt.dll")]
            private static extern int BCryptHashData(IntPtr hHash, IntPtr pbInput, uint cbInput, uint dwFlags);

            [DllImport("bcrypt.dll")]
            private static extern int BCryptFinishHash(IntPtr hHash, byte[] pbOutput, uint cbOutput, uint dwFlags);

            [DllImport("bcrypt.dll")]
            private static extern int BCryptDestroyHash(IntPtr hHash);
        }
#endif
    }
}
