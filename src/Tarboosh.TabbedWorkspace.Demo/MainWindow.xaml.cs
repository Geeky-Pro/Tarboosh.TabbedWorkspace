using System.Windows;
namespace Tarboosh.TabbedWorkspace.Demo;
public partial class MainWindow : Window
{
    public TabManager TabManager => _tabManager;

    public MainWindow() => InitializeComponent();
}
