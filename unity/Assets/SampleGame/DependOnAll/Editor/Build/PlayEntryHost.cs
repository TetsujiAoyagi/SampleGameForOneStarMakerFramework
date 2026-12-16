#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using OneStarMaker.Build.Selection;
using OneStarMaker.Editor.Build.Content;
using OneStarMaker.Runtime.BuildContent.Distribution;

namespace SampleGame.DependOnAll.Editor.Build
{
    /// <summary>
    /// ゲームが Play 入口に渡す値と関数の入れ物（未検証）。ゲームは 1 か所の組立（<see cref="PlayHostAccess"/> の登録）でこれを埋め、
    /// 機構は <see cref="PlayEntryHost"/> に固めた値だけを読む。宣言・表現・成果物の配置・build 関数はゲームの意味で、機構は推測しない。
    /// </summary>
    internal sealed class PlayEntryHostDefinition
    {
        internal IReadOnlyList<BuildPurposeDeclaration>? Declarations { get; set; }
        /// <summary>保存値が無い・読めない時の宣言の名前。</summary>
        internal string DefaultDeclaration { get; set; } = "";
        /// <summary>宣言名から、その目的で起動する時の初回 Scene。未知の名前は <see cref="ArgumentException"/>。</summary>
        internal Func<string, string>? FirstSceneOf { get; set; }
        /// <summary>表現の主値から source の Play の Variant の値。空は Variant なし、未知の値は <see cref="ArgumentException"/>。</summary>
        internal Func<string, string>? SceneVariantOf { get; set; }
        /// <summary>config の環境変数の接頭辞（Runtime の起動と同じ値）。</summary>
        internal string EnvironmentPrefix { get; set; } = "";
        /// <summary>project の相対 path の app-config（Runtime の起動と同じ file）。</summary>
        internal string AppConfigPath { get; set; } = "";
        internal string SceneResourceMapPath { get; set; } = "";
        /// <summary>content から起動する時の UICommon の Scene の asset path。</summary>
        internal string UiCommonPath { get; set; } = "";
        /// <summary>検証 Play の publish の root（絶対 path。<c>transport/&lt;identity&gt;</c> をこの下に作る）。</summary>
        internal string ContentArtifactsRoot { get; set; } = "";
        /// <summary>検証 Play の Full build。失敗は例外。</summary>
        internal Func<BuildPurposeDeclaration, BuildContentResult>? BuildForVerify { get; set; }
        internal Func<BuildPurposeDeclaration, string>? OverlayContentSetOf { get; set; }
        internal Func<BuildPurposeDeclaration, string>? PlayerOverlayContentSetOf { get; set; }
        /// <summary>install した base の上書きの段の port（宣言、base、複製が載せる Scene の key、上書きの contentSet、時計）。</summary>
        internal Func<BuildPurposeDeclaration, ContentInstallResult, IReadOnlyList<string>, string, Func<double>, PlayEntryOverlayPorts>? OverlayPorts { get; set; }
        /// <summary>単位に分けた revision を base にした上書きの段の port。</summary>
        internal Func<BuildPurposeDeclaration, ContentUnitOverlayBase, IReadOnlyList<string>, string, Func<double>, PlayEntryOverlayPorts>? UnitOverlayPorts { get; set; }
        internal string LocalPublishOriginId { get; set; } = "";
        internal string LanOriginId { get; set; } = "";
        /// <summary>手元の取得元の既定の root（絶対 path）。</summary>
        internal string DefaultOriginRoot { get; set; } = "";
        /// <summary>Delivery 窓の手入力の欄の既定（保存値が無い時だけ使う）。</summary>
        internal string DeliveryContentSet { get; set; } = "";
        internal string DeliveryRepresentation { get; set; } = "";
        internal PlayEntryPlayerDefinition? Player { get; set; }
    }

