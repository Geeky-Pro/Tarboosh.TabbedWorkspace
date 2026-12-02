using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Tarboosh.TabbedWorkspace;
using Tarboosh.TabbedWorkspace.Models;

namespace Tarboosh.UI.Controls;

/// <summary>Browser-style horizontal tab strip backed by the framework-independent TabManager.</summary>
public partial class TabStrip : UserControl
{
    private readonly ObservableCollection<WorkspaceTab> _tabs = [];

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

    private static void OnManagerChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var control = (TabStrip)d;
        if (e.OldValue is TabManager oldManager)
        {
            oldManager.TabAdded -= control.OnTabAdded;
            oldManager.TabRemoved -= control.OnTabRemoved;
        }

        control._tabs.Clear();
        if (e.NewValue is not TabManager manager)
            return;

        foreach (var tab in manager.Tabs)
            control._tabs.Add(tab);

        manager.TabAdded += control.OnTabAdded;
        manager.TabRemoved += control.OnTabRemoved;
    }

    private void OnTabAdded(object? sender, WorkspaceTab tab) => Dispatcher.Invoke(() => _tabs.Add(tab));
    private void OnTabRemoved(object? sender, WorkspaceTab tab) => Dispatcher.Invoke(() => _tabs.Remove(tab));

    private void TabHeader_ActivateRequested(object sender, RoutedEventArgs e)
    {
        if (sender is TabHeader { Tab: { } tab } && Manager?.Activate(tab.Id) == true)
            TabActivated?.Invoke(this, tab);
    }

    private void TabHeader_CloseRequested(object sender, RoutedEventArgs e)
    {
        if (sender is TabHeader { Tab: { CanClose: true } tab })
            Manager?.Remove(tab.Id);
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

    private void NewTab_Click(object sender, RoutedEventArgs e) => NewTabRequested?.Invoke(this, EventArgs.Empty);
}