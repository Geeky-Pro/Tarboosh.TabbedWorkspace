using System;
using System.Collections;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using Tarboosh.TabbedWorkspace;
using Tarboosh.TabbedWorkspace.Models;
using Tarboosh.UI;
using Tarboosh.UI.Adapters;
using Tarboosh.UI.Content;

namespace Tarboosh.UI.Controls;

/// <summary>
/// Embeddable browser-style tab workspace for an existing WPF application window.
/// The control composes the existing tab strip and presents active content resolved by the host, or tab state by default.
/// </summary>
public partial class TabbedWorkspace : UserControl
{
    private bool _updatingSelection;
    private bool _restoringScreenCatalog;
    private ScreenCatalog? _defaultScreenCatalog;
    private WorkspaceItemsSourceBridge? _itemsSourceBridge;
    private readonly Dictionary<WorkspaceTab, WorkspaceContentResolution> _contentCache =
        new(ReferenceEqualityComparer.Instance);
    private CancellationTokenSource? _contentResolutionCancellation;
    private WorkspaceContentResolution? _activeContentResolution;
    private WorkspaceTab? _contentTab;
    private long _contentResolutionVersion;
    private ContentPresentationState _contentPresentationState;
    private CatalogContentResolver? _catalogIntegration;
    private WorkspaceManager? _catalogWorkspace;
    private IWorkspaceContentResolver? _catalogResolver;

    public TabbedWorkspace()
    {
        InitializeComponent();
        _defaultScreenCatalog = new ScreenCatalog();
        SetCurrentValue(ScreenCatalogProperty, _defaultScreenCatalog);
        SetResourceReference(EmptyContentProperty, "Workspace.String.ContentEmpty");
        SetResourceReference(LoadingContentProperty, "Workspace.String.ContentLoading");
        SetResourceReference(ErrorContentProperty, "Workspace.String.ContentError");
        PART_TabStrip.ConfirmUnsavedChangesAsync = ConfirmUnsavedChangesAsync;
        Loaded += Control_Loaded;
        Unloaded += Control_Unloaded;
        SetCurrentValue(ManagerProperty, new TabManager());
    }

    /// <summary>Shows standard window commands in the tab caption row when hosted by a ChromelessWindow.</summary>
    public bool ShowWindowChromeControls
    {
        get => (bool)GetValue(ShowWindowChromeControlsProperty);
        set => SetValue(ShowWindowChromeControlsProperty, value);
    }

    public static readonly DependencyProperty ShowWindowChromeControlsProperty =
        DependencyProperty.Register(nameof(ShowWindowChromeControls), typeof(bool), typeof(TabbedWorkspace),
            new PropertyMetadata(false));

    /// <summary>Application-owned persistent UI placed below the TabStrip and above the active workspace content.</summary>
    public object? ApplicationHeader
    {
        get => GetValue(ApplicationHeaderProperty);
        set => SetValue(ApplicationHeaderProperty, value);
    }

    public static readonly DependencyProperty ApplicationHeaderProperty =
        DependencyProperty.Register(nameof(ApplicationHeader), typeof(object), typeof(TabbedWorkspace),
            new PropertyMetadata(null));

    public DataTemplate? ApplicationHeaderTemplate
    {
        get => (DataTemplate?)GetValue(ApplicationHeaderTemplateProperty);
        set => SetValue(ApplicationHeaderTemplateProperty, value);
    }

    public static readonly DependencyProperty ApplicationHeaderTemplateProperty =
        DependencyProperty.Register(nameof(ApplicationHeaderTemplate), typeof(DataTemplate), typeof(TabbedWorkspace),
            new PropertyMetadata(null));

    /// <summary>Optional application-owned toolbar placed below the persistent header and above workspace content.</summary>
    public object? ApplicationToolbar
    {
        get => GetValue(ApplicationToolbarProperty);
        set => SetValue(ApplicationToolbarProperty, value);
    }

    public static readonly DependencyProperty ApplicationToolbarProperty =
        DependencyProperty.Register(nameof(ApplicationToolbar), typeof(object), typeof(TabbedWorkspace),
            new PropertyMetadata(null));

    public DataTemplate? ApplicationToolbarTemplate
    {
        get => (DataTemplate?)GetValue(ApplicationToolbarTemplateProperty);
        set => SetValue(ApplicationToolbarTemplateProperty, value);
    }

