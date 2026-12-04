using Tarboosh.TabbedWorkspace.Models;

namespace Tarboosh.TabbedWorkspace.Events;

/// <summary>Identifies a tab lifecycle event and the logical window that owns it.</summary>
public sealed class WorkspaceTabEventArgs(WorkspaceWindow window, WorkspaceTab tab) : EventArgs
{
    public WorkspaceWindow Window { get; } = window ?? throw new ArgumentNullException(nameof(window));
    public WorkspaceTab Tab { get; } = tab ?? throw new ArgumentNullException(nameof(tab));
}
