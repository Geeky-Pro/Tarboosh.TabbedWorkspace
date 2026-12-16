using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace TabbedWorkspace.ConsumerSample;

public partial class ConsumerApplicationHeader : UserControl
{
    public ConsumerApplicationHeader()
    {
        InitializeComponent();
    }

    public event EventHandler? OpenCompanyInfoRequested;
    public event EventHandler? ThemeToggleRequested;

    public void SetThemeIcon(bool isDarkTheme) =>
        ThemeToggleButton.Content = isDarkTheme ? "☀" : "🌙";

    private void OpenCompanyInfo_Click(object sender, RoutedEventArgs e) =>
        OpenCompanyInfoRequested?.Invoke(this, EventArgs.Empty);

    private void ThemeToggle_Click(object sender, RoutedEventArgs e) =>
        ThemeToggleRequested?.Invoke(this, EventArgs.Empty);

    private void MenuToggle_Click(object sender, RoutedEventArgs e)
    {
        var fileMenu = FindFileMenu();
        if (fileMenu is not null)
            fileMenu.IsSubmenuOpen = !fileMenu.IsSubmenuOpen;
    }

    private MenuItem? FindFileMenu()
    {
        foreach (var menuItem in FindVisualChildren<MenuItem>(this))
        {
            if (Equals(menuItem.Header, "ملف"))
                return menuItem;
        }

        return null;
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
}