    public static readonly DependencyProperty ApplicationToolbarTemplateProperty =
        DependencyProperty.Register(nameof(ApplicationToolbarTemplate), typeof(DataTemplate), typeof(TabbedWorkspace),
            new PropertyMetadata(null));

    /// <summary>Workspace-wide coordinator required for Screen Catalog duplicate detection and restore lifetime.</summary>
    public WorkspaceManager? WorkspaceManager
    {
        get => (WorkspaceManager?)GetValue(WorkspaceManagerProperty);
        set => SetValue(WorkspaceManagerProperty, value);
    }

    public static readonly DependencyProperty WorkspaceManagerProperty =
        DependencyProperty.Register(nameof(WorkspaceManager), typeof(WorkspaceManager), typeof(TabbedWorkspace),
            new PropertyMetadata(null, OnWorkspaceIntegrationChanged));

    /// <summary>Logical tab manager.</summary>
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

    /// <summary>Optional command invoked by the new-tab button and Ctrl+T; parameter is the TabManager.</summary>
    public ICommand? NewTabCommand
    {
        get => (ICommand?)GetValue(NewTabCommandProperty);
        set => SetValue(NewTabCommandProperty, value);
    }

    public static readonly DependencyProperty NewTabCommandProperty =
        DependencyProperty.Register(nameof(NewTabCommand), typeof(ICommand), typeof(TabbedWorkspace),
            new PropertyMetadata(null, OnNewTabCommandChanged));

    /// <summary>Optional command invoked when the user reopens a recently closed tab; parameter is the TabManager.</summary>
    public ICommand? ReopenLastClosedCommand
    {
        get => (ICommand?)GetValue(ReopenLastClosedCommandProperty);
        set => SetValue(ReopenLastClosedCommandProperty, value);
    }

    public static readonly DependencyProperty ReopenLastClosedCommandProperty =
        DependencyProperty.Register(nameof(ReopenLastClosedCommand), typeof(ICommand), typeof(TabbedWorkspace),
            new PropertyMetadata(null, OnReopenLastClosedCommandChanged));

    /// <summary>Optional command for the close-all-tabs action; parameter is the TabManager.</summary>
    public ICommand? CloseAllTabsCommand
    {
        get => (ICommand?)GetValue(CloseAllTabsCommandProperty);
        set => SetValue(CloseAllTabsCommandProperty, value);
    }

    public static readonly DependencyProperty CloseAllTabsCommandProperty =
        DependencyProperty.Register(nameof(CloseAllTabsCommand), typeof(ICommand), typeof(TabbedWorkspace),
            new PropertyMetadata(null, OnCloseAllTabsCommandChanged));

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

    /// <summary>The consumer item represented by the active tab, mapped through <see cref="ItemAdapter"/>.</summary>
    public object? SelectedItem
    {
        get => GetValue(SelectedItemProperty);
        set => SetValue(SelectedItemProperty, value);
    }

    public static readonly DependencyProperty SelectedItemProperty =
        DependencyProperty.Register(
            nameof(SelectedItem),
            typeof(object),
            typeof(TabbedWorkspace),
            new FrameworkPropertyMetadata(
                null,
                FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                OnSelectedItemChanged));

    /// <summary>The active logical workspace tab. Supports two-way binding.</summary>
    public WorkspaceTab? SelectedTab
    {
        get => (WorkspaceTab?)GetValue(SelectedTabProperty);
        set => SetValue(SelectedTabProperty, value);
    }

    public static readonly DependencyProperty SelectedTabProperty =
        DependencyProperty.Register(
            nameof(SelectedTab),
            typeof(WorkspaceTab),
            typeof(TabbedWorkspace),
            new FrameworkPropertyMetadata(
                null,
                FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                OnSelectedTabChanged));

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

    /// <summary>Resolves the active logical tab into content owned by this WPF host.</summary>
    public IWorkspaceContentResolver? ContentResolver
    {
        get => (IWorkspaceContentResolver?)GetValue(ContentResolverProperty);
        set => SetValue(ContentResolverProperty, value);
    }

    public static readonly DependencyProperty ContentResolverProperty =
        DependencyProperty.Register(nameof(ContentResolver), typeof(IWorkspaceContentResolver),
            typeof(TabbedWorkspace), new PropertyMetadata(null, OnContentConfigurationChanged));

