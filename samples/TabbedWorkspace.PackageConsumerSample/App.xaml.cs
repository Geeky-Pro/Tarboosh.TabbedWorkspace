using System.Windows;
using Tarboosh.UI;

namespace TabbedWorkspace.PackageConsumerSample;

public partial class App : Application
{
    public App()
    {
        InitializeComponent();
        ThemeManager.ApplyTheme(Resources, WorkspaceTheme.Light);
    }
}
