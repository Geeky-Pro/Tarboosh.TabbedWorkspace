using System.Collections.ObjectModel;
using Tarboosh.TabbedWorkspace.Models;

namespace TabbedWorkspace.PackageConsumerSample;

public sealed class MainWindowViewModel
{
    public MainWindowViewModel()
    {
        Tabs.Add(new WorkspaceTab(
            "welcome",
            "Welcome",
            "sample.welcome",
            state: "This WPF application consumes Tarboosh.UI and Tarboosh.TabbedWorkspace from a local NuGet feed."));
        Tabs.Add(new WorkspaceTab(
            "second",
            "Second tab",
            "sample.second",
            state: "Package references resolve the Core dependency through the WPF UI package."));
    }

    public ObservableCollection<WorkspaceTab> Tabs { get; } = [];
}