    /// <summary>Controls whether resolved content is recreated or cached within this host.</summary>
    public WorkspaceContentCachePolicy ContentCachePolicy
    {
        get => (WorkspaceContentCachePolicy)GetValue(ContentCachePolicyProperty);
        set => SetValue(ContentCachePolicyProperty, value);
    }

    public static readonly DependencyProperty ContentCachePolicyProperty =
        DependencyProperty.Register(nameof(ContentCachePolicy), typeof(WorkspaceContentCachePolicy),
            typeof(TabbedWorkspace), new PropertyMetadata(WorkspaceContentCachePolicy.None, OnContentConfigurationChanged));

    /// <summary>Content displayed when the workspace has no active tab.</summary>
    public object? EmptyContent
    {
        get => GetValue(EmptyContentProperty);
        set => SetValue(EmptyContentProperty, value);
    }

    public static readonly DependencyProperty EmptyContentProperty =
        DependencyProperty.Register(nameof(EmptyContent), typeof(object), typeof(TabbedWorkspace),
            new PropertyMetadata("No tab selected.", OnEmptyContentChanged));

    /// <summary>Optional template used when the workspace has no active tab.</summary>
    public DataTemplate? EmptyContentTemplate
    {
        get => (DataTemplate?)GetValue(EmptyContentTemplateProperty);
        set => SetValue(EmptyContentTemplateProperty, value);
    }

    public static readonly DependencyProperty EmptyContentTemplateProperty =
        DependencyProperty.Register(nameof(EmptyContentTemplate), typeof(DataTemplate), typeof(TabbedWorkspace),
            new PropertyMetadata(null, OnContentTemplateChanged));

    /// <summary>Content displayed while the resolver is running. Defaults to a simple text message.</summary>
    public object? LoadingContent
    {
        get => GetValue(LoadingContentProperty);
        set => SetValue(LoadingContentProperty, value);
    }

    public static readonly DependencyProperty LoadingContentProperty =
        DependencyProperty.Register(nameof(LoadingContent), typeof(object), typeof(TabbedWorkspace),
            new PropertyMetadata("Loading…", OnLoadingContentChanged));

    /// <summary>Content displayed when resolution fails. Detailed errors are reported by ContentResolutionFailed.</summary>
    public object? ErrorContent
    {
        get => GetValue(ErrorContentProperty);
        set => SetValue(ErrorContentProperty, value);
    }

    public static readonly DependencyProperty ErrorContentProperty =
        DependencyProperty.Register(nameof(ErrorContent), typeof(object), typeof(TabbedWorkspace),
            new PropertyMetadata("Unable to load this tab.", OnErrorContentChanged));

    /// <summary>Template used to present resolved active content (or WorkspaceTab.State when no resolver is configured).</summary>
    public DataTemplate? ActiveContentTemplate
    {
        get => (DataTemplate?)GetValue(ActiveContentTemplateProperty);
        set => SetValue(ActiveContentTemplateProperty, value);
    }

    public static readonly DependencyProperty ActiveContentTemplateProperty =
        DependencyProperty.Register(nameof(ActiveContentTemplate), typeof(DataTemplate), typeof(TabbedWorkspace),
            new PropertyMetadata(null, OnContentTemplateChanged));

    /// <summary>Selector used to choose a template for resolved active content (or WorkspaceTab.State).</summary>
    public DataTemplateSelector? ActiveContentTemplateSelector
    {
        get => (DataTemplateSelector?)GetValue(ActiveContentTemplateSelectorProperty);
        set => SetValue(ActiveContentTemplateSelectorProperty, value);
    }

    public static readonly DependencyProperty ActiveContentTemplateSelectorProperty =
        DependencyProperty.Register(nameof(ActiveContentTemplateSelector), typeof(DataTemplateSelector), typeof(TabbedWorkspace),
            new PropertyMetadata(null, OnContentTemplateChanged));

    /// <summary>Optional template used while asynchronous content is being resolved.</summary>
    public DataTemplate? LoadingContentTemplate
    {
        get => (DataTemplate?)GetValue(LoadingContentTemplateProperty);
        set => SetValue(LoadingContentTemplateProperty, value);
    }

    public static readonly DependencyProperty LoadingContentTemplateProperty =
        DependencyProperty.Register(nameof(LoadingContentTemplate), typeof(DataTemplate), typeof(TabbedWorkspace),
            new PropertyMetadata(null, OnContentTemplateChanged));

