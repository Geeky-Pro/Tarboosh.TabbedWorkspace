using System.Windows;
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
            CaptionHeight = 44,
            ResizeBorderThickness = new Thickness(6),
            GlassFrameThickness = new Thickness(0),
            CornerRadius = new CornerRadius(8),
            UseAeroCaptionButtons = false
        });
    }

    /// <summary>Toggles the window between normal and maximized state for caption double-click.</summary>
    public void ToggleCaptionWindowState()
    {
        WindowState = WindowState == WindowState.Maximized
            ? WindowState.Normal
            : WindowState.Maximized;
    }
}
