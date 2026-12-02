using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Tarboosh.TabbedWorkspace;
using Tarboosh.TabbedWorkspace.Models;

namespace Tarboosh.UI.Controls;

/// <summary>Browser-style horizontal tab strip backed by the framework-independent TabManager.</summary>
public partial class TabStrip : UserControl
{
    private readonly ObservableCollection<WorkspaceTab> _tabs = [];
    private readonly HashSet<string> _closingTabs = [];

    public TabStrip()
    {
        InitializeComponent();
    }

    public ObservableCollection<WorkspaceTab> Tabs => _tabs;

    public TabManager? Manager
    {
        get => (TabManager?)GetValue(ManagerProperty);
        set => SetValue(ManagerProperty, value);
    }

    public static readonly DependencyProperty ManagerProperty =
        DependencyProperty.Register(nameof(Manager), typeof(TabManager), typeof(TabStrip),
            new PropertyMetadata(null, OnManagerChanged));

    public event EventHandler? NewTabRequested;
    public event EventHandler<WorkspaceTab>? TabActivated;
    public event EventHandler<Exception>? CloseFailed;

    public Func<WorkspaceTab, CancellationToken, ValueTask<bool>>? ConfirmUnsavedChangesAsync { get; set; }

    private static void OnManagerChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var control = (TabStrip)d;
        if (e.OldValue is TabManager oldManager)
        {
            oldManager.TabAdded -= control.OnTabAdded;
            oldManager.TabRemoved -= control.OnTabRemoved;
            oldManager.TabOrderChanged -= control.OnTabOrderChanged;
        }

        control._tabs.Clear();
        if (e.NewValue is not TabManager manager)
            return;

        foreach (var tab in manager.Tabs)
            control._tabs.Add(tab);

        manager.TabAdded += control.OnTabAdded;
        manager.TabRemoved += control.OnTabRemoved;
        manager.TabOrderChanged += control.OnTabOrderChanged;
    }

    private void OnTabAdded(object? sender, WorkspaceTab tab) => Dispatcher.Invoke(() => _tabs.Add(tab));
    private void OnTabRemoved(object? sender, WorkspaceTab tab) => Dispatcher.Invoke(() => _tabs.Remove(tab));

    private void OnTabOrderChanged(object? sender, EventArgs e) => Dispatcher.Invoke(SynchronizeTabOrder);

    private void SynchronizeTabOrder()
    {
        if (Manager is null)
            return;

        _tabs.Clear();
        foreach (var tab in Manager.Tabs)
            _tabs.Add(tab);
    }

    private void TabHeader_ActivateRequested(object sender, RoutedEventArgs e)
    {
        if (sender is TabHeader { Tab: { } tab } && Manager?.Activate(tab.Id) == true)
            TabActivated?.Invoke(this, tab);
    }

    private async void TabHeader_CloseRequested(object sender, RoutedEventArgs e)
    {
        if (sender is TabHeader { Tab: { } tab })
            await TryCloseTabAsync(tab);
    }

    private async Task TryCloseTabAsync(WorkspaceTab tab)
    {
        if (Manager is null || !tab.CanClose || !_closingTabs.Add(tab.Id))
            return;

        try
        {
            await Manager.CloseAsync(tab.Id, ConfirmUnsavedChangesAsync);
        }
        catch (Exception exception)
        {
            CloseFailed?.Invoke(this, exception);
        }
        finally
        {
            _closingTabs.Remove(tab.Id);
        }
    }

    private void Overflow_Click(object sender, RoutedEventArgs e)
    {
        if (Manager is null || Manager.Tabs.Count == 0)
            return;

        var menu = new ContextMenu();
        foreach (var tab in Manager.Tabs)
        {
            var item = new MenuItem
            {
                Header = tab.Title,
                Tag = tab.Id,
                IsCheckable = true,
                IsChecked = ReferenceEquals(tab, Manager.ActiveTab)
            };
            item.Click += OverflowTab_Click;
            menu.Items.Add(item);
        }

        OverflowButton.ContextMenu = menu;
        menu.PlacementTarget = OverflowButton;
        menu.Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom;
        menu.IsOpen = true;
    }

    private void OverflowTab_Click(object sender, RoutedEventArgs e)
    {
        if (sender is MenuItem { Tag: string id } && Manager?.Activate(id) == true)
        {
            var tab = Manager.Tabs.FirstOrDefault(x => x.Id == id);
            if (tab is not null)
                TabActivated?.Invoke(this, tab);
        }
    }

    private async void TabStrip_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (Manager is null || Manager.Tabs.Count == 0 || (Keyboard.Modifiers & ModifierKeys.Control) == 0)
            return;

        var tabs = Manager.Tabs;
        var activeIndex = ActiveIndex();
        if (e.Key == Key.Tab)
        {
            var offset = (Keyboard.Modifiers & ModifierKeys.Shift) != 0 ? -1 : 1;
            ActivateAt((activeIndex + offset + tabs.Count) % tabs.Count);
            e.Handled = true;
        }
        else if (e.Key == Key.W)
        {
            if (Manager.ActiveTab is { CanClose: true } active)
                await TryCloseTabAsync(active);
            e.Handled = true;
        }
        else if (e.Key == Key.T)
        {
            NewTabRequested?.Invoke(this, EventArgs.Empty);
            e.Handled = true;
        }
        else if ((int)e.Key >= (int)Key.D1 && (int)e.Key <= (int)Key.D8)
        {
            ActivateAt((int)e.Key - (int)Key.D1);
            e.Handled = true;
        }
        else if (e.Key == Key.D9)
        {
            ActivateAt(tabs.Count - 1);
            e.Handled = true;
        }
    }

    private void TabStrip_MouseWheel(object sender, MouseWheelEventArgs e)
    {
        if (Manager is null || Manager.Tabs.Count < 2)
            return;

        var offset = e.Delta > 0 ? -1 : 1;
        ActivateAt((ActiveIndex() + offset + Manager.Tabs.Count) % Manager.Tabs.Count);
        e.Handled = true;
    }

    private int ActiveIndex()
    {
        if (Manager?.ActiveTab is null)
            return 0;
        var index = Array.FindIndex(Manager.Tabs.ToArray(), tab => ReferenceEquals(tab, Manager.ActiveTab));
        return index < 0 ? 0 : index;
    }

    private void ActivateAt(int index)
    {
        if (Manager is null || index < 0 || index >= Manager.Tabs.Count)
            return;

        var tab = Manager.Tabs[index];
        if (Manager.Activate(tab.Id))
            TabActivated?.Invoke(this, tab);
    }

    private void NewTab_Click(object sender, RoutedEventArgs e) => NewTabRequested?.Invoke(this, EventArgs.Empty);
}