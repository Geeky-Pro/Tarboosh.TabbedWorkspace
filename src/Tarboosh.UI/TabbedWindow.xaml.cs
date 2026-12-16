using System;
using System.Collections;
using System.ComponentModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Threading;
using Tarboosh.TabbedWorkspace;
using Tarboosh.TabbedWorkspace.Models;
using Tarboosh.UI.Adapters;
using Tarboosh.UI.Content;
using Tarboosh.UI.Controls;
using TabbedWorkspaceControl = global::Tarboosh.UI.Controls.TabbedWorkspace;

namespace Tarboosh.UI;

/// <summary>
/// Optional top-level browser-style workspace window. It composes the embeddable workspace control
/// and owns one logical workspace window; the default constructor creates the workspace services.
/// </summary>
public class TabbedWindow : ChromelessWindow
{
    private bool _configuringWorkspace;
    private bool _isPrimaryHost;
    private bool _closeInProgress;
    private bool _allowClose;
    private readonly TabbedWorkspaceControl PART_Workspace = new();
    private bool _synchronizingSelection;
    private bool _selectionSynchronizationHooked;
    private WorkspaceManager _workspaceManager = null!;
    private WorkspaceWindow _workspaceWindow = null!;
    private FloatingWindowManager _floatingWindowManager = null!;

    public TabbedWindow()
    {
        Content = PART_Workspace;
        BindWorkspaceProperties();
        Closing += OnClosing;

        ScreenCatalog = new ScreenCatalog();
        var workspaceManager = new WorkspaceManager();
        var floatingWindowManager = CreateFloatingWindowManager(workspaceManager, this);
        floatingWindowManager.ReservePrimaryOwnership();
        WorkspaceWindow? workspaceWindow = null;
        try
        {
            workspaceWindow = workspaceManager.CreateWindow();
            InitializeWorkspace(workspaceManager, workspaceWindow, floatingWindowManager, isPrimaryHost: true);
        }
        catch
        {
            if (workspaceWindow is not null && workspaceManager.Windows.Contains(workspaceWindow))
                workspaceManager.RemoveWindow(workspaceWindow.Id);
            floatingWindowManager.ReleasePrimaryOwnership();
            throw;
        }
    }

    /// <summary>Creates a top-level host and a new logical window in the supplied workspace manager.</summary>
    public TabbedWindow(WorkspaceManager workspaceManager)
    {
        ArgumentNullException.ThrowIfNull(workspaceManager);
        Content = PART_Workspace;
        BindWorkspaceProperties();
        Closing += OnClosing;

        ScreenCatalog = new ScreenCatalog();
        var floatingWindowManager = CreateFloatingWindowManager(workspaceManager, this);
        floatingWindowManager.ReservePrimaryOwnership();
        WorkspaceWindow? workspaceWindow = null;
        try
        {
            workspaceWindow = workspaceManager.CreateWindow();
            InitializeWorkspace(workspaceManager, workspaceWindow, floatingWindowManager, isPrimaryHost: true);
        }
        catch
        {
            if (workspaceWindow is not null && workspaceManager.Windows.Contains(workspaceWindow))
                workspaceManager.RemoveWindow(workspaceWindow.Id);
            floatingWindowManager.ReleasePrimaryOwnership();
            throw;
        }
    }