    /// <summary>Optional template used when asynchronous content resolution fails.</summary>
    public DataTemplate? ErrorContentTemplate
    {
        get => (DataTemplate?)GetValue(ErrorContentTemplateProperty);
        set => SetValue(ErrorContentTemplateProperty, value);
    }

    public static readonly DependencyProperty ErrorContentTemplateProperty =
        DependencyProperty.Register(nameof(ErrorContentTemplate), typeof(DataTemplate), typeof(TabbedWorkspace),
            new PropertyMetadata(null, OnContentTemplateChanged));

    public string? WorkspaceWindowId
    {
        get => (string?)GetValue(WorkspaceWindowIdProperty);
        set => SetValue(WorkspaceWindowIdProperty, value);
    }

    public static readonly DependencyProperty WorkspaceWindowIdProperty =
        DependencyProperty.Register(nameof(WorkspaceWindowId), typeof(string), typeof(TabbedWorkspace),
            new PropertyMetadata(null, OnWorkspaceIntegrationChanged));

    /// <summary>Application-level screen definitions. A workspace owns its tab-to-registration bindings separately.</summary>
    public ScreenCatalog? ScreenCatalog
    {
        get => (ScreenCatalog?)GetValue(ScreenCatalogProperty);
        set => SetValue(ScreenCatalogProperty, value);
    }

    public static readonly DependencyProperty ScreenCatalogProperty =
        DependencyProperty.Register(nameof(ScreenCatalog), typeof(ScreenCatalog), typeof(TabbedWorkspace),
            new PropertyMetadata(null, OnWorkspaceIntegrationChanged));

    public FloatingWindowManager? FloatingWindowManager
    {
        get => (FloatingWindowManager?)GetValue(FloatingWindowManagerProperty);
        set => SetValue(FloatingWindowManagerProperty, value);
    }

    public static readonly DependencyProperty FloatingWindowManagerProperty =
        DependencyProperty.Register(nameof(FloatingWindowManager), typeof(FloatingWindowManager), typeof(TabbedWorkspace),
            new PropertyMetadata(null, OnWorkspaceIntegrationChanged));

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

    /// <summary>The active content object resolved for the selected tab, or its State object when no resolver is configured.</summary>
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

    /// <summary>Closes every tab through the workspace close guards without partially mutating the collection.</summary>
    public ValueTask<bool> CloseAllTabsAsync(CancellationToken cancellationToken = default) =>
        Manager.CloseAllAsync(ConfirmUnsavedChangesAsync, cancellationToken);

    private static void OnNewTabCommandChanged(DependencyObject dependencyObject, DependencyPropertyChangedEventArgs e) =>
        ((TabbedWorkspace)dependencyObject).PART_TabStrip.NewTabCommand = e.NewValue as ICommand;

    private static void OnReopenLastClosedCommandChanged(DependencyObject dependencyObject, DependencyPropertyChangedEventArgs e) =>
        ((TabbedWorkspace)dependencyObject).PART_TabStrip.ReopenLastClosedCommand = e.NewValue as ICommand;

    private static void OnCloseAllTabsCommandChanged(DependencyObject dependencyObject, DependencyPropertyChangedEventArgs e) =>
        ((TabbedWorkspace)dependencyObject).PART_TabStrip.CloseAllTabsCommand = e.NewValue as ICommand;

    private static void OnConfirmUnsavedChangesAsyncChanged(
        DependencyObject dependencyObject,
        DependencyPropertyChangedEventArgs e)
    {
        var control = (TabbedWorkspace)dependencyObject;
        control.PART_TabStrip.ConfirmUnsavedChangesAsync =
            e.NewValue as Func<WorkspaceTab, CancellationToken, ValueTask<bool>>;
    }

    /// <summary>Opens a registered screen in this control's logical workspace window.</summary>
    public ValueTask<ScreenOpenResult> OpenScreenAsync(
        string screenKey,
        object? parameters = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(screenKey);

        if (cancellationToken.IsCancellationRequested)
            return ValueTask.FromResult(ScreenOpenResult.Cancelled(screenKey));

        if (Dispatcher.CheckAccess())
            return ValueTask.FromResult(OpenScreenOnDispatcher(screenKey, parameters, cancellationToken));

        return new ValueTask<ScreenOpenResult>(
            OpenScreenOnDispatcherAsync(screenKey, parameters, cancellationToken));
    }

