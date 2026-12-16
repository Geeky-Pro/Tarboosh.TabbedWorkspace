using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using Tarboosh.TabbedWorkspace;
using Tarboosh.TabbedWorkspace.Events;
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
    private bool _mainWindowCloseAuthorized;
    private bool _mainWindowCloseInProgress;

    public MainWindow()
    {
        _mainWorkspaceWindow = _workspaceManager.CreateWindow("main");
        _floatingWindowManager = new FloatingWindowManager(_workspaceManager, CreateFloatingWindow);

        ThemeManager.ApplyTheme(Application.Current.Resources, WorkspaceTheme.Dark);
        InitializeComponent();
        _viewModel = new MainWindowViewModel(_mainWorkspaceWindow);
        DataContext = _viewModel;
        Workspace.ApplicationHeader = CreateApplicationHeader(Workspace);

        Workspace.WorkspaceWindowId = _mainWorkspaceWindow.Id;
        Workspace.FloatingWindowManager = _floatingWindowManager;
        Workspace.ConfirmUnsavedChangesAsync = ConfirmUnsavedChangesAsync;

        _floatingWindowManager.RegisterPrimaryWindow(_mainWorkspaceWindow.Id, this);
        Workspace.NewTabRequested += Workspace_NewTabRequested;
        _viewModel.CompanyCloseRequested += OnCompanyCloseRequested;
        _viewModel.CompanyTabCreated += OnCompanyTabCreated;
        _workspaceManager.TabClosed += OnWorkspaceTabClosed;
        Closing += OnMainWindowClosing;
    }

    private async void OnMainWindowClosing(object? sender, CancelEventArgs e)
    {
        if (_mainWindowCloseAuthorized)
            return;

        e.Cancel = true;
        if (_mainWindowCloseInProgress)
            return;

        _mainWindowCloseInProgress = true;
        try
        {
            using var closeDeferral = _floatingWindowManager.DeferEmptyFloatingWindowClosure();
            var closed = await _workspaceManager.CloseAllWindowsAsync(ConfirmUnsavedChangesAsync);
            if (!closed)
                return;

            _floatingWindowManager.Shutdown();
            _mainWindowCloseAuthorized = true;
            Dispatcher.BeginInvoke(new Action(Close));
        }
        catch (Exception exception)
        {
            MessageBox.Show(this, exception.Message, "Unable to close workspace",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            _mainWindowCloseInProgress = false;
        }
    }

    private void Workspace_NewTabRequested(object? sender, EventArgs e) => _viewModel.AddDocument();

    private bool _isDarkTheme = true;

    private ConsumerApplicationHeader CreateApplicationHeader(Tarboosh.UI.Controls.TabbedWorkspace workspace)
    {
        var header = new ConsumerApplicationHeader();
        header.OpenCompanyInfoRequested += (_, _) => OpenCompanyInfo(workspace);
        header.ThemeToggleRequested += ThemeToggle_Requested;
        header.SetThemeIcon(_isDarkTheme);
        return header;
    }

    private void OpenCompanyInfo(Tarboosh.UI.Controls.TabbedWorkspace workspace)
    {
        var existingWindow = _workspaceManager.Windows.FirstOrDefault(window =>
            window.TabManager.Tabs.FirstOrDefault(tab => tab.TabKey == "company.info") is not null);
        if (existingWindow is not null)
        {
            var existingTab = existingWindow.TabManager.Tabs.First(tab => tab.TabKey == "company.info");
            existingWindow.TabManager.Activate(existingTab.Id);
            _floatingWindowManager.GetWindow(existingWindow.Id)?.Activate();
            return;
        }

        if (ReferenceEquals(workspace.Manager, _mainWorkspaceWindow.TabManager))
        {
            _viewModel.OpenCompanyInfo();
            return;
        }

        var item = _viewModel.CreateCompanyInfoTab();
        workspace.Manager.Add(new WorkspaceTab(
            item.Id,
            item.Title,
            item.Kind,
            state: item,
            tabKey: item.TabKey));
    }

    private void OnCompanyTabCreated(object? sender, DocumentTabViewModel item)
    {
        if (_companyTabStateHandlers.ContainsKey(item))
            return;

        PropertyChangedEventHandler stateChanged = (_, args) =>
        {
            foreach (var window in _workspaceManager.Windows)
            {
                foreach (var tab in window.TabManager.Tabs)
                {
                    if (!ReferenceEquals(tab.State, item))
                        continue;

                    if (args.PropertyName is nameof(DocumentTabViewModel.HasUnsavedChanges) or null)
                        tab.HasUnsavedChanges = item.HasUnsavedChanges;
                    if (args.PropertyName is nameof(DocumentTabViewModel.Title) or null)
                        tab.Rename(item.Title);
                }
            }
        };

        item.PropertyChanged += stateChanged;
        _companyTabStateHandlers.Add(item, stateChanged);
    }

    private readonly Dictionary<DocumentTabViewModel, PropertyChangedEventHandler> _companyTabStateHandlers = [];

    private void OnWorkspaceTabClosed(object? sender, WorkspaceTabEventArgs e)
    {
        if (e.Tab.State is not DocumentTabViewModel item ||
            _workspaceManager.Windows.Any(window => window.TabManager.Tabs.Any(tab =>
                ReferenceEquals(tab.State, item))))
            return;

        if (item.Kind == "company-info" && item.HasUnsavedChanges)
            item.DiscardCompanyChanges();

        if (_companyTabStateHandlers.Remove(item, out var stateChanged))
            item.PropertyChanged -= stateChanged;
    }

    private void ThemeToggle_Requested(object? sender, EventArgs e)
    {
        _isDarkTheme = !_isDarkTheme;
        ThemeManager.ApplyTheme(
            Application.Current.Resources,
            _isDarkTheme ? WorkspaceTheme.Dark : WorkspaceTheme.Light);

        foreach (var host in _floatingWindowManager.Windows.Values.OfType<Window>())
        {
            if (host.Content is Tarboosh.UI.Controls.TabbedWorkspace workspace &&
                workspace.ApplicationHeader is ConsumerApplicationHeader header)
                header.SetThemeIcon(_isDarkTheme);
        }
    }

    private async void OnCompanyCloseRequested(object? sender, EventArgs e)
    {
        var owningWindow = _workspaceManager.Windows.FirstOrDefault(window =>
            window.TabManager.Tabs.Any(tab => tab.Id == "company-info"));
        if (owningWindow is not null)
            await owningWindow.TabManager.CloseAsync("company-info", ConfirmUnsavedChangesAsync);
    }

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
        ConfigureFloatingWindowCloseGuard(window, workspaceWindow);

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
        workspace.ApplicationHeader = CreateApplicationHeader(workspace);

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

    private void ConfigureFloatingWindowCloseGuard(Window window, WorkspaceWindow workspaceWindow)
    {
        var closeAuthorized = false;
        var closeInProgress = false;

        window.Closing += async (_, e) =>
        {
            if (closeAuthorized)
                return;

            if (!_workspaceManager.Windows.Contains(workspaceWindow))
            {
                closeAuthorized = true;
                return;
            }

            e.Cancel = true;
            if (closeInProgress)
                return;

            closeInProgress = true;
            try
            {
                using var closeDeferral = _floatingWindowManager.DeferEmptyFloatingWindowClosure();
                var closed = await _workspaceManager.CloseWindowAsync(
                    workspaceWindow.Id, ConfirmUnsavedChangesAsync);
                if (!closed)
                {
                    window.Dispatcher.BeginInvoke(
                        new Action(() => _floatingWindowManager.ClearClosingMarker(workspaceWindow.Id)));
                    return;
                }

                closeAuthorized = true;
                window.Dispatcher.BeginInvoke(new Action(window.Close));
            }
            catch (Exception exception)
            {
                window.Dispatcher.BeginInvoke(
                    new Action(() => _floatingWindowManager.ClearClosingMarker(workspaceWindow.Id)));
                MessageBox.Show(window, exception.Message, "Unable to close window",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                closeInProgress = false;
            }
        };
    }

    private ValueTask<bool> ConfirmUnsavedChangesAsync(WorkspaceTab tab, CancellationToken cancellationToken)
    {
        var result = MessageBox.Show($"Discard unsaved changes in '{tab.Title}'?",
            "Confirm close", MessageBoxButton.YesNo, MessageBoxImage.Warning);
        return ValueTask.FromResult(result == MessageBoxResult.Yes);
    }
}
