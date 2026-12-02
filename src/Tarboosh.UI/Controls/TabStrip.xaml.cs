using System;
using System.Collections.ObjectModel;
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
        DataContext = this;
    }

    public ObservableCollection<WorkspaceTab> Tabs => _tabs;

    public string? ActiveTabId => Manager?.ActiveTab?.Id;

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
            oldManager.ActiveTabChanged -= control.OnActiveTabChanged;
        }

        control._tabs.Clear();
        if (e.NewValue is not TabManager manager)
            return;

        foreach (var tab in manager.Tabs)
            control._tabs.Add(tab);

        manager.TabAdded += control.OnTabAdded;
        manager.TabRemoved += control.OnTabRemoved;
        manager.ActiveTabChanged += control.OnActiveTabChanged;
    }

    private void OnTabAdded(object? sender, WorkspaceTab tab) => Dispatcher.Invoke(() => _tabs.Add(tab));
    private void OnTabRemoved(object? sender, WorkspaceTab tab) => Dispatcher.Invoke(() => _tabs.Remove(tab));
    private void OnActiveTabChanged(object? sender, WorkspaceTab? tab) => Dispatcher.Invoke(() => { InvalidateVisual(); });

    private void Tab_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string id } && Manager?.Activate(id) == true)
        {
            var tab = Manager.Tabs.FirstOrDefault(x => x.Id == id);
            if (tab is not null)
                TabActivated?.Invoke(this, tab);
        }
    }

    private void CloseTab_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string id } && Manager?.Tabs.FirstOrDefault(x => x.Id == id) is { CanClose: true })
            Manager.Remove(id);
    }

    private void NewTab_Click(object sender, RoutedEventArgs e) => NewTabRequested?.Invoke(this, EventArgs.Empty);
}