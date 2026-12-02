using System.Windows;
using System.Windows.Controls;
using Tarboosh.TabbedWorkspace;
using Tarboosh.TabbedWorkspace.Models;

namespace Tarboosh.UI.Controls;

/// <summary>Visual header for one logical workspace tab.</summary>
public partial class TabHeader : UserControl
{
    public TabHeader()
    {
        InitializeComponent();
        ContextMenu = BuildContextMenu();
        ContextMenuOpening += (_, _) => RefreshContextMenu();
    }

    public WorkspaceTab? Tab
    {
        get => (WorkspaceTab?)GetValue(TabProperty);
        set => SetValue(TabProperty, value);
    }

    public static readonly DependencyProperty TabProperty =
        DependencyProperty.Register(nameof(Tab), typeof(WorkspaceTab), typeof(TabHeader),
            new PropertyMetadata(null, OnTabChanged));

    private static void OnTabChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((TabHeader)d).UpdateActiveState();

    public TabManager? Manager
    {
        get => (TabManager?)GetValue(ManagerProperty);
        set => SetValue(ManagerProperty, value);
    }

    public static readonly DependencyProperty ManagerProperty =
        DependencyProperty.Register(nameof(Manager), typeof(TabManager), typeof(TabHeader),
            new PropertyMetadata(null, OnManagerChanged));

    public bool IsActive
    {
        get => (bool)GetValue(IsActiveProperty);
        private set => SetValue(IsActivePropertyKey, value);
    }

    private static readonly DependencyPropertyKey IsActivePropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(IsActive), typeof(bool), typeof(TabHeader),
            new PropertyMetadata(false));

    public static readonly DependencyProperty IsActiveProperty = IsActivePropertyKey.DependencyProperty;

    public event RoutedEventHandler? ActivateRequested;
    public event RoutedEventHandler? CloseRequested;

    private static void OnManagerChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var header = (TabHeader)d;
        if (e.OldValue is TabManager oldManager)
            oldManager.ActiveTabChanged -= header.OnActiveTabChanged;
        if (e.NewValue is TabManager newManager)
            newManager.ActiveTabChanged += header.OnActiveTabChanged;
        header.UpdateActiveState();
    }

    private void OnActiveTabChanged(object? sender, WorkspaceTab? tab) => Dispatcher.Invoke(UpdateActiveState);

    private void UpdateActiveState() => IsActive = Tab is not null && ReferenceEquals(Manager?.ActiveTab, Tab);

    private void Activate_Click(object sender, RoutedEventArgs e) => ActivateRequested?.Invoke(this, new RoutedEventArgs());

    private void Close_Click(object sender, RoutedEventArgs e)
    {
        if (Tab is { CanClose: true })
            CloseRequested?.Invoke(this, new RoutedEventArgs());
    }

    private ContextMenu BuildContextMenu()
    {
        var menu = new ContextMenu();
        var activate = new MenuItem { Header = "Activate" };
        activate.Click += (_, _) => ActivateRequested?.Invoke(this, new RoutedEventArgs());
        var pin = new MenuItem { Header = "Pin tab" };
        pin.Click += (_, _) =>
        {
            if (Tab is { } tab)
                Manager?.SetPinned(tab.Id, !tab.IsPinned);
            RefreshContextMenu();
        };
        var close = new MenuItem { Header = "Close tab" };
        close.Click += (_, _) => Close_Click(this, new RoutedEventArgs());
        menu.Items.Add(activate);
        menu.Items.Add(pin);
        menu.Items.Add(new Separator());
        menu.Items.Add(close);
        return menu;
    }

    private void RefreshContextMenu()
    {
        if (ContextMenu?.Items.Count >= 4 && ContextMenu.Items[1] is MenuItem pin && Tab is { } tab)
        {
            pin.Header = tab.IsPinned ? "Unpin tab" : "Pin tab";
            ((MenuItem)ContextMenu.Items[3]).IsEnabled = tab.CanClose;
        }
    }
}