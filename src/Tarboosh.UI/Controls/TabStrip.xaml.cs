using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Tarboosh.TabbedWorkspace;
using Tarboosh.TabbedWorkspace.Models;
using Tarboosh.UI;
using Tarboosh.UI.Automation;

namespace Tarboosh.UI.Controls;

/// <summary>Browser-style horizontal tab strip backed by the framework-independent TabManager.</summary>
public partial class TabStrip : UserControl
{
    private readonly ObservableCollection<WorkspaceTab> _tabs = [];
    private readonly HashSet<string> _closingTabs = [];
    private Window? _hostWindow;
    private TabDragSession? _dragSession;
    private TabHeader? _dragPreviewHeader;
    private bool _endingDrag;

    protected override AutomationPeer OnCreateAutomationPeer() =>
        new TabStripAutomationPeer(this);

    public TabStrip()
    {
        InitializeComponent();
        if (TryFindResource("Workspace.String.TabAll") is not null)
        {
            OverflowButton.SetResourceReference(ToolTipProperty, "Workspace.String.TabAll");
            OverflowButton.SetResourceReference(AutomationProperties.NameProperty, "Workspace.String.TabAll");
        }
        if (TryFindResource("Workspace.String.TabNew") is not null)
        {
            NewTabButton.SetResourceReference(ToolTipProperty, "Workspace.String.TabNew");
            NewTabButton.SetResourceReference(AutomationProperties.NameProperty, "Workspace.String.TabNew");
        }
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    public ObservableCollection<WorkspaceTab> Tabs => _tabs;

    public DataTemplate? ItemTemplate
    {
        get => (DataTemplate?)GetValue(ItemTemplateProperty);
        set => SetValue(ItemTemplateProperty, value);
    }

    public static readonly DependencyProperty ItemTemplateProperty =
        DependencyProperty.Register(nameof(ItemTemplate), typeof(DataTemplate), typeof(TabStrip));

    public DataTemplateSelector? ItemTemplateSelector
    {
        get => (DataTemplateSelector?)GetValue(ItemTemplateSelectorProperty);
        set => SetValue(ItemTemplateSelectorProperty, value);
    }

    public static readonly DependencyProperty ItemTemplateSelectorProperty =
        DependencyProperty.Register(nameof(ItemTemplateSelector), typeof(DataTemplateSelector), typeof(TabStrip));

    public Style? ItemContainerStyle
    {
        get => (Style?)GetValue(ItemContainerStyleProperty);
        set => SetValue(ItemContainerStyleProperty, value);
    }

    public static readonly DependencyProperty ItemContainerStyleProperty =
        DependencyProperty.Register(nameof(ItemContainerStyle), typeof(Style), typeof(TabStrip));

    /// <summary>Catalog used to resolve screen icons for the default tab headers.</summary>
    public ScreenCatalog? ScreenCatalog
    {
        get => (ScreenCatalog?)GetValue(ScreenCatalogProperty);
        set => SetValue(ScreenCatalogProperty, value);
    }

    public static readonly DependencyProperty ScreenCatalogProperty =
        DependencyProperty.Register(nameof(ScreenCatalog), typeof(ScreenCatalog), typeof(TabStrip),
            new PropertyMetadata(null));

    public TabManager? Manager
    {
        get => (TabManager?)GetValue(ManagerProperty);
        set => SetValue(ManagerProperty, value);
    }

    public static readonly DependencyProperty ManagerProperty =
        DependencyProperty.Register(nameof(Manager), typeof(TabManager), typeof(TabStrip),
            new PropertyMetadata(null, OnManagerChanged));

    /// <summary>Optional consumer command executed when the new-tab button or Ctrl+T is used; parameter is the TabManager.</summary>
    public ICommand? NewTabCommand
    {
        get => (ICommand?)GetValue(NewTabCommandProperty);
        set => SetValue(NewTabCommandProperty, value);
    }

    public static readonly DependencyProperty NewTabCommandProperty =
        DependencyProperty.Register(nameof(NewTabCommand), typeof(ICommand), typeof(TabStrip),
            new PropertyMetadata(null, OnNewTabCommandChanged));

    /// <summary>Optional command for reopening a recently closed tab; parameter is the TabManager.</summary>
    public ICommand? ReopenLastClosedCommand
    {
        get => (ICommand?)GetValue(ReopenLastClosedCommandProperty);
        set => SetValue(ReopenLastClosedCommandProperty, value);
    }

    public static readonly DependencyProperty ReopenLastClosedCommandProperty =
        DependencyProperty.Register(nameof(ReopenLastClosedCommand), typeof(ICommand), typeof(TabStrip),
            new PropertyMetadata(null, OnReopenLastClosedCommandChanged));

    /// <summary>Optional command for closing all tabs through the host's chosen workflow; parameter is the TabManager.</summary>
    public ICommand? CloseAllTabsCommand
    {
        get => (ICommand?)GetValue(CloseAllTabsCommandProperty);
        set => SetValue(CloseAllTabsCommandProperty, value);
    }

    public static readonly DependencyProperty CloseAllTabsCommandProperty =
        DependencyProperty.Register(nameof(CloseAllTabsCommand), typeof(ICommand), typeof(TabStrip),
            new PropertyMetadata(null, OnCloseAllTabsCommandChanged));

    /// <summary>Logical workspace window represented by this tab strip.</summary>
    public string? WorkspaceWindowId
    {
        get => (string?)GetValue(WorkspaceWindowIdProperty);
        set => SetValue(WorkspaceWindowIdProperty, value);
    }

    public static readonly DependencyProperty WorkspaceWindowIdProperty =
        DependencyProperty.Register(nameof(WorkspaceWindowId), typeof(string), typeof(TabStrip));

    /// <summary>Optional floating-window coordinator used when a drag ends outside the host window.</summary>
    public FloatingWindowManager? FloatingWindowManager
    {
        get => (FloatingWindowManager?)GetValue(FloatingWindowManagerProperty);
        set => SetValue(FloatingWindowManagerProperty, value);
    }

    public static readonly DependencyProperty FloatingWindowManagerProperty =
        DependencyProperty.Register(nameof(FloatingWindowManager), typeof(FloatingWindowManager), typeof(TabStrip));

    public bool EnableTearOff
    {
        get => (bool)GetValue(EnableTearOffProperty);
        set => SetValue(EnableTearOffProperty, value);
    }

    public static readonly DependencyProperty EnableTearOffProperty =
        DependencyProperty.Register(nameof(EnableTearOff), typeof(bool), typeof(TabStrip),
            new PropertyMetadata(true));

    /// <summary>Enables browser-style shortcuts while focus is anywhere inside the host Window.</summary>
    public bool EnableWindowShortcuts
    {
        get => (bool)GetValue(EnableWindowShortcutsProperty);
        set => SetValue(EnableWindowShortcutsProperty, value);
    }

    public static readonly DependencyProperty EnableWindowShortcutsProperty =
        DependencyProperty.Register(nameof(EnableWindowShortcuts), typeof(bool), typeof(TabStrip),
            new PropertyMetadata(true, OnEnableWindowShortcutsChanged));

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
            oldManager.ActiveTabChanged -= control.OnActiveTabChanged;
        }

