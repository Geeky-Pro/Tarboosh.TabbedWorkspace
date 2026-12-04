using System.Collections.ObjectModel;
using Tarboosh.TabbedWorkspace;
using Tarboosh.TabbedWorkspace.Models;
using Tarboosh.UI.Adapters;

namespace TabbedWorkspace.ConsumerSample;

public sealed class MainWindowViewModel
{
    private int _nextDocumentNumber = 4;

    public MainWindowViewModel()
    {
        OpenTabs.Add(new("home", "Welcome", "Overview",
            "The application owns its view models and collection. The workspace adapts them into logical tabs."));
        OpenTabs.Add(new("customers", "Customers", "Customer list",
            "A second content item represented by an ordinary application view model."));
        OpenTabs.Add(new("report-q4", "Quarterly report", "Report",
            "This document starts modified to demonstrate close confirmation.") { HasUnsavedChanges = true });
        OpenTabs.Add(new("settings", "Settings", "Preferences",
            "A third example of application-owned content."));

        TabItemAdapter = new DelegateWorkspaceTabItemAdapter<DocumentTabViewModel>(
            item => new WorkspaceTab(item.Id, item.Title, item.Kind, state: item),
            tab => (DocumentTabViewModel)tab.State!,
            (item, tab, propertyName) =>
            {
                if (propertyName is nameof(DocumentTabViewModel.Title) or null)
                    tab.Rename(item.Title);
                if (propertyName is nameof(DocumentTabViewModel.HasUnsavedChanges) or null)
                    tab.HasUnsavedChanges = item.HasUnsavedChanges;
            });
    }

    public TabManager TabManager { get; } = new();
    public ObservableCollection<DocumentTabViewModel> OpenTabs { get; } = [];
    public IWorkspaceTabItemAdapter TabItemAdapter { get; }
    public WorkspaceTab? ActiveTab { get; set; }

    public void AddDocument()
    {
        var number = _nextDocumentNumber++;
        OpenTabs.Add(new DocumentTabViewModel($"document-{number}", $"Document {number}",
            "New document", "Created by the consumer application's Add Document command."));
    }
}
