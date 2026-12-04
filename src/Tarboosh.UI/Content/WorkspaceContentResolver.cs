using Tarboosh.TabbedWorkspace.Models;
using System.Windows.Threading;

namespace Tarboosh.UI.Content;

/// <summary>Resolves logical tab metadata into content for one WPF host.</summary>
public interface IWorkspaceContentResolver
{
    ValueTask<WorkspaceContentResolution> ResolveAsync(
        WorkspaceContentRequest request,
        CancellationToken cancellationToken);
}

/// <summary>Context supplied to a resolver. The request never contains a WPF visual.</summary>
public sealed record WorkspaceContentRequest(
    WorkspaceTab Tab,
    string? WorkspaceWindowId,
    Dispatcher HostDispatcher);

/// <summary>Describes the resolved content and who is responsible for releasing it.</summary>
public sealed class WorkspaceContentResolution
{
    public WorkspaceContentResolution(
        object? content,
        WorkspaceContentOwnership ownership = WorkspaceContentOwnership.Consumer)
    {
        Content = content;
        Ownership = ownership;
    }

    public object? Content { get; }
    public WorkspaceContentOwnership Ownership { get; }
}

/// <summary>Controls whether a resolved object is released by the consumer or by its WPF host.</summary>
public enum WorkspaceContentOwnership
{
    Consumer,
    Host
}

/// <summary>Controls how resolved content is retained by one TabbedWorkspace host.</summary>
public enum WorkspaceContentCachePolicy
{
    /// <summary>Resolve on each activation and release host-owned content when another tab becomes active.</summary>
    None,

    /// <summary>Cache each resolved tab's content inside this control until the tab leaves this host.</summary>
    PerHost
}

/// <summary>Raised when a resolver fails to create content for the active tab.</summary>
public sealed class WorkspaceContentResolutionFailedEventArgs(
    WorkspaceTab tab,
    Exception exception) : EventArgs
{
    public WorkspaceTab Tab { get; } = tab;
    public Exception Exception { get; } = exception;
}
