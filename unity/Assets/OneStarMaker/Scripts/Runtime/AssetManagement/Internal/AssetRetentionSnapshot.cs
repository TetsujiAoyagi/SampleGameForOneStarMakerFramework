#nullable enable

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace OneStarMaker.Runtime.AssetManagement.Internal
{
    internal sealed class RetainedOwnerGroup
    {
        private const int MaxOwners = 64;
        internal int Total { get; }
        internal IReadOnlyDictionary<string, int>? Owners { get; }

        private RetainedOwnerGroup(int total, Dictionary<string, int>? owners)
        {
            Total = total;
            Owners = owners == null ? null : new ReadOnlyDictionary<string, int>(owners);
        }

        internal bool Matches(RetainedOwnerGroup other)
        {
            if (Total != other.Total || Owners?.Count != other.Owners?.Count)
                return false;
            if (Owners == null || other.Owners == null)
                return true;
            foreach (var pair in Owners)
            {
                if (!other.Owners.TryGetValue(pair.Key, out int count) || count != pair.Value)
                    return false;
            }
            return true;
        }

        internal sealed class Builder
        {
            private int _total;
            private Dictionary<string, int>? _owners = new(StringComparer.Ordinal);

            internal void Add(string id)
            {
                _total++;
                if (_owners == null)
                    return;
                if (_owners.TryGetValue(id, out int previous))
                    _owners[id] = previous + 1;
                else if (_owners.Count < MaxOwners)
                    _owners.Add(id, 1);
                else
                    _owners = null;
            }

            internal RetainedOwnerGroup Snapshot()
            {
                var snapshot = new RetainedOwnerGroup(_total, _owners);
                _owners = null;
                return snapshot;
            }
        }
    }

    internal readonly struct RegistryRetention
    {
        internal readonly int Entries;
        internal readonly int RefCountMismatches;
        internal readonly int App;
        internal readonly int Manual;
        internal readonly RetainedOwnerGroup Scene;
        internal readonly RetainedOwnerGroup Bind;

        internal RegistryRetention(int entries, int mismatches, int app, int manual,
            RetainedOwnerGroup scene, RetainedOwnerGroup bind)
        {
            Entries = entries;
            RefCountMismatches = mismatches;
            App = app;
            Manual = manual;
            Scene = scene;
            Bind = bind;
        }

        internal bool Matches(in RegistryRetention other) =>
            Entries == other.Entries && RefCountMismatches == other.RefCountMismatches &&
            App == other.App && Manual == other.Manual && Scene.Matches(other.Scene) && Bind.Matches(other.Bind);
    }

    internal sealed class AssetRetentionSnapshot
    {
        internal readonly RegistryRetention Registry;
        internal readonly bool CacheConfigured;
        internal readonly int? CacheEntries;
        internal readonly bool DirectoryAttached;
        internal readonly DirectoryRetention? Directory;

        internal AssetRetentionSnapshot(in RegistryRetention registry, bool cacheConfigured, int? cacheEntries,
            bool directoryAttached, DirectoryRetention? directory)
        {
            Registry = registry;
            CacheConfigured = cacheConfigured;
            CacheEntries = cacheEntries;
            DirectoryAttached = directoryAttached;
            Directory = directory;
        }

        internal bool Matches(AssetRetentionSnapshot other) =>
            Registry.Matches(other.Registry) && CacheConfigured == other.CacheConfigured &&
            CacheEntries == other.CacheEntries && DirectoryAttached == other.DirectoryAttached &&
            Directory.HasValue == other.Directory.HasValue &&
            (!Directory.HasValue || Directory.Value.Matches(other.Directory.GetValueOrDefault()));
    }
}
