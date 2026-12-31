#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using OneStarMaker.Build.Selection;
using OneStarMaker.Editor.Build.Content;
using OneStarMaker.Editor.Build.Materialization;
using OneStarMaker.Runtime.BuildContent.Distribution;

namespace OneStarMaker.Editor.Play
{
    /// <summary>
    /// 検証済みで変えない Play 入口の登録（domain ごとに 1 つ）。宣言の検索は名前の ordinal で、一覧は名前の ordinal 順。
    /// 構築は値の検査だけで、登録の関数を呼ばない（呼び戻すと登録の途中の読取が再入になる）。
    /// </summary>
    internal sealed class PlayEntryHost
    {
        internal PlayEntryHost(PlayEntryHostDefinition definition)
        {
            if (definition == null) throw new ArgumentNullException(nameof(definition));
            var declarations = definition.Declarations ?? throw new ArgumentException("The host registers no declarations.");
            if (declarations.Count == 0 || declarations.Any(x => x == null)) throw new ArgumentException("The host registers no or null declarations.");
            var duplicate = declarations.GroupBy(x => x.Name, StringComparer.Ordinal).FirstOrDefault(x => x.Count() > 1);
            if (duplicate != null) throw new ArgumentException("The host registers the declaration '" + duplicate.Key + "' twice.");
            Declarations = Array.AsReadOnly(declarations.OrderBy(x => x.Name, StringComparer.Ordinal).ToArray());
            if (!TryFind(definition.DefaultDeclaration, out var fallback))
                throw new ArgumentException("The default declaration '" + definition.DefaultDeclaration + "' is not registered.");
            Default = fallback!;
            SharedBuilds = Array.AsReadOnly((definition.SharedBuilds ?? Array.Empty<string>()).ToArray());
            foreach (var name in SharedBuilds)
                if (!TryFind(name, out _)) throw new ArgumentException("The shared build '" + name + "' is not a registered declaration.");
            var repeated = SharedBuilds.GroupBy(x => x, StringComparer.Ordinal).FirstOrDefault(x => x.Count() > 1);
            if (repeated != null) throw new ArgumentException("The host lists the shared build '" + repeated.Key + "' twice.");
            EnvironmentPrefix = Required(definition.EnvironmentPrefix, "environment prefix");
            AppConfigPath = Required(definition.AppConfigPath, "app-config path");
            SceneResourceMapPath = Required(definition.SceneResourceMapPath, "SceneResourceMap path");
            UiCommonPath = Required(definition.UiCommonPath, "UICommon scene path");
            ContentArtifactsRoot = definition.ContentArtifactsRoot ?? "";
            LocalPublishOriginId = definition.LocalPublishOriginId ?? "";
            LanOriginId = definition.LanOriginId ?? "";
            DefaultOriginRoot = definition.DefaultOriginRoot ?? "";
            DeliveryContentSet = definition.DeliveryContentSet ?? "";
            DeliveryRepresentation = definition.DeliveryRepresentation ?? "";
            FirstSceneOf = definition.FirstSceneOf ?? throw Missing("first scene function");
            SceneVariantOf = definition.SceneVariantOf ?? throw Missing("scene variant function");
            BuildForVerify = definition.BuildForVerify;
            Bootstrap = definition.Bootstrap;
            NodeTags = definition.NodeTags;
            if ((Bootstrap == null) != (NodeTags == null))
                throw new ArgumentException("Built preparation requires both bootstrap assets and a tag policy.");
            if (Bootstrap != null && (ContentArtifactsRoot.Length == 0 ||
                Bootstrap.SceneResourceMapPath != SceneResourceMapPath || Bootstrap.UiScenePath != UiCommonPath))
                throw new ArgumentException("Built preparation requires an output root and the same bootstrap assets as Play.");
            OverlayContentSetOf = definition.OverlayContentSetOf ?? (purpose => purpose.Name + "-local-edits");
            PlayerOverlayContentSetOf = definition.PlayerOverlayContentSetOf ?? (purpose => purpose.Name + "-player-local-edits");
            OverlayPorts = definition.OverlayPorts ?? ((purpose, install, supplied, set, now) =>
                PlayOverlayPreparation.Create(this, purpose, install, supplied, set, now, ContentOverlayPlanner.Plan));
            UnitOverlayPorts = definition.UnitOverlayPorts ?? ((purpose, units, supplied, set, now) =>
                PlayOverlayPreparation.Create(this, purpose, units, supplied, set, now, ContentOverlayPlanner.Plan));
            Player = definition.Player == null ? null : new PlayEntryPlayerSettings(definition.Player, this);
        }