    private async Task<ScreenOpenResult> OpenScreenOnDispatcherAsync(
        string screenKey,
        object? parameters,
        CancellationToken cancellationToken)
    {
        try
        {
            return await Dispatcher.InvokeAsync(
                () => OpenScreenOnDispatcher(screenKey, parameters, cancellationToken),
                DispatcherPriority.Normal,
                cancellationToken).Task.ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return ScreenOpenResult.Cancelled(screenKey);
        }
    }

    private ScreenOpenResult OpenScreenOnDispatcher(
        string screenKey,
        object? parameters,
        CancellationToken cancellationToken)
    {
        if (ScreenCatalog is null)
            throw new InvalidOperationException("No ScreenCatalog is configured.");
        var workspace = WorkspaceManager ?? FloatingWindowManager?.Workspace ??
            throw new InvalidOperationException("OpenScreenAsync requires a WorkspaceManager or a FloatingWindowManager.");
        if (string.IsNullOrWhiteSpace(WorkspaceWindowId))
            throw new InvalidOperationException("OpenScreenAsync requires a WorkspaceWindowId.");

        var integration = EnsureCatalogResolver() ??
            throw new InvalidOperationException("The workspace Screen Catalog integration could not be initialized.");
        return integration.OpenScreen(WorkspaceWindowId, screenKey, parameters, cancellationToken);
    }

    public event EventHandler? NewTabRequested;
    public event EventHandler<WorkspaceTab>? TabActivated;
    public event EventHandler<Exception>? CloseFailed;
    public event EventHandler<Exception>? ItemsSourceSynchronizationFailed;
    public event EventHandler<WorkspaceContentResolutionFailedEventArgs>? ContentResolutionFailed;
    public event EventHandler<Exception>? ContentDisposalFailed;

    private static void OnManagerChanged(DependencyObject dependencyObject, DependencyPropertyChangedEventArgs e)
    {
        var control = (TabbedWorkspace)dependencyObject;
        control.ClearResolvedContent();
        control._contentTab = null;

        if (e.OldValue is TabManager oldManager)
        {
            oldManager.ActiveTabChanged -= control.Manager_ActiveTabChanged;
            oldManager.TabOrderChanged -= control.Manager_TabOrderChanged;
            oldManager.TabRemoved -= control.Manager_TabRemoved;
        }

        if (e.NewValue is TabManager newManager)
        {
            newManager.ActiveTabChanged += control.Manager_ActiveTabChanged;
            newManager.TabOrderChanged += control.Manager_TabOrderChanged;
            newManager.TabRemoved += control.Manager_TabRemoved;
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
        {
            SynchronizeSelection(Manager?.ActiveTab);
            return;
        }

        var bridge = new WorkspaceItemsSourceBridge(Manager, ItemAdapter);
        bridge.SynchronizationFailed += ItemsSourceBridge_SynchronizationFailed;
        try
        {
            bridge.Attach(ItemsSource);
            _itemsSourceBridge = bridge;
            SynchronizeSelection(Manager.ActiveTab);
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

        var requestedItem = e.NewValue;
        var requestedTab = requestedItem is null ? null : control.FindTabForItem(requestedItem);
        control.SelectTab(requestedTab);
    }

    private static void OnSelectedTabChanged(DependencyObject dependencyObject, DependencyPropertyChangedEventArgs e)
    {
        var control = (TabbedWorkspace)dependencyObject;
        if (control._updatingSelection || control.Manager is null)
            return;

        control.SelectTab(e.NewValue as WorkspaceTab);
    }

    private void SelectTab(WorkspaceTab? requested)
    {
        if (requested is null)
        {
            Manager.ClearActiveTab();
            return;
        }

        if (Manager.Tabs.Contains(requested))
            Manager.Activate(requested.Id);
        else
            SynchronizeSelection(Manager.ActiveTab);
    }

    private WorkspaceTab? FindTabForItem(object item)
    {
        var bridgedTab = _itemsSourceBridge?.FindTab(item);
        if (bridgedTab is not null)
            return bridgedTab;

        foreach (var tab in Manager.Tabs)
        {
            if (WorkspaceItemsSourceBridge.ItemsEqual(ItemAdapter.GetItem(tab), item))
                return tab;
        }

        return null;
    }

    private static void OnSelectedIndexChanged(DependencyObject dependencyObject, DependencyPropertyChangedEventArgs e)
    {
        var control = (TabbedWorkspace)dependencyObject;
        if (control._updatingSelection || control.Manager is null)
            return;

        var index = (int)e.NewValue;
        if (index == -1)
            control.Manager.ClearActiveTab();
        else if (index >= 0 && index < control.Manager.Tabs.Count)
            control.Manager.Activate(control.Manager.Tabs[index].Id);
        else
            control.SynchronizeSelection(control.Manager.ActiveTab);
    }

    private void Manager_ActiveTabChanged(object? sender, WorkspaceTab? activeTab) =>
        SynchronizeSelection(activeTab);

    private void Manager_TabRemoved(object? sender, WorkspaceTab tab)
    {
        CancelPendingResolutionFor(tab);
        if (_contentCache.Remove(tab, out var cached))
            _ = DisposeResolutionAsync(cached);

        if (ReferenceEquals(_contentTab, tab))
        {
            ReleaseActiveResolution();
            _contentTab = null;
        }
    }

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
            SetCurrentValue(SelectedItemProperty, GetConsumerItem(activeTab));
            SetCurrentValue(SelectedTabProperty, activeTab);
            SetCurrentValue(SelectedIndexProperty, activeTab is null ? -1 : GetTabIndex(Manager, activeTab));
            if (activeTab is null)
                SetSelectedContent(EmptyContent, ContentPresentationState.Empty);
        }
        finally
        {
            _updatingSelection = false;
        }

        ResolveContentForTab(activeTab);
        GetBindingExpression(SelectedItemProperty)?.UpdateSource();
        GetBindingExpression(SelectedTabProperty)?.UpdateSource();
        GetBindingExpression(SelectedIndexProperty)?.UpdateSource();
    }

