namespace Tarboosh.TabbedWorkspace.Models;

/// <summary>Describes a tab without retaining a WPF visual instance.</summary>
public sealed class WorkspaceTab
{
    public WorkspaceTab(string id, string title, string contentKey, object? state = null, bool isPinned = false, bool canClose = true)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        ArgumentException.ThrowIfNullOrWhiteSpace(contentKey);
        Id = id;
        Title = title;
        ContentKey = contentKey;
        State = state;
        IsPinned = isPinned;
        CanClose = canClose;
    }

    public string Id { get; }
    public string Title { get; private set; }
    public string ContentKey { get; }
    public object? State { get; set; }
    public bool IsPinned { get; private set; }
    public bool CanClose { get; set; }
    public bool HasUnsavedChanges { get; set; }

    public void Rename(string title)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        Title = title;
    }

    public void SetPinned(bool isPinned) => IsPinned = isPinned;
}