        internal IReadOnlyList<BuildPurposeDeclaration> Declarations { get; }
        internal BuildPurposeDeclaration Default { get; }
        /// <summary>発行している共有ビルドの宣言の名前（登録の並びのまま。どれも登録済みで重複しない）。</summary>
        internal IReadOnlyList<string> SharedBuilds { get; }
        internal IReadOnlyList<string> Names => Declarations.Select(x => x.Name).ToArray();
        internal Func<string, string> FirstSceneOf { get; }
        internal Func<string, string> SceneVariantOf { get; }
        internal string EnvironmentPrefix { get; }
        internal string AppConfigPath { get; }
        internal string SceneResourceMapPath { get; }
        internal string UiCommonPath { get; }
        internal string ContentArtifactsRoot { get; }
        internal Func<BuildPurposeDeclaration, BuildContentResult>? BuildForVerify { get; }
        internal BootstrapAssets? Bootstrap { get; }
        internal IBuildNodeTagProvider? NodeTags { get; }
        internal Func<BuildPurposeDeclaration, string> OverlayContentSetOf { get; }
        internal Func<BuildPurposeDeclaration, string> PlayerOverlayContentSetOf { get; }
        internal Func<BuildPurposeDeclaration, ContentInstallResult, IReadOnlyList<string>, string, Func<double>, PlayEntryOverlayPorts> OverlayPorts { get; }
        internal Func<BuildPurposeDeclaration, ContentUnitOverlayBase, IReadOnlyList<string>, string, Func<double>, PlayEntryOverlayPorts> UnitOverlayPorts { get; }
        internal string LocalPublishOriginId { get; }
        internal string LanOriginId { get; }
        internal string DefaultOriginRoot { get; }
        internal string DeliveryContentSet { get; }
        internal string DeliveryRepresentation { get; }
        internal PlayEntryPlayerSettings? Player { get; }

        internal bool TryFind(string? name, out BuildPurposeDeclaration? declaration)
        {
            declaration = Declarations.FirstOrDefault(x => string.Equals(x.Name, name, StringComparison.Ordinal));
            return declaration != null;
        }

        /// <summary>名前の宣言。未登録は <see cref="ArgumentException"/>（明示の指定を既定へ落とさない）。</summary>
        internal BuildPurposeDeclaration Find(string name) =>
            TryFind(name, out var found) ? found! : throw new ArgumentException("Unknown build purpose: " + name, nameof(name));

        private static string Required(string? value, string what) =>
            string.IsNullOrWhiteSpace(value) ? throw new ArgumentException("The host registers an empty " + what + ".") : value!;

        private static ArgumentException Missing(string what) => new("The host registers no " + what + ".");
    }

    /// <summary>検証済みの Player の配置（<see cref="PlayEntryPlayerDefinition"/> の固めた写し）。</summary>
    internal sealed class PlayEntryPlayerSettings
    {
        internal PlayEntryPlayerSettings(PlayEntryPlayerDefinition definition, PlayEntryHost host)
        {
            if (!host.TryFind(definition.Declaration, out var declaration))
                throw new ArgumentException("The Player declaration '" + definition.Declaration + "' is not registered.");
            Declaration = declaration!;
            ArtifactsRoot = Required(definition.ArtifactsRoot, "Player artifacts root");
            Executable = Required(definition.Executable, "Player executable");
            StartScene = Required(definition.StartScene, "Player start scene");
            BuildGuidance = definition.BuildGuidance ?? "";
            MutationAssetRoot = Required(definition.MutationAssetRoot, "Player build asset root");
            MutationRuntimeConfig = Required(definition.MutationRuntimeConfig, "Player build runtime config");
            MutationMarker = Required(definition.MutationMarker, "Player build marker");
        }

        internal BuildPurposeDeclaration Declaration { get; }
        internal string ArtifactsRoot { get; }
        internal string Executable { get; }
        internal string StartScene { get; }
        internal string BuildGuidance { get; }
        internal string MutationAssetRoot { get; }
        internal string MutationRuntimeConfig { get; }
        internal string MutationMarker { get; }

        private static string Required(string? value, string what) =>
            string.IsNullOrWhiteSpace(value) ? throw new ArgumentException("The host registers an empty " + what + ".") : value!;
    }
}
