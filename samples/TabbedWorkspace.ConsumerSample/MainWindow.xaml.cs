using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using Tarboosh.TabbedWorkspace;
using Tarboosh.TabbedWorkspace.Models;
using Tarboosh.UI;
using Tarboosh.UI.Controls;

namespace TabbedWorkspace.ConsumerSample;

public partial class MainWindow : ChromelessWindow
{
    private readonly WorkspaceManager _workspaceManager = new();
    private readonly WorkspaceWindow _mainWorkspaceWindow;
    private readonly FloatingWindowManager _floatingWindowManager;
    private readonly MainWindowViewModel _viewModel;

    public MainWindow()
    {
        _mainWorkspaceWindow = _workspaceManager.CreateWindow("main");
        _floatingWindowManager = new FloatingWindowManager(_workspaceManager, CreateFloatingWindow);

        ThemeManager.ApplyTheme(Application.Current.Resources, WorkspaceTheme.Dark);
        InitializeComponent();
        _viewModel = new MainWindowViewModel(_mainWorkspaceWindow);
        DataContext = _viewModel;

        Workspace.WorkspaceWindowId = _mainWorkspaceWindow.Id;
        Workspace.FloatingWindowManager = _floatingWindowManager;
        Workspace.ConfirmUnsavedChangesAsync = ConfirmUnsavedChangesAsync;

        _floatingWindowManager.RegisterPrimaryWindow(_mainWorkspaceWindow.Id, this);
        Workspace.NewTabRequested += Workspace_NewTabRequested;
        _viewModel.CompanyCloseRequested += OnCompanyCloseRequested;
        Closing += (_, _) => _floatingWindowManager.Shutdown();
    }

    private void Workspace_NewTabRequested(object? sender, EventArgs e) => _viewModel.AddDocument();

    private void OpenCompanyInfo_Click(object sender, RoutedEventArgs e)
    {
        _viewModel.OpenCompanyInfo();
    }

    private bool _isDarkTheme = true;

    private void ThemeToggle_Click(object sender, RoutedEventArgs e)
    {
        _isDarkTheme = !_isDarkTheme;
        ThemeManager.ApplyTheme(
            Application.Current.Resources,
            _isDarkTheme ? WorkspaceTheme.Dark : WorkspaceTheme.Light);
        if (sender is Button button)
            button.Content = _isDarkTheme ? "☀" : "🌙";
    }

    private void MenuToggle_Click(object sender, RoutedEventArgs e)
    {
        var fileMenu = FindFileMenu();
        if (fileMenu is not null)
            fileMenu.IsSubmenuOpen = !fileMenu.IsSubmenuOpen;
    }

    private MenuItem? FindFileMenu()
    {
        if (Workspace.ApplicationHeader is not DependencyObject header)
            return null;

        foreach (var menuItem in FindVisualChildren<MenuItem>(header))
        {
            if (Equals(menuItem.Header, "ملف"))
                return menuItem;
        }

        return null;
    }

    private static IEnumerable<T> FindVisualChildren<T>(DependencyObject parent)
        where T : DependencyObject
    {
        for (var index = 0; index < System.Windows.Media.VisualTreeHelper.GetChildrenCount(parent); index++)
        {
            var child = System.Windows.Media.VisualTreeHelper.GetChild(parent, index);
            if (child is T match)
                yield return match;

            foreach (var descendant in FindVisualChildren<T>(child))
                yield return descendant;
        }
    }

    private async void OnCompanyCloseRequested(object? sender, EventArgs e) =>
        await Workspace.CloseTabAsync("company-info");

    private Window CreateFloatingWindow(WorkspaceWindow workspaceWindow)
    {
        var window = new ChromelessWindow
        {
            Title = "TabbedWorkspace",
            Width = 980,
            Height = 640,
            MinWidth = 640,
            MinHeight = 420,
            WindowStartupLocation = WindowStartupLocation.Manual,
            Background = (System.Windows.Media.Brush)Application.Current.FindResource("Workspace.Surface"),
            FlowDirection = FlowDirection.RightToLeft
        };

        var workspace = new Tarboosh.UI.Controls.TabbedWorkspace
        {
            Manager = workspaceWindow.TabManager,
            WorkspaceWindowId = workspaceWindow.Id,
            FloatingWindowManager = _floatingWindowManager,
            ShowWindowChromeControls = true,
            FlowDirection = FlowDirection.RightToLeft,
            ItemTemplate = (DataTemplate)Application.Current.FindResource("DocumentHeaderTemplate"),
            ActiveContentTemplateSelector = (DataTemplateSelector)Application.Current.FindResource("DocumentContentTemplateSelector"),
            ConfirmUnsavedChangesAsync = ConfirmUnsavedChangesAsync
        };

        workspace.NewTabRequested += (_, _) =>
        {
            var number = workspaceWindow.TabManager.Tabs.Count + 1;
            var id = $"floating-{Guid.NewGuid():N}";
            var title = $"New document {number}";
            workspaceWindow.TabManager.Add(new WorkspaceTab(
                id, title, "New document",
                state: new DocumentTabViewModel(id, title,
                    "New document", "Created in a floating workspace window.")));
        };

        window.Content = workspace;
        return window;
    }

    private ValueTask<bool> ConfirmUnsavedChangesAsync(WorkspaceTab tab, CancellationToken cancellationToken)
    {
        var result = MessageBox.Show($"Discard unsaved changes in '{tab.Title}'?",
            "Confirm close", MessageBoxButton.YesNo, MessageBoxImage.Warning);
        return ValueTask.FromResult(result == MessageBoxResult.Yes);
    }
}
