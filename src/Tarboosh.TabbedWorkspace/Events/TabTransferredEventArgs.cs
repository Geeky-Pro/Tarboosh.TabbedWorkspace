using Tarboosh.TabbedWorkspace.Models;

namespace Tarboosh.TabbedWorkspace.Events;

/// <summary>Describes a completed logical tab transfer between workspace windows.</summary>
public sealed class TabTransferredEventArgs : EventArgs
{
    public TabTransferredEventArgs(
        WorkspaceWindow source,
        WorkspaceWindow destination,
        WorkspaceTab tab,
        int sourceIndex,
        int destinationIndex)
    {
        Source = source;
        Destination = destination;
        Tab = tab;
        SourceIndex = sourceIndex;
        DestinationIndex = destinationIndex;
    }

    public WorkspaceWindow Source { get; }
    public WorkspaceWindow Destination { get; }
    public WorkspaceTab Tab { get; }
    public int SourceIndex { get; }
    public int DestinationIndex { get; }
}
