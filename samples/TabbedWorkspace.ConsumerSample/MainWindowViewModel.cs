using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using Tarboosh.TabbedWorkspace;
using Tarboosh.TabbedWorkspace.Models;
using Tarboosh.UI.Adapters;

namespace TabbedWorkspace.ConsumerSample;

public sealed class MainWindowViewModel : INotifyPropertyChanged
{
    private int _nextDocumentNumber = 4;
    private DocumentTabViewModel? _activeItem;
    private WorkspaceTab? _activeTab;

    public MainWindowViewModel(WorkspaceWindow primaryWorkspaceWindow)
    {
        PrimaryWorkspaceWindow = primaryWorkspaceWindow;

        OpenTabs.Add(new("home", "Welcome", "Overview",
            "The application owns its view models and collection. The workspace adapts them into logical tabs."));
        OpenTabs.Add(new("customers", "Customers", "Customer list",
            "A second content item represented by an ordinary application view model."));
        OpenTabs.Add(new("report-q4", "Quarterly report", "Report",
            "This document starts modified to demonstrate close confirmation.") { HasUnsavedChanges = true });
        OpenTabs.Add(new("settings", "Settings", "Preferences",
            "A third example of application-owned content."));

        TabItemAdapter = new DelegateWorkspaceTabItemAdapter<DocumentTabViewModel>(
            item => new WorkspaceTab(item.Id, item.Title, item.Kind, state: item, tabKey: item.TabKey),
            tab => (DocumentTabViewModel)tab.State!,
            (item, tab, propertyName) =>
            {
                if (propertyName is nameof(DocumentTabViewModel.Title) or null)
                    tab.Rename(item.Title);
                if (propertyName is nameof(DocumentTabViewModel.HasUnsavedChanges) or null)
                    tab.HasUnsavedChanges = item.HasUnsavedChanges;
            });
    }

    public WorkspaceWindow PrimaryWorkspaceWindow { get; }
    public string WorkspaceWindowId => PrimaryWorkspaceWindow.Id;
    public TabManager TabManager => PrimaryWorkspaceWindow.TabManager;
    public ObservableCollection<DocumentTabViewModel> OpenTabs { get; } = [];
    public IWorkspaceTabItemAdapter TabItemAdapter { get; }
    public DocumentTabViewModel? ActiveItem
    {
        get => _activeItem;
        set => SetField(ref _activeItem, value);
    }

    public WorkspaceTab? ActiveTab
    {
        get => _activeTab;
        set => SetField(ref _activeTab, value);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void SetField<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
            return;

        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    public void AddDocument()
    {
        var number = _nextDocumentNumber++;
        OpenTabs.Add(new DocumentTabViewModel($"document-{number}", $"Document {number}",
            "New document", "Created by the consumer application's Add Document command."));
    }

    public event EventHandler? CompanyCloseRequested;
    public event EventHandler<DocumentTabViewModel>? CompanyTabCreated;

    public void OpenCompanyInfo()
    {
        var existing = OpenTabs.FirstOrDefault(item => item.TabKey == "company.info");
        var existingTab = TabManager.Tabs.FirstOrDefault(tab => tab.TabKey == "company.info");
        if (existingTab is not null)
        {
            TabManager.Activate(existingTab.Id);
            ActiveItem = existing ?? existingTab.State as DocumentTabViewModel;
            return;
        }

        var companyTab = existing ?? CreateCompanyInfoTab();
        if (existing is not null)
        {
            CompanyTabCreated?.Invoke(this, existing);
            OpenTabs.Remove(existing);
        }

        OpenTabs.Add(companyTab);
        var companyTabDescriptor = TabManager.Tabs.FirstOrDefault(tab => tab.TabKey == "company.info");
        if (companyTabDescriptor is not null)
            TabManager.Activate(companyTabDescriptor.Id);

        ActiveItem = companyTab;
    }

    public DocumentTabViewModel CreateCompanyInfoTab()
    {
        var companyTab = new DocumentTabViewModel(
            "company-info",
            "بيانات الشركة",
            "company-info",
            "البيانات الأساسية ومعلومات الاتصال الخاصة بالمؤسسة.",
            tabKey: "company.info");
        companyTab.CloseCompanyRequested += (_, _) => CompanyCloseRequested?.Invoke(this, EventArgs.Empty);
        CompanyTabCreated?.Invoke(this, companyTab);
        return companyTab;
    }
}
