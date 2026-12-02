using Tarboosh.TabbedWorkspace;

namespace Tarboosh.UI;

/// <summary>In-process drag payload identifying a logical tab without carrying a WPF visual.</summary>
public sealed record WorkspaceTabDragData(
    WorkspaceManager Workspace,
    string SourceWindowId,
    string TabId);
