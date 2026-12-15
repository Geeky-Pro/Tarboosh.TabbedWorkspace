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

    /// <summary>Toggles the window between normal and maximized state for caption double-click.</summary>
    public void ToggleCaptionWindowState()
    {
        WindowState = WindowState == WindowState.Maximized
            ? WindowState.Normal
            : WindowState.Maximized;
    }
}
