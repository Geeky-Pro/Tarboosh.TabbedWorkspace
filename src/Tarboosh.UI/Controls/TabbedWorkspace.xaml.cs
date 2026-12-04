using System;
using System.Collections;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using Tarboosh.TabbedWorkspace;
using Tarboosh.TabbedWorkspace.Models;
using Tarboosh.UI.Adapters;

namespace Tarboosh.UI.Controls;

/// <summary>
/// Embeddable browser-style tab workspace for an existing WPF application window.
/// The control composes the existing tab strip and presents the active tab's logical state.
/// </summary>
public partial class TabbedWorkspace : UserControl
{
    private bool _updatingSelection;
    private WorkspaceItemsSourceBridge? _itemsSourceBridge;

    public TabbedWorkspace()
    {
        InitializeComponent();
        PART_TabStrip.ConfirmUnsavedChangesAsync = ConfirmUnsavedChangesAsync;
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

    /// <summary>Consumer-owned observable collection adapted into the Core tab manager.</summary>
    public IEnumerable? ItemsSource
    {
        get => (IEnumerable?)GetValue(ItemsSourceProperty);
        set => SetValue(ItemsSourceProperty, value);
    }

    public static readonly DependencyProperty ItemsSourceProperty =
        DependencyProperty.Register(nameof(ItemsSource), typeof(IEnumerable), typeof(TabbedWorkspace),
            new FrameworkPropertyMetadata(null, OnItemsSourceChanged));

    /// <summary>Maps application items to and from logical workspace tab descriptors.</summary>
    public IWorkspaceTabItemAdapter ItemAdapter
    {
        get => (IWorkspaceTabItemAdapter)GetValue(ItemAdapterProperty);
        set => SetValue(ItemAdapterProperty, value);
    }

    public static readonly DependencyProperty ItemAdapterProperty =
        DependencyProperty.Register(nameof(ItemAdapter), typeof(IWorkspaceTabItemAdapter), typeof(TabbedWorkspace),
            new FrameworkPropertyMetadata(WorkspaceTabItemAdapter.Instance, OnItemAdapterChanged));

    /// <summary>Template for the tab header content. The built-in TabHeader container and its interactions remain active.</summary>
    public DataTemplate? ItemTemplate
    {
        get => (DataTemplate?)GetValue(ItemTemplateProperty);
        set => SetValue(ItemTemplateProperty, value);
    }

    public static readonly DependencyProperty ItemTemplateProperty =
        DependencyProperty.Register(nameof(ItemTemplate), typeof(DataTemplate), typeof(TabbedWorkspace));

    public DataTemplateSelector? ItemTemplateSelector
    {
        get => (DataTemplateSelector?)GetValue(ItemTemplateSelectorProperty);
        set => SetValue(ItemTemplateSelectorProperty, value);
    }

    public static readonly DependencyProperty ItemTemplateSelectorProperty =
        DependencyProperty.Register(nameof(ItemTemplateSelector), typeof(DataTemplateSelector), typeof(TabbedWorkspace));

    /// <summary>Style applied to each built-in TabHeader container.</summary>
    public Style? ItemContainerStyle
    {
        get => (Style?)GetValue(ItemContainerStyleProperty);
        set => SetValue(ItemContainerStyleProperty, value);
    }

    public static readonly DependencyProperty ItemContainerStyleProperty =
        DependencyProperty.Register(nameof(ItemContainerStyle), typeof(Style), typeof(TabbedWorkspace));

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

    /// <summary>Host callback used when a tab with unsaved changes is closed.</summary>
    public Func<WorkspaceTab, CancellationToken, ValueTask<bool>>? ConfirmUnsavedChangesAsync
    {
        get => (Func<WorkspaceTab, CancellationToken, ValueTask<bool>>?)GetValue(ConfirmUnsavedChangesAsyncProperty);
        set => SetValue(ConfirmUnsavedChangesAsyncProperty, value);
    }

    public static readonly DependencyProperty ConfirmUnsavedChangesAsyncProperty =
        DependencyProperty.Register(nameof(ConfirmUnsavedChangesAsync),
            typeof(Func<WorkspaceTab, CancellationToken, ValueTask<bool>>), typeof(TabbedWorkspace),
            new PropertyMetadata(null, OnConfirmUnsavedChangesAsyncChanged));

    /// <summary>Closes a tab through the Core close guard and mirrors a successful close to ItemsSource.</summary>
    public ValueTask<bool> CloseTabAsync(string tabId, CancellationToken cancellationToken = default) =>
        Manager.CloseAsync(tabId, ConfirmUnsavedChangesAsync, cancellationToken);

    private static void OnConfirmUnsavedChangesAsyncChanged(
        DependencyObject dependencyObject,
        DependencyPropertyChangedEventArgs e)
    {
        var control = (TabbedWorkspace)dependencyObject;
        control.PART_TabStrip.ConfirmUnsavedChangesAsync =
            e.NewValue as Func<WorkspaceTab, CancellationToken, ValueTask<bool>>;
    }

    public event EventHandler? NewTabRequested;
    public event EventHandler<WorkspaceTab>? TabActivated;
    public event EventHandler<Exception>? CloseFailed;
    public event EventHandler<Exception>? ItemsSourceSynchronizationFailed;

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

        control.RebuildItemsSourceBridge();
    }

    private static void OnItemsSourceChanged(DependencyObject dependencyObject, DependencyPropertyChangedEventArgs e) =>
        ((TabbedWorkspace)dependencyObject).RebuildItemsSourceBridge();

    private static void OnItemAdapterChanged(DependencyObject dependencyObject, DependencyPropertyChangedEventArgs e) =>
        ((TabbedWorkspace)dependencyObject).RebuildItemsSourceBridge();

    private void RebuildItemsSourceBridge()
    {
        _itemsSourceBridge?.Dispose();
        _itemsSourceBridge = null;

        if (ItemsSource is null || Manager is null)
            return;

        var bridge = new WorkspaceItemsSourceBridge(Manager, ItemAdapter);
        bridge.SynchronizationFailed += ItemsSourceBridge_SynchronizationFailed;
        try
        {
            bridge.Attach(ItemsSource);
            _itemsSourceBridge = bridge;
        }
        catch
        {
            bridge.SynchronizationFailed -= ItemsSourceBridge_SynchronizationFailed;
            bridge.Dispose();
            throw;
        }
    }

    private void ItemsSourceBridge_SynchronizationFailed(object? sender, Exception exception) =>
        ItemsSourceSynchronizationFailed?.Invoke(this, exception);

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