    private object? GetConsumerItem(WorkspaceTab? tab)
    {
        if (tab is null)
            return null;
        if (_itemsSourceBridge?.TryGetItem(tab, out var item) == true)
            return item;
        return ItemAdapter.GetItem(tab);
    }

    private enum ContentPresentationState
    {
        Empty,
        Active,
        Loading,
        Error
    }

    private static void OnContentTemplateChanged(DependencyObject dependencyObject, DependencyPropertyChangedEventArgs e) =>
        ((TabbedWorkspace)dependencyObject).UpdateContentTemplate();

    private static void OnEmptyContentChanged(DependencyObject dependencyObject, DependencyPropertyChangedEventArgs e)
    {
        var control = (TabbedWorkspace)dependencyObject;
        if (control._contentPresentationState == ContentPresentationState.Empty)
            control.SetSelectedContent(e.NewValue, ContentPresentationState.Empty);
    }

    private static void OnLoadingContentChanged(DependencyObject dependencyObject, DependencyPropertyChangedEventArgs e)
    {
        var control = (TabbedWorkspace)dependencyObject;
        if (control._contentPresentationState == ContentPresentationState.Loading)
            control.SetSelectedContent(e.NewValue, ContentPresentationState.Loading);
    }

    private static void OnErrorContentChanged(DependencyObject dependencyObject, DependencyPropertyChangedEventArgs e)
    {
        var control = (TabbedWorkspace)dependencyObject;
        if (control._contentPresentationState == ContentPresentationState.Error)
            control.SetSelectedContent(e.NewValue, ContentPresentationState.Error);
    }

    private void SetSelectedContent(object? content, ContentPresentationState state)
    {
        _contentPresentationState = state;
        SetValue(SelectedContentPropertyKey, content);
        UpdateContentTemplate();
    }

    private void UpdateContentTemplate()
    {
        if (PART_ContentPresenter is null)
            return;

        var template = _contentPresentationState switch
        {
            ContentPresentationState.Empty => EmptyContentTemplate,
            ContentPresentationState.Loading => LoadingContentTemplate,
            ContentPresentationState.Error => ErrorContentTemplate,
            _ => ActiveContentTemplate
        };
        var selector = _contentPresentationState == ContentPresentationState.Active
            ? ActiveContentTemplateSelector
            : null;

        PART_ContentPresenter.SetCurrentValue(ContentPresenter.ContentTemplateProperty, template);
        PART_ContentPresenter.SetCurrentValue(ContentPresenter.ContentTemplateSelectorProperty, selector);
    }

