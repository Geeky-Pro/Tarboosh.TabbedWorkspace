using System.Windows;
using Tarboosh.UI;

namespace TabbedWorkspace.PackageConsumerSample;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        ThemeManager.ApplyTheme(Application.Current.Resources, WorkspaceTheme.System);
        LocalizationManager.ApplyLanguage(Application.Current.Resources, WorkspaceLanguage.English);
        InitializeComponent();
        DataContext = new MainWindowViewModel();
    }
}
