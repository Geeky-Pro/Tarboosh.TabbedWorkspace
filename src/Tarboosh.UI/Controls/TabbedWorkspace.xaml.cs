using System;
using System.Windows;
using System.Windows.Controls;
using Tarboosh.TabbedWorkspace;
using Tarboosh.TabbedWorkspace.Models;

namespace Tarboosh.UI.Controls;

/// <summary>
/// Embeddable browser-style tab workspace for an existing WPF application window.
/// The control composes the existing tab strip and presents the active tab's logical state.
/// </summary>
public partial class TabbedWorkspace : UserControl
{
    private bool _updatingSelection;

    public TabbedWorkspace()
    {
        InitializeComponent();
        SetCurrentValue(ManagerProperty, new TabManager());
    }

    /// <summary>Logical tab manager. The supplied manager remains the source of truth for tab state.</summary>
    public TabManager Manager
    {
        get => (TabManager)GetValue(ManagerProperty);
        set => SetValue(ManagerProperty, value);
    }

    public static readonly DependencyProperty ManagerProperty =
        DependencyProperty.Register(
            nameof(Manager),
            typeof(TabManager),
            typeof(TabbedWorkspace),
            new FrameworkPropertyMetadata(null, OnManagerChanged));

    /// <summary>The active logical tab. Supports two-way binding.</summary>
    public WorkspaceTab? SelectedItem
    {
        get => (WorkspaceTab?)GetValue(SelectedItemProperty);
        set => SetValue(SelectedItemProperty, value);
    }

    public static readonly DependencyProperty SelectedItemProperty =
        DependencyProperty.Register(
            nameof(SelectedItem),
            typeof(WorkspaceTab),
            typeof(TabbedWorkspace),
            new FrameworkPropertyMetadata(
                null,
                FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                OnSelectedItemChanged));

    /// <summary>The zero-based index of the active tab, or -1 when no tab is active.</summary>
    public int SelectedIndex
    {
        get => (int)GetValue(SelectedIndexProperty);
        set => SetValue(SelectedIndexProperty, value);
    }

    public static readonly DependencyProperty SelectedIndexProperty =
        DependencyProperty.Register(
            nameof(SelectedIndex),
            typeof(int),
            typeof(TabbedWorkspace),
            new FrameworkPropertyMetadata(
                -1,
                FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                OnSelectedIndexChanged));

    /// <summary>Template used to present the active tab's State object.</summary>
    public DataTemplate? ActiveContentTemplate
    {
        get => (DataTemplate?)GetValue(ActiveContentTemplateProperty);
        set => SetValue(ActiveContentTemplateProperty, value);
    }

    public static readonly DependencyProperty ActiveContentTemplateProperty =
        DependencyProperty.Register(nameof(ActiveContentTemplate), typeof(DataTemplate), typeof(TabbedWorkspace));

    /// <summary>Selector used to choose a template for the active tab's State object.</summary>
    public DataTemplateSelector? ActiveContentTemplateSelector
    {
        get => (DataTemplateSelector?)GetValue(ActiveContentTemplateSelectorProperty);
        set => SetValue(ActiveContentTemplateSelectorProperty, value);
    }

    public static readonly DependencyProperty ActiveContentTemplateSelectorProperty =
        DependencyProperty.Register(nameof(ActiveContentTemplateSelector), typeof(DataTemplateSelector), typeof(TabbedWorkspace));

    public string? WorkspaceWindowId
    {
        get => (string?)GetValue(WorkspaceWindowIdProperty);
        set => SetValue(WorkspaceWindowIdProperty, value);
    }

    public static readonly DependencyProperty WorkspaceWindowIdProperty =
        DependencyProperty.Register(nameof(WorkspaceWindowId), typeof(string), typeof(TabbedWorkspace));

    public FloatingWindowManager? FloatingWindowManager
    {
        get => (FloatingWindowManager?)GetValue(FloatingWindowManagerProperty);
        set => SetValue(FloatingWindowManagerProperty, value);
    }

    public static readonly DependencyProperty FloatingWindowManagerProperty =
        DependencyProperty.Register(nameof(FloatingWindowManager), typeof(FloatingWindowManager), typeof(TabbedWorkspace));

    public bool EnableTearOff
    {
        get => (bool)GetValue(EnableTearOffProperty);
        set => SetValue(EnableTearOffProperty, value);
    }

    public static readonly DependencyProperty EnableTearOffProperty =
        DependencyProperty.Register(nameof(EnableTearOff), typeof(bool), typeof(TabbedWorkspace), new PropertyMetadata(true));