    private static void OnWorkspaceIntegrationChanged(DependencyObject dependencyObject, DependencyPropertyChangedEventArgs e)
    {
        var control = (TabbedWorkspace)dependencyObject;
        if (control._restoringScreenCatalog)
        {
            control.PART_TabStrip.ScreenCatalog = control.ScreenCatalog;
            return;
        }

        try
        {
            control.ConfigureCatalogResolver();
        }
        catch when (e.Property == ScreenCatalogProperty)
        {
            control._restoringScreenCatalog = true;
            try
            {
                control.SetCurrentValue(ScreenCatalogProperty, e.OldValue);
            }
            finally
            {
                control._restoringScreenCatalog = false;
            }
            throw;
        }

        control.ClearResolvedContent();
        control._contentTab = null;

        var workspace = control.WorkspaceManager ?? control.FloatingWindowManager?.Workspace;
        if (e.Property != WorkspaceManagerProperty ||
            workspace?.Windows.Any(window => ReferenceEquals(window.TabManager, control.Manager)) == true)
            control.ResolveContentForTab(control.Manager?.ActiveTab, force: true);
    }

    private void ConfigureCatalogResolver()
    {
        var workspace = WorkspaceManager ?? FloatingWindowManager?.Workspace;
        if (workspace is not null)
        {
            // A host created for a floating window starts with its own empty
            // default catalog; adopt the workspace catalog instead of failing
            // the tear-off. An explicitly configured catalog still must match.
            if (ReferenceEquals(ScreenCatalog, _defaultScreenCatalog) &&
                CatalogContentResolver.TryGetExistingCatalog(workspace) is { } existing &&
                !ReferenceEquals(existing, ScreenCatalog))
            {
                _defaultScreenCatalog = null;
                _restoringScreenCatalog = true;
                try { SetCurrentValue(ScreenCatalogProperty, existing); }
                finally { _restoringScreenCatalog = false; }
            }
            else
            {
                CatalogContentResolver.EnsureCatalogIfExists(workspace, ScreenCatalog);
            }
        }

        PART_TabStrip.ScreenCatalog = ScreenCatalog;

        if (workspace is null || ScreenCatalog is null)
        {
            _catalogIntegration = null;
            _catalogWorkspace = null;
            _catalogResolver = null;
            return;
        }

        if (_catalogIntegration is not null && _catalogIntegration.IsShuttingDown)
        {
            _catalogIntegration = null;
            _catalogWorkspace = null;
            _catalogResolver = null;
        }

        if (_catalogIntegration is not null && ReferenceEquals(_catalogWorkspace, workspace))
        {
            _catalogResolver = _catalogIntegration.CreateHostResolver(ContentResolver);
            return;
        }

        _catalogIntegration = null;
        _catalogWorkspace = null;
        _catalogResolver = null;
    }

    private CatalogContentResolver? EnsureCatalogResolver()
    {
        var workspace = WorkspaceManager ?? FloatingWindowManager?.Workspace;
        if (workspace is null || ScreenCatalog is null)
            return null;

        if (_catalogIntegration is null || _catalogIntegration.IsShuttingDown || !ReferenceEquals(_catalogWorkspace, workspace))
        {
            _catalogIntegration = CatalogContentResolver.GetOrCreate(workspace, ScreenCatalog);
            _catalogWorkspace = workspace;
        }

        _catalogResolver = _catalogIntegration.CreateHostResolver(ContentResolver);
        return _catalogIntegration;
    }

    private static void OnContentConfigurationChanged(DependencyObject dependencyObject, DependencyPropertyChangedEventArgs e)
    {
        var control = (TabbedWorkspace)dependencyObject;
        control.ConfigureCatalogResolver();
        control.ClearResolvedContent();
        control._contentTab = null;
        control.ResolveContentForTab(control.Manager?.ActiveTab, force: true);
    }

    private void ResolveContentForTab(WorkspaceTab? tab, bool force = false)
    {
        if (!force && ReferenceEquals(_contentTab, tab))
            return;

        CancelPendingResolution();
        ReleaseActiveResolution();
        _contentTab = tab;

        if (tab is null)
        {
            SetSelectedContent(EmptyContent, ContentPresentationState.Empty);
            return;
        }

        EnsureCatalogResolver();

        if (_catalogResolver is null && ContentResolver is null)
        {
            SetSelectedContent(tab.State, ContentPresentationState.Active);
            return;
        }

        if (ContentCachePolicy == WorkspaceContentCachePolicy.PerHost &&
            _contentCache.TryGetValue(tab, out var cached))
        {
            SetSelectedContent(cached.Content, ContentPresentationState.Active);
            return;
        }

        SetSelectedContent(LoadingContent, ContentPresentationState.Loading);
        var cancellation = new CancellationTokenSource();
        _contentResolutionCancellation = cancellation;
        var version = ++_contentResolutionVersion;
        _ = ResolveContentAsync(tab, version, cancellation);
    }

