using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Tarboosh.UI.Controls;

/// <summary>Standard window commands for a ChromelessWindow caption area.</summary>
public partial class WindowChromeControls : UserControl
{
    private Window? _hostWindow;

    public WindowChromeControls()
    {
        InitializeComponent();
        if (TryFindResource("Workspace.String.WindowClose") is not null)
        {
            CloseWindowButton.SetResourceReference(ToolTipProperty, "Workspace.String.WindowClose");
            CloseWindowButton.SetResourceReference(AutomationProperties.NameProperty, "Workspace.String.WindowClose");
        }
        if (TryFindResource("Workspace.String.WindowMaximizeRestore") is not null)
        {
            MaximizeButton.SetResourceReference(ToolTipProperty, "Workspace.String.WindowMaximizeRestore");
            MaximizeButton.SetResourceReference(AutomationProperties.NameProperty, "Workspace.String.WindowMaximizeRestore");
        }
        if (TryFindResource("Workspace.String.WindowMinimize") is not null)
        {
            MinimizeWindowButton.SetResourceReference(ToolTipProperty, "Workspace.String.WindowMinimize");
            MinimizeWindowButton.SetResourceReference(AutomationProperties.NameProperty, "Workspace.String.WindowMinimize");
        }
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        _hostWindow = Window.GetWindow(this);
        if (_hostWindow is not null)
            _hostWindow.StateChanged += HostWindow_StateChanged;
        UpdateMaximizeGlyph();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        if (_hostWindow is not null)
            _hostWindow.StateChanged -= HostWindow_StateChanged;
        _hostWindow = null;
    }

    private void HostWindow_StateChanged(object? sender, EventArgs e) => UpdateMaximizeGlyph();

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
            button.Background = Brushes.Transparent;
    }

    private void UpdateMaximizeGlyph()
    {
        if (Window.GetWindow(this) is { } window)
            MaximizeButton.Content = window.WindowState == WindowState.Maximized ? "❐" : "□";
    }
}
