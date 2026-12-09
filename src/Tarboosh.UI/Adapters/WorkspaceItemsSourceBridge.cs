using System.Collections;
using System.Collections.Specialized;
using System.ComponentModel;
using Tarboosh.TabbedWorkspace;
using Tarboosh.TabbedWorkspace.Models;

namespace Tarboosh.UI.Adapters;

/// <summary>Synchronizes a mutable observable consumer collection with one Core TabManager.</summary>
internal sealed class WorkspaceItemsSourceBridge : IDisposable
{
    private readonly TabManager _manager;
    private readonly IWorkspaceTabItemAdapter _adapter;
    private readonly Dictionary<WorkspaceTab, object> _itemsByTab = [];
    private readonly Dictionary<WorkspaceTab, (INotifyPropertyChanged Source, PropertyChangedEventHandler Handler)> _propertyHandlers = [];
    private IList? _items;
    private INotifyCollectionChanged? _notifications;
    private bool _syncingItems;
    private bool _syncingManager;
    private bool _disposed;

    public WorkspaceItemsSourceBridge(TabManager manager, IWorkspaceTabItemAdapter adapter)
    {
        _manager = manager ?? throw new ArgumentNullException(nameof(manager));
        _adapter = adapter ?? throw new ArgumentNullException(nameof(adapter));
    }

    public event EventHandler<Exception>? SynchronizationFailed;

    public bool TryGetItem(WorkspaceTab tab, out object? item) =>
        _itemsByTab.TryGetValue(tab, out item);

    public WorkspaceTab? FindTab(object item)
    {
        foreach (var pair in _itemsByTab)
        {
            if (ItemsEqual(pair.Value, item))
                return pair.Key;
        }

        return null;
    }

    public void Attach(IEnumerable source)
    {
        ArgumentNullException.ThrowIfNull(source);
        if (source is not IList list || list.IsReadOnly || list.IsFixedSize)
            throw new ArgumentException("ItemsSource must implement a mutable IList.", nameof(source));
        if (source is not INotifyCollectionChanged notifications)
            throw new ArgumentException("ItemsSource must also implement INotifyCollectionChanged.", nameof(source));

        _items = list;
        _notifications = notifications;

        foreach (var tab in _manager.Tabs)
            _itemsByTab[tab] = GetItem(tab);

        ReconcileFromItems();
        _notifications.CollectionChanged += OnCollectionChanged;
        _manager.TabAdded += OnManagerTabAdded;
        _manager.TabRemoved += OnManagerTabRemoved;
        _manager.TabOrderChanged += OnManagerTabOrderChanged;
        RefreshPropertySubscriptions();
    }

    private void OnCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (_syncingItems || _disposed)
            return;

