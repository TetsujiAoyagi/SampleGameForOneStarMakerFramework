#nullable enable

using System;
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace OneStarMaker.Runtime.BuildContent.Distribution
{
    // 同じ path に公開し直された実体を、receipt の内容と独立して見分ける。
    internal sealed class ContentCacheEntryStamp : IDisposable
    {
        private const uint OpenExisting = 3;
        private const uint ShareReadWriteDelete = 7;
        private const uint BackupSemantics = 0x02000000;
        private const int FileIdInfo = 18;
        private readonly SafeFileHandle _handle;
        private readonly FileId _id;

        private ContentCacheEntryStamp(SafeFileHandle handle, FileId id) => (_handle, _id) = (handle, id);

        internal static ContentCacheEntryStamp? TryOpen(string path)
        {
            try
            {
                ContentDeliveryFiles.RejectReparseAncestors(Path.GetPathRoot(path)!, path);
                var attributes = File.GetAttributes(path);
                if ((attributes & FileAttributes.ReparsePoint) != 0) return null;
                // 他の取得が rename・物理回収できるように、削除単位そのものの属性だけ開く。子の handle は親の rename を妨げる。
                var flags = (attributes & FileAttributes.Directory) != 0 ? BackupSemantics : 0u;
                var handle = CreateFileW(path, 0, ShareReadWriteDelete, IntPtr.Zero, OpenExisting, flags, IntPtr.Zero);
                if (!handle.IsInvalid && GetFileInformationByHandleEx(handle, FileIdInfo, out var id, 24))
                    return new ContentCacheEntryStamp(handle, id);
                handle.Dispose();
                return null;
            }
            catch (Exception ex) when (ex is ContentDeliveryException or IOException or UnauthorizedAccessException)
            {
                return null;
            }
        }

        internal (ulong, ulong, ulong) Identity => (_id.Volume, _id.Low, _id.High);

        internal bool Matches(string path)
        {
            if (_handle.IsClosed) return false;
            using var current = TryOpen(path);
            return current != null && current._id.Volume == _id.Volume && current._id.Low == _id.Low && current._id.High == _id.High;
        }

        public void Dispose() => _handle.Dispose();

        [StructLayout(LayoutKind.Sequential)]
        private struct FileId
        {
            internal ulong Volume;
            internal ulong Low;
            internal ulong High;
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern SafeFileHandle CreateFileW(string path, uint access, uint share, IntPtr security,
            uint creation, uint flags, IntPtr template);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool GetFileInformationByHandleEx(SafeFileHandle file, int informationClass, out FileId fileId, uint size);
    }
}
