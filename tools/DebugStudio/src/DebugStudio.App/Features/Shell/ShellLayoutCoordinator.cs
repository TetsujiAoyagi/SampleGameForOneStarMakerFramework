#nullable enable

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using AvalonDock;
using AvalonDock.Layout;

namespace DebugStudio.App.Features.Shell;

/// <summary>
/// DockingManager・shell inventory・layout persistence を結び付ける orchestrator。
///
/// <para>
/// MainWindow が直接 serializer や file I/O の詳細を知らないようにし、
/// 起動時 restore / 終了時 save の順序制御だけを 1 箇所へまとめる。
/// </para>
/// <para>
/// 失敗時は常に default layout へ戻す。
/// 「保存済み XML が壊れているせいで起動できない」状態を作らないことを最優先にする。
/// </para>
/// </summary>
public sealed class ShellLayoutCoordinator
{
    private readonly DockingManager _dockingManager;
    private readonly ShellLayoutViewModel _shellLayout;
    private readonly ShellLayoutPersistenceService _persistenceService;
    private readonly ShellLayoutSerializerService _serializerService;

    public ShellLayoutCoordinator(
        DockingManager dockingManager,
        ShellLayoutViewModel shellLayout,
        ShellLayoutPersistenceService persistenceService,
        ShellLayoutSerializerService serializerService)
    {
        _dockingManager = dockingManager ?? throw new ArgumentNullException(nameof(dockingManager));
        _shellLayout = shellLayout ?? throw new ArgumentNullException(nameof(shellLayout));
        _persistenceService = persistenceService ?? throw new ArgumentNullException(nameof(persistenceService));
        _serializerService = serializerService ?? throw new ArgumentNullException(nameof(serializerService));
    }

    /// <summary>
    /// 保存済み layout が有効なら復元し、そうでなければ default layout を適用する。
    /// validation と deserialize の 2 段階で安全性を確保する。
    /// </summary>
    public void RestoreLayout()
    {
        var xml = _persistenceService.LoadLayoutXml();
        if (!string.IsNullOrWhiteSpace(xml))
        {
            try
            {
                var candidate = RestoreCandidate(xml);
                if (candidate != null)
                {
                    _dockingManager.Layout = candidate;
                    return;
                }
            }
            catch (Exception ex) { Trace.TraceError($"Applying saved layout failed: {ex}"); }
        }

        ApplyDefaultLayout();
    }

    private LayoutRoot? RestoreCandidate(string xml)
    {
        if (!ShellLayoutRestorePolicy.TryReadIds(xml, _shellLayout, out var savedIds, out _)) return null;

        var staging = new DockingManager();
        var empty = new LayoutRoot();
        try
        {
            if (!_serializerService.TryDeserializeLayout(staging, _shellLayout, xml)) return null;
            var candidate = staging.Layout;
            RequireInventory(candidate, savedIds);
            ShellLayoutSupplement.AddMissing(candidate, _shellLayout, savedIds);
            RequireInventory(candidate, _shellLayout.Inventory.Select(window => window.Id));
            return candidate;
        }
        finally
        {
            // Release the staging manager's subscriptions before the product manager takes the candidate.
            staging.Layout = empty;
        }
    }

    private void RequireInventory(LayoutRoot root, IEnumerable<string> expectedIds)
    {
        var remaining = expectedIds.ToHashSet(StringComparer.Ordinal);
        foreach (var content in root.Descendents().OfType<LayoutContent>())
        {
            if (!remaining.Remove(content.ContentId) ||
                !_shellLayout.TryGetWindow(content.ContentId, out var window) ||
                !ReferenceEquals(window!.ContentViewModel, content.Content))
                throw new InvalidOperationException($"Restored content does not match the inventory: {content.ContentId}");
        }
        if (remaining.Count > 0)
            throw new InvalidOperationException($"Restored content is missing: {string.Join(", ", remaining)}");
    }

    /// <summary>
    /// 現在の layout を保存する。
    /// serializer / file I/O 失敗は下位層で degrade し、終了経路は継続する。
    /// </summary>
    public void SaveLayout()
    {
        var layoutXml = _serializerService.SerializeLayout(_dockingManager);
        _persistenceService.SaveLayoutXml(layoutXml);
    }

    private void ApplyDefaultLayout()
    {
        _dockingManager.Layout = _serializerService.CreateDefaultLayout(_shellLayout);
    }
}
