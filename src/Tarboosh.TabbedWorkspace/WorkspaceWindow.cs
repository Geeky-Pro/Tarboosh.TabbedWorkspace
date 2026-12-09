namespace Tarboosh.TabbedWorkspace;

/// <summary>
/// Represents a logical workspace window. This is not a WPF Window and owns no visual objects.
/// </summary>
public sealed class WorkspaceWindow
{
    private WorkspaceWindowPlacement? _placement;

    internal WorkspaceWindow(string id)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        Id = id;
        TabManager = new TabManager();
    }

    /// <summary>Stable identity of this logical window.</summary>
    public string Id { get; }

    /// <summary>Tabs and active-tab state owned by this logical window.</summary>
    public TabManager TabManager { get; }

    /// <summary>Optional normal/maximized placement metadata; it contains no WPF window reference.</summary>
    public WorkspaceWindowPlacement? Placement
    {
        get => _placement;
        set
        {
            if (_placement == value)
                return;
            _placement = value;
            PlacementChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public event EventHandler? PlacementChanged;

    public override string ToString() => Id;
}
