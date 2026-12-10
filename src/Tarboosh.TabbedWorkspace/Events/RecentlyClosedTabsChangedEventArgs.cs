using Tarboosh.TabbedWorkspace.Models;

namespace Tarboosh.TabbedWorkspace.Events;

/// <summary>Identifies tabs removed from a logical window's recently closed history.</summary>
public sealed class RecentlyClosedTabsChangedEventArgs : EventArgs
{
    internal RecentlyClosedTabsChangedEventArgs(
        IReadOnlyList<WorkspaceTab> affectedTabs,
        RecentlyClosedTabsChangeReason reason)
    {
        ArgumentNullException.ThrowIfNull(affectedTabs);
        if (affectedTabs.Count == 0)
            throw new ArgumentException("At least one affected tab is required.", nameof(affectedTabs));

        AffectedTabs = Array.AsReadOnly(affectedTabs.ToArray());
        Reason = reason;
    }

    public IReadOnlyList<WorkspaceTab> AffectedTabs { get; }
    public RecentlyClosedTabsChangeReason Reason { get; }
}

/// <summary>Forwards a recently-closed history change with its owning logical workspace window.</summary>
public sealed class WorkspaceRecentlyClosedTabsChangedEventArgs : EventArgs
{
    internal WorkspaceRecentlyClosedTabsChangedEventArgs(
        WorkspaceWindow window,
        RecentlyClosedTabsChangedEventArgs change)
    {
        Window = window ?? throw new ArgumentNullException(nameof(window));
        ArgumentNullException.ThrowIfNull(change);
        AffectedTabs = change.AffectedTabs;
        Reason = change.Reason;
    }

    public WorkspaceWindow Window { get; }
    public IReadOnlyList<WorkspaceTab> AffectedTabs { get; }
    public RecentlyClosedTabsChangeReason Reason { get; }
}
