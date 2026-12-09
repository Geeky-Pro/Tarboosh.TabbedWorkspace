namespace Tarboosh.TabbedWorkspace;

/// <summary>Monitor-independent window placement metadata stored in device-independent pixels.</summary>
public sealed record WorkspaceWindowPlacement(
    double Left,
    double Top,
    double Width,
    double Height,
    bool IsMaximized = false);
