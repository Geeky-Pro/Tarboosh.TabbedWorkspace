using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Media3D;
using Tarboosh.TabbedWorkspace;
using Tarboosh.TabbedWorkspace.Models;
using Tarboosh.UI;
using Tarboosh.UI.Automation;

namespace Tarboosh.UI.Controls;

/// <summary>Visual header for one logical workspace tab, including drag-reorder behavior.</summary>
public partial class TabHeader : UserControl
{
    internal const string TabDragDataFormat = "Tarboosh.TabbedWorkspace.TabId";
    private Point _dragStartPoint;
    private bool _dragArmed;
    private MenuItem? _moveToPrimaryMenuItem;
    private Separator? _moveToPrimarySeparator;
    private MenuItem? _closeMenuItem;

    protected override AutomationPeer OnCreateAutomationPeer() =>
        new TabHeaderAutomationPeer(this);

    internal void InvokeAutomationActivate() =>
        ActivateRequested?.Invoke(this, new RoutedEventArgs());

    public TabHeader()
    {
        InitializeComponent();
        DependencyPropertyDescriptor.FromProperty(Border.CornerRadiusProperty, typeof(Border))
            ?.AddValueChanged(HeaderBorder, OnHeaderCornerRadiusChanged);
        if (TryFindResource("Workspace.String.TabClose") is not null)
        {
            CloseButton.SetResourceReference(ToolTipProperty, "Workspace.String.TabClose");
            CloseButton.SetResourceReference(AutomationProperties.NameProperty, "Workspace.String.TabClose");
        }
        ContextMenu = BuildContextMenu();
        ContextMenuOpening += (_, _) => RefreshContextMenu();
    }

    public DataTemplate? ItemTemplate
    {
        get => (DataTemplate?)GetValue(ItemTemplateProperty);
        set => SetValue(ItemTemplateProperty, value);
    }

    public static readonly DependencyProperty ItemTemplateProperty =
        DependencyProperty.Register(nameof(ItemTemplate), typeof(DataTemplate), typeof(TabHeader),
            new PropertyMetadata(null, OnHeaderTemplateChanged));

    public DataTemplateSelector? ItemTemplateSelector
    {
        get => (DataTemplateSelector?)GetValue(ItemTemplateSelectorProperty);
        set => SetValue(ItemTemplateSelectorProperty, value);
    }

    public static readonly DependencyProperty ItemTemplateSelectorProperty =
        DependencyProperty.Register(nameof(ItemTemplateSelector), typeof(DataTemplateSelector), typeof(TabHeader),
            new PropertyMetadata(null, OnHeaderTemplateChanged));

    /// <summary>Catalog used to resolve the icon associated with this tab's content key.</summary>
    public ScreenCatalog? ScreenCatalog
    {
        get => (ScreenCatalog?)GetValue(ScreenCatalogProperty);
        set => SetValue(ScreenCatalogProperty, value);
    }

    public static readonly DependencyProperty ScreenCatalogProperty =
        DependencyProperty.Register(nameof(ScreenCatalog), typeof(ScreenCatalog), typeof(TabHeader),
            new PropertyMetadata(null, OnScreenCatalogChanged));

    /// <summary>The host-owned visual resolved for the default header icon slot.</summary>
    public FrameworkElement? ResolvedIcon
    {
        get => (FrameworkElement?)GetValue(ResolvedIconProperty);
        private set => SetValue(ResolvedIconProperty, value);
    }

    public static readonly DependencyProperty ResolvedIconProperty =
        DependencyProperty.Register(nameof(ResolvedIcon), typeof(FrameworkElement), typeof(TabHeader));

    /// <summary>Visibility of the default header icon slot.</summary>
    public Visibility IconVisibility
    {
        get => (Visibility)GetValue(IconVisibilityProperty);
        private set => SetValue(IconVisibilityProperty, value);
    }

    public static readonly DependencyProperty IconVisibilityProperty =
        DependencyProperty.Register(nameof(IconVisibility), typeof(Visibility), typeof(TabHeader),
            new PropertyMetadata(Visibility.Collapsed));

    private static void OnScreenCatalogChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((TabHeader)d).RefreshIcon();

    private static void OnHeaderTemplateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((TabHeader)d).RefreshIcon();

    public WorkspaceTab? Tab
    {
        get => (WorkspaceTab?)GetValue(TabProperty);
        set => SetValue(TabProperty, value);
    }

