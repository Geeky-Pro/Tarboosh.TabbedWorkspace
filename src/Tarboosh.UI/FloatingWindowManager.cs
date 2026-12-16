using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Interop;
using Tarboosh.TabbedWorkspace;
using Tarboosh.TabbedWorkspace.Models;

namespace Tarboosh.UI;

/// <summary>
/// Coordinates WPF floating hosts for logical workspace windows. Core remains unaware of WPF.
/// </summary>
public sealed class FloatingWindowManager
{
    private static readonly object PrimaryOwnershipSync = new();
    private static readonly ConditionalWeakTable<WorkspaceManager, PrimaryOwnershipRegistration> PrimaryOwnerships = new();

    private readonly WorkspaceManager _workspace;
    private readonly Func<WorkspaceWindow, Window> _windowFactory;
    private readonly Dictionary<string, Window> _windows = new(StringComparer.Ordinal);
    private readonly HashSet<string> _floatingWindowIds = new(StringComparer.Ordinal);
    private readonly HashSet<string> _windowsClosing = new(StringComparer.Ordinal);
    private readonly Dictionary<string, WorkspaceWindow> _closingLogicalWindows = new(StringComparer.Ordinal);
    private readonly Dictionary<string, int> _dragHoldCounts = new(StringComparer.Ordinal);
    private readonly Dictionary<string, WorkspaceWindowPlacementTracker> _placementTrackers = new(StringComparer.Ordinal);
    private bool _isShuttingDown;
    private int _emptyFloatingWindowClosureDeferrals;

    public FloatingWindowManager(
        WorkspaceManager workspace,
        Func<WorkspaceWindow, Window> windowFactory)
    {
        _workspace = workspace ?? throw new ArgumentNullException(nameof(workspace));
        _windowFactory = windowFactory ?? throw new ArgumentNullException(nameof(windowFactory));
    }

    public WorkspaceManager Workspace => _workspace;
    public string? PrimaryWindowId { get; private set; }
    public IReadOnlyDictionary<string, Window> Windows => _windows;

    public event EventHandler<WorkspaceWindow>? FloatingWindowCreated;
    public event EventHandler<WorkspaceWindow>? FloatingWindowClosed;

    internal void ReservePrimaryOwnership()
    {
        lock (PrimaryOwnershipSync)
        {
            if (PrimaryOwnerships.TryGetValue(_workspace, out var registration))
            {
                if (!ReferenceEquals(registration.Owner, this))
                    throw new InvalidOperationException(
                        "A WorkspaceManager can be owned by exactly one primary workspace host. Use a separate WorkspaceManager for each independent primary window.");

                return;
            }

            PrimaryOwnerships.Add(_workspace, new PrimaryOwnershipRegistration(this));
        }
    }

    internal void ReleasePrimaryOwnership()
    {
        lock (PrimaryOwnershipSync)
        {
            if (PrimaryOwnerships.TryGetValue(_workspace, out var registration) &&
                ReferenceEquals(registration.Owner, this))
                PrimaryOwnerships.Remove(_workspace);

        }
    }

    private sealed record PrimaryOwnershipRegistration(FloatingWindowManager Owner);

    /// <summary>Associates the application's primary WPF window with an existing logical workspace window.</summary>
    public void RegisterPrimaryWindow(string workspaceWindowId, Window window)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(workspaceWindowId);
        ArgumentNullException.ThrowIfNull(window);
        if (_workspace.Windows.All(item => !string.Equals(item.Id, workspaceWindowId, StringComparison.Ordinal)))
            throw new ArgumentException("The logical workspace window is not registered.", nameof(workspaceWindowId));
        if (PrimaryWindowId is not null)
            throw new InvalidOperationException("A primary workspace window is already registered.");
        if (_windows.ContainsKey(workspaceWindowId))
            throw new InvalidOperationException("A WPF host is already registered for this workspace window.");

