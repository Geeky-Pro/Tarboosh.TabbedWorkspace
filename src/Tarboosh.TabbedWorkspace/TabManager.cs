using Tarboosh.TabbedWorkspace.Models;

namespace Tarboosh.TabbedWorkspace;

/// <summary>Owns tab membership, ordering, and activation for one logical window.</summary>
public sealed class TabManager
{
    private readonly List<WorkspaceTab> _tabs = [];
    public IReadOnlyList<WorkspaceTab> Tabs => _tabs;
    public WorkspaceTab? ActiveTab { get; private set; }

    public event EventHandler<WorkspaceTab>? TabAdded;
    public event EventHandler<WorkspaceTab>? TabRemoved;
    public event EventHandler<WorkspaceTab?>? ActiveTabChanged;

    public void Add(WorkspaceTab tab, int? index = null, bool activate = true)
    {
        ArgumentNullException.ThrowIfNull(tab);
        if (_tabs.Any(existing => existing.Id == tab.Id))
            throw new InvalidOperationException($"A tab with id '{tab.Id}' already exists.");
        var insertionIndex = index ?? _tabs.Count;
        if (insertionIndex < 0 || insertionIndex > _tabs.Count)
            throw new ArgumentOutOfRangeException(nameof(index));
        _tabs.Insert(insertionIndex, tab);
        TabAdded?.Invoke(this, tab);
        if (activate || ActiveTab is null) Activate(tab.Id);
    }

    public bool Activate(string tabId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(tabId);
        var tab = _tabs.FirstOrDefault(candidate => candidate.Id == tabId);
        if (tab is null) return false;
        if (ReferenceEquals(ActiveTab, tab)) return true;
        ActiveTab = tab;
        ActiveTabChanged?.Invoke(this, ActiveTab);
        return true;
    }

    public bool Remove(string tabId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(tabId);
        var index = _tabs.FindIndex(tab => tab.Id == tabId);
        if (index < 0) return false;
        var removed = _tabs[index];
        _tabs.RemoveAt(index);
        TabRemoved?.Invoke(this, removed);
        if (ReferenceEquals(ActiveTab, removed))
        {
            ActiveTab = _tabs.Count == 0 ? null : _tabs[Math.Min(index, _tabs.Count - 1)];
            ActiveTabChanged?.Invoke(this, ActiveTab);
        }
        return true;
    }

    public bool Move(string tabId, int newIndex)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(tabId);
        var oldIndex = _tabs.FindIndex(tab => tab.Id == tabId);
        if (oldIndex < 0) return false;
        if (newIndex < 0 || newIndex >= _tabs.Count) throw new ArgumentOutOfRangeException(nameof(newIndex));
        if (oldIndex == newIndex) return true;
        var tab = _tabs[oldIndex];
        _tabs.RemoveAt(oldIndex);
        _tabs.Insert(newIndex, tab);
        return true;
    }
}
