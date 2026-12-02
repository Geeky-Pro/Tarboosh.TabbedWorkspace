using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Threading;
using System.Threading.Tasks;
using Tarboosh.TabbedWorkspace;
using Tarboosh.TabbedWorkspace.Models;
using Tarboosh.UI;

namespace Tarboosh.TabbedWorkspace.Demo;

public partial class MainWindow : Window
{
    private readonly TabManager _tabManager = new();
    public TabManager TabManager => _tabManager;

    public MainWindow()
    {
        InitializeComponent();
        DataContext = this;
        ThemeManager.ApplyTheme(Application.Current.Resources, WorkspaceTheme.Light);

        _tabManager.Add(new WorkspaceTab("overview", "Overview", "overview"));
        _tabManager.Add(new WorkspaceTab("activity", "Activity", "activity"));
        var reportsTab = new WorkspaceTab("reports", "Reports", "reports");
        reportsTab.HasUnsavedChanges = true;
        _tabManager.Add(reportsTab);
        _tabManager.Add(new WorkspaceTab("settings", "Settings", "settings"));

        WorkspaceTabs.ConfirmUnsavedChangesAsync = ConfirmUnsavedChangesAsync;
        WorkspaceTabs.NewTabRequested += (_, _) => AddSampleTab();
        WorkspaceTabs.TabActivated += (_, tab) => ShowTab(tab);
        _tabManager.ActiveTabChanged += (_, tab) =>
        {
            if (tab is not null)
                ShowTab(tab);
        };

        if (_tabManager.ActiveTab is not null)
            ShowTab(_tabManager.ActiveTab);
    }

    private void AddSampleTab()
    {
        var number = _tabManager.Tabs.Count + 1;
        var tab = new WorkspaceTab($"workspace-{Guid.NewGuid():N}", $"New workspace {number}", "new");
        _tabManager.Add(tab);
        ShowTab(tab);
    }

    private void ShowTab(WorkspaceTab tab)
    {
        var panel = new StackPanel
        {
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Center
        };
        panel.Children.Add(new TextBlock
        {
            Text = tab.Title,
            FontSize = 26,
            FontWeight = FontWeights.SemiBold,
            Foreground = (Brush)FindResource("Workspace.Foreground")
        });
        panel.Children.Add(new TextBlock
        {
            Text = $"This is the {tab.ContentKey} workspace view. The tab strip is connected to the Core TabManager.",
            Margin = new Thickness(0, 12, 0, 0),
            FontSize = 14,
            Foreground = (Brush)FindResource("Workspace.Muted"),
            TextWrapping = TextWrapping.Wrap
        });

        ActiveContent.Content = panel;
        StatusText.Text = $"{_tabManager.Tabs.Count} tabs  •  Active: {tab.Title}";
    }

    private ValueTask<bool> ConfirmUnsavedChangesAsync(WorkspaceTab tab, CancellationToken cancellationToken)
    {
        var result = MessageBox.Show(
            $"Discard unsaved changes in '{tab.Title}'?",
            "Unsaved changes",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);
        return ValueTask.FromResult(result == MessageBoxResult.Yes);
    }

    private void LightTheme_Click(object sender, RoutedEventArgs e) =>
        ThemeManager.ApplyTheme(Application.Current.Resources, WorkspaceTheme.Light);

    private void DarkTheme_Click(object sender, RoutedEventArgs e) =>
        ThemeManager.ApplyTheme(Application.Current.Resources, WorkspaceTheme.Dark);
}