namespace Tarboosh.TabbedWorkspace.Persistence;

/// <summary>Provides details when a debounced layout save fails.</summary>
public sealed class WorkspaceLayoutSaveFailedEventArgs(Exception exception) : EventArgs
{
    public Exception Exception { get; } = exception ?? throw new ArgumentNullException(nameof(exception));
}
