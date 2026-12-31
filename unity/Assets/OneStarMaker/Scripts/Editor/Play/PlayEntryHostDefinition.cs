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
    /// ゲームが Play 入口に渡す値と関数の入れ物（未検証）。ゲームは 1 か所の組立（<see cref="PlayHostAccess"/> の登録）でこれを埋め、
    /// 機構は <see cref="PlayEntryHost"/> に固めた値だけを読む。宣言・表現・成果物の配置・build 関数はゲームの意味で、機構は推測しない。
    /// </summary>
    public sealed class PlayEntryHostDefinition
    {
        public IReadOnlyList<BuildPurposeDeclaration>? Declarations { get; set; }
        /// <summary>保存値が無い・読めない時の宣言の名前。</summary>
        public string DefaultDeclaration { get; set; } = "";
        /// <summary>
        /// 発行している共有ビルドの宣言の名前（優先する順）。経路 Built + local edits は、選んだ宣言の範囲を全て含む最初の共有ビルドを base に使える。
        /// 名前は <see cref="Declarations"/> にあり、重複しない。null か空なら、どの宣言も同じ名前の共有ビルドだけを使う。
        /// </summary>
        public IReadOnlyList<string>? SharedBuilds { get; set; }
        /// <summary>宣言名から、その目的で起動する時の初回 Scene。未知の名前は <see cref="ArgumentException"/>。</summary>
        public Func<string, string>? FirstSceneOf { get; set; }
        /// <summary>表現の主値から source の Play の Variant の値。空は Variant なし、未知の値は <see cref="ArgumentException"/>。</summary>
        public Func<string, string>? SceneVariantOf { get; set; }
        /// <summary>config の環境変数の接頭辞（Runtime の起動と同じ値）。</summary>
        public string EnvironmentPrefix { get; set; } = "";
        /// <summary>project の相対 path の app-config（Runtime の起動と同じ file）。</summary>
        public string AppConfigPath { get; set; } = "";
        public string SceneResourceMapPath { get; set; } = "";
        /// <summary>content から起動する時の UICommon の Scene の asset path。</summary>
        public string UiCommonPath { get; set; } = "";
        /// <summary>検証 Play の publish の root（絶対 path。<c>transport/&lt;identity&gt;</c> をこの下に作る）。</summary>
        public string ContentArtifactsRoot { get; set; } = "";
        /// <summary>検証 Play の Full build。失敗は例外。</summary>
        public Func<BuildPurposeDeclaration, BuildContentResult>? BuildForVerify { get; set; }
        public Func<BuildPurposeDeclaration, string>? OverlayContentSetOf { get; set; }
        public Func<BuildPurposeDeclaration, string>? PlayerOverlayContentSetOf { get; set; }
        /// <summary>install した base の上書きの段の port（宣言、base、複製が載せる Scene の key、上書きの contentSet、時計）。</summary>
        internal Func<BuildPurposeDeclaration, ContentInstallResult, IReadOnlyList<string>, string, Func<double>, PlayEntryOverlayPorts>? OverlayPorts { get; set; }
        /// <summary>単位に分けた revision を base にした上書きの段の port。</summary>
        internal Func<BuildPurposeDeclaration, ContentUnitOverlayBase, IReadOnlyList<string>, string, Func<double>, PlayEntryOverlayPorts>? UnitOverlayPorts { get; set; }
        public string LocalPublishOriginId { get; set; } = "";
        public string LanOriginId { get; set; } = "";
        /// <summary>手元の取得元の既定の root（絶対 path）。</summary>
        public string DefaultOriginRoot { get; set; } = "";
        /// <summary>Delivery 窓の手入力の欄の既定（保存値が無い時だけ使う）。</summary>
        public string DeliveryContentSet { get; set; } = "";
        public string DeliveryRepresentation { get; set; } = "";
        public BootstrapAssets? Bootstrap { get; set; }
        public IBuildNodeTagProvider? NodeTags { get; set; }
        public PlayEntryPlayerDefinition? Player { get; set; }
    }

}
