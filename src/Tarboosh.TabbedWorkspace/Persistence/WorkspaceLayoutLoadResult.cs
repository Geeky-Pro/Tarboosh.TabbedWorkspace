namespace Tarboosh.TabbedWorkspace.Persistence;

/// <summary>Result of loading a saved workspace layout.</summary>
public sealed class WorkspaceLayoutLoadResult
{
    internal WorkspaceLayoutLoadResult(
        WorkspaceLayoutLoadStatus status,
        WorkspaceManager? workspace = null,
        Exception? error = null,
        Exception? primaryError = null)
    {
        Status = status;
        Workspace = workspace;
        Error = error;
        PrimaryError = primaryError;
    }

    public WorkspaceLayoutLoadStatus Status { get; }
    public WorkspaceManager? Workspace { get; }
    public Exception? Error { get; }
    public Exception? PrimaryError { get; }
    public bool Succeeded => Status is WorkspaceLayoutLoadStatus.Loaded or WorkspaceLayoutLoadStatus.RecoveredFromBackup;
}

/// <summary>Describes whether a workspace layout was loaded, recovered, missing, or invalid.</summary>
public enum WorkspaceLayoutLoadStatus
{
    Loaded,
    RecoveredFromBackup,
    NotFound,
    Failed
}
