using Tarboosh.TabbedWorkspace;
using Tarboosh.TabbedWorkspace.Models;

namespace TabbedWorkspace.PackageConsumerSample;

public sealed class MainWindowViewModel
{
    private readonly WorkspaceManager _workspace = new();

    public MainWindowViewModel()
    {
        var window = _workspace.CreateWindow("main");
        TabManager = window.TabManager;
        TabManager.Add(new WorkspaceTab(
            "welcome",
            "Welcome",
            "sample.welcome",
            state: "This WPF application consumes Tarboosh.UI and Tarboosh.TabbedWorkspace from a local NuGet feed."));
        TabManager.Add(new WorkspaceTab(
            "second",
            "Second tab",
            "sample.second",
            state: "Package references resolve the Core dependency through the WPF UI package."));
    }

    public TabManager TabManager { get; }
}
