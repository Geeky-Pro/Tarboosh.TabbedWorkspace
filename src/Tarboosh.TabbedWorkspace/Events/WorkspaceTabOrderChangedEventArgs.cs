namespace Tarboosh.TabbedWorkspace.Events;

/// <summary>Identifies a tab order change for a logical workspace window.</summary>
public sealed class WorkspaceTabOrderChangedEventArgs(WorkspaceWindow window) : EventArgs
{
    public WorkspaceWindow Window { get; } = window ?? throw new ArgumentNullException(nameof(window));
}
