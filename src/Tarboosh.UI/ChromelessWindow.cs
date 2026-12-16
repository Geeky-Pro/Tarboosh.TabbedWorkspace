using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Shell;

namespace Tarboosh.UI;

/// <summary>
/// A resizable WPF window with a custom non-client frame. Hosts place their tab strip
/// and window controls in the caption area and mark interactive elements as hit-testable.
/// </summary>
public class ChromelessWindow : Window
{
    public ChromelessWindow()
    {
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.CanResize;

        WindowChrome.SetWindowChrome(this, new WindowChrome
        {
            CaptionHeight = ResolveCaptionHeight(),
            ResizeBorderThickness = new Thickness(6),
            GlassFrameThickness = new Thickness(0),
            CornerRadius = new CornerRadius(8),
            UseAeroCaptionButtons = false
        });

        // The consumer may override Workspace.CaptionHeight after the window
        // is constructed (theme application order), so re-read it once loaded.
        Loaded += (_, _) =>
        {
            var chrome = WindowChrome.GetWindowChrome(this);
            if (chrome is not null)
                chrome.CaptionHeight = ResolveCaptionHeight();
        };
    }

    private static double ResolveCaptionHeight()
        => Application.Current?.Resources["Workspace.CaptionHeight"] is double height && height > 0
            ? height
            : 40d;

    protected override void OnStateChanged(EventArgs e)
    {
        base.OnStateChanged(e);
        if (WindowState == WindowState.Maximized)
            ConstrainToWorkArea();
    }

    // WindowStyle.None + WindowChrome maximizes over the taskbar unless the
    // window is capped to the work area of the monitor it sits on.
    private void ConstrainToWorkArea()
    {
        var handle = new WindowInteropHelper(this).Handle;
        if (handle == IntPtr.Zero)
            return;

        var monitor = MonitorFromWindow(handle, MonitorDefaultToNearest);
        var info = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>() };
        if (monitor == IntPtr.Zero || !GetMonitorInfo(monitor, ref info))
            return;

        var source = PresentationSource.FromVisual(this);
        var transform = source?.CompositionTarget?.TransformFromDevice ?? System.Windows.Media.Matrix.Identity;
        var workWidth = (info.WorkArea.Right - info.WorkArea.Left) * transform.M11;
        var workHeight = (info.WorkArea.Bottom - info.WorkArea.Top) * transform.M22;
        if (workWidth > 0)
            MaxWidth = workWidth;
        if (workHeight > 0)
            MaxHeight = workHeight;
    }

    private const uint MonitorDefaultToNearest = 2;

    [DllImport("user32.dll")]
    private static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint flags);

    [DllImport("user32.dll", CharSet = CharSet.Auto)]
    private static extern bool GetMonitorInfo(IntPtr monitor, ref MonitorInfo info);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
    private struct MonitorInfo
    {
        public int Size;
        public Rect MonitorArea;
        public Rect WorkArea;
        public uint Flags;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Rect
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    /// <summary>Toggles the window between normal and maximized state for caption double-click.</summary>
    public void ToggleCaptionWindowState()
    {
        WindowState = WindowState == WindowState.Maximized
            ? WindowState.Normal
            : WindowState.Maximized;
    }
}
