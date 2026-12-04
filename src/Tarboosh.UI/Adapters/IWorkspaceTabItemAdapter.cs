using Tarboosh.TabbedWorkspace.Models;

namespace Tarboosh.UI.Adapters;

/// <summary>
/// Maps consumer-owned items to logical workspace tabs and back. The adapter must return a stable
/// item for an existing tab and must not create or retain WPF visual objects.
/// </summary>
public interface IWorkspaceTabItemAdapter
{
    WorkspaceTab CreateTab(object item);

    object GetItem(WorkspaceTab tab);

    /// <summary>Updates tab metadata when a mapped consumer item raises PropertyChanged.</summary>
    void UpdateTab(object item, WorkspaceTab tab, string? propertyName) { }
}

/// <summary>Adapter for collections that already contain WorkspaceTab instances.</summary>
public sealed class WorkspaceTabItemAdapter : IWorkspaceTabItemAdapter
{
    public static WorkspaceTabItemAdapter Instance { get; } = new();

    private WorkspaceTabItemAdapter() { }

    public WorkspaceTab CreateTab(object item) =>
        item as WorkspaceTab ?? throw new ArgumentException(
            $"The default adapter accepts only {nameof(WorkspaceTab)} items.", nameof(item));

    public object GetItem(WorkspaceTab tab) => tab;
}

/// <summary>
/// Creates an adapter for an application-specific item type without requiring view-model inheritance.
/// </summary>
public sealed class DelegateWorkspaceTabItemAdapter<TItem> : IWorkspaceTabItemAdapter
    where TItem : notnull
{
    private readonly Func<TItem, WorkspaceTab> _createTab;
    private readonly Func<WorkspaceTab, TItem> _getItem;
    private readonly Action<TItem, WorkspaceTab, string?>? _updateTab;

    public DelegateWorkspaceTabItemAdapter(
        Func<TItem, WorkspaceTab> createTab,
        Func<WorkspaceTab, TItem> getItem,
        Action<TItem, WorkspaceTab, string?>? updateTab = null)
    {
        _createTab = createTab ?? throw new ArgumentNullException(nameof(createTab));
        _getItem = getItem ?? throw new ArgumentNullException(nameof(getItem));
        _updateTab = updateTab;
    }

    public WorkspaceTab CreateTab(object item) =>
        item is TItem typed
            ? _createTab(typed)
            : throw new ArgumentException($"Expected an item of type {typeof(TItem).FullName}.", nameof(item));

    public object GetItem(WorkspaceTab tab) =>
        _getItem(tab) ?? throw new InvalidOperationException("The item adapter returned a null item.");

    public void UpdateTab(object item, WorkspaceTab tab, string? propertyName)
    {
        if (item is TItem typed)
            _updateTab?.Invoke(typed, tab, propertyName);
    }
}