    /// <summary>遊べる Player の入口と build が使う、ゲームの Player の配置。</summary>
    internal sealed class PlayEntryPlayerDefinition
    {
        /// <summary>Player が載せる content の宣言の名前（<see cref="PlayEntryHostDefinition.Declarations"/> の 1 件）。</summary>
        internal string Declaration { get; set; } = "";
        /// <summary>遊べる Player の成果物の root（絶対 path。players・transport・overlays を下に置く）。</summary>
        internal string ArtifactsRoot { get; set; } = "";
        /// <summary>Player の folder の中の実行 file の名前。</summary>
        internal string Executable { get; set; } = "";
        /// <summary>Player の開始 Scene の asset path（指紋に入れる。meta も入れる）。</summary>
        internal string StartScene { get; set; } = "";
        internal string BuildGuidance { get; set; } = "";
        /// <summary>build が一時に書く Resources の folder（asset path。指紋から外す）。</summary>
        internal string MutationAssetRoot { get; set; } = "";
        /// <summary>build が一時に書く StreamingAssets の config（asset path。指紋から外す）。</summary>
        internal string MutationRuntimeConfig { get; set; } = "";
        /// <summary>build の一時 folder の自己所有の印の file 名。</summary>
        internal string MutationMarker { get; set; } = "";
    }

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
            EnvironmentPrefix = Required(definition.EnvironmentPrefix, "environment prefix");
            AppConfigPath = Required(definition.AppConfigPath, "app-config path");
            SceneResourceMapPath = Required(definition.SceneResourceMapPath, "SceneResourceMap path");
            UiCommonPath = Required(definition.UiCommonPath, "UICommon scene path");
            ContentArtifactsRoot = Required(definition.ContentArtifactsRoot, "content artifacts root");
            LocalPublishOriginId = Required(definition.LocalPublishOriginId, "local origin id");
            LanOriginId = Required(definition.LanOriginId, "LAN origin id");
            DefaultOriginRoot = Required(definition.DefaultOriginRoot, "default origin root");
            DeliveryContentSet = definition.DeliveryContentSet ?? "";
            DeliveryRepresentation = definition.DeliveryRepresentation ?? "";
            FirstSceneOf = definition.FirstSceneOf ?? throw Missing("first scene function");
            SceneVariantOf = definition.SceneVariantOf ?? throw Missing("scene variant function");
            BuildForVerify = definition.BuildForVerify ?? throw Missing("Verify build function");
            OverlayContentSetOf = definition.OverlayContentSetOf ?? throw Missing("overlay content set function");
            PlayerOverlayContentSetOf = definition.PlayerOverlayContentSetOf ?? throw Missing("Player overlay content set function");
            OverlayPorts = definition.OverlayPorts ?? throw Missing("overlay ports function");
            UnitOverlayPorts = definition.UnitOverlayPorts ?? throw Missing("unit overlay ports function");
            Player = new PlayEntryPlayerSettings(definition.Player ?? throw Missing("Player settings"), this);
        }

        internal IReadOnlyList<BuildPurposeDeclaration> Declarations { get; }
        internal BuildPurposeDeclaration Default { get; }
        internal IReadOnlyList<string> Names => Declarations.Select(x => x.Name).ToArray();
        internal Func<string, string> FirstSceneOf { get; }
        internal Func<string, string> SceneVariantOf { get; }
        internal string EnvironmentPrefix { get; }
        internal string AppConfigPath { get; }
        internal string SceneResourceMapPath { get; }
        internal string UiCommonPath { get; }
        internal string ContentArtifactsRoot { get; }
        internal Func<BuildPurposeDeclaration, BuildContentResult> BuildForVerify { get; }
        internal Func<BuildPurposeDeclaration, string> OverlayContentSetOf { get; }
        internal Func<BuildPurposeDeclaration, string> PlayerOverlayContentSetOf { get; }
        internal Func<BuildPurposeDeclaration, ContentInstallResult, IReadOnlyList<string>, string, Func<double>, PlayEntryOverlayPorts> OverlayPorts { get; }
        internal Func<BuildPurposeDeclaration, ContentUnitOverlayBase, IReadOnlyList<string>, string, Func<double>, PlayEntryOverlayPorts> UnitOverlayPorts { get; }
        internal string LocalPublishOriginId { get; }
        internal string LanOriginId { get; }
        internal string DefaultOriginRoot { get; }
        internal string DeliveryContentSet { get; }
        internal string DeliveryRepresentation { get; }
        internal PlayEntryPlayerSettings Player { get; }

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