    public static readonly DependencyProperty TabProperty =
        DependencyProperty.Register(nameof(Tab), typeof(WorkspaceTab), typeof(TabHeader),
            new PropertyMetadata(null, OnTabChanged));

    private static void OnTabChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var header = (TabHeader)d;
        if (e.OldValue is WorkspaceTab oldTab)
            PropertyChangedEventManager.RemoveHandler(oldTab, header.OnTabPropertyChanged, nameof(WorkspaceTab.CanClose));
        if (e.NewValue is WorkspaceTab newTab)
            PropertyChangedEventManager.AddHandler(newTab, header.OnTabPropertyChanged, nameof(WorkspaceTab.CanClose));

        header.UpdateActiveState();
        header.UpdateCloseButtonVisibility();
        header.RefreshIcon();
    }

    private void OnTabPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(WorkspaceTab.CanClose))
            return;

        if (Dispatcher.CheckAccess())
            UpdateCloseButtonVisibility();
        else
            Dispatcher.BeginInvoke(new Action(UpdateCloseButtonVisibility));
    }

    private void UpdateCloseButtonVisibility()
    {
        if (CloseButton is null)
            return;

        CloseButton.Visibility = Tab?.CanClose == true && (IsActive || IsHeaderHovered)
            ? Visibility.Visible
            : Visibility.Collapsed;
    }

    private void RefreshIcon()
    {
        ResolvedIcon = null;
        IconVisibility = Visibility.Collapsed;
        var catalog = ScreenCatalog;

        // ItemTemplate/Selector is a complete consumer replacement for the default header content.
        if (ItemTemplate is not null || ItemTemplateSelector is not null ||
            Tab is null || catalog is null ||
            !catalog.TryGetByContentKey(Tab.ContentKey, out var registration) ||
            registration?.Icon is not { } icon)
            return;

        switch (icon)
        {
            case ScreenIcon.ImageScreenIcon imageIcon:
                ResolvedIcon = new Image
                {
                    Source = imageIcon.Source,
                    Width = 16,
                    Height = 16,
                    Stretch = Stretch.Uniform
                };
                break;

            case ScreenIcon.TemplateScreenIcon templateIcon:
                ResolvedIcon = new ContentPresenter
                {
                    Content = Tab,
                    ContentTemplate = templateIcon.Template
                };
                break;

            case ScreenIcon.ResourceScreenIcon resourceIcon:
                var resource = TryFindResource(resourceIcon.ResourceKey) ??
                    Application.Current?.TryFindResource(resourceIcon.ResourceKey);
                if (resource is null)
                {
                    catalog.ReportDiagnostic(new ScreenCatalogDiagnostic(
                        "IconResourceMissing",
                        registration.Key.Value,
                        Tab.TabKey,
                        $"Icon resource '{resourceIcon.ResourceKey}' was not found for screen '{registration.Key.Value}'."));
                    return;
                }

                if (resource is UIElement)
                {
                    catalog.ReportDiagnostic(new ScreenCatalogDiagnostic(
                        "IconResourceNotShareable",
                        registration.Key.Value,
                        Tab.TabKey,
                        $"Icon resource '{resourceIcon.ResourceKey}' resolves to a live UI element and cannot be shared between tab hosts."));
                    return;
                }

                if (resource is ImageSource)
                {
                    var image = new Image
                    {
                        Width = 16,
                        Height = 16,
                        Stretch = Stretch.Uniform
                    };
                    image.SetResourceReference(Image.SourceProperty, resourceIcon.ResourceKey);
                    ResolvedIcon = image;
                }
                else if (resource is DataTemplate)
                {
                    var presenter = new ContentPresenter { Content = Tab };
                    presenter.SetResourceReference(ContentPresenter.ContentTemplateProperty, resourceIcon.ResourceKey);
                    ResolvedIcon = presenter;
                }
                else
                {
                    var presenter = new ContentPresenter();
                    presenter.SetResourceReference(ContentPresenter.ContentProperty, resourceIcon.ResourceKey);
                    ResolvedIcon = presenter;
                }
                break;
        }

        IconVisibility = ResolvedIcon is null ? Visibility.Collapsed : Visibility.Visible;
    }

    public TabManager? Manager
    {
        get => (TabManager?)GetValue(ManagerProperty);
        set => SetValue(ManagerProperty, value);
    }

    public static readonly DependencyProperty ManagerProperty =
        DependencyProperty.Register(nameof(Manager), typeof(TabManager), typeof(TabHeader),
            new PropertyMetadata(null, OnManagerChanged));

    public WorkspaceManager? WorkspaceManager
    {
        get => (WorkspaceManager?)GetValue(WorkspaceManagerProperty);
        set => SetValue(WorkspaceManagerProperty, value);
    }

    public static readonly DependencyProperty WorkspaceManagerProperty =
        DependencyProperty.Register(nameof(WorkspaceManager), typeof(WorkspaceManager), typeof(TabHeader));

    public FloatingWindowManager? FloatingWindowManager
    {
        get => (FloatingWindowManager?)GetValue(FloatingWindowManagerProperty);
        set => SetValue(FloatingWindowManagerProperty, value);
    }

    public static readonly DependencyProperty FloatingWindowManagerProperty =
        DependencyProperty.Register(nameof(FloatingWindowManager), typeof(FloatingWindowManager), typeof(TabHeader));

    public string? WorkspaceWindowId
    {
        get => (string?)GetValue(WorkspaceWindowIdProperty);
        set => SetValue(WorkspaceWindowIdProperty, value);
    }

    public static readonly DependencyProperty WorkspaceWindowIdProperty =
        DependencyProperty.Register(nameof(WorkspaceWindowId), typeof(string), typeof(TabHeader));

    public bool IsActive
    {
        get => (bool)GetValue(IsActiveProperty);
        private set => SetValue(IsActivePropertyKey, value);
    }

    private static readonly DependencyPropertyKey IsActivePropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(IsActive), typeof(bool), typeof(TabHeader),
            new PropertyMetadata(false));

    public static readonly DependencyProperty IsActiveProperty = IsActivePropertyKey.DependencyProperty;

    /// <summary>Whether the pointer is currently within this tab header.</summary>
    public bool IsHeaderHovered
    {
        get => (bool)GetValue(IsHeaderHoveredProperty);
        private set => SetValue(IsHeaderHoveredPropertyKey, value);
    }

    private static readonly DependencyPropertyKey IsHeaderHoveredPropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(IsHeaderHovered), typeof(bool), typeof(TabHeader),
            new PropertyMetadata(false));

    public static readonly DependencyProperty IsHeaderHoveredProperty =
        IsHeaderHoveredPropertyKey.DependencyProperty;

    internal bool IsSeparatorVisible
    {
        get => (bool)GetValue(IsSeparatorVisibleProperty);
        private set => SetValue(IsSeparatorVisiblePropertyKey, value);
    }

    private static readonly DependencyPropertyKey IsSeparatorVisiblePropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(IsSeparatorVisible), typeof(bool), typeof(TabHeader),
            new PropertyMetadata(false));

    public static readonly DependencyProperty IsSeparatorVisibleProperty =
        IsSeparatorVisiblePropertyKey.DependencyProperty;

    internal void SetSeparatorVisible(bool visible) => IsSeparatorVisible = visible;

    public event EventHandler? HoverStateChanged;

    protected override void OnMouseEnter(MouseEventArgs e)
    {
        base.OnMouseEnter(e);
        IsHeaderHovered = true;
        UpdateCloseButtonVisibility();
        UpdateSurfaceState();
        HoverStateChanged?.Invoke(this, EventArgs.Empty);
    }

    protected override void OnMouseLeave(MouseEventArgs e)
    {
        base.OnMouseLeave(e);
        IsHeaderHovered = false;
        UpdateCloseButtonVisibility();
        UpdateSurfaceState();
        HoverStateChanged?.Invoke(this, EventArgs.Empty);
    }

    private void HeaderBorder_Loaded(object sender, RoutedEventArgs e)
    {
        UpdateHeaderClip();
        UpdateSurfaceState();
    }

    private void OnHeaderCornerRadiusChanged(object? sender, EventArgs e) => UpdateHeaderClip();

    private void UpdateSurfaceState()
    {
        var duration = TryFindResource("Workspace.TabTransitionDuration") is Duration themeDuration
            ? themeDuration
            : new Duration(TimeSpan.FromMilliseconds(150));

        AnimateOpacity(HoverOverlay, IsHeaderHovered && !IsActive ? 1d : 0d, duration);
        AnimateOpacity(ActiveOverlay, IsActive ? 1d : 0d, duration);
    }

    private static void AnimateOpacity(UIElement target, double opacity, Duration duration)
    {
        if (duration.HasTimeSpan && duration.TimeSpan == TimeSpan.Zero)
        {
            target.BeginAnimation(UIElement.OpacityProperty, null);
            target.Opacity = opacity;
            return;
        }

        var animation = new DoubleAnimation
        {
            To = opacity,
            Duration = duration,
            EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
        };
        target.BeginAnimation(UIElement.OpacityProperty, animation, HandoffBehavior.SnapshotAndReplace);
    }

    private void HeaderBorder_SizeChanged(object sender, SizeChangedEventArgs e) => UpdateHeaderClip();

    private void UpdateHeaderClip()
    {
        var width = HeaderBorder.ActualWidth;
        var height = HeaderBorder.ActualHeight;
        if (width <= 0 || height <= 0)
        {
            HeaderBorder.Clip = null;
            return;
        }

        var radius = Math.Max(0, Math.Min(HeaderBorder.CornerRadius.TopLeft,
            Math.Min(width / 2, height)));
        var geometry = new StreamGeometry();
        using (var context = geometry.Open())
        {
            context.BeginFigure(new Point(0, height), true, true);
            context.LineTo(new Point(0, radius), true, false);
            if (radius > 0)
            {
                context.ArcTo(new Point(radius, 0), new Size(radius, radius), 0, false, SweepDirection.Clockwise, true, false);
                context.LineTo(new Point(width - radius, 0), true, false);
                context.ArcTo(new Point(width, radius), new Size(radius, radius), 0, false, SweepDirection.Clockwise, true, false);
            }
            else
            {
                context.LineTo(new Point(width, 0), true, false);
            }
            context.LineTo(new Point(width, height), true, false);
        }

        geometry.Freeze();
        HeaderBorder.Clip = geometry;
    }

    public bool IsDropTarget
    {
        get => (bool)GetValue(IsDropTargetProperty);
        private set => SetValue(IsDropTargetPropertyKey, value);
    }

    private static readonly DependencyPropertyKey IsDropTargetPropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(IsDropTarget), typeof(bool), typeof(TabHeader),
            new PropertyMetadata(false));

    public static readonly DependencyProperty IsDropTargetProperty = IsDropTargetPropertyKey.DependencyProperty;

    public bool IsDropAfter
    {
        get => (bool)GetValue(IsDropAfterProperty);
        private set => SetValue(IsDropAfterPropertyKey, value);
    }

    private static readonly DependencyPropertyKey IsDropAfterPropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(IsDropAfter), typeof(bool), typeof(TabHeader),
            new PropertyMetadata(false));

    public static readonly DependencyProperty IsDropAfterProperty = IsDropAfterPropertyKey.DependencyProperty;

    public event RoutedEventHandler? ActivateRequested;
    public event RoutedEventHandler? CloseRequested;
    public event EventHandler<WorkspaceTab>? DragRequested;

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

    private void UpdateActiveState()
    {
        IsActive = Tab is not null && ReferenceEquals(Manager?.ActiveTab, Tab);
        UpdateCloseButtonVisibility();
        UpdateSurfaceState();
    }

    private void Activate_Click(object sender, RoutedEventArgs e) => ActivateRequested?.Invoke(this, new RoutedEventArgs());

    private void Close_Click(object sender, RoutedEventArgs e)
    {
        if (Tab is { CanClose: true })
            CloseRequested?.Invoke(this, new RoutedEventArgs());
    }

    private void TabHeader_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (Tab is null || IsWithin(e.OriginalSource as DependencyObject, CloseButton))
        {
            _dragArmed = false;
            return;
        }

        _dragStartPoint = e.GetPosition(this);
        _dragArmed = true;
    }

    private void TabHeader_PreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e) => _dragArmed = false;

    private void TabHeader_PreviewMouseMove(object sender, MouseEventArgs e)
    {
        if (!_dragArmed || e.LeftButton != MouseButtonState.Pressed || Tab is not { } tab)
            return;

        var current = e.GetPosition(this);
        if (Math.Abs(current.X - _dragStartPoint.X) < SystemParameters.MinimumHorizontalDragDistance &&
            Math.Abs(current.Y - _dragStartPoint.Y) < SystemParameters.MinimumVerticalDragDistance)
            return;

        _dragArmed = false;

        // A child Button may still own mouse capture (especially for the already-active
        // tab). Release it before entering WPF's OLE drag loop so the gesture behaves
        // consistently for active and inactive tab headers.
        if (Mouse.Captured is not null)
            Mouse.Capture(null);

        System.Diagnostics.Debug.WriteLine($"[drag] header threshold crossed tab={tab.Id}");
        DragRequested?.Invoke(this, tab);
    }

    internal void SetDragPreview(bool active, bool after)
    {
        IsDropTarget = active;
        IsDropAfter = active && after;
    }

    private static bool IsWithin(DependencyObject? child, DependencyObject ancestor)
    {
        while (child is not null)
        {
            if (ReferenceEquals(child, ancestor))
                return true;

            child = child is Visual or Visual3D
                ? VisualTreeHelper.GetParent(child)
                : LogicalTreeHelper.GetParent(child);
        }

        return false;
    }

    private void TabHeader_DragEnter(object sender, DragEventArgs e) => UpdateDropTarget(e);

    private void TabHeader_DragOver(object sender, DragEventArgs e) => UpdateDropTarget(e);

    private void UpdateDropTarget(DragEventArgs e)
    {
        var pointer = e.GetPosition(this);
        IsDropAfter = FlowDirection == FlowDirection.RightToLeft
            ? pointer.X < ActualWidth / 2
            : pointer.X >= ActualWidth / 2;
        IsDropTarget = TryGetDropIndex(e, out _);
        e.Effects = IsDropTarget ? DragDropEffects.Move : DragDropEffects.None;
        e.Handled = true;
    }

    private bool TryGetDropIndex(DragEventArgs e, out int insertionIndex)
    {
        insertionIndex = -1;
        if (Tab is null || Manager is null || !e.Data.GetDataPresent(TabDragDataFormat))
            return false;

        var dragData = e.Data.GetData(TabDragDataFormat);
        IReadOnlyList<WorkspaceTab> sourceTabs;
        string sourceId;
        var sameWindow = true;

        if (dragData is WorkspaceTabDragData payload)
        {
            if (WorkspaceManager is null || string.IsNullOrWhiteSpace(WorkspaceWindowId) ||
                !ReferenceEquals(payload.Workspace, WorkspaceManager))
                return false;

            var sourceWindow = WorkspaceManager.Windows.FirstOrDefault(window =>
                string.Equals(window.Id, payload.SourceWindowId, StringComparison.Ordinal));
            if (sourceWindow is null)
                return false;

            sourceTabs = sourceWindow.TabManager.Tabs;
            sourceId = payload.TabId;
            sameWindow = string.Equals(payload.SourceWindowId, WorkspaceWindowId, StringComparison.Ordinal);
            if (sameWindow && !ReferenceEquals(sourceWindow.TabManager, Manager))
                return false;
        }
        else if (dragData is string localTabId)
        {
            sourceTabs = Manager.Tabs;
            sourceId = localTabId;
        }
        else
        {
            return false;
        }

        var sourceIndex = sourceTabs.ToList().FindIndex(tab =>
            string.Equals(tab.Id, sourceId, StringComparison.Ordinal));
        var targetIndex = Manager.Tabs.ToList().FindIndex(tab => ReferenceEquals(tab, Tab));
        if (sourceIndex < 0 || targetIndex < 0)
            return false;

        var source = sourceTabs[sourceIndex];
        var pointer = e.GetPosition(this);
        var dropAfter = FlowDirection == FlowDirection.RightToLeft
            ? pointer.X < ActualWidth / 2
            : pointer.X >= ActualWidth / 2;
        var requestedIndex = targetIndex + (dropAfter ? 1 : 0);
        insertionIndex = sameWindow && sourceIndex < requestedIndex
            ? requestedIndex - 1
            : requestedIndex;

        var pinnedCountAfterRemoval = Manager.Tabs.Count(tab => tab.IsPinned) -
            (sameWindow && source.IsPinned ? 1 : 0);
        var maximumIndex = Manager.Tabs.Count - (sameWindow ? 1 : 0);
        if (insertionIndex < 0 || insertionIndex > maximumIndex ||
            (sameWindow && insertionIndex == sourceIndex))
            return false;

        if ((source.IsPinned && insertionIndex > pinnedCountAfterRemoval) ||
            (!source.IsPinned && insertionIndex < pinnedCountAfterRemoval))
            return false;

        return true;
    }

    private void TabHeader_DragLeave(object sender, DragEventArgs e)
    {
        IsDropTarget = false;
        e.Handled = true;
    }

    private void TabHeader_Drop(object sender, DragEventArgs e)
    {
        try
        {
            if (TryGetDropIndex(e, out var insertionIndex))
            {
                var dragData = e.Data.GetData(TabDragDataFormat);
                var moved = dragData switch
                {
                    WorkspaceTabDragData payload when WorkspaceManager is not null &&
                        !string.IsNullOrWhiteSpace(WorkspaceWindowId) &&
                        ReferenceEquals(payload.Workspace, WorkspaceManager) =>
                        string.Equals(payload.SourceWindowId, WorkspaceWindowId, StringComparison.Ordinal)
                            ? Manager?.Move(payload.TabId, insertionIndex) == true
                            : WorkspaceManager.TransferTab(payload.SourceWindowId, WorkspaceWindowId, payload.TabId, insertionIndex),
                    string localTabId => Manager?.Move(localTabId, insertionIndex) == true,
                    _ => false
                };
                e.Effects = moved ? DragDropEffects.Move : DragDropEffects.None;
            }
            else
            {
                e.Effects = DragDropEffects.None;
            }
        }
        catch (InvalidOperationException)
        {
            e.Effects = DragDropEffects.None;
        }
        catch (ArgumentOutOfRangeException)
        {
            e.Effects = DragDropEffects.None;
        }
        finally
        {
            IsDropTarget = false;
            e.Handled = true;
        }
    }

    private ContextMenu BuildContextMenu()
    {
        var menu = new ContextMenu();
        var activate = new MenuItem();
        SetLocalizedHeader(activate, "Workspace.String.TabActivate", "Activate");
        activate.Click += (_, _) => ActivateRequested?.Invoke(this, new RoutedEventArgs());
        var pin = new MenuItem();
        SetLocalizedHeader(pin, "Workspace.String.TabPin", "Pin tab");
        pin.Click += (_, _) =>
        {
            if (Tab is { } tab)
                Manager?.SetPinned(tab.Id, !tab.IsPinned);
            RefreshContextMenu();
        };
        _moveToPrimaryMenuItem = new MenuItem();
        SetLocalizedHeader(_moveToPrimaryMenuItem, "Workspace.String.TabMoveToMain", "Move to main window");
        _moveToPrimaryMenuItem.Click += (_, _) =>
        {
            if (Tab is { } tab && !string.IsNullOrWhiteSpace(WorkspaceWindowId))
                FloatingWindowManager?.ReattachTab(WorkspaceWindowId, tab.Id);
        };
        _closeMenuItem = new MenuItem();
        SetLocalizedHeader(_closeMenuItem, "Workspace.String.TabClose", "Close tab");
        _closeMenuItem.Click += (_, _) => Close_Click(this, new RoutedEventArgs());
        _moveToPrimarySeparator = new Separator();
        menu.Items.Add(activate);
        menu.Items.Add(pin);
        menu.Items.Add(_moveToPrimarySeparator);
        menu.Items.Add(_moveToPrimaryMenuItem);
        menu.Items.Add(_closeMenuItem);
        return menu;
    }

    private void SetLocalizedHeader(MenuItem item, string resourceKey, string fallback)
    {
        if (TryFindResource(resourceKey) is not null)
            item.SetResourceReference(MenuItem.HeaderProperty, resourceKey);
        else
            item.Header = fallback;
    }

    private void RefreshContextMenu()
    {
        if (ContextMenu?.Items.Count >= 5 && ContextMenu.Items[1] is MenuItem pin && Tab is { } tab)
        {
            SetLocalizedHeader(pin,
                tab.IsPinned ? "Workspace.String.TabUnpin" : "Workspace.String.TabPin",
                tab.IsPinned ? "Unpin tab" : "Pin tab");
            _closeMenuItem!.IsEnabled = tab.CanClose;

            var canReattach = FloatingWindowManager is not null &&
                !string.IsNullOrWhiteSpace(WorkspaceWindowId) &&
                !string.Equals(WorkspaceWindowId, FloatingWindowManager.PrimaryWindowId, StringComparison.Ordinal);
            _moveToPrimaryMenuItem!.Visibility = canReattach ? Visibility.Visible : Visibility.Collapsed;
            _moveToPrimaryMenuItem.IsEnabled = canReattach;
            _moveToPrimarySeparator!.Visibility = canReattach ? Visibility.Visible : Visibility.Collapsed;
        }
    }
}
