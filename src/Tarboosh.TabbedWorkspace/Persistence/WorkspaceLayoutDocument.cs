namespace Tarboosh.TabbedWorkspace.Persistence;

/// <summary>Versioned, layout-only snapshot of a logical workspace.</summary>
public sealed class WorkspaceLayoutDocument
{
    public int SchemaVersion { get; set; } = WorkspaceLayoutSerializer.CurrentSchemaVersion;
    public string? ActiveWindowId { get; set; }
    public List<WorkspaceWindowLayout> Windows { get; set; } = [];
}

/// <summary>Layout metadata for one logical workspace window.</summary>
public sealed class WorkspaceWindowLayout
{
    public string Id { get; set; } = string.Empty;
    public string? ActiveTabId { get; set; }
    public WorkspaceWindowPlacement? Placement { get; set; }
    public List<WorkspaceTabLayout> Tabs { get; set; } = [];
}

/// <summary>Serializable tab metadata. Application state and business data are deliberately excluded.</summary>
public sealed class WorkspaceTabLayout
{
    public string Id { get; set; } = string.Empty;
    public string TabKey { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string ContentKey { get; set; } = string.Empty;
    public bool IsPinned { get; set; }
    public bool CanClose { get; set; } = true;
}
