using Tarboosh.TabbedWorkspace.Models;

namespace Tarboosh.TabbedWorkspace;

/// <summary>Outcome of opening a tab through the workspace-level API.</summary>
public sealed class WorkspaceTabOpenResult
{
    internal WorkspaceTabOpenResult(WorkspaceTabOpenStatus status, WorkspaceWindow window, WorkspaceTab tab)
    {
        Status = status;
        Window = window;
        Tab = tab;
    }

    public WorkspaceTabOpenStatus Status { get; }
    public WorkspaceWindow Window { get; }
    public WorkspaceTab Tab { get; }
    public bool WasAdded => Status == WorkspaceTabOpenStatus.Added;
}

/// <summary>Describes whether an open request created, reused, or rejected a tab.</summary>
public enum WorkspaceTabOpenStatus
{
    Added,
    ActivatedExisting,
    Rejected
}
