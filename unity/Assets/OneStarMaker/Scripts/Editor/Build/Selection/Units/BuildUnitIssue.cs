#nullable enable

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace OneStarMaker.Build.Selection
{
    /// <summary>単位の宣言と配置の検査が出す issue の閉じた集合。1 件でもあれば単位の build をしない。</summary>
    public enum BuildUnitIssueCode
    {
        // 宣言の形（BuildUnitLayout.Validate）。
        InvalidUnitName,
        DuplicateUnitName,
        InvalidTreeTop,
        UnknownParent,
        TreeCycle,
        UnknownBootstrapUnit,
        UnknownRootUnit,
        DuplicateRootAssignment,
        UnknownOwnerUnit,
        // root と閉包に対する検査（BuildUnitPlanner）。
        UnassignedRoot,
        DuplicateRootGuid,
        RepresentationSplit,
        SiblingAssetInClosure,
        EmptyUnit
    }

    /// <summary>
    /// 単位の検査の結果 1 件。<see cref="Unit"/> は問題のある単位。兄弟の asset の issue では <see cref="OwnerUnit"/> が asset の持ち主、
    /// <see cref="FixUnit"/> が移し先（両方の単位の最寄りの共通の祖先）。表示の文言は <see cref="Message"/> だけで、並びには使わない。
    /// </summary>
    public sealed class BuildUnitIssue
    {
        public BuildUnitIssue(BuildUnitIssueCode code, string unit, string? logicalKey, string? assetGuid, string? assetPath,
            string? ownerUnit, string? fixUnit, string message)
        {
            Code = code;
            Unit = unit ?? throw new ArgumentNullException(nameof(unit));
            LogicalKey = logicalKey;
            AssetGuid = assetGuid;
            AssetPath = assetPath;
            OwnerUnit = ownerUnit;
            FixUnit = fixUnit;
            Message = message ?? string.Empty;
        }

        public BuildUnitIssueCode Code { get; }
        public string Unit { get; }
        public string? LogicalKey { get; }
        public string? AssetGuid { get; }
        public string? AssetPath { get; }
        public string? OwnerUnit { get; }
        public string? FixUnit { get; }
        public string Message { get; }

        public override string ToString() => Code + "|" + Unit + "|" + (LogicalKey ?? "") + "|" + (AssetPath ?? AssetGuid ?? "") + ": " + Message;

        internal static BuildUnitIssue Create(BuildUnitIssueCode code, string unit, string message, string? logicalKey = null,
            string? assetGuid = null, string? assetPath = null, string? ownerUnit = null, string? fixUnit = null)
            => new BuildUnitIssue(code, unit, logicalKey, assetGuid, assetPath, ownerUnit, fixUnit, message);

        // 入力の並びに依らない順（code、単位、key、asset）。同じ値の issue は 1 件にする。
        internal static IReadOnlyList<BuildUnitIssue> Canonical(IEnumerable<BuildUnitIssue> issues)
            => new ReadOnlyCollection<BuildUnitIssue>(issues
                .GroupBy(x => (x.Code, x.Unit, x.LogicalKey, x.AssetGuid, x.AssetPath, x.OwnerUnit, x.FixUnit)).Select(x => x.First())
                .OrderBy(x => x.Code).ThenBy(x => x.Unit, StringComparer.Ordinal).ThenBy(x => x.LogicalKey ?? "", StringComparer.Ordinal)
                .ThenBy(x => x.AssetPath ?? "", StringComparer.Ordinal).ThenBy(x => x.AssetGuid ?? "", StringComparer.Ordinal)
                .ThenBy(x => x.Message, StringComparer.Ordinal).ToArray());
    }
}
