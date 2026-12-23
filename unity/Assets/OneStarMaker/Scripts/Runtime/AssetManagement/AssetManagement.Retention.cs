#nullable enable

using OneStarMaker.Runtime.AssetManagement.Internal;

namespace OneStarMaker.Runtime.AssetManagement
{
    public sealed partial class AssetManagement
    {
        // Called on the Unity main thread without awaiting or contacting a native backend.
        internal AssetRetentionSnapshot CaptureRetention()
        {
            var registry = _registry.CaptureRetention();
            var directory = _contentDirectory;
            return new AssetRetentionSnapshot(registry, _cache != null, _cache?.RetentionEntryCount,
                directory != null, directory?.CaptureRetention());
        }
    }
}