    private void BindWorkspaceProperties()
    {
        void Bind(string path, DependencyProperty targetProperty) =>
            BindingOperations.SetBinding(PART_Workspace, targetProperty,
                new Binding(path) { Source = this, Mode = BindingMode.OneWay });

        Bind(nameof(WorkspaceManager), TabbedWorkspaceControl.WorkspaceManagerProperty);
        Bind(nameof(ItemAdapter), TabbedWorkspaceControl.ItemAdapterProperty);
        Bind(nameof(ItemsSource), TabbedWorkspaceControl.ItemsSourceProperty);
        Bind(nameof(ApplicationHeader), TabbedWorkspaceControl.ApplicationHeaderProperty);
        Bind(nameof(ApplicationHeaderTemplate), TabbedWorkspaceControl.ApplicationHeaderTemplateProperty);
        Bind(nameof(ApplicationToolbar), TabbedWorkspaceControl.ApplicationToolbarProperty);
        Bind(nameof(ApplicationToolbarTemplate), TabbedWorkspaceControl.ApplicationToolbarTemplateProperty);
        Bind(nameof(ItemTemplate), TabbedWorkspaceControl.ItemTemplateProperty);
        Bind(nameof(ItemTemplateSelector), TabbedWorkspaceControl.ItemTemplateSelectorProperty);
        Bind(nameof(ItemContainerStyle), TabbedWorkspaceControl.ItemContainerStyleProperty);
        Bind(nameof(ContentResolver), TabbedWorkspaceControl.ContentResolverProperty);
        Bind(nameof(ScreenCatalog), TabbedWorkspaceControl.ScreenCatalogProperty);
        Bind(nameof(ContentCachePolicy), TabbedWorkspaceControl.ContentCachePolicyProperty);
        Bind(nameof(ActiveContentTemplate), TabbedWorkspaceControl.ActiveContentTemplateProperty);
        Bind(nameof(ActiveContentTemplateSelector), TabbedWorkspaceControl.ActiveContentTemplateSelectorProperty);
        Bind(nameof(ConfirmUnsavedChangesAsync), TabbedWorkspaceControl.ConfirmUnsavedChangesAsyncProperty);
        Bind(nameof(NewTabCommand), TabbedWorkspaceControl.NewTabCommandProperty);
        Bind(nameof(ReopenLastClosedCommand), TabbedWorkspaceControl.ReopenLastClosedCommandProperty);
        Bind(nameof(CloseAllTabsCommand), TabbedWorkspaceControl.CloseAllTabsCommandProperty);
        Bind(nameof(EnableTearOff), TabbedWorkspaceControl.EnableTearOffProperty);
        Bind(nameof(EnableWindowShortcuts), TabbedWorkspaceControl.EnableWindowShortcutsProperty);
    }

    /// <summary>The logical workspace manager used by this window. Assigning a manager creates a new logical window in it.</summary>
    public WorkspaceManager WorkspaceManager
    {
        get => (WorkspaceManager)GetValue(WorkspaceManagerProperty);
        set => SetValue(WorkspaceManagerProperty, value);
    }

    public static readonly DependencyProperty WorkspaceManagerProperty =
        DependencyProperty.Register(nameof(WorkspaceManager), typeof(WorkspaceManager), typeof(TabbedWindow),
            new PropertyMetadata(null, OnWorkspaceManagerChanged));

    /// <summary>Application-level screen definitions shared by this workspace and its floating hosts.</summary>
    public ScreenCatalog ScreenCatalog
    {
        get => (ScreenCatalog)GetValue(ScreenCatalogProperty);
        set => SetValue(ScreenCatalogProperty, value);
    }

    public static readonly DependencyProperty ScreenCatalogProperty =
        DependencyProperty.Register(nameof(ScreenCatalog), typeof(ScreenCatalog), typeof(TabbedWindow),
            new PropertyMetadata(null, OnScreenCatalogChanged));

    /// <summary>Opens a registered screen in this window's logical workspace.</summary>
    public ValueTask<ScreenOpenResult> OpenScreenAsync(
        string screenKey,
        object? parameters = null,
        CancellationToken cancellationToken = default) =>
        PART_Workspace.OpenScreenAsync(screenKey, parameters, cancellationToken);

    /// <summary>The logical workspace window hosted by this WPF window.</summary>
    public WorkspaceWindow WorkspaceWindow => (WorkspaceWindow)GetValue(WorkspaceWindowProperty);

