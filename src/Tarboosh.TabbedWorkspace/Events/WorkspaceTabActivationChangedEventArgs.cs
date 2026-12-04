using Tarboosh.TabbedWorkspace.Models;

namespace Tarboosh.TabbedWorkspace.Events;

/// <summary>Identifies the active tab change for a logical workspace window.</summary>
public sealed class WorkspaceTabActivationChangedEventArgs(
    WorkspaceWindow window,
    WorkspaceTab? tab) : EventArgs
{
    public WorkspaceWindow Window { get; } = window ?? throw new ArgumentNullException(nameof(window));
    public WorkspaceTab? Tab { get; } = tab;
}
