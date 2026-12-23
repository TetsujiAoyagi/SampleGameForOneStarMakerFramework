#nullable enable

namespace OneStarMaker.Foundation.Telemetry
{
    /// <summary>Optional fields for a retention summary or a Scene/Bind owner sample.</summary>
    public readonly struct AssetRetentionFields
    {
        public long? SnapshotSequence { get; }
        public bool? ObservationRestarted { get; }
        public int? RegistryEntries { get; }
        public int? RefCountMismatches { get; }
        public int? AppOwnerRefs { get; }
        public int? ManualOwnerRefs { get; }
        public int? SceneOwnerRefs { get; }
        public int? BindOwnerRefs { get; }
        public int? SceneOwnerRows { get; }
        public int? BindOwnerRows { get; }
        public string? SceneOwnerOmissionReason { get; }
        public string? BindOwnerOmissionReason { get; }
        public int? OwnerRefs { get; }
        public string? CacheState { get; }
        public int? CacheEntries { get; }
        public string? DirectoryState { get; }
        public string? DirectorySessionState { get; }
        public int? AttachedSessions { get; }
        public int? RegisteredSessions { get; }
        public int? LiveTokens { get; }
        public int? UnreleasedLayers { get; }
        public int? PendingOperations { get; }
        public int? FailedCleanups { get; }
        public bool? ReservationReturnConfirmed { get; }

        public AssetRetentionFields(long? snapshotSequence = null,
            bool? observationRestarted = null,
            int? registryEntries = null,
            int? refCountMismatches = null,
            int? appOwnerRefs = null,
            int? manualOwnerRefs = null,
            int? sceneOwnerRefs = null,
            int? bindOwnerRefs = null,
            int? sceneOwnerRows = null,
            int? bindOwnerRows = null,
            string? sceneOwnerOmissionReason = null,
            string? bindOwnerOmissionReason = null,
            int? ownerRefs = null,
            string? cacheState = null,
            int? cacheEntries = null,
            string? directoryState = null,
            string? directorySessionState = null,
            int? attachedSessions = null,
            int? registeredSessions = null,
            int? liveTokens = null,
            int? unreleasedLayers = null,
            int? pendingOperations = null,
            int? failedCleanups = null,
            bool? reservationReturnConfirmed = null)
        {
            SnapshotSequence = snapshotSequence;
            ObservationRestarted = observationRestarted;
            RegistryEntries = registryEntries;
            RefCountMismatches = refCountMismatches;
            AppOwnerRefs = appOwnerRefs;
            ManualOwnerRefs = manualOwnerRefs;
            SceneOwnerRefs = sceneOwnerRefs;
            BindOwnerRefs = bindOwnerRefs;
            SceneOwnerRows = sceneOwnerRows;
            BindOwnerRows = bindOwnerRows;
            SceneOwnerOmissionReason = sceneOwnerOmissionReason;
            BindOwnerOmissionReason = bindOwnerOmissionReason;
            OwnerRefs = ownerRefs;
            CacheState = cacheState;
            CacheEntries = cacheEntries;
            DirectoryState = directoryState;
            DirectorySessionState = directorySessionState;
            AttachedSessions = attachedSessions;
            RegisteredSessions = registeredSessions;
            LiveTokens = liveTokens;
            UnreleasedLayers = unreleasedLayers;
            PendingOperations = pendingOperations;
            FailedCleanups = failedCleanups;
            ReservationReturnConfirmed = reservationReturnConfirmed;
        }
    }
}