    private async Task ResolveContentAsync(WorkspaceTab tab, long version, CancellationTokenSource cancellation)
    {
        WorkspaceContentResolution? resolution = null;
        try
        {
            var resolver = _catalogResolver ?? ContentResolver;
            if (resolver is null)
                return;

            resolution = await resolver.ResolveAsync(
                new WorkspaceContentRequest(tab, WorkspaceWindowId, Dispatcher),
                cancellation.Token);

            if (resolution is null)
                throw new InvalidOperationException("The content resolver returned a null resolution.");

            if (cancellation.IsCancellationRequested ||
                version != _contentResolutionVersion ||
                !ReferenceEquals(Manager.ActiveTab, tab) ||
                !Manager.Tabs.Contains(tab))
            {
                await DisposeResolutionAsync(resolution);
                return;
            }

            if (ContentCachePolicy == WorkspaceContentCachePolicy.PerHost)
                _contentCache[tab] = resolution;
            else
                _activeContentResolution = resolution;

            SetSelectedContent(resolution.Content, ContentPresentationState.Active);
        }
        catch (OperationCanceledException) when (
            cancellation.IsCancellationRequested ||
            _catalogIntegration?.IsShuttingDown == true ||
            Manager is null ||
            !Manager.Tabs.Contains(tab))
        {
            if (resolution is not null)
                await DisposeResolutionAsync(resolution);
        }
        catch (Exception exception)
        {
            if (version == _contentResolutionVersion &&
                ReferenceEquals(Manager.ActiveTab, tab))
            {
                SetSelectedContent(ErrorContent, ContentPresentationState.Error);
                ContentResolutionFailed?.Invoke(
                    this,
                    new WorkspaceContentResolutionFailedEventArgs(tab, exception));
            }
        }
        finally
        {
            if (ReferenceEquals(_contentResolutionCancellation, cancellation))
                _contentResolutionCancellation = null;
            cancellation.Dispose();
        }
    }

    private void CancelPendingResolution()
    {
        _contentResolutionVersion++;
        _contentResolutionCancellation?.Cancel();
        _contentResolutionCancellation = null;
    }

    private void CancelPendingResolutionFor(WorkspaceTab tab)
    {
        if (ReferenceEquals(_contentTab, tab))
            CancelPendingResolution();
    }

    private void ReleaseActiveResolution()
    {
        if (_activeContentResolution is { } resolution)
        {
            _activeContentResolution = null;
            _ = DisposeResolutionAsync(resolution);
        }
    }

    private void ClearResolvedContent()
    {
        CancelPendingResolution();
        ReleaseActiveResolution();
        foreach (var resolution in _contentCache.Values)
            _ = DisposeResolutionAsync(resolution);
        _contentCache.Clear();
    }

    private async Task DisposeResolutionAsync(WorkspaceContentResolution resolution)
    {
        if (resolution.Ownership != WorkspaceContentOwnership.Host)
            return;

        try
        {
            switch (resolution.Content)
            {
                case IAsyncDisposable asyncDisposable:
                    await asyncDisposable.DisposeAsync();
                    break;
                case IDisposable disposable:
                    disposable.Dispose();
                    break;
            }
        }
        catch (Exception exception)
        {
            ContentDisposalFailed?.Invoke(this, exception);
        }
    }

    private void Control_Loaded(object sender, RoutedEventArgs e)
    {
        ResolveContentForTab(Manager?.ActiveTab);
    }

    private void Control_Unloaded(object sender, RoutedEventArgs e)
    {
        ClearResolvedContent();
        _contentTab = null;
        SetSelectedContent(EmptyContent, ContentPresentationState.Empty);
    }

    private void TabStrip_NewTabRequested(object? sender, EventArgs e) =>
        NewTabRequested?.Invoke(this, EventArgs.Empty);

    private void TabStrip_TabActivated(object? sender, WorkspaceTab tab) =>
        TabActivated?.Invoke(this, tab);

    private void TabStrip_CloseFailed(object? sender, Exception exception) =>
        CloseFailed?.Invoke(this, exception);
}