        try
        {
            ReconcileFromItems();
        }
        catch (Exception exception)
        {
            RestoreItemsFromManager();
            SynchronizationFailed?.Invoke(this, exception);
        }
    }

    private void ReconcileFromItems()
    {
        if (_items is null)
            return;

        var desiredItems = new List<object>(_items.Count);
        foreach (var candidate in _items)
        {
            if (candidate is null)
                throw new InvalidOperationException("ItemsSource cannot contain null items.");
            desiredItems.Add(candidate);
        }

        var currentPairs = _manager.Tabs
            .Select(tab => new ItemTabPair(tab, _itemsByTab.TryGetValue(tab, out var item) ? item : GetItem(tab)))
            .ToList();

        var usedTabs = new HashSet<WorkspaceTab>();
        var desiredPairs = new List<ItemTabPair>(desiredItems.Count);
        foreach (var item in desiredItems)
        {
            var existing = currentPairs.FirstOrDefault(pair =>
                !usedTabs.Contains(pair.Tab) && ItemsEqual(pair.Item, item));

            if (existing is not null)
            {
                usedTabs.Add(existing.Tab);
                desiredPairs.Add(new ItemTabPair(existing.Tab, item));
            }
            else
            {
                var tab = _adapter.CreateTab(item) ??
                    throw new InvalidOperationException("The item adapter returned a null WorkspaceTab.");
                desiredPairs.Add(new ItemTabPair(tab, item));
            }
        }

        var duplicateId = desiredPairs
            .GroupBy(pair => pair.Tab.Id, StringComparer.Ordinal)
            .FirstOrDefault(group => group.Count() > 1);
        if (duplicateId is not null)
            throw new InvalidOperationException($"ItemsSource maps more than one item to tab id '{duplicateId.Key}'.");

        var foundUnpinned = false;
        foreach (var pair in desiredPairs)
        {
            if (!pair.Tab.IsPinned)
                foundUnpinned = true;
            else if (foundUnpinned)
                throw new InvalidOperationException("Pinned items must precede unpinned items in ItemsSource.");
        }

        var desiredTabs = new HashSet<WorkspaceTab>(desiredPairs.Select(pair => pair.Tab));
        var removedTabs = _manager.Tabs.Where(tab => !desiredTabs.Contains(tab)).ToArray();
        var blockedTab = removedTabs.FirstOrDefault(tab => !tab.CanClose || tab.HasUnsavedChanges);
        if (blockedTab is not null)
            throw new InvalidOperationException(
                $"ItemsSource cannot remove tab '{blockedTab.Id}' while it is non-closable or has unsaved changes. Close it through the workspace first.");

        _syncingManager = true;
        try
        {
            foreach (var tab in removedTabs)
            {
                if (!_manager.Remove(tab.Id))
                    throw new InvalidOperationException($"Tab '{tab.Id}' could not be removed from the workspace.");
            }

            for (var desiredIndex = 0; desiredIndex < desiredPairs.Count; desiredIndex++)
            {
                var tab = desiredPairs[desiredIndex].Tab;
                var currentIndex = IndexOf(_manager.Tabs, tab);
                if (currentIndex < 0)
                {
                    _itemsByTab[tab] = desiredPairs[desiredIndex].Item;
                    _manager.Add(tab, desiredIndex, activate: false);
                }
                else if (currentIndex != desiredIndex)
                {
                    _manager.Move(tab.Id, desiredIndex);
                }
            }

            _itemsByTab.Clear();
            foreach (var pair in desiredPairs)
                _itemsByTab[pair.Tab] = pair.Item;
        }
        finally
        {
            _syncingManager = false;
        }

        RefreshPropertySubscriptions();
    }

    private void OnManagerTabAdded(object? sender, WorkspaceTab tab)
    {
        if (_syncingManager || _disposed || _items is null)
            return;

        try
        {
            var item = GetItem(tab);
            _itemsByTab[tab] = item;
            _syncingItems = true;
            _items.Insert(Math.Clamp(IndexOf(_manager.Tabs, tab), 0, _items.Count), item);
            _syncingItems = false;
            SubscribeToItem(tab, item);
        }
        catch (Exception exception)
        {
            _syncingItems = false;
            SynchronizationFailed?.Invoke(this, exception);
        }
    }

    private void OnManagerTabRemoved(object? sender, WorkspaceTab tab)
    {
        if (_syncingManager || _disposed || _items is null)
            return;

        if (!_itemsByTab.TryGetValue(tab, out var item))
            return;

        UnsubscribeFromItem(tab);
        _itemsByTab.Remove(tab);
        _syncingItems = true;
        try
        {
            var index = FindItemIndex(_items, item);
            if (index >= 0)
                _items.RemoveAt(index);
        }
        finally
        {
            _syncingItems = false;
        }
    }

    private void OnManagerTabOrderChanged(object? sender, EventArgs e)
    {
        if (_syncingManager || _disposed || _items is null)
            return;

        try
        {
            SynchronizeItemsToManagerOrder();
        }
        catch (Exception exception)
        {
            SynchronizationFailed?.Invoke(this, exception);
        }
    }

    private void SynchronizeItemsToManagerOrder()
    {
        if (_items is null)
            return;

        var desired = _manager.Tabs.Select(tab =>
        {
            if (!_itemsByTab.TryGetValue(tab, out var item))
            {
                item = GetItem(tab);
                _itemsByTab[tab] = item;
            }
            return item;
        }).ToArray();

        _syncingItems = true;
        try
        {
            for (var index = 0; index < desired.Length; index++)
            {
                if (index < _items.Count && _items[index] is { } currentItem && ItemsEqual(currentItem, desired[index]))
                    continue;

                var existingIndex = FindItemIndex(_items, desired[index], index + 1);
                if (existingIndex >= 0)
                {
                    var item = _items[existingIndex];
                    _items.RemoveAt(existingIndex);
                    _items.Insert(index, item);
                }
                else
                {
                    _items.Insert(index, desired[index]);
                }
            }

            while (_items.Count > desired.Length)
                _items.RemoveAt(_items.Count - 1);
        }
        finally
        {
            _syncingItems = false;
        }
    }

    private void RestoreItemsFromManager()
    {
        if (_items is null || _disposed)
            return;

        try
        {
            _itemsByTab.Clear();
            foreach (var tab in _manager.Tabs)
                _itemsByTab[tab] = GetItem(tab);
            SynchronizeItemsToManagerOrder();
            RefreshPropertySubscriptions();
        }
        catch (Exception exception)
        {
            SynchronizationFailed?.Invoke(this, exception);
        }
    }

    private void RefreshPropertySubscriptions()
    {
        foreach (var tab in _propertyHandlers.Keys.ToArray())
            UnsubscribeFromItem(tab);

        foreach (var pair in _itemsByTab)
            SubscribeToItem(pair.Key, pair.Value);
    }

    private void SubscribeToItem(WorkspaceTab tab, object item)
    {
        if (item is not INotifyPropertyChanged notifying || _propertyHandlers.ContainsKey(tab))
            return;

        PropertyChangedEventHandler handler = (_, args) =>
        {
            if (_disposed || !_manager.Tabs.Contains(tab))
                return;

            try
            {
                _adapter.UpdateTab(item, tab, args.PropertyName);
            }
            catch (Exception exception)
            {
                SynchronizationFailed?.Invoke(this, exception);
            }
        };

        _propertyHandlers.Add(tab, (notifying, handler));
        notifying.PropertyChanged += handler;
    }

    private void UnsubscribeFromItem(WorkspaceTab tab)
    {
        if (!_propertyHandlers.Remove(tab, out var subscription))
            return;

        subscription.Source.PropertyChanged -= subscription.Handler;
    }

    private object GetItem(WorkspaceTab tab) =>
        _adapter.GetItem(tab) ??
        throw new InvalidOperationException($"The item adapter returned null for tab '{tab.Id}'.");

    private static int IndexOf(IReadOnlyList<WorkspaceTab> tabs, WorkspaceTab target)
    {
        for (var index = 0; index < tabs.Count; index++)
        {
            if (ReferenceEquals(tabs[index], target))
                return index;
        }
        return -1;
    }

    private static int FindItemIndex(IList items, object target, int startIndex = 0)
    {
        for (var index = startIndex; index < items.Count; index++)
        {
            if (items[index] is { } candidate && ItemsEqual(candidate, target))
                return index;
        }
        return -1;
    }

    internal static bool ItemsEqual(object left, object right) =>
        ReferenceEquals(left, right) ||
        (left.GetType().IsValueType || left is string) && left.Equals(right);

    public void Dispose()
    {
        if (_disposed)
            return;
        _disposed = true;

        if (_notifications is not null)
            _notifications.CollectionChanged -= OnCollectionChanged;
        _manager.TabAdded -= OnManagerTabAdded;
        _manager.TabRemoved -= OnManagerTabRemoved;
        _manager.TabOrderChanged -= OnManagerTabOrderChanged;

        foreach (var tab in _propertyHandlers.Keys.ToArray())
            UnsubscribeFromItem(tab);

        _items = null;
        _notifications = null;
        _itemsByTab.Clear();
    }

    private sealed record ItemTabPair(WorkspaceTab Tab, object Item);
}