        control._tabs.Clear();
        if (e.NewValue is not TabManager manager)
        {
            control.UpdateCommandStates();
            control.QueueHeaderSeparatorRefresh();
            return;
        }

        foreach (var tab in manager.Tabs)
            control._tabs.Add(tab);

        manager.TabAdded += control.OnTabAdded;
        manager.TabRemoved += control.OnTabRemoved;
        manager.TabOrderChanged += control.OnTabOrderChanged;
        manager.ActiveTabChanged += control.OnActiveTabChanged;
        control.UpdateCommandStates();
        control.QueueHeaderSeparatorRefresh();
    }

    private static void OnEnableWindowShortcutsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var control = (TabStrip)d;
        if ((bool)e.NewValue)
            control.AttachToHostWindow();
        else
            control.DetachFromHostWindow();
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        AttachToHostWindow();
        AttachCommandEvents();
        UpdateCommandStates();
        QueueHeaderSeparatorRefresh();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        FinishDrag(commit: false);
        DetachFromHostWindow();
        DetachCommandEvents();
    }

    private void AttachToHostWindow()
    {
        if (!EnableWindowShortcuts)
            return;

        var window = Window.GetWindow(this);
        if (window is null || ReferenceEquals(window, _hostWindow))
            return;

        DetachFromHostWindow();
        _hostWindow = window;
        _hostWindow.PreviewKeyDown += HostWindow_PreviewKeyDown;
    }

    private void DetachFromHostWindow()
    {
        if (_dragSession is not null)
            FinishDrag(commit: false);

        if (_hostWindow is null)
            return;

        _hostWindow.PreviewKeyDown -= HostWindow_PreviewKeyDown;
        _hostWindow = null;
    }

    private void OnTabAdded(object? sender, WorkspaceTab tab) => Dispatcher.Invoke(() =>
    {
        _tabs.Add(tab);
        QueueHeaderSeparatorRefresh();
    });

    private void OnTabRemoved(object? sender, WorkspaceTab tab) => Dispatcher.Invoke(() =>
    {
        _tabs.Remove(tab);
        QueueHeaderSeparatorRefresh();
    });

    private void OnTabOrderChanged(object? sender, EventArgs e) => Dispatcher.Invoke(SynchronizeTabOrder);

    private void OnActiveTabChanged(object? sender, WorkspaceTab? tab) => QueueHeaderSeparatorRefresh();

    private void TabHeader_HoverStateChanged(object? sender, EventArgs e) => RefreshHeaderSeparators();

    private void QueueHeaderSeparatorRefresh() =>
        Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(RefreshHeaderSeparators));

    private void RefreshHeaderSeparators()
    {
        if (!IsLoaded || Manager is null)
            return;

        var headers = FindVisualChildren<TabHeader>(TabItems).ToArray();
        for (var index = 0; index < headers.Length; index++)
        {
            var current = headers[index];
            var next = index + 1 < headers.Length ? headers[index + 1] : null;
            var showSeparator = next is not null &&
                !current.IsActive && !current.IsHeaderHovered &&
                !next.IsActive && !next.IsHeaderHovered;
            current.SetSeparatorVisible(showSeparator);
        }
    }

    private static IEnumerable<T> FindVisualChildren<T>(DependencyObject parent)
        where T : DependencyObject
    {
        for (var index = 0; index < VisualTreeHelper.GetChildrenCount(parent); index++)
        {
            var child = VisualTreeHelper.GetChild(parent, index);
            if (child is T match)
                yield return match;

            foreach (var descendant in FindVisualChildren<T>(child))
                yield return descendant;
        }
    }

    private void SynchronizeTabOrder()
    {
        if (Manager is null)
            return;

        _tabs.Clear();
        foreach (var tab in Manager.Tabs)
            _tabs.Add(tab);
        QueueHeaderSeparatorRefresh();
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
        if (Manager is null || (Manager.Tabs.Count == 0 && Manager.RecentlyClosedTabs.Count == 0))
            return;

        var menu = new ContextMenu();
        var reopenItem = new MenuItem
        {
            Header = TryFindResource("Workspace.String.TabReopenLastClosed") as string ?? "Reopen closed tab",
            IsEnabled = ReopenLastClosedCommand?.CanExecute(Manager) ?? (Manager.RecentlyClosedTabs.Count > 0)
        };
        reopenItem.Click += ReopenLastClosed_Click;
        menu.Items.Add(reopenItem);

        if (Manager.Tabs.Count > 0)
        {
            menu.Items.Add(new Separator());
            var closeAllItem = new MenuItem
            {
                Header = TryFindResource("Workspace.String.TabCloseAll") as string ?? "Close all tabs",
                IsEnabled = CloseAllTabsCommand?.CanExecute(Manager) ?? true
            };
            closeAllItem.Click += CloseAllTabs_Click;
            menu.Items.Add(closeAllItem);
            menu.Items.Add(new Separator());
        }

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

    private async void HostWindow_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (_dragSession is not null && e.Key == Key.Escape)
        {
            FinishDrag(commit: false);
            e.Handled = true;
            return;
        }

        if (Manager is null || Manager.Tabs.Count == 0 ||
            (Keyboard.Modifiers & ModifierKeys.Control) == 0 ||
            (Keyboard.Modifiers & ModifierKeys.Alt) != 0)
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
            e.Handled = true;
            if (Manager.ActiveTab is { CanClose: true } active)
                await TryCloseTabAsync(active);
        }
        else if (e.Key == Key.T && (Keyboard.Modifiers & ModifierKeys.Shift) != 0)
        {
            e.Handled = true;
            ReopenLastClosed_Click(this, new RoutedEventArgs());
        }
        else if (e.Key == Key.T)
        {
            ExecuteNewTabCommand();
            e.Handled = true;
        }
        else if (TryGetDigitIndex(e.Key, out var digitIndex))
        {
            ActivateAt(digitIndex == 8 ? tabs.Count - 1 : digitIndex);
            e.Handled = true;
        }
    }

    private static bool TryGetDigitIndex(Key key, out int index)
    {
        if (key >= Key.D1 && key <= Key.D9)
        {
            index = (int)key - (int)Key.D1;
            return true;
        }

        if (key >= Key.NumPad1 && key <= Key.NumPad9)
        {
            index = (int)key - (int)Key.NumPad1;
            return true;
        }

        index = -1;
        return false;
    }

    private void TabHeader_DragRequested(object? sender, WorkspaceTab tab)
    {
        if (sender is not TabHeader header || Manager is null)
            return;

        // Adapter-backed tabs may surface a different WorkspaceTab instance
        // than the manager holds; resolve by identity of the tab id.
        var resolvedTab = Manager.Tabs.FirstOrDefault(current =>
            string.Equals(current.Id, tab.Id, StringComparison.Ordinal));
        if (resolvedTab is null)
            return;
        tab = resolvedTab;

        if (EnableTearOff && FloatingWindowManager is not null &&
            !string.IsNullOrWhiteSpace(WorkspaceWindowId))
        {
            var hostWindow = _hostWindow ?? Window.GetWindow(this);
            if (hostWindow is not null)
            {
                var devicePosition = GetCursorDevicePosition(hostWindow);
                var pointerOffset = header.PointFromScreen(devicePosition);
                var session = new TabDragSession(
                    this,
                    header,
                    tab,
                    FloatingWindowManager,
                    WorkspaceWindowId,
                    hostWindow,
                    pointerOffset);

                _dragSession = session;
                if (Mouse.Capture(this, CaptureMode.SubTree))
                {
                    try
                    {
                        session.Update(devicePosition);
                    }
                    catch
                    {
                        FinishDrag(commit: false);
                    }

                    return;
                }

                _dragSession = null;
                session.Cancel();
            }
        }

        StartLegacyDrag(header, tab);
    }

    private void StartLegacyDrag(TabHeader header, WorkspaceTab tab)
    {
        object dragPayload = FloatingWindowManager is not null && !string.IsNullOrWhiteSpace(WorkspaceWindowId)
            ? new WorkspaceTabDragData(FloatingWindowManager.Workspace, WorkspaceWindowId, tab.Id)
            : tab.Id;
        var data = new DataObject(TabHeader.TabDragDataFormat, dragPayload);
        var escapePressed = false;
        QueryContinueDragEventHandler queryContinueDrag = (_, args) =>
        {
            if (args.EscapePressed)
                escapePressed = true;
        };

        DragDrop.AddQueryContinueDragHandler(header, queryContinueDrag);
        try
        {
            var effect = DragDrop.DoDragDrop(header, data, DragDropEffects.Move);
            if (effect != DragDropEffects.None || escapePressed || !EnableTearOff ||
                FloatingWindowManager is null || string.IsNullOrWhiteSpace(WorkspaceWindowId))
                return;

            var hostWindow = _hostWindow ?? Window.GetWindow(this);
            if (hostWindow is null)
                return;

            var pointer = Mouse.GetPosition(hostWindow);
            if (pointer.X >= 0 && pointer.Y >= 0 &&
                pointer.X <= hostWindow.ActualWidth && pointer.Y <= hostWindow.ActualHeight)
                return;

            FloatingWindowManager.TearOffTab(
                WorkspaceWindowId,
                tab.Id,
                GetCursorScreenPosition(hostWindow));
        }
        finally
        {
            DragDrop.RemoveQueryContinueDragHandler(header, queryContinueDrag);
        }
    }

    private void TabStrip_PreviewMouseMove(object sender, MouseEventArgs e)
    {
        if (_dragSession is null)
            return;

        if (e.LeftButton != MouseButtonState.Pressed)
        {
            FinishDrag(commit: false);
            return;
        }

        var hostWindow = _hostWindow ?? Window.GetWindow(this);
        if (hostWindow is null)
        {
            FinishDrag(commit: false);
            return;
        }

        try
        {
            _dragSession.Update(GetCursorDevicePosition(hostWindow));
            e.Handled = true;
        }
        catch
        {
            FinishDrag(commit: false);
        }
    }

    private void TabStrip_PreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (_dragSession is null)
            return;

        FinishDrag(commit: true);
        e.Handled = true;
    }

    private void TabStrip_LostMouseCapture(object sender, MouseEventArgs e)
    {
        if (_dragSession is not null && !_endingDrag)
            FinishDrag(commit: false);
    }

    private void FinishDrag(bool commit)
    {
        var session = _dragSession;
        if (session is null)
            return;

        _dragSession = null;
        _endingDrag = true;
        try
        {
            if (commit)
            {
                var hostWindow = _hostWindow ?? Window.GetWindow(this);
                if (hostWindow is not null)
                    session.Complete(GetCursorDevicePosition(hostWindow));
                else
                    session.Cancel();
            }
            else
            {
                session.Cancel();
            }
        }
        catch
        {
            session.Cancel();
        }
        finally
        {
            session.Dispose();
            if (Mouse.Captured is not null)
                Mouse.Capture(null);
            _endingDrag = false;
        }
    }

    internal bool IsNearHorizontalScrollEdge(Point deviceScreenPosition)
    {
        if (!IsVisible || !TabDropSurface.IsVisible || TabDropSurface.ScrollableWidth <= 0)
            return false;

        var point = TabDropSurface.PointFromScreen(deviceScreenPosition);
        const double edgeThreshold = 26;
        return point.X >= 0 && point.X <= TabDropSurface.ActualWidth &&
               point.Y >= 0 && point.Y <= TabDropSurface.ActualHeight &&
               (point.X <= edgeThreshold || point.X >= TabDropSurface.ActualWidth - edgeThreshold);
    }

    internal bool ScrollForDrag(Point deviceScreenPosition)
    {
        if (!IsNearHorizontalScrollEdge(deviceScreenPosition))
            return false;

        var point = TabDropSurface.PointFromScreen(deviceScreenPosition);
        var previousOffset = TabDropSurface.HorizontalOffset;
        if (point.X <= 26)
            TabDropSurface.LineLeft();
        else
            TabDropSurface.LineRight();

        return Math.Abs(TabDropSurface.HorizontalOffset - previousOffset) > 0.1;
    }

    internal bool IsPointInsideDropSurface(Point deviceScreenPosition)
    {
        if (!IsVisible || !TabDropSurface.IsVisible)
            return false;

        var point = TabDropSurface.PointFromScreen(deviceScreenPosition);
        return point.X >= 0 && point.Y >= 0 &&
               point.X <= TabDropSurface.ActualWidth &&
               point.Y <= TabDropSurface.ActualHeight;
    }

    internal bool TryGetDropIndexFromScreen(
        Point deviceScreenPosition,
        string sourceWindowId,
        string tabId,
        out int insertionIndex,
        out TabHeader? targetHeader,
        out bool dropAfter,
        out bool emptyStrip)
    {
        insertionIndex = -1;
        targetHeader = null;
        dropAfter = false;
        emptyStrip = false;

        if (Manager is null || FloatingWindowManager is null ||
            string.IsNullOrWhiteSpace(WorkspaceWindowId))
            return false;

        var sourceWindow = FloatingWindowManager.Workspace.Windows.FirstOrDefault(window =>
            string.Equals(window.Id, sourceWindowId, StringComparison.Ordinal));
        var sourceTab = sourceWindow?.TabManager.Tabs.FirstOrDefault(tab =>
            string.Equals(tab.Id, tabId, StringComparison.Ordinal));
        if (sourceWindow is null || sourceTab is null)
            return false;

        var surfacePoint = TabDropSurface.PointFromScreen(deviceScreenPosition);
        if (surfacePoint.X < 0 || surfacePoint.Y < 0 ||
            surfacePoint.X > TabDropSurface.ActualWidth ||
            surfacePoint.Y > TabDropSurface.ActualHeight)
            return false;

        var hit = System.Windows.Media.VisualTreeHelper.HitTest(TabDropSurface, surfacePoint)?.VisualHit as DependencyObject;
        targetHeader = FindAncestor<TabHeader>(hit);
        if (targetHeader is null && IsWithinButton(hit))
            return false;

        var sameWindow = string.Equals(sourceWindowId, WorkspaceWindowId, StringComparison.Ordinal);
        var sourceIndex = sourceWindow.TabManager.Tabs.ToList().FindIndex(tab =>
            string.Equals(tab.Id, tabId, StringComparison.Ordinal));
        if (sourceIndex < 0)
            return false;

        var pinnedCountAfterRemoval = Manager.Tabs.Count(tab => tab.IsPinned) -
            (sameWindow && sourceTab.IsPinned ? 1 : 0);
        var maximumIndex = Manager.Tabs.Count - (sameWindow ? 1 : 0);

        if (targetHeader?.Tab is { } targetTab)
        {
            var targetIndex = Manager.Tabs.ToList().FindIndex(tab => ReferenceEquals(tab, targetTab));
            if (targetIndex < 0)
                return false;

            var headerPoint = targetHeader.PointFromScreen(deviceScreenPosition);
            dropAfter = FlowDirection == FlowDirection.RightToLeft
                ? headerPoint.X < targetHeader.ActualWidth / 2
                : headerPoint.X >= targetHeader.ActualWidth / 2;
            var requestedIndex = targetIndex + (dropAfter ? 1 : 0);
            insertionIndex = sameWindow && sourceIndex < requestedIndex
                ? requestedIndex - 1
                : requestedIndex;
        }
        else
        {
            emptyStrip = true;
            insertionIndex = sourceTab.IsPinned ? pinnedCountAfterRemoval : maximumIndex;
        }

        if (insertionIndex < 0 || insertionIndex > maximumIndex ||
            (sameWindow && insertionIndex == sourceIndex))
            return false;

        if ((sourceTab.IsPinned && insertionIndex > pinnedCountAfterRemoval) ||
            (!sourceTab.IsPinned && insertionIndex < pinnedCountAfterRemoval))
            return false;

        return true;
    }

    internal void ShowDragPreview(TabHeader? targetHeader, bool dropAfter, bool emptyStrip)
    {
        ClearDragPreview();
        if (targetHeader is not null)
        {
            _dragPreviewHeader = targetHeader;
            targetHeader.SetDragPreview(true, dropAfter);
        }
        else if (emptyStrip)
        {
            DropPreviewOverlay.Visibility = Visibility.Visible;
        }
    }


    // Chrome-like drag motion: the dragged header follows the cursor and
    // siblings slide aside to open the insertion gap.
    internal void UpdateDragMotion(string draggedTabId, int insertionIndex, Point pointerInStrip, double grabOffsetX)
    {
        if (Manager is null)
            return;
        var headers = FindVisualChildren<TabHeader>(TabItems)
            .Where(h => h.Tab is not null)
            .OrderBy(h => Manager.Tabs.ToList().FindIndex(t => t.Id == h.Tab!.Id))
            .ToList();
        var draggedIndex = headers.FindIndex(h => h.Tab!.Id == draggedTabId);
        if (draggedIndex < 0)
            return;
        var dragged = headers[draggedIndex];
        var draggedWidth = dragged.ActualWidth;
        var rtl = FlowDirection == FlowDirection.RightToLeft;
        for (var i = 0; i < headers.Count; i++)
        {
            var header = headers[i];
            if (header.RenderTransform is not TranslateTransform transform)
            {
                transform = new TranslateTransform();
                header.RenderTransform = transform;
            }
            double target;
            if (i == draggedIndex)
            {
                var layoutLeft = header.TransformToAncestor(this).Transform(new Point(0, 0)).X;
                target = pointerInStrip.X - grabOffsetX - layoutLeft;
                transform.BeginAnimation(TranslateTransform.XProperty, null);
                transform.X = target;
                Panel.SetZIndex(header, 10);
                continue;
            }
            Panel.SetZIndex(header, 0);
            var shift = 0d;
            if (draggedIndex < insertionIndex && i > draggedIndex && i < insertionIndex)
                shift = -draggedWidth;
            else if (draggedIndex > insertionIndex && i >= insertionIndex && i < draggedIndex)
                shift = draggedWidth;
            target = rtl ? -shift : shift;
            var animation = new DoubleAnimation(target, TimeSpan.FromMilliseconds(180))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            };
            transform.BeginAnimation(TranslateTransform.XProperty, animation);
        }
    }

    internal void ClearDragMotion()
    {
        foreach (var header in FindVisualChildren<TabHeader>(TabItems))
        {
            if (header.RenderTransform is TranslateTransform transform)
            {
                transform.BeginAnimation(TranslateTransform.XProperty, null);
                transform.X = 0;
            }
            Panel.SetZIndex(header, 0);
        }
    }

    private static IEnumerable<T> FindVisualChildren<T>(DependencyObject root) where T : DependencyObject
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is T match)
                yield return match;
            foreach (var descendant in FindVisualChildren<T>(child))
                yield return descendant;
        }
    }

    internal void ClearDragPreview()
    {
        _dragPreviewHeader?.SetDragPreview(false, false);
        _dragPreviewHeader = null;
        DropPreviewOverlay.Visibility = Visibility.Collapsed;
    }

    private static T? FindAncestor<T>(DependencyObject? element) where T : DependencyObject
    {
        while (element is not null)
        {
            if (element is T match)
                return match;

            element = element is System.Windows.Media.Visual or System.Windows.Media.Media3D.Visual3D
                ? System.Windows.Media.VisualTreeHelper.GetParent(element)
                : LogicalTreeHelper.GetParent(element);
        }

        return null;
    }

    private static Point GetCursorDevicePosition(Window hostWindow)
    {
        if (GetCursorPos(out var cursorPosition))
            return new Point(cursorPosition.X, cursorPosition.Y);

        return hostWindow.PointToScreen(Mouse.GetPosition(hostWindow));
    }

    internal static Point ConvertDeviceToDips(Window hostWindow, Point devicePosition)
    {
        var presentationSource = PresentationSource.FromVisual(hostWindow);
        return presentationSource?.CompositionTarget is { } compositionTarget
            ? compositionTarget.TransformFromDevice.Transform(devicePosition)
            : devicePosition;
    }

    private static Point GetCursorScreenPosition(Window hostWindow) =>
        ConvertDeviceToDips(hostWindow, GetCursorDevicePosition(hostWindow));

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetCursorPos(out NativePoint point);

    [StructLayout(LayoutKind.Sequential)]
    private struct NativePoint
    {
        public int X;
        public int Y;
    }

    private void TabStrip_CaptionDrag(object sender, MouseButtonEventArgs e)
    {
        var source = e.OriginalSource as DependencyObject;
        if (IsWithinTabHeader(source) || IsWithinButton(source))
            return;

        if (e.ClickCount == 2 && Window.GetWindow(this) is ChromelessWindow chromelessWindow)
        {
            chromelessWindow.ToggleCaptionWindowState();
            e.Handled = true;
            return;
        }

        try
        {
            Window.GetWindow(this)?.DragMove();
            e.Handled = true;
        }
        catch (InvalidOperationException)
        {
            // The window may no longer be in a draggable state.
        }
    }

    private static bool IsWithinTabHeader(DependencyObject? element)
    {
        while (element is not null)
        {
            if (element is TabHeader)
                return true;

            element = element is System.Windows.Media.Visual or System.Windows.Media.Media3D.Visual3D
                ? System.Windows.Media.VisualTreeHelper.GetParent(element)
                : LogicalTreeHelper.GetParent(element);
        }

        return false;
    }

    private static bool IsWithinButton(DependencyObject? element)
    {
        while (element is not null)
        {
            if (element is Button)
                return true;

            element = element is System.Windows.Media.Visual or System.Windows.Media.Media3D.Visual3D
                ? System.Windows.Media.VisualTreeHelper.GetParent(element)
                : LogicalTreeHelper.GetParent(element);
        }

        return false;
    }

    private void TabStrip_DragEnter(object sender, DragEventArgs e) => UpdateStripDropEffect(e);

    private void TabStrip_DragOver(object sender, DragEventArgs e) => UpdateStripDropEffect(e);

    private void UpdateStripDropEffect(DragEventArgs e)
    {
        e.Effects = CanAcceptStripDrop(e) ? DragDropEffects.Move : DragDropEffects.None;
        e.Handled = true;
    }

    private bool CanAcceptStripDrop(DragEventArgs e)
    {
        if (Manager is null || FloatingWindowManager is null ||
            string.IsNullOrWhiteSpace(WorkspaceWindowId) ||
            !e.Data.GetDataPresent(TabHeader.TabDragDataFormat) ||
            e.Data.GetData(TabHeader.TabDragDataFormat) is not WorkspaceTabDragData payload ||
            !ReferenceEquals(payload.Workspace, FloatingWindowManager.Workspace))
            return false;

        var sourceWindow = FloatingWindowManager.Workspace.Windows.FirstOrDefault(window =>
            string.Equals(window.Id, payload.SourceWindowId, StringComparison.Ordinal));
        return sourceWindow?.TabManager.Tabs.Any(tab =>
            string.Equals(tab.Id, payload.TabId, StringComparison.Ordinal)) == true;
    }

    private void TabStrip_DragLeave(object sender, DragEventArgs e)
    {
        e.Handled = true;
    }

    private void TabStrip_Drop(object sender, DragEventArgs e)
    {
        try
        {
            if (!CanAcceptStripDrop(e) || Manager is null ||
                string.IsNullOrWhiteSpace(WorkspaceWindowId) ||
                e.Data.GetData(TabHeader.TabDragDataFormat) is not WorkspaceTabDragData payload)
            {
                e.Effects = DragDropEffects.None;
                return;
            }

            var sourceWindow = FloatingWindowManager!.Workspace.Windows.First(window =>
                string.Equals(window.Id, payload.SourceWindowId, StringComparison.Ordinal));
            var sourceTab = sourceWindow.TabManager.Tabs.First(tab =>
                string.Equals(tab.Id, payload.TabId, StringComparison.Ordinal));

            // Empty strip space means append to the end of the matching pinned group.
            var sameWindow = string.Equals(payload.SourceWindowId, WorkspaceWindowId, StringComparison.Ordinal);
            var pinnedCountAfterRemoval = Manager.Tabs.Count(tab => tab.IsPinned) -
                (sameWindow && sourceTab.IsPinned ? 1 : 0);
            var tabCountAfterRemoval = Manager.Tabs.Count - (sameWindow ? 1 : 0);
            var insertionIndex = sourceTab.IsPinned ? pinnedCountAfterRemoval : tabCountAfterRemoval;

            var moved = sameWindow
                ? Manager.Move(payload.TabId, insertionIndex)
                : FloatingWindowManager.Workspace.TransferTab(
                    payload.SourceWindowId, WorkspaceWindowId, payload.TabId, insertionIndex);

            e.Effects = moved ? DragDropEffects.Move : DragDropEffects.None;
        }
        catch (InvalidOperationException)
        {
            e.Effects = DragDropEffects.None;
        }
        catch (ArgumentException)
        {
            e.Effects = DragDropEffects.None;
        }
        finally
        {
            e.Handled = true;
        }
    }

    private void ReopenLastClosed_Click(object sender, RoutedEventArgs e)
    {
        if (ReopenLastClosedCommand is { } command)
        {
            if (command.CanExecute(Manager))
                command.Execute(Manager);
            return;
        }

        ReopenLastClosed();
    }

    private void ReopenLastClosed()
    {
        var reopened = Manager?.ReopenLastClosed();
        if (reopened is not null)
            TabActivated?.Invoke(this, reopened);
    }

    private async void CloseAllTabs_Click(object sender, RoutedEventArgs e)
    {
        if (CloseAllTabsCommand is { } command)
        {
            if (command.CanExecute(Manager))
                command.Execute(Manager);
            return;
        }

        try
        {
            await CloseAllTabsAsync();
        }
        catch (Exception exception)
        {
            CloseFailed?.Invoke(this, exception);
        }
    }

    public ValueTask<bool> CloseAllTabsAsync(CancellationToken cancellationToken = default) =>
        Manager is null
            ? ValueTask.FromResult(false)
            : Manager.CloseAllAsync(ConfirmUnsavedChangesAsync, cancellationToken);

    private void TabStrip_MouseWheel(object sender, MouseWheelEventArgs e)
    {
        if (Manager is null || Manager.Tabs.Count < 2)
            return;

        var offset = FlowDirection == FlowDirection.RightToLeft
            ? (e.Delta > 0 ? 1 : -1)
            : (e.Delta > 0 ? -1 : 1);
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

    private static void OnNewTabCommandChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((TabStrip)d).ReplaceCommand(e.OldValue as ICommand, e.NewValue as ICommand);

    private static void OnReopenLastClosedCommandChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((TabStrip)d).ReplaceCommand(e.OldValue as ICommand, e.NewValue as ICommand);

    private static void OnCloseAllTabsCommandChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((TabStrip)d).ReplaceCommand(e.OldValue as ICommand, e.NewValue as ICommand);

    private void ReplaceCommand(ICommand? oldCommand, ICommand? newCommand)
    {
        if (IsLoaded)
        {
            if (oldCommand is not null)
                oldCommand.CanExecuteChanged -= OnCommandCanExecuteChanged;
            if (newCommand is not null)
                newCommand.CanExecuteChanged += OnCommandCanExecuteChanged;
        }
        UpdateCommandStates();
    }

    private void AttachCommandEvents()
    {
        if (NewTabCommand is not null)
            NewTabCommand.CanExecuteChanged += OnCommandCanExecuteChanged;
        if (ReopenLastClosedCommand is not null)
            ReopenLastClosedCommand.CanExecuteChanged += OnCommandCanExecuteChanged;
        if (CloseAllTabsCommand is not null)
            CloseAllTabsCommand.CanExecuteChanged += OnCommandCanExecuteChanged;
    }

    private void DetachCommandEvents()
    {
        if (NewTabCommand is not null)
            NewTabCommand.CanExecuteChanged -= OnCommandCanExecuteChanged;
        if (ReopenLastClosedCommand is not null)
            ReopenLastClosedCommand.CanExecuteChanged -= OnCommandCanExecuteChanged;
        if (CloseAllTabsCommand is not null)
            CloseAllTabsCommand.CanExecuteChanged -= OnCommandCanExecuteChanged;
    }

    private void OnCommandCanExecuteChanged(object? sender, EventArgs e)
    {
        if (Dispatcher.CheckAccess())
            UpdateCommandStates();
        else
            Dispatcher.BeginInvoke(new Action(UpdateCommandStates));
    }

    private void UpdateCommandStates() =>
        NewTabButton.IsEnabled = NewTabCommand?.CanExecute(Manager) ?? true;

    private void NewTab_Click(object sender, RoutedEventArgs e) => ExecuteNewTabCommand();

    private void ExecuteNewTabCommand()
    {
        if (NewTabCommand is { } command)
        {
            if (command.CanExecute(Manager))
                command.Execute(Manager);
            return;
        }

        NewTabRequested?.Invoke(this, EventArgs.Empty);
    }
}
