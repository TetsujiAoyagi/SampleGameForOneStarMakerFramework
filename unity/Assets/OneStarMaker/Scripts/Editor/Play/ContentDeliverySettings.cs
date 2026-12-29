#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using UnityEngine;

namespace OneStarMaker.Editor.Play
{
    internal static class ContentDeliverySettings
    {
        internal const string SettingsPath = "UserSettings/OSMContentDelivery.json";
        private static readonly object CacheSelectionSync = new();
        private static readonly Dictionary<string, long> CacheVersions = new(StringComparer.OrdinalIgnoreCase);

        // Admission is ordered with Save. The store is opened after releasing this lock.
        internal static bool AdmitCacheOperation(Func<bool> isCurrent)
        {
            lock (CacheSelectionSync) return isCurrent();
        }

        internal static long CacheVersion(string path)
        {
            lock (CacheSelectionSync)
                return CacheVersions.TryGetValue(Path.GetFullPath(path), out var version) ? version : 0;
        }

        internal static (string Root, long Budget, long Version) ReadCacheSelection(string path)
        {
            string? json;
            long version;
            var fullPath = Path.GetFullPath(path);
            // Associate the saved bytes with the same generation used by Save.
            lock (CacheSelectionSync)
            {
                try { json = File.ReadAllText(fullPath); }
                catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException) { json = null; }
                CacheVersions.TryGetValue(fullPath, out version);
            }
            var defaults = new ContentDeliveryWindow.Settings();
            if (json == null) return (defaults.cacheRoot, defaults.budget, version);
            using var fields = JsonDocument.Parse(json);
            if (fields.RootElement.ValueKind != JsonValueKind.Object) throw new InvalidDataException("Delivery settings must be a JSON object.");
            var root = fields.RootElement.TryGetProperty(nameof(defaults.cacheRoot), out var rootField) ? rootField.GetString() ?? "" : defaults.cacheRoot;
            var budget = fields.RootElement.TryGetProperty(nameof(defaults.budget), out var budgetField) ? budgetField.GetInt64() : defaults.budget;
            return (root, budget, version);
        }

        internal static ContentDeliveryWindow.Settings Read(string path, PlayEntryHost? host)
        {
            var settings = new ContentDeliveryWindow.Settings();
            if (File.Exists(path))
            {
                var json = File.ReadAllText(path);
                using var fields = JsonDocument.Parse(json);
                if (fields.RootElement.ValueKind != JsonValueKind.Object) throw new InvalidDataException("Delivery settings must be a JSON object.");
                JsonUtility.FromJsonOverwrite(json, settings);
                if (!fields.RootElement.TryGetProperty(nameof(settings.contentSetExplicit), out _))
                    settings.contentSetExplicit = !string.IsNullOrEmpty(settings.contentSet);
                if (!fields.RootElement.TryGetProperty(nameof(settings.representationExplicit), out _))
                    settings.representationExplicit = !string.IsNullOrEmpty(settings.representation);
            }
            ApplyDefaults(settings, host);
            return settings;
        }

        internal static void ApplyDefaults(ContentDeliveryWindow.Settings settings, PlayEntryHost? host)
        {
            if (!settings.contentSetExplicit) settings.contentSet = host?.DeliveryContentSet ?? "";
            if (!settings.representationExplicit) settings.representation = host?.DeliveryRepresentation ?? "";
        }

        internal static void Save(string path, ContentDeliveryWindow.Settings settings, ContentRetentionPorts ports)
        {
            ContentDeliveryWindow.Settings previous;
            lock (CacheSelectionSync)
            {
                previous = Read(path, null);
                var fullPath = Path.GetFullPath(path);
                Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
                File.WriteAllText(fullPath, JsonUtility.ToJson(settings, true));
                if (previous.budget != settings.budget || !SameCacheRoot(previous.cacheRoot, settings.cacheRoot))
                    CacheVersions[fullPath] = CacheVersions.TryGetValue(fullPath, out var version) ? version + 1 : 1;
            }
            // Only a change to the budget should write the cache budget shared by other checkouts.
            ContentRetentionHost.SaveBudget(ports, VerifyPlayLauncher.ResolveCacheRoot(settings.cacheRoot), previous.budget, settings.budget);
        }

        private static bool SameCacheRoot(string before, string after)
        {
            var previous = VerifyPlayLauncher.ResolveCacheRoot(before);
            var next = VerifyPlayLauncher.ResolveCacheRoot(after);
            if (string.Equals(previous, next, StringComparison.OrdinalIgnoreCase)) return true;
            try
            {
                return string.Equals(Path.GetFullPath(previous).TrimEnd(Path.DirectorySeparatorChar),
                    Path.GetFullPath(next).TrimEnd(Path.DirectorySeparatorChar), StringComparison.OrdinalIgnoreCase);
            }
            catch (Exception ex) when (ex is ArgumentException or IOException or NotSupportedException)
            {
                return false;
            }
        }

        internal static PlayRefusal? RefusalFor(PlayHostRead read, ContentDeliveryWindow.Settings settings)
        {
            if (!read.IsReady) return read.Refusal;
            if (settings.contentSetExplicit && string.IsNullOrWhiteSpace(settings.contentSet))
                return PlayRefusal.ExplicitEmptyContentSet();
            if (settings.representationExplicit && string.IsNullOrWhiteSpace(settings.representation))
                return PlayRefusal.ExplicitEmptyRepresentation();
            return null;
        }
    }
}
