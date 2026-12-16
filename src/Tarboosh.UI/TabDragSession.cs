using System;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;
using Tarboosh.TabbedWorkspace.Models;
using Tarboosh.UI.Controls;

namespace Tarboosh.UI;

/// <summary>
/// Owns one continuous left-button tab gesture. Logical ownership changes only at
/// tear-off/commit boundaries; WPF views are always created by their destination host.
/// </summary>
internal sealed class TabDragSession : IDisposable
{
    private readonly TabStrip _originStrip;
    private readonly FloatingWindowManager _manager;
    private readonly string _originWindowId;
    private readonly string _tabId;
    private readonly Window _originHost;
    private readonly Point _pointerOffsetInHeader;
    private readonly IDisposable _originHold;
    private readonly DispatcherTimer _autoScrollTimer;
    private Point _lastPointerDevicePosition;
    private string _currentWindowId;
    private Window? _floatingHost;
    private TabStrip? _previewStrip;
    private int? _previewIndex;
    private bool _isDetached;
    private bool _disposed;

    public TabDragSession(
        TabStrip originStrip,
        TabHeader originHeader,
        WorkspaceTab tab,
        FloatingWindowManager manager,
        string originWindowId,
        Window originHost,
        Point pointerOffsetInHeader)
    {
        _originStrip = originStrip ?? throw new ArgumentNullException(nameof(originStrip));
        ArgumentNullException.ThrowIfNull(originHeader);
        ArgumentNullException.ThrowIfNull(tab);
        _manager = manager ?? throw new ArgumentNullException(nameof(manager));
        _originWindowId = string.IsNullOrWhiteSpace(originWindowId)
            ? throw new ArgumentException("A source workspace window ID is required.", nameof(originWindowId))
            : originWindowId;
        _originHost = originHost ?? throw new ArgumentNullException(nameof(originHost));
        _tabId = tab.Id;
        _currentWindowId = originWindowId;
        _pointerOffsetInHeader = pointerOffsetInHeader;
        _originHold = manager.AcquireDragHold(originWindowId);
        _autoScrollTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(90) };
        _autoScrollTimer.Tick += AutoScrollTimer_Tick;
    }

    public void Update(Point deviceScreenPosition)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        _lastPointerDevicePosition = deviceScreenPosition;

        if (!_isDetached && !_originStrip.IsPointInsideDropSurface(deviceScreenPosition))
            Detach(deviceScreenPosition);

        if (_isDetached)
            MoveFloatingHost(deviceScreenPosition);

        UpdatePreview(deviceScreenPosition);
    }

    public void Complete(Point deviceScreenPosition)
    {
        if (_disposed)
            return;

        Update(deviceScreenPosition);
        if (_previewStrip is not null && _previewIndex is { } insertionIndex &&
            !string.IsNullOrWhiteSpace(_previewStrip.WorkspaceWindowId))
        {
            var destinationId = _previewStrip.WorkspaceWindowId;
            if (_isDetached)
            {
                if (!string.Equals(destinationId, _currentWindowId, StringComparison.Ordinal))
                    _manager.Workspace.TransferTab(_currentWindowId, destinationId, _tabId, insertionIndex);
            }
            else if (string.Equals(destinationId, _originWindowId, StringComparison.Ordinal))
            {
                _originStrip.Manager?.Move(_tabId, insertionIndex);
            }
            else
            {
                _manager.Workspace.TransferTab(_originWindowId, destinationId, _tabId, insertionIndex);
            }
        }

        Dispose();
    }

    public void Cancel()
    {
        if (_disposed)
            return;

        if (_isDetached && ContainsTab(_currentWindowId))
        {
            var destinationId = ContainsWindow(_originWindowId)
                ? _originWindowId
                : _manager.PrimaryWindowId;

            if (!string.IsNullOrWhiteSpace(destinationId) && ContainsWindow(destinationId))
            {
                var sourceTab = FindTab(_currentWindowId);
                var destination = _manager.Workspace.Windows.First(window =>
                    string.Equals(window.Id, destinationId, StringComparison.Ordinal));
                var insertionIndex = sourceTab?.IsPinned == true
                    ? destination.TabManager.Tabs.Count(tab => tab.IsPinned)
                    : destination.TabManager.Tabs.Count;
                _manager.Workspace.TransferTab(_currentWindowId, destinationId, _tabId, insertionIndex);
            }
        }

        Dispose();
    }

    private void Detach(Point deviceScreenPosition)
    {
        // Browser behavior: when a floating window contains only the dragged tab,
        // move that window itself. Creating a second host would leave the original
        // empty window behind and make the gesture feel like only the tab moved.
        if (_manager.ShouldMoveFloatingHostWithSingleTab(_originWindowId))
        {
            _floatingHost = _originHost;
            _currentWindowId = _originWindowId;
            _isDetached = true;
            return;
        }

        var screenPosition = TabStrip.ConvertDeviceToDips(_originHost, deviceScreenPosition);
        _floatingHost = _manager.TearOffTab(_originWindowId, _tabId, screenPosition, activate: false, ownedBySource: false);
        _floatingHost.Topmost = true;
        _currentWindowId = _manager.Windows.First(pair => ReferenceEquals(pair.Value, _floatingHost)).Key;
        _isDetached = true;
    }

    private void MoveFloatingHost(Point deviceScreenPosition)
    {
        if (_floatingHost is null || !_floatingHost.IsVisible)
            return;

        _floatingHost.UpdateLayout();
        var header = FindTabHeader(_floatingHost, _tabId);
        if (header is null)
            return;

        // Anchor by the grab point's real screen position instead of layout
        // math: RTL mirroring and DPI scaling made the window flee left of
        // the cursor. PointToScreen and the cursor are both device pixels,
        // so their delta is exact; convert only the delta to DIPs.
        var grabScreen = header.PointToScreen(_pointerOffsetInHeader);
        var deltaDevice = new Point(
            deviceScreenPosition.X - grabScreen.X,
            deviceScreenPosition.Y - grabScreen.Y);
        var transform = PresentationSource.FromVisual(_floatingHost)?.CompositionTarget?.TransformFromDevice
            ?? Matrix.Identity;
        _floatingHost.Left += deltaDevice.X * transform.M11;
        _floatingHost.Top += deltaDevice.Y * transform.M22;
    }

    private void UpdatePreview(Point deviceScreenPosition)
    {
        ClearPreview();

        foreach (var pair in _manager.Windows)
        {
            if (_isDetached && string.Equals(pair.Key, _currentWindowId, StringComparison.Ordinal))
                continue;

            var host = pair.Value;
            if (!host.IsVisible)
                continue;

            var strip = FindTabStrip(host);
            if (strip is null ||
                !strip.TryGetDropIndexFromScreen(
                    deviceScreenPosition,
                    _currentWindowId,
                    _tabId,
                    out var insertionIndex,
                    out var targetHeader,
                    out var dropAfter,
                    out var emptyStrip))
                continue;

            _previewStrip = strip;
            _previewIndex = insertionIndex;
            strip.ShowDragPreview(targetHeader, dropAfter, emptyStrip);
            if (!_isDetached && ReferenceEquals(strip, _originStrip))
                strip.UpdateDragMotion(_tabId, insertionIndex,
                    strip.PointFromScreen(deviceScreenPosition), _pointerOffsetInHeader.X);
            if (strip.IsNearHorizontalScrollEdge(deviceScreenPosition))
                _autoScrollTimer.Start();
            else
                _autoScrollTimer.Stop();
            if (_isDetached && _floatingHost is { IsVisible: true })
                _floatingHost.Opacity = 0.12;
            return;
        }

        _autoScrollTimer.Stop();
    }

    private void ClearPreview()
    {
        _previewStrip?.ClearDragPreview();
        if (_floatingHost is { IsVisible: true })
            _floatingHost.Opacity = 1;
        _previewStrip = null;
        _previewIndex = null;
    }

    private void AutoScrollTimer_Tick(object? sender, EventArgs e)
    {
        var target = _previewStrip;
        if (target is null || !target.ScrollForDrag(_lastPointerDevicePosition))
        {
            _autoScrollTimer.Stop();
            return;
        }

        UpdatePreview(_lastPointerDevicePosition);
    }

    private bool ContainsWindow(string id) =>
        _manager.Workspace.Windows.Any(window => string.Equals(window.Id, id, StringComparison.Ordinal));

    private bool ContainsTab(string windowId) =>
        _manager.Workspace.Windows.FirstOrDefault(window =>
            string.Equals(window.Id, windowId, StringComparison.Ordinal))?
            .TabManager.Tabs.Any(tab => string.Equals(tab.Id, _tabId, StringComparison.Ordinal)) == true;

    private WorkspaceTab? FindTab(string windowId) =>
        _manager.Workspace.Windows.FirstOrDefault(window =>
            string.Equals(window.Id, windowId, StringComparison.Ordinal))?
            .TabManager.Tabs.FirstOrDefault(tab => string.Equals(tab.Id, _tabId, StringComparison.Ordinal));

    private static TabStrip? FindTabStrip(DependencyObject root)
    {
        if (root is TabStrip strip)
            return strip;

        for (var index = 0; index < VisualTreeHelper.GetChildrenCount(root); index++)
        {
            var result = FindTabStrip(VisualTreeHelper.GetChild(root, index));
            if (result is not null)
                return result;
        }

        return null;
    }

    private static TabHeader? FindTabHeader(DependencyObject root, string tabId)
    {
        if (root is TabHeader header && string.Equals(header.Tab?.Id, tabId, StringComparison.Ordinal))
            return header;

        for (var index = 0; index < VisualTreeHelper.GetChildrenCount(root); index++)
        {
            var result = FindTabHeader(VisualTreeHelper.GetChild(root, index), tabId);
            if (result is not null)
                return result;
        }

        return null;
    }

    public void Dispose()
    {
        _originStrip.ClearDragMotion();
        if (_disposed)
            return;

        _disposed = true;
        _autoScrollTimer.Stop();
        _autoScrollTimer.Tick -= AutoScrollTimer_Tick;
        ClearPreview();
        if (_floatingHost is { IsVisible: true } && ContainsTab(_currentWindowId))
        {
            _floatingHost.Topmost = false;
            _floatingHost.Activate();
        }
        _originHold.Dispose();
    }
}