    public bool EnableWindowShortcuts
    {
        get => (bool)GetValue(EnableWindowShortcutsProperty);
        set => SetValue(EnableWindowShortcutsProperty, value);
    }

    public static readonly DependencyProperty EnableWindowShortcutsProperty =
        DependencyProperty.Register(nameof(EnableWindowShortcuts), typeof(bool), typeof(TabbedWorkspace), new PropertyMetadata(true));

    /// <summary>The active tab's State object, presented by the active content template.</summary>
    public object? SelectedContent => GetValue(SelectedContentProperty);

    private static readonly DependencyPropertyKey SelectedContentPropertyKey =
        DependencyProperty.RegisterReadOnly(
            nameof(SelectedContent),
            typeof(object),
            typeof(TabbedWorkspace),
            new PropertyMetadata(null));

    public static readonly DependencyProperty SelectedContentProperty =
        SelectedContentPropertyKey.DependencyProperty;

    public event EventHandler? NewTabRequested;
    public event EventHandler<WorkspaceTab>? TabActivated;
    public event EventHandler<Exception>? CloseFailed;

    private static void OnManagerChanged(DependencyObject dependencyObject, DependencyPropertyChangedEventArgs e)
    {
        var control = (TabbedWorkspace)dependencyObject;
        if (e.OldValue is TabManager oldManager)
        {
            oldManager.ActiveTabChanged -= control.Manager_ActiveTabChanged;
            oldManager.TabOrderChanged -= control.Manager_TabOrderChanged;
        }

        if (e.NewValue is TabManager newManager)
        {
            newManager.ActiveTabChanged += control.Manager_ActiveTabChanged;
            newManager.TabOrderChanged += control.Manager_TabOrderChanged;
            control.SynchronizeSelection(newManager.ActiveTab);
        }
        else
        {
            control.SynchronizeSelection(null);
        }
    }

    private static void OnSelectedItemChanged(DependencyObject dependencyObject, DependencyPropertyChangedEventArgs e)
    {
        var control = (TabbedWorkspace)dependencyObject;
        if (control._updatingSelection || control.Manager is null)
            return;

        var requested = e.NewValue as WorkspaceTab;
        if (requested is null)
        {
            if (control.Manager.ActiveTab is { } active)
                control.Manager.Activate(active.Id);
            return;
        }

        if (control.Manager.Tabs.Contains(requested))
            control.Manager.Activate(requested.Id);
        else
            control.SynchronizeSelection(control.Manager.ActiveTab);
    }

    private static void OnSelectedIndexChanged(DependencyObject dependencyObject, DependencyPropertyChangedEventArgs e)
    {
        var control = (TabbedWorkspace)dependencyObject;
        if (control._updatingSelection || control.Manager is null)
            return;

        var index = (int)e.NewValue;
        if (index >= 0 && index < control.Manager.Tabs.Count)
            control.Manager.Activate(control.Manager.Tabs[index].Id);
        else
            control.SynchronizeSelection(control.Manager.ActiveTab);
    }

    private void Manager_ActiveTabChanged(object? sender, WorkspaceTab? activeTab) =>
        SynchronizeSelection(activeTab);

    private void Manager_TabOrderChanged(object? sender, EventArgs e) =>
        SynchronizeSelection(Manager.ActiveTab);

    private static int GetTabIndex(TabManager manager, WorkspaceTab tab)
    {
        for (var index = 0; index < manager.Tabs.Count; index++)
        {
            if (ReferenceEquals(manager.Tabs[index], tab))
                return index;
        }

        return -1;
    }

    private void SynchronizeSelection(WorkspaceTab? activeTab)
    {
        _updatingSelection = true;
        try
        {
            SetCurrentValue(SelectedItemProperty, activeTab);
            SetCurrentValue(SelectedIndexProperty, activeTab is null ? -1 : GetTabIndex(Manager, activeTab));
            SetValue(SelectedContentPropertyKey, activeTab?.State);
        }
        finally
        {
            _updatingSelection = false;
        }

        GetBindingExpression(SelectedItemProperty)?.UpdateSource();
        GetBindingExpression(SelectedIndexProperty)?.UpdateSource();
    }

    private void TabStrip_NewTabRequested(object? sender, EventArgs e) =>
        NewTabRequested?.Invoke(this, EventArgs.Empty);

    private void TabStrip_TabActivated(object? sender, WorkspaceTab tab) =>
        TabActivated?.Invoke(this, tab);

    private void TabStrip_CloseFailed(object? sender, Exception exception) =>
        CloseFailed?.Invoke(this, exception);
}
