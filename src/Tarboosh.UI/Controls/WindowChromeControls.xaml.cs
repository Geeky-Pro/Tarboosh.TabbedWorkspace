using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Tarboosh.UI.Controls;

/// <summary>Standard window commands for a ChromelessWindow caption area.</summary>
public partial class WindowChromeControls : UserControl
{
    public WindowChromeControls()
    {
        InitializeComponent();
        Loaded += (_, _) => UpdateMaximizeGlyph();
    }

    private void Minimize_Click(object sender, RoutedEventArgs e)
    {
        if (Window.GetWindow(this) is { } window)
            window.WindowState = WindowState.Minimized;
    }

    private void Maximize_Click(object sender, RoutedEventArgs e)
    {
        if (Window.GetWindow(this) is not { } window)
            return;

        window.WindowState = window.WindowState == WindowState.Maximized
            ? WindowState.Normal
            : WindowState.Maximized;
        UpdateMaximizeGlyph();
    }

    private void Close_Click(object sender, RoutedEventArgs e) => Window.GetWindow(this)?.Close();

    private void Close_MouseEnter(object sender, MouseEventArgs e)
    {
        if (sender is Button button)
            button.Background = (System.Windows.Media.Brush)FindResource("Workspace.DangerHover");
    }

    private void Close_MouseLeave(object sender, MouseEventArgs e)
    {
        if (sender is Button button)
            button.ClearValue(BackgroundProperty);
    }

    private void UpdateMaximizeGlyph()
    {
        if (Window.GetWindow(this) is { } window)
            MaximizeButton.Content = window.WindowState == WindowState.Maximized ? "❐" : "□";
    }
}
