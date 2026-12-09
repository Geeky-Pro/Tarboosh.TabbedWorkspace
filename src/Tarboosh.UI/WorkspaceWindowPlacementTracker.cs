using System;
using System.Windows;
using Tarboosh.TabbedWorkspace;

namespace Tarboosh.UI;

/// <summary>Tracks WPF window bounds into the Core layout-only placement descriptor.</summary>
public sealed class WorkspaceWindowPlacementTracker : IDisposable
{
    private readonly Window _window;
    private readonly WorkspaceWindow _workspaceWindow;
    private bool _disposed;

    public WorkspaceWindowPlacementTracker(Window window, WorkspaceWindow workspaceWindow)
    {
        _window = window ?? throw new ArgumentNullException(nameof(window));
        _workspaceWindow = workspaceWindow ?? throw new ArgumentNullException(nameof(workspaceWindow));

        ApplySavedPlacement(_window, _workspaceWindow.Placement);
        _window.LocationChanged += OnPlacementChanged;
        _window.SizeChanged += OnSizeChanged;
        _window.StateChanged += OnStateChanged;
        CapturePlacement();
    }

    public static void ApplySavedPlacement(Window window, WorkspaceWindowPlacement? placement)
    {
        ArgumentNullException.ThrowIfNull(window);
        if (placement is null)
            return;

        var workArea = SystemParameters.WorkArea;
        var virtualLeft = SystemParameters.VirtualScreenLeft;
        var virtualTop = SystemParameters.VirtualScreenTop;
        var virtualRight = virtualLeft + SystemParameters.VirtualScreenWidth;
        var virtualBottom = virtualTop + SystemParameters.VirtualScreenHeight;
        var intersectsVirtualScreen =
            placement.Left + placement.Width > virtualLeft &&
            placement.Left < virtualRight &&
            placement.Top + placement.Height > virtualTop &&
            placement.Top < virtualBottom;

        window.WindowStartupLocation = WindowStartupLocation.Manual;
        window.Width = Math.Min(placement.Width, workArea.Width);
        window.Height = Math.Min(placement.Height, workArea.Height);

        if (intersectsVirtualScreen)
        {
            window.Left = Math.Clamp(
                placement.Left,
                virtualLeft,
                Math.Max(virtualLeft, virtualRight - window.Width));
            window.Top = Math.Clamp(
                placement.Top,
                virtualTop,
                Math.Max(virtualTop, virtualBottom - window.Height));
        }
        else
        {
            window.Left = workArea.Left + Math.Max(0, (workArea.Width - window.Width) / 2);
            window.Top = workArea.Top + Math.Max(0, (workArea.Height - window.Height) / 2);
        }

        if (placement.IsMaximized)
            window.WindowState = WindowState.Maximized;
    }

    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;
        _window.LocationChanged -= OnPlacementChanged;
        _window.SizeChanged -= OnSizeChanged;
        _window.StateChanged -= OnStateChanged;
        CapturePlacement();
    }

    private void OnPlacementChanged(object? sender, EventArgs e) => CapturePlacement();
    private void OnSizeChanged(object sender, SizeChangedEventArgs e) => CapturePlacement();
    private void OnStateChanged(object? sender, EventArgs e) => CapturePlacement();

    private void CapturePlacement()
    {
        if (_disposed && !_window.IsLoaded)
            return;

        var bounds = _window.WindowState == WindowState.Normal
            ? new Rect(_window.Left, _window.Top,
                _window.ActualWidth > 0 ? _window.ActualWidth : _window.Width,
                _window.ActualHeight > 0 ? _window.ActualHeight : _window.Height)
            : _window.RestoreBounds;

        if (!double.IsFinite(bounds.Left) ||
            !double.IsFinite(bounds.Top) ||
            !double.IsFinite(bounds.Width) ||
            !double.IsFinite(bounds.Height) ||
            bounds.Width <= 0 ||
            bounds.Height <= 0)
            return;

        _workspaceWindow.Placement = new WorkspaceWindowPlacement(
            bounds.Left,
            bounds.Top,
            bounds.Width,
            bounds.Height,
            _window.WindowState == WindowState.Maximized);
    }
}