        ReservePrimaryOwnership();
        try
        {
            PrimaryWindowId = workspaceWindowId;
            _windows.Add(workspaceWindowId, window);
            _placementTrackers[workspaceWindowId] = new WorkspaceWindowPlacementTracker(
                window,
                _workspace.Windows.Single(item => string.Equals(item.Id, workspaceWindowId, StringComparison.Ordinal)));
        }
        catch
        {
            _windows.Remove(workspaceWindowId);
            PrimaryWindowId = null;
            ReleasePrimaryOwnership();
            throw;
        }
    }

    public Window? GetWindow(string workspaceWindowId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(workspaceWindowId);
        return _windows.TryGetValue(workspaceWindowId, out var window) ? window : null;
    }

    internal bool ShouldMoveFloatingHostWithSingleTab(string workspaceWindowId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(workspaceWindowId);

        if (string.Equals(workspaceWindowId, PrimaryWindowId, StringComparison.Ordinal) ||
            !_floatingWindowIds.Contains(workspaceWindowId) ||
            !_windows.ContainsKey(workspaceWindowId))
            return false;

        var logicalWindow = _workspace.Windows.FirstOrDefault(item =>
            string.Equals(item.Id, workspaceWindowId, StringComparison.Ordinal));
        return logicalWindow?.TabManager.Tabs.Count == 1;
    }
 
    /// <summary>
    /// Keeps an existing floating host alive while a drag session temporarily transfers
    /// its final tab elsewhere. Dispose the returned lease after commit or rollback.
    /// </summary>
    public IDisposable AcquireDragHold(string workspaceWindowId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(workspaceWindowId);
        if (!_floatingWindowIds.Contains(workspaceWindowId) ||
            !_windows.ContainsKey(workspaceWindowId))
            return EmptyDisposable.Instance;

        _dragHoldCounts.TryGetValue(workspaceWindowId, out var count);
        _dragHoldCounts[workspaceWindowId] = count + 1;
        return new DragHoldLease(this, workspaceWindowId);
    }

    /// <summary>Temporarily prevents floating hosts from closing automatically when their final tab is removed.</summary>
    public IDisposable DeferEmptyFloatingWindowClosure()
    {
        _emptyFloatingWindowClosureDeferrals++;
        return new EmptyFloatingWindowClosureDeferral(this);
    }

    private void ReleaseEmptyFloatingWindowClosureDeferral()
    {
        if (Interlocked.Decrement(ref _emptyFloatingWindowClosureDeferrals) != 0)
            return;

        ReconcileEmptyFloatingWindows();
    }

    private void ReconcileEmptyFloatingWindows()
    {
        if (_isShuttingDown)
            return;

        foreach (var logicalWindow in _workspace.Windows.ToArray())
        {
            if (string.Equals(logicalWindow.Id, PrimaryWindowId, StringComparison.Ordinal) ||
                !_floatingWindowIds.Contains(logicalWindow.Id) ||
                _windowsClosing.Contains(logicalWindow.Id) ||
                _dragHoldCounts.ContainsKey(logicalWindow.Id) ||
                logicalWindow.TabManager.Tabs.Count != 0)
                continue;

            if (_windows.TryGetValue(logicalWindow.Id, out var window))
                window.Close();
        }
    }

    private sealed class EmptyFloatingWindowClosureDeferral : IDisposable
    {
        private FloatingWindowManager? _owner;

        public EmptyFloatingWindowClosureDeferral(FloatingWindowManager owner) => _owner = owner;

        public void Dispose() =>
            Interlocked.Exchange(ref _owner, null)?.ReleaseEmptyFloatingWindowClosureDeferral();
    }

    private void ReleaseDragHold(string workspaceWindowId)
    {
        if (!_dragHoldCounts.TryGetValue(workspaceWindowId, out var count))
            return;

        if (count > 1)
        {
            _dragHoldCounts[workspaceWindowId] = count - 1;
            return;
        }

        _dragHoldCounts.Remove(workspaceWindowId);
        if (_isShuttingDown)
            return;

        var logicalWindow = _workspace.Windows.FirstOrDefault(item =>
            string.Equals(item.Id, workspaceWindowId, StringComparison.Ordinal));
        if (logicalWindow is not null && logicalWindow.TabManager.Tabs.Count == 0 &&
            _windows.TryGetValue(workspaceWindowId, out var host))
            host.Close();
    }

    private sealed class DragHoldLease : IDisposable
    {
        private FloatingWindowManager? _owner;
        private readonly string _workspaceWindowId;

        public DragHoldLease(FloatingWindowManager owner, string workspaceWindowId)
        {
            _owner = owner;
            _workspaceWindowId = workspaceWindowId;
        }

        public void Dispose() =>
            Interlocked.Exchange(ref _owner, null)?.ReleaseDragHold(_workspaceWindowId);
    }

    private sealed class EmptyDisposable : IDisposable
    {
        public static EmptyDisposable Instance { get; } = new();
        public void Dispose() { }
    }

    /// <summary>
    /// Moves a tab into a newly-created floating WPF window. When supplied, <paramref name="screenPosition"/>
    /// is the window's top-left position in WPF device-independent screen coordinates (DIPs).
    /// The new logical window is removed again if host creation or transfer fails, so the source tab
    /// remains owned by its source.
    /// </summary>
    public Window TearOffTab(string sourceWindowId, string tabId, Point? screenPosition = null, bool activate = true, bool ownedBySource = false)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceWindowId);
        ArgumentException.ThrowIfNullOrWhiteSpace(tabId);
        if (_isShuttingDown)
            throw new InvalidOperationException("The floating window manager is shutting down.");
        if (PrimaryWindowId is null)
            throw new InvalidOperationException("Register a primary workspace window before tearing off tabs.");
        if (_workspace.Windows.All(item => !string.Equals(item.Id, sourceWindowId, StringComparison.Ordinal)))
            throw new ArgumentException("The source logical window is not registered.", nameof(sourceWindowId));

        var source = _workspace.Windows.Single(item => string.Equals(item.Id, sourceWindowId, StringComparison.Ordinal));
        if (source.TabManager.Tabs.All(tab => !string.Equals(tab.Id, tabId, StringComparison.Ordinal)))
            throw new ArgumentException("The tab does not belong to the source workspace window.", nameof(tabId));

        var logicalWindow = _workspace.CreateWindow(activate: true);
        Window? floatingWindow = null;
        try
        {
            floatingWindow = _windowFactory(logicalWindow)
                ?? throw new InvalidOperationException("The floating window factory returned null.");

            if (_windows.TryGetValue(sourceWindowId, out var sourceHost))
                InheritFloatingWindowPresentation(sourceHost, floatingWindow, screenPosition);

            if (!_workspace.TransferTab(sourceWindowId, logicalWindow.Id, tabId))
                throw new InvalidOperationException("The tab could not be transferred to the floating workspace.");

            RegisterFloatingWindow(logicalWindow, floatingWindow);
            if (ownedBySource && _windows.TryGetValue(sourceWindowId, out var owner) &&
                !ReferenceEquals(owner, floatingWindow) && owner.IsVisible)
                floatingWindow.Owner = owner;

            if (screenPosition is { } position)
            {
                floatingWindow.WindowStartupLocation = WindowStartupLocation.Manual;
                floatingWindow.Left = position.X;
                floatingWindow.Top = position.Y;
            }

            floatingWindow.ShowActivated = activate;
            floatingWindow.Show();
            if (activate)
                floatingWindow.Activate();
            return floatingWindow;
        }
        catch
        {
            if (_windows.ContainsKey(logicalWindow.Id))
            {
                DetachFloatingWindowHandlers(floatingWindow!);
                _windows.Remove(logicalWindow.Id);
                _floatingWindowIds.Remove(logicalWindow.Id);
            }

            if (logicalWindow.TabManager.Tabs.Any(tab => string.Equals(tab.Id, tabId, StringComparison.Ordinal)))
                _workspace.TransferTab(logicalWindow.Id, sourceWindowId, tabId);

            if (floatingWindow is not null)
                floatingWindow.Close();
            _workspace.RemoveWindow(logicalWindow.Id);
            throw;
        }
    }

    /// <summary>Moves one tab from a floating workspace window back to the primary workspace.</summary>
    public bool ReattachTab(string sourceWindowId, string tabId, bool activate = true)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceWindowId);
        ArgumentException.ThrowIfNullOrWhiteSpace(tabId);
        if (PrimaryWindowId is null ||
            string.Equals(sourceWindowId, PrimaryWindowId, StringComparison.Ordinal))
            return false;

        var source = _workspace.Windows.FirstOrDefault(item =>
            string.Equals(item.Id, sourceWindowId, StringComparison.Ordinal));
        if (source is null || source.TabManager.Tabs.All(tab =>
                !string.Equals(tab.Id, tabId, StringComparison.Ordinal)))
            return false;

        if (!_workspace.TransferTab(sourceWindowId, PrimaryWindowId, tabId, activate: activate))
            return false;

        // The TabRemoved observer closes the host when this was its final tab.
        return true;
    }

    /// <summary>Shuts down floating hosts and releases primary ownership; call when the primary host is closing or this coordinator is being permanently replaced.</summary>
    public void Shutdown()
    {
        if (_isShuttingDown)
            return;

        _isShuttingDown = true;
        try
        {
            _dragHoldCounts.Clear();
            foreach (var id in _floatingWindowIds.ToArray())
            {
                if (!_windows.TryGetValue(id, out var window))
                    continue;

                ReattachAllTabs(id);
                DetachFloatingWindowHandlers(window);
                if (window is TabbedWindow tabbedWindow)
                    tabbedWindow.AllowClose();
                _windows.Remove(id);
                _floatingWindowIds.Remove(id);
                window.Close();
                var logicalWindow = _workspace.Windows.FirstOrDefault(item =>
                    string.Equals(item.Id, id, StringComparison.Ordinal));
                if (logicalWindow is not null && logicalWindow.TabManager.Tabs.Count == 0)
                    _workspace.RemoveWindow(id);
            }

            if (PrimaryWindowId is { } primaryId &&
                _placementTrackers.Remove(primaryId, out var primaryTracker))
                primaryTracker.Dispose();

            ReleasePrimaryOwnership();
        }
        catch
        {
            // A failed shutdown is retryable. Keep primary ownership while this coordinator
            // is still attached, and allow a later call to finish the remaining cleanup.
            _isShuttingDown = false;
            throw;
        }
    }

    private static void InheritFloatingWindowPresentation(Window source, Window floating, Point? screenPosition)
    {
        floating.FlowDirection = source.FlowDirection;

        // Use the monitor at the requested tear-off position when available; otherwise use
        // the monitor containing the source host. Monitor work areas are returned in physical
        // pixels, so convert them to DIPs using that monitor's effective DPI.
        var workArea = GetMonitorWorkArea(source, screenPosition);

        // Respect each dimension independently when a factory explicitly configured it.
        // An unmeasured source dimension is not inherited: leave the factory/default value alone.
        if (double.IsNaN(floating.Width) && IsFinitePositive(source.ActualWidth))
            floating.Width = Math.Min(source.ActualWidth, workArea.Width);
        if (double.IsNaN(floating.Height) && IsFinitePositive(source.ActualHeight))
            floating.Height = Math.Min(source.ActualHeight, workArea.Height);
    }

    private static bool IsFinitePositive(double value) =>
        value > 0d && !double.IsNaN(value) && !double.IsInfinity(value);

    private static Size GetMonitorWorkArea(Window source, Point? screenPosition)
    {
        var sourceHandle = new WindowInteropHelper(source).Handle;
        var monitor = screenPosition is { } position
            ? MonitorFromPoint(ToNativeScreenPoint(source, position), MonitorDefaultToNearest)
            : sourceHandle != IntPtr.Zero
                ? MonitorFromWindow(sourceHandle, MonitorDefaultToNearest)
                : MonitorFromPoint(new NativePoint(0, 0), MonitorDefaultToNearest);

        var info = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>() };
        if (monitor == IntPtr.Zero || !GetMonitorInfo(monitor, ref info))
        {
            var fallback = SystemParameters.WorkArea;
            return new Size(Math.Max(1d, fallback.Width), Math.Max(1d, fallback.Height));
        }

        var dpiX = 96u;
        var dpiY = 96u;
        try
        {
            _ = GetDpiForMonitor(monitor, MonitorDpiType.Effective, out dpiX, out dpiY);
        }
        catch (DllNotFoundException) { }
        catch (EntryPointNotFoundException) { }

        var scaleX = dpiX > 0 ? dpiX / 96d : 1d;
        var scaleY = dpiY > 0 ? dpiY / 96d : 1d;
        var width = (info.WorkArea.Right - info.WorkArea.Left) / scaleX;
        var height = (info.WorkArea.Bottom - info.WorkArea.Top) / scaleY;
        return new Size(Math.Max(1d, width), Math.Max(1d, height));
    }

    private static NativePoint ToNativeScreenPoint(Window source, Point screenPosition)
    {
        // TearOffTab's public position is expressed in WPF DIPs. Convert through the
        // source visual when possible so MonitorFromPoint receives native screen pixels.
        if (source.IsVisible && !double.IsNaN(source.Left) && !double.IsNaN(source.Top))
        {
            try
            {
                var sourceRelativePoint = new Point(
                    screenPosition.X - source.Left,
                    screenPosition.Y - source.Top);
                var devicePoint = source.PointToScreen(sourceRelativePoint);
                return new NativePoint(
                    (int)Math.Round(devicePoint.X),
                    (int)Math.Round(devicePoint.Y));
            }
            catch (InvalidOperationException)
            {
                // A source without a presentation source falls back to the supplied coordinates.
            }
        }

        return new NativePoint((int)Math.Round(screenPosition.X), (int)Math.Round(screenPosition.Y));
    }

    private const uint MonitorDefaultToNearest = 2;

    [DllImport("user32.dll")]
    private static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint flags);

    [DllImport("user32.dll")]
    private static extern IntPtr MonitorFromPoint(NativePoint point, uint flags);

    [DllImport("user32.dll", CharSet = CharSet.Auto)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetMonitorInfo(IntPtr monitor, ref MonitorInfo info);

    [DllImport("shcore.dll")]
    private static extern int GetDpiForMonitor(IntPtr monitor, MonitorDpiType dpiType, out uint dpiX, out uint dpiY);

    private enum MonitorDpiType
    {
        Effective = 0
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativePoint
    {
        public NativePoint(int x, int y) { X = x; Y = y; }
        public int X;
        public int Y;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
    private struct MonitorInfo
    {
        public int Size;
        public NativeRect MonitorArea;
        public NativeRect WorkArea;
        public uint Flags;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeRect
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    private void RegisterFloatingWindow(WorkspaceWindow logicalWindow, Window window)
    {
        if (_windows.ContainsKey(logicalWindow.Id))
            throw new InvalidOperationException("A WPF host is already registered for this workspace window.");

        _windows.Add(logicalWindow.Id, window);
        _floatingWindowIds.Add(logicalWindow.Id);
        _placementTrackers[logicalWindow.Id] = new WorkspaceWindowPlacementTracker(window, logicalWindow);
        logicalWindow.TabManager.TabRemoved += OnFloatingTabRemoved;
        window.Closing += OnFloatingWindowClosing;
        window.Closed += OnFloatingWindowClosed;
        FloatingWindowCreated?.Invoke(this, logicalWindow);
    }

    private void OnFloatingWindowClosing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        if (_isShuttingDown || sender is not Window window)
            return;

        var id = FindWindowId(window);
        if (id is null)
        {
            e.Cancel = true;
            return;
        }

        // Closing a floating window closes its tabs (the host's own closing
        // handler runs the unsaved-changes guard); tabs are no longer
        // returned to the primary window automatically.
        _windowsClosing.Add(id);
        var logical = _workspace.Windows.FirstOrDefault(item =>
            string.Equals(item.Id, id, StringComparison.Ordinal));
        if (logical is not null)
            _closingLogicalWindows[id] = logical;
    }

    private void OnFloatingWindowClosed(object? sender, EventArgs e)
    {
        if (sender is not Window window)
            return;

        var id = FindWindowId(window);
        if (id is null)
            return;

        DetachFloatingWindowHandlers(window);
        _windowsClosing.Remove(id);
        _windows.Remove(id);
        _floatingWindowIds.Remove(id);
        _closingLogicalWindows.TryGetValue(id, out var closingLogical);
        _closingLogicalWindows.Remove(id);

        var logicalWindow = _workspace.Windows.FirstOrDefault(item =>
            string.Equals(item.Id, id, StringComparison.Ordinal));
        if (logicalWindow is not null)
        {
            // A custom host factory may not close tabs itself; close them
            // here so they are never orphaned without a window.
            if (logicalWindow.TabManager.Tabs.Count > 0)
                _ = _workspace.CloseWindowAsync(id);
            else
                _workspace.RemoveWindow(id);
            FloatingWindowClosed?.Invoke(this, logicalWindow);
        }
        else if (closingLogical is not null)
        {
            // TabbedWindow already closed the logical window during its
            // closing handler; still raise the closed notification.
            FloatingWindowClosed?.Invoke(this, closingLogical);
        }
    }

    private void OnFloatingTabRemoved(object? sender, WorkspaceTab tab)
    {
        if (_isShuttingDown || _emptyFloatingWindowClosureDeferrals > 0 ||
            sender is not TabManager tabManager || tabManager.Tabs.Count != 0)
            return;

        var logicalWindow = _workspace.Windows.FirstOrDefault(item =>
            ReferenceEquals(item.TabManager, tabManager));
        if (logicalWindow is null || _windowsClosing.Contains(logicalWindow.Id) ||
            _dragHoldCounts.ContainsKey(logicalWindow.Id))
            return;

        if (_windows.TryGetValue(logicalWindow.Id, out var window))
            window.Close();
    }

    /// <summary>Clears the pending-close state when a host cancels its asynchronous window-close workflow.</summary>
    public void ClearClosingMarker(string windowId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(windowId);
        _windowsClosing.Remove(windowId);
        _closingLogicalWindows.Remove(windowId);
    }

    private bool ReattachAllTabs(string floatingWindowId)
    {
        if (PrimaryWindowId is null)
            return false;

        var floating = _workspace.Windows.FirstOrDefault(item =>
            string.Equals(item.Id, floatingWindowId, StringComparison.Ordinal));
        var primary = _workspace.Windows.FirstOrDefault(item =>
            string.Equals(item.Id, PrimaryWindowId, StringComparison.Ordinal));
        if (floating is null || primary is null)
            return false;

        if (floating.TabManager.Tabs.Any(tab =>
                primary.TabManager.Tabs.Any(existing => string.Equals(existing.Id, tab.Id, StringComparison.Ordinal))))
            return false;

        foreach (var tab in floating.TabManager.Tabs.ToArray())
        {
            if (!_workspace.TransferTab(floatingWindowId, PrimaryWindowId, tab.Id, activate: false))
                return false;
        }

        if (primary.TabManager.ActiveTab is null && primary.TabManager.Tabs.Count > 0)
            primary.TabManager.Activate(primary.TabManager.Tabs[0].Id);

        return floating.TabManager.Tabs.Count == 0;
    }

    private string? FindWindowId(Window window) =>
        _windows.FirstOrDefault(pair => ReferenceEquals(pair.Value, window)).Key;

    private void DetachFloatingWindowHandlers(Window window)
    {
        var id = FindWindowId(window);
        var logicalWindow = id is null ? null : _workspace.Windows.FirstOrDefault(item =>
            string.Equals(item.Id, id, StringComparison.Ordinal));
        if (logicalWindow is not null)
            logicalWindow.TabManager.TabRemoved -= OnFloatingTabRemoved;
        if (id is not null && _placementTrackers.Remove(id, out var tracker))
            tracker.Dispose();

        window.Closing -= OnFloatingWindowClosing;
        window.Closed -= OnFloatingWindowClosed;
    }
}
