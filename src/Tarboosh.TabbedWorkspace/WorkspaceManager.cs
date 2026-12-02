using Tarboosh.TabbedWorkspace.Events;
using Tarboosh.TabbedWorkspace.Models;

namespace Tarboosh.TabbedWorkspace;

/// <summary>
/// Coordinates logical workspace windows. It deliberately has no dependency on WPF.
/// </summary>
public sealed class WorkspaceManager
{
    private readonly List<WorkspaceWindow> _windows = [];

    public IReadOnlyList<WorkspaceWindow> Windows => _windows;
    public WorkspaceWindow? ActiveWindow { get; private set; }

    public event EventHandler<WorkspaceWindow>? WindowAdded;
    public event EventHandler<WorkspaceWindow>? WindowRemoved;
    public event EventHandler<WorkspaceWindow?>? ActiveWindowChanged;
    public event EventHandler<TabTransferredEventArgs>? TabTransferred;

    /// <summary>Creates and registers a logical window. IDs are unique within this workspace.</summary>
    public WorkspaceWindow CreateWindow(string? id = null, bool activate = true)
    {
        var windowId = string.IsNullOrWhiteSpace(id) ? Guid.NewGuid().ToString("N") : id;
        if (_windows.Any(window => string.Equals(window.Id, windowId, StringComparison.Ordinal)))
            throw new InvalidOperationException($"A workspace window with id '{windowId}' already exists.");

        var window = new WorkspaceWindow(windowId);
        _windows.Add(window);
        WindowAdded?.Invoke(this, window);

        if (activate || ActiveWindow is null)
            SetActiveWindow(window);

        return window;
    }

    /// <summary>Activates a registered window. Returns false when the ID is not registered.</summary>
    public bool ActivateWindow(string windowId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(windowId);
        var window = FindWindow(windowId);
        if (window is null)
            return false;

        SetActiveWindow(window);
        return true;
    }

    /// <summary>
    /// Removes an empty logical window. Non-empty windows must have their tabs moved or closed first.
    /// An empty workspace is allowed; no implicit replacement window is created.
    /// </summary>
    public bool RemoveWindow(string windowId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(windowId);
        var index = _windows.FindIndex(window =>
            string.Equals(window.Id, windowId, StringComparison.Ordinal));

        if (index < 0)
            return false;

        var window = _windows[index];
        if (window.TabManager.Tabs.Count > 0)
            return false;

        _windows.RemoveAt(index);
        var wasActive = ReferenceEquals(ActiveWindow, window);
        if (wasActive)
        {
            ActiveWindow = _windows.Count == 0
                ? null
                : _windows[Math.Min(index, _windows.Count - 1)];
        }

        WindowRemoved?.Invoke(this, window);
        if (wasActive)
            ActiveWindowChanged?.Invoke(this, ActiveWindow);

        return true;
    }

    /// <summary>
    /// Moves a logical tab between two registered windows. The operation commits both collections
    /// before publishing collection events, so event-handler failures cannot leave a tab lost.
    /// </summary>
    public bool TransferTab(
        string sourceWindowId,
        string destinationWindowId,
        string tabId,
        int? destinationIndex = null,
        bool activate = true)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceWindowId);
        ArgumentException.ThrowIfNullOrWhiteSpace(destinationWindowId);
        ArgumentException.ThrowIfNullOrWhiteSpace(tabId);

        var source = FindWindow(sourceWindowId);
        var destination = FindWindow(destinationWindowId);
        if (source is null || destination is null || ReferenceEquals(source, destination))
            return false;

        var sourceTabs = source.TabManager;
        var destinationTabs = destination.TabManager;
        var sourceIndex = IndexOf(sourceTabs, tabId);
        if (sourceIndex < 0)
            return false;

        var tab = sourceTabs.Tabs[sourceIndex];
        if (destinationTabs.Tabs.Any(existing =>
                string.Equals(existing.Id, tab.Id, StringComparison.Ordinal)))
            return false;

        var insertionIndex = destinationIndex ?? destinationTabs.Tabs.Count;
        if (insertionIndex < 0 || insertionIndex > destinationTabs.Tabs.Count)
            throw new ArgumentOutOfRangeException(nameof(destinationIndex));

        // Mutate both owners before notifying observers. All expected failure conditions
        // have been validated above; the same tab instance and its state are preserved.
        var removed = sourceTabs.DetachForTransfer(
            tabId, out var sourcePreviousActive, out var sourceCurrentActive);
        if (removed is null)
            return false;

        destinationTabs.AttachTransferred(
            removed, insertionIndex, activate,
            out var destinationPreviousActive, out var destinationCurrentActive);

        sourceTabs.PublishTransferOut(removed, sourcePreviousActive, sourceCurrentActive);
        destinationTabs.PublishTransferIn(removed, destinationPreviousActive, destinationCurrentActive);
        TabTransferred?.Invoke(this,
            new TabTransferredEventArgs(source, destination, removed, sourceIndex, insertionIndex));

        return true;
    }

    private WorkspaceWindow? FindWindow(string id) =>
        _windows.FirstOrDefault(window => string.Equals(window.Id, id, StringComparison.Ordinal));

    private static int IndexOf(TabManager manager, string tabId)
    {
        for (var index = 0; index < manager.Tabs.Count; index++)
        {
            if (string.Equals(manager.Tabs[index].Id, tabId, StringComparison.Ordinal))
                return index;
        }

        return -1;
    }

    private void SetActiveWindow(WorkspaceWindow window)
    {
        if (ReferenceEquals(ActiveWindow, window))
            return;

        ActiveWindow = window;
        ActiveWindowChanged?.Invoke(this, ActiveWindow);
    }
}
