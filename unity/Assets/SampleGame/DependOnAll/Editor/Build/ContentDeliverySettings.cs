#nullable enable

using System;
using System.IO;
using System.Text.Json;
using UnityEngine;

namespace SampleGame.DependOnAll.Editor.Build
{
    internal static class ContentDeliverySettings
    {
        internal const string SettingsPath = "UserSettings/OSMContentDelivery.json";
        internal static long SaveVersion { get; private set; }

        internal static (string Root, long Budget, string? Json) ReadCacheSelection(string path)
        {
            string? json;
            try { json = File.ReadAllText(path); }
            catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException) { json = null; }
            var defaults = new ContentDeliveryWindow.Settings();
            if (json == null) return (defaults.cacheRoot, defaults.budget, null);
            using var fields = JsonDocument.Parse(json);
            if (fields.RootElement.ValueKind != JsonValueKind.Object) throw new InvalidDataException("Delivery settings must be a JSON object.");
            var root = fields.RootElement.TryGetProperty(nameof(defaults.cacheRoot), out var rootField) ? rootField.GetString() ?? "" : defaults.cacheRoot;
            var budget = fields.RootElement.TryGetProperty(nameof(defaults.budget), out var budgetField) ? budgetField.GetInt64() : defaults.budget;
            return (root, budget, json);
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
            var previous = Read(path, null);
            var directory = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
            File.WriteAllText(path, JsonUtility.ToJson(settings, true));
            SaveVersion++;
            // Only a change to the budget should write the cache budget shared by other checkouts.
            ContentRetentionHost.SaveBudget(ports, VerifyPlayLauncher.ResolveCacheRoot(settings.cacheRoot), previous.budget, settings.budget);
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
