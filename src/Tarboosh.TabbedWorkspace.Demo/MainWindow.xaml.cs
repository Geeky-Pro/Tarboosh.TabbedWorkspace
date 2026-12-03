using System;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Tarboosh.TabbedWorkspace;
using Tarboosh.TabbedWorkspace.Models;
using Tarboosh.UI;
using Tarboosh.UI.Controls;

namespace Tarboosh.TabbedWorkspace.Demo;

public partial class MainWindow : ChromelessWindow
{
    private readonly WorkspaceManager _workspaceManager = new();
    private readonly WorkspaceWindow _mainWorkspaceWindow;
    private readonly FloatingWindowManager _floatingWindowManager;

    public TabManager TabManager => _mainWorkspaceWindow.TabManager;
    public WorkspaceWindow MainWorkspaceWindow => _mainWorkspaceWindow;
    public FloatingWindowManager FloatingWindowManager => _floatingWindowManager;

    public MainWindow()
    {
        _mainWorkspaceWindow = _workspaceManager.CreateWindow("main");
        _floatingWindowManager = new FloatingWindowManager(_workspaceManager, CreateFloatingWindow);

        InitializeComponent();
        DataContext = this;
        ThemeManager.ApplyTheme(Application.Current.Resources, WorkspaceTheme.Light);
        _floatingWindowManager.RegisterPrimaryWindow(_mainWorkspaceWindow.Id, this);

        TabManager.Add(new WorkspaceTab("overview", "Overview", "overview"));
        TabManager.Add(new WorkspaceTab("activity", "Activity", "activity"));
        var reportsTab = new WorkspaceTab("reports", "Reports", "reports");
        reportsTab.HasUnsavedChanges = true;
        TabManager.Add(reportsTab);
        TabManager.Add(new WorkspaceTab("settings", "Settings", "settings"));

        WorkspaceTabs.ConfirmUnsavedChangesAsync = ConfirmUnsavedChangesAsync;
        WorkspaceTabs.NewTabRequested += (_, _) => AddSampleTab(TabManager);
        WorkspaceTabs.TabActivated += (_, tab) => ShowTab(tab);
        TabManager.ActiveTabChanged += (_, tab) =>
        {
            if (tab is not null)
                ShowTab(tab);
        };
        Closing += (_, _) => _floatingWindowManager.Shutdown();

        if (TabManager.ActiveTab is not null)
            ShowTab(TabManager.ActiveTab);
    }

    private Window CreateFloatingWindow(WorkspaceWindow workspaceWindow)
    {
        var window = new ChromelessWindow
        {
            Title = "Tarboosh Workspace",
            Width = 980,
            Height = 640,
            MinWidth = 640,
            MinHeight = 420,
            WindowStartupLocation = WindowStartupLocation.Manual,
            Background = (Brush)Application.Current.FindResource("Workspace.Surface")
        };

        var layout = new Grid { FlowDirection = FlowDirection.RightToLeft };
        layout.RowDefinitions.Add(new RowDefinition { Height = new GridLength(44) });
        layout.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

        var content = new ContentControl();
        var tabStrip = new TabStrip
        {
            FlowDirection = FlowDirection.RightToLeft,
            Manager = workspaceWindow.TabManager,
            WorkspaceWindowId = workspaceWindow.Id,
            FloatingWindowManager = _floatingWindowManager,
            ConfirmUnsavedChangesAsync = ConfirmUnsavedChangesAsync
        };
        var captionBar = new DockPanel
        {
            Background = (Brush)Application.Current.FindResource("Workspace.TabSurface"),
            LastChildFill = true,
            FlowDirection = FlowDirection.LeftToRight
        };
        var windowControls = new WindowChromeControls();
        DockPanel.SetDock(windowControls, Dock.Left);
        captionBar.Children.Add(windowControls);
        captionBar.Children.Add(tabStrip);
        tabStrip.NewTabRequested += (_, _) => AddSampleTab(workspaceWindow.TabManager);
        tabStrip.TabActivated += (_, tab) => ShowTab(tab, content, window);
        workspaceWindow.TabManager.ActiveTabChanged += (_, tab) =>
        {
            if (tab is not null)
                ShowTab(tab, content, window);
        };
        var contentBorder = new Border
        {
            Margin = new Thickness(22),
            Padding = new Thickness(28),
            CornerRadius = new CornerRadius(12),
            BorderThickness = new Thickness(1),
            BorderBrush = (Brush)Application.Current.FindResource("Workspace.Border"),
            Background = (Brush)Application.Current.FindResource("Workspace.TabActive"),
            Child = content
        };

        Grid.SetRow(captionBar, 0);
        Grid.SetRow(contentBorder, 1);
        layout.Children.Add(captionBar);
        layout.Children.Add(contentBorder);
        window.Content = layout;
        window.Title = $"Tarboosh Workspace — {workspaceWindow.Id[..Math.Min(8, workspaceWindow.Id.Length)]}";
        return window;
    }

    private void AddSampleTab(TabManager manager)
    {
        var number = manager.Tabs.Count + 1;
        var tab = new WorkspaceTab($"workspace-{Guid.NewGuid():N}", $"New workspace {number}", "new");
        manager.Add(tab);
    }

    private void ShowTab(WorkspaceTab tab) => ShowTab(tab, ActiveContent, this);

    private void ShowTab(WorkspaceTab tab, ContentControl contentHost, Window owner)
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
            Foreground = (Brush)owner.FindResource("Workspace.Foreground")
        });
        panel.Children.Add(new TextBlock
        {
            Text = $"This is the {tab.ContentKey} workspace view. The view is created by the host window.",
            Margin = new Thickness(0, 12, 0, 0),
            FontSize = 14,
            Foreground = (Brush)owner.FindResource("Workspace.Muted"),
            TextWrapping = TextWrapping.Wrap
        });

        contentHost.Content = panel;
        if (ReferenceEquals(owner, this))
            StatusText.Text = $"{TabManager.Tabs.Count} tabs  •  Active: {tab.Title}";
        else
            owner.Title = $"Tarboosh Workspace — {tab.Title}";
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
