using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using Tarboosh.TabbedWorkspace.Models;

namespace TabbedWorkspace.ConsumerSample;

public partial class MainWindow : Window
{
    private readonly MainWindowViewModel _viewModel;

    public MainWindow()
    {
        InitializeComponent();
        _viewModel = new MainWindowViewModel();
        DataContext = _viewModel;
        Workspace.ConfirmUnsavedChangesAsync = ConfirmUnsavedChangesAsync;
    }

    private void AddDocument_Click(object sender, RoutedEventArgs e) => _viewModel.AddDocument();
    private void Workspace_NewTabRequested(object? sender, System.EventArgs e) => _viewModel.AddDocument();

    private ValueTask<bool> ConfirmUnsavedChangesAsync(WorkspaceTab tab, CancellationToken cancellationToken)
    {
        var result = MessageBox.Show($"Discard unsaved changes in '{tab.Title}'?",
            "Confirm close", MessageBoxButton.YesNo, MessageBoxImage.Warning);
        return ValueTask.FromResult(result == MessageBoxResult.Yes);
    }
}