    private static readonly DependencyPropertyKey WorkspaceWindowPropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(WorkspaceWindow), typeof(WorkspaceWindow), typeof(TabbedWindow),
            new PropertyMetadata(null));

    public static readonly DependencyProperty WorkspaceWindowProperty = WorkspaceWindowPropertyKey.DependencyProperty;

    /// <summary>The Core tab manager owned by <see cref="WorkspaceWindow"/>.</summary>
    public TabManager TabManager => WorkspaceWindow.TabManager;

    /// <summary>The composed embeddable workspace control for advanced host-specific configuration.</summary>
    public TabbedWorkspaceControl Workspace => PART_Workspace;

    /// <summary>The floating-window coordinator created for this host.</summary>
    public FloatingWindowManager FloatingWindowManager => _floatingWindowManager;

    /// <summary>Consumer-owned observable collection adapted into the logical tab manager.</summary>
    public IEnumerable? ItemsSource
    {
        get => (IEnumerable?)GetValue(ItemsSourceProperty);
        set => SetValue(ItemsSourceProperty, value);
    }

    public static readonly DependencyProperty ItemsSourceProperty =
        RegisterProperty(nameof(ItemsSource), typeof(IEnumerable));

    /// <summary>Maps consumer items to logical workspace tabs.</summary>
    public IWorkspaceTabItemAdapter ItemAdapter
    {
        get => (IWorkspaceTabItemAdapter)GetValue(ItemAdapterProperty);
        set => SetValue(ItemAdapterProperty, value);
    }

    public static readonly DependencyProperty ItemAdapterProperty =
        RegisterProperty(nameof(ItemAdapter), typeof(IWorkspaceTabItemAdapter), WorkspaceTabItemAdapter.Instance);

    /// <summary>The consumer item represented by the active tab. Supports two-way binding.</summary>
    public object? SelectedItem
    {
        get => GetValue(SelectedItemProperty);
        set => SetValue(SelectedItemProperty, value);
    }

    public static readonly DependencyProperty SelectedItemProperty =
        RegisterTwoWayProperty(nameof(SelectedItem), typeof(object), propertyChanged: OnSelectedItemChanged);

    /// <summary>The active logical tab. Supports two-way binding.</summary>
    public WorkspaceTab? SelectedTab
    {
        get => (WorkspaceTab?)GetValue(SelectedTabProperty);
        set => SetValue(SelectedTabProperty, value);
    }

    public static readonly DependencyProperty SelectedTabProperty =
        RegisterTwoWayProperty(nameof(SelectedTab), typeof(WorkspaceTab), propertyChanged: OnSelectedTabChanged);

    /// <summary>The active tab index, or -1 when no tab is selected. Supports two-way binding.</summary>
    public int SelectedIndex
    {
        get => (int)GetValue(SelectedIndexProperty);
        set => SetValue(SelectedIndexProperty, value);
    }

    public static readonly DependencyProperty SelectedIndexProperty =
        RegisterTwoWayProperty(nameof(SelectedIndex), typeof(int), -1, OnSelectedIndexChanged);

    /// <summary>Application-owned persistent UI placed below TabStrip and above workspace content.</summary>
    public object? ApplicationHeader
    {
        get => GetValue(ApplicationHeaderProperty);
        set => SetValue(ApplicationHeaderProperty, value);
    }

    public static readonly DependencyProperty ApplicationHeaderProperty =
        RegisterProperty(nameof(ApplicationHeader), typeof(object));

    /// <summary>
    /// Optional factory creating a fresh application header for each floating
    /// window, with its event handlers wired. Takes precedence over cloning
    /// <see cref="ApplicationHeader"/>; use it when the header relies on
    /// code-behind Click handlers instead of MVVM commands.
    /// </summary>
    public Func<object?>? FloatingHeaderFactory { get; set; }

    public DataTemplate? ApplicationHeaderTemplate
    {
        get => (DataTemplate?)GetValue(ApplicationHeaderTemplateProperty);
        set => SetValue(ApplicationHeaderTemplateProperty, value);
    }

    public static readonly DependencyProperty ApplicationHeaderTemplateProperty =
        RegisterProperty(nameof(ApplicationHeaderTemplate), typeof(DataTemplate));

    /// <summary>Optional application-owned toolbar placed below the header and above workspace content.</summary>
    public object? ApplicationToolbar
    {
        get => GetValue(ApplicationToolbarProperty);
        set => SetValue(ApplicationToolbarProperty, value);
    }

    public static readonly DependencyProperty ApplicationToolbarProperty =
        RegisterProperty(nameof(ApplicationToolbar), typeof(object));

    public DataTemplate? ApplicationToolbarTemplate
    {
        get => (DataTemplate?)GetValue(ApplicationToolbarTemplateProperty);
        set => SetValue(ApplicationToolbarTemplateProperty, value);
    }

    public static readonly DependencyProperty ApplicationToolbarTemplateProperty =
        RegisterProperty(nameof(ApplicationToolbarTemplate), typeof(DataTemplate));

    /// <summary>Template for content inside each built-in tab header.</summary>
    public DataTemplate? ItemTemplate
    {
        get => (DataTemplate?)GetValue(ItemTemplateProperty);
        set => SetValue(ItemTemplateProperty, value);
    }

    public static readonly DependencyProperty ItemTemplateProperty =
        RegisterProperty(nameof(ItemTemplate), typeof(DataTemplate));

    public DataTemplateSelector? ItemTemplateSelector
    {
        get => (DataTemplateSelector?)GetValue(ItemTemplateSelectorProperty);
        set => SetValue(ItemTemplateSelectorProperty, value);
    }

    public static readonly DependencyProperty ItemTemplateSelectorProperty =
        RegisterProperty(nameof(ItemTemplateSelector), typeof(DataTemplateSelector));

    /// <summary>Style applied to the built-in tab header containers.</summary>
    public Style? ItemContainerStyle
    {
        get => (Style?)GetValue(ItemContainerStyleProperty);
        set => SetValue(ItemContainerStyleProperty, value);
    }

    public static readonly DependencyProperty ItemContainerStyleProperty =
        RegisterProperty(nameof(ItemContainerStyle), typeof(Style));

    /// <summary>Resolves an active logical tab into content owned by this WPF host.</summary>
    public IWorkspaceContentResolver? ContentResolver
    {
        get => (IWorkspaceContentResolver?)GetValue(ContentResolverProperty);
        set => SetValue(ContentResolverProperty, value);
    }

    public static readonly DependencyProperty ContentResolverProperty =
        RegisterProperty(nameof(ContentResolver), typeof(IWorkspaceContentResolver));

    /// <summary>Controls whether resolved content is recreated or cached within this host.</summary>
    public WorkspaceContentCachePolicy ContentCachePolicy
    {
        get => (WorkspaceContentCachePolicy)GetValue(ContentCachePolicyProperty);
        set => SetValue(ContentCachePolicyProperty, value);
    }

    public static readonly DependencyProperty ContentCachePolicyProperty =
        RegisterProperty(nameof(ContentCachePolicy), typeof(WorkspaceContentCachePolicy), WorkspaceContentCachePolicy.None);

    /// <summary>Template used to present resolved active content or the active tab state.</summary>
    public DataTemplate? ActiveContentTemplate
    {
        get => (DataTemplate?)GetValue(ActiveContentTemplateProperty);
        set => SetValue(ActiveContentTemplateProperty, value);
    }

    public static readonly DependencyProperty ActiveContentTemplateProperty =
        RegisterProperty(nameof(ActiveContentTemplate), typeof(DataTemplate));

    public DataTemplateSelector? ActiveContentTemplateSelector
    {
        get => (DataTemplateSelector?)GetValue(ActiveContentTemplateSelectorProperty);
        set => SetValue(ActiveContentTemplateSelectorProperty, value);
    }

    public static readonly DependencyProperty ActiveContentTemplateSelectorProperty =
        RegisterProperty(nameof(ActiveContentTemplateSelector), typeof(DataTemplateSelector));

    /// <summary>Host callback used when a tab with unsaved changes is closed.</summary>
    public Func<WorkspaceTab, CancellationToken, ValueTask<bool>>? ConfirmUnsavedChangesAsync
    {
        get => (Func<WorkspaceTab, CancellationToken, ValueTask<bool>>?)GetValue(ConfirmUnsavedChangesAsyncProperty);
        set => SetValue(ConfirmUnsavedChangesAsyncProperty, value);
    }

    public static readonly DependencyProperty ConfirmUnsavedChangesAsyncProperty =
        RegisterProperty(nameof(ConfirmUnsavedChangesAsync), typeof(Func<WorkspaceTab, CancellationToken, ValueTask<bool>>));

    /// <summary>Optional command invoked by the new-tab button and Ctrl+T.</summary>
    public ICommand? NewTabCommand
    {
        get => (ICommand?)GetValue(NewTabCommandProperty);
        set => SetValue(NewTabCommandProperty, value);
    }

    public static readonly DependencyProperty NewTabCommandProperty =
        RegisterProperty(nameof(NewTabCommand), typeof(ICommand));

    /// <summary>Optional command invoked to reopen the most recently closed tab.</summary>
    public ICommand? ReopenLastClosedCommand
    {
        get => (ICommand?)GetValue(ReopenLastClosedCommandProperty);
        set => SetValue(ReopenLastClosedCommandProperty, value);
    }

    public static readonly DependencyProperty ReopenLastClosedCommandProperty =
        RegisterProperty(nameof(ReopenLastClosedCommand), typeof(ICommand));

    /// <summary>Optional command for the close-all-tabs action.</summary>
    public ICommand? CloseAllTabsCommand
    {
        get => (ICommand?)GetValue(CloseAllTabsCommandProperty);
        set => SetValue(CloseAllTabsCommandProperty, value);
    }

    public static readonly DependencyProperty CloseAllTabsCommandProperty =
        RegisterProperty(nameof(CloseAllTabsCommand), typeof(ICommand));

    public bool EnableTearOff
    {
        get => (bool)GetValue(EnableTearOffProperty);
        set => SetValue(EnableTearOffProperty, value);
    }

    public static readonly DependencyProperty EnableTearOffProperty =
        RegisterProperty(nameof(EnableTearOff), typeof(bool), true);

    public bool EnableWindowShortcuts
    {
        get => (bool)GetValue(EnableWindowShortcutsProperty);
        set => SetValue(EnableWindowShortcutsProperty, value);
    }

    public static readonly DependencyProperty EnableWindowShortcutsProperty =
        RegisterProperty(nameof(EnableWindowShortcuts), typeof(bool), true);

    public event EventHandler<Exception>? WindowCloseFailed;

    private static DependencyProperty RegisterProperty(string name, Type propertyType, object? defaultValue = null) =>
        DependencyProperty.Register(name, propertyType, typeof(TabbedWindow), new PropertyMetadata(defaultValue));

    private static DependencyProperty RegisterTwoWayProperty(
        string name,
        Type propertyType,
        object? defaultValue = null,
        PropertyChangedCallback? propertyChanged = null) =>
        DependencyProperty.Register(name, propertyType, typeof(TabbedWindow),
            new FrameworkPropertyMetadata(defaultValue, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, propertyChanged));

    private static readonly DependencyPropertyDescriptor SelectedItemDescriptor =
        DependencyPropertyDescriptor.FromProperty(TabbedWorkspaceControl.SelectedItemProperty, typeof(TabbedWorkspaceControl))!;
    private static readonly DependencyPropertyDescriptor SelectedTabDescriptor =
        DependencyPropertyDescriptor.FromProperty(TabbedWorkspaceControl.SelectedTabProperty, typeof(TabbedWorkspaceControl))!;
    private static readonly DependencyPropertyDescriptor SelectedIndexDescriptor =
        DependencyPropertyDescriptor.FromProperty(TabbedWorkspaceControl.SelectedIndexProperty, typeof(TabbedWorkspaceControl))!;

    private static void OnSelectedItemChanged(DependencyObject dependencyObject, DependencyPropertyChangedEventArgs e)
    {
        var window = (TabbedWindow)dependencyObject;
        window.ApplySelectionToWorkspace(() =>
            window.PART_Workspace.SetCurrentValue(TabbedWorkspaceControl.SelectedItemProperty, e.NewValue));
    }

    private static void OnSelectedTabChanged(DependencyObject dependencyObject, DependencyPropertyChangedEventArgs e)
    {
        var window = (TabbedWindow)dependencyObject;
        window.ApplySelectionToWorkspace(() =>
            window.PART_Workspace.SetCurrentValue(TabbedWorkspaceControl.SelectedTabProperty, e.NewValue));
    }

    private static void OnSelectedIndexChanged(DependencyObject dependencyObject, DependencyPropertyChangedEventArgs e)
    {
        var window = (TabbedWindow)dependencyObject;
        window.ApplySelectionToWorkspace(() =>
            window.PART_Workspace.SetCurrentValue(TabbedWorkspaceControl.SelectedIndexProperty, e.NewValue));
    }

    private static FloatingWindowManager CreateFloatingWindowManager(
        WorkspaceManager workspaceManager,
        TabbedWindow primaryHost)
    {
        FloatingWindowManager? floatingWindowManager = null;
        floatingWindowManager = new FloatingWindowManager(workspaceManager,
            workspaceWindow =>
            {
                var floating = new TabbedWindow(
                    workspaceManager, workspaceWindow, floatingWindowManager!, primaryHost.ScreenCatalog);
                // Floating hosts inherit the primary host's behaviour so the
                // new-tab button, unsaved-changes guard and application header
                // work in every window, not only the primary one.
                floating.NewTabCommand = primaryHost.NewTabCommand;
                floating.ConfirmUnsavedChangesAsync = primaryHost.ConfirmUnsavedChangesAsync;
                floating.ApplicationHeaderTemplate = primaryHost.ApplicationHeaderTemplate;
                floating.ApplicationHeader = primaryHost.FloatingHeaderFactory?.Invoke() ?? CloneHeader(primaryHost.ApplicationHeader);
                floating.ApplicationToolbarTemplate = primaryHost.ApplicationToolbarTemplate;
                floating.ApplicationToolbar = CloneHeader(primaryHost.ApplicationToolbar);
                return floating;
            });
        return floatingWindowManager;
    }

    private static object? CloneHeader(object? header)
    {
        if (header is null or not FrameworkElement)
            return header;
        try
        {
            // A visual element cannot live in two windows; clone it through
            // XAML so the floating host shows the same header. The clone is
            // a snapshot: bindings freeze to current values and code-behind
            // Click handlers do not transfer. Prefer FloatingHeaderFactory
            // or ApplicationHeaderTemplate with MVVM commands.
            var xaml = System.Windows.Markup.XamlWriter.Save(header);
            return System.Windows.Markup.XamlReader.Parse(xaml);
        }
        catch
        {
            return null;
        }
    }

    private TabbedWindow(
        WorkspaceManager workspaceManager,
        WorkspaceWindow workspaceWindow,
        FloatingWindowManager floatingWindowManager,
        ScreenCatalog screenCatalog)
    {
        Content = PART_Workspace;
        BindWorkspaceProperties();
        Closing += OnClosing;
        SetCurrentValue(ScreenCatalogProperty, screenCatalog);
        InitializeWorkspace(workspaceManager, workspaceWindow, floatingWindowManager,
            isPrimaryHost: false);
    }

    private void InitializeWorkspace(
        WorkspaceManager workspaceManager,
        WorkspaceWindow workspaceWindow,
        FloatingWindowManager floatingWindowManager,
        bool isPrimaryHost)
    {
        if (!workspaceManager.Windows.Contains(workspaceWindow))
            throw new ArgumentException("The logical workspace window is not registered with the supplied manager.", nameof(workspaceWindow));
        if (!ReferenceEquals(floatingWindowManager.Workspace, workspaceManager))
            throw new ArgumentException("The floating-window manager must use the same workspace manager.", nameof(floatingWindowManager));

        _workspaceManager = workspaceManager;
        _workspaceWindow = workspaceWindow;
        _floatingWindowManager = floatingWindowManager;
        _isPrimaryHost = isPrimaryHost;

        _configuringWorkspace = true;
        try
        {
            SetCurrentValue(WorkspaceManagerProperty, workspaceManager);
            SetValue(WorkspaceWindowPropertyKey, workspaceWindow);
        }
        finally
        {
            _configuringWorkspace = false;
        }

        HookWorkspaceSelectionSynchronization();
        PART_Workspace.SetCurrentValue(TabbedWorkspaceControl.WorkspaceManagerProperty, workspaceManager);
        PART_Workspace.Manager = workspaceWindow.TabManager;
        PART_Workspace.SetCurrentValue(TabbedWorkspaceControl.ScreenCatalogProperty, ScreenCatalog);
        PART_Workspace.WorkspaceWindowId = workspaceWindow.Id;
        PART_Workspace.FloatingWindowManager = floatingWindowManager;
        PART_Workspace.ShowWindowChromeControls = true;

        if (isPrimaryHost)
            floatingWindowManager.RegisterPrimaryWindow(workspaceWindow.Id, this);
    }

    private void HookWorkspaceSelectionSynchronization()
    {
        if (_selectionSynchronizationHooked)
            return;

        SelectedItemDescriptor.AddValueChanged(PART_Workspace, OnWorkspaceSelectionChanged);
        SelectedTabDescriptor.AddValueChanged(PART_Workspace, OnWorkspaceSelectionChanged);
        SelectedIndexDescriptor.AddValueChanged(PART_Workspace, OnWorkspaceSelectionChanged);
        Closed += OnWindowClosed;
        _selectionSynchronizationHooked = true;
    }

    private void OnWorkspaceSelectionChanged(object? sender, EventArgs e)
    {
        if (_synchronizingSelection)
            return;

        _synchronizingSelection = true;
        try
        {
            SetCurrentValue(SelectedItemProperty, PART_Workspace.SelectedItem);
            SetCurrentValue(SelectedTabProperty, PART_Workspace.SelectedTab);
            SetCurrentValue(SelectedIndexProperty, PART_Workspace.SelectedIndex);
        }
        finally
        {
            _synchronizingSelection = false;
        }
    }

    private void ApplySelectionToWorkspace(Action updateWorkspace)
    {
        if (_synchronizingSelection || PART_Workspace is null)
            return;

        _synchronizingSelection = true;
        try
        {
            updateWorkspace();
            SetCurrentValue(SelectedItemProperty, PART_Workspace.SelectedItem);
            SetCurrentValue(SelectedTabProperty, PART_Workspace.SelectedTab);
            SetCurrentValue(SelectedIndexProperty, PART_Workspace.SelectedIndex);
        }
        finally
        {
            _synchronizingSelection = false;
        }
    }

    private void OnWindowClosed(object? sender, EventArgs e)
    {
        SelectedItemDescriptor.RemoveValueChanged(PART_Workspace, OnWorkspaceSelectionChanged);
        SelectedTabDescriptor.RemoveValueChanged(PART_Workspace, OnWorkspaceSelectionChanged);
        SelectedIndexDescriptor.RemoveValueChanged(PART_Workspace, OnWorkspaceSelectionChanged);
        if (_isPrimaryHost)
            _ = CatalogContentResolver.ShutdownAsync(_workspaceManager);
    }

    private static void OnScreenCatalogChanged(DependencyObject dependencyObject, DependencyPropertyChangedEventArgs e)
    {
        var window = (TabbedWindow)dependencyObject;
        if (window._configuringWorkspace || window.PART_Workspace is null || window._workspaceWindow is null)
            return;

        if (e.NewValue is not ScreenCatalog catalog)
        {
            window.RestoreScreenCatalog(e.OldValue as ScreenCatalog);
            throw new InvalidOperationException("A workspace host must have a non-null ScreenCatalog.");
        }

        if (!window._isPrimaryHost)
        {
            window.RestoreScreenCatalog(e.OldValue as ScreenCatalog);
            throw new InvalidOperationException("A floating host must use its workspace's ScreenCatalog.");
        }

        try
        {
            CatalogContentResolver.EnsureCatalogIfExists(window._workspaceManager, catalog);
        }
        catch
        {
            window.RestoreScreenCatalog(e.OldValue as ScreenCatalog);
            throw;
        }

        window.PART_Workspace.SetCurrentValue(TabbedWorkspaceControl.ScreenCatalogProperty, catalog);

        foreach (var host in window._floatingWindowManager?.Windows.Values.OfType<TabbedWindow>() ?? [])
            host.ApplyScreenCatalogFromWorkspace(catalog);
    }

    private void ApplyScreenCatalogFromWorkspace(ScreenCatalog? catalog)
    {
        _configuringWorkspace = true;
        try
        {
            SetCurrentValue(ScreenCatalogProperty, catalog);
        }
        finally
        {
            _configuringWorkspace = false;
        }
    }

    private void RestoreScreenCatalog(ScreenCatalog? catalog)
    {
        _configuringWorkspace = true;
        try
        {
            SetCurrentValue(ScreenCatalogProperty, catalog);
        }
        finally
        {
            _configuringWorkspace = false;
        }
    }

    private static void OnWorkspaceManagerChanged(DependencyObject dependencyObject, DependencyPropertyChangedEventArgs e)
    {
        var window = (TabbedWindow)dependencyObject;
        if (window._configuringWorkspace || window._workspaceWindow is null)
            return;

        if (!window._isPrimaryHost)
        {
            window.RestoreWorkspaceManager(e.OldValue as WorkspaceManager);
            throw new InvalidOperationException("The workspace manager cannot be changed on a floating host.");
        }

        if (ReferenceEquals(e.NewValue, window._workspaceManager))
            return;

        if (window._floatingWindowManager.Windows.Count > 1 ||
            window._floatingWindowManager.Windows.Keys.Any(id =>
                window._workspaceManager.Windows.FirstOrDefault(item => item.Id == id)?.TabManager.Tabs.Count > 0))
        {
            window.RestoreWorkspaceManager(e.OldValue as WorkspaceManager);
            throw new InvalidOperationException("The workspace manager cannot be changed while this host has open tabs or floating windows.");
        }

        var nextManager = e.NewValue as WorkspaceManager ?? new WorkspaceManager();
        var nextFloatingWindowManager = CreateFloatingWindowManager(nextManager, window);
        try
        {
            // Reserve before tearing down the current workspace so a rejected manager swap is non-destructive.
            nextFloatingWindowManager.ReservePrimaryOwnership();
        }
        catch
        {
            window.RestoreWorkspaceManager(e.OldValue as WorkspaceManager);
            throw;
        }

        WorkspaceWindow? nextWindow = null;
        try
        {
            nextWindow = nextManager.CreateWindow();
            window._floatingWindowManager.Shutdown();
            window._workspaceManager.RemoveWindow(window._workspaceWindow.Id);
            window.InitializeWorkspace(nextManager, nextWindow, nextFloatingWindowManager, isPrimaryHost: true);
        }
        catch
        {
            if (nextWindow is not null && nextManager.Windows.Contains(nextWindow))
                nextManager.RemoveWindow(nextWindow.Id);
            nextFloatingWindowManager.ReleasePrimaryOwnership();
            window.RestoreWorkspaceManager(e.OldValue as WorkspaceManager);
            throw;
        }
    }

    private void RestoreWorkspaceManager(WorkspaceManager? workspaceManager)
    {
        _configuringWorkspace = true;
        try
        {
            SetCurrentValue(WorkspaceManagerProperty, workspaceManager);
        }
        finally
        {
            _configuringWorkspace = false;
        }
    }

    private async void OnClosing(object? sender, CancelEventArgs e)
    {
        if (_allowClose)
            return;

        if (!_workspaceManager.Windows.Contains(_workspaceWindow))
        {
            _allowClose = true;
            return;
        }

        if (!_isPrimaryHost)
        {
            // Chrome-like: closing a floating window closes its tabs (with
            // the unsaved-changes guard) instead of returning them to the
            // primary window. Merging back happens only by manual drag.
            e.Cancel = true;
            if (_closeInProgress)
                return;
            _closeInProgress = true;
            try
            {
                using var closeDeferral = _floatingWindowManager.DeferEmptyFloatingWindowClosure();
                var closed = await _workspaceManager.CloseWindowAsync(
                    _workspaceWindow.Id, ConfirmUnsavedChangesAsync);
                if (closed)
                    ScheduleClose();
                else
                    _floatingWindowManager.ClearClosingMarker(_workspaceWindow.Id);
            }
            catch (Exception exception)
            {
                if (WindowCloseFailed is null)
                    throw;
                WindowCloseFailed.Invoke(this, exception);
            }
            finally
            {
                _closeInProgress = false;
            }
            return;
        }

        e.Cancel = true;
        if (_closeInProgress)
            return;

        _closeInProgress = true;
        try
        {
            using var closeDeferral = _floatingWindowManager.DeferEmptyFloatingWindowClosure();
            // Owned floating windows would be force-closed by WPF together
            // with this primary before the unsaved guard can refuse, so
            // detach them during the attempt and restore ownership if the
            // guard keeps the workspace open.
            var detachedOwners = _floatingWindowManager.Windows.Values
                .Where(host => !ReferenceEquals(host, this) && ReferenceEquals(host.Owner, this))
                .ToArray();
            foreach (var host in detachedOwners)
                host.Owner = null;
            var closed = await _workspaceManager.CloseAllWindowsAsync(ConfirmUnsavedChangesAsync);
            if (!closed)
            {
                foreach (var host in detachedOwners)
                {
                    if (host.IsVisible)
                        host.Owner = this;
                }
                return;
            }

            _floatingWindowManager.Shutdown();
            ScheduleClose();
        }
        catch (Exception exception)
        {
            if (!_workspaceManager.Windows.Contains(_workspaceWindow))
            {
                _floatingWindowManager.Shutdown();
                ScheduleClose();
            }

            if (WindowCloseFailed is null)
                throw;
            WindowCloseFailed.Invoke(this, exception);
        }
        finally
        {
            _closeInProgress = false;
        }
    }

    internal void AllowClose() => _allowClose = true;

    private void ScheduleClose()
    {
        _allowClose = true;
        Dispatcher.BeginInvoke(DispatcherPriority.Normal, new Action(Close));
    }
}
