using System.Text.Json;
using Tarboosh.TabbedWorkspace;
using Tarboosh.TabbedWorkspace.Models;
using Tarboosh.TabbedWorkspace.Persistence;
using Xunit;

namespace Tarboosh.TabbedWorkspace.Tests;

public sealed class WorkspaceLayoutPersistenceTests
{
    [Fact]
    public void SerializeAndRestore_RoundTripsLayoutWithoutPersistingApplicationState()
    {
        var workspace = new WorkspaceManager();
        var main = workspace.CreateWindow("main");
        var floating = workspace.CreateWindow("floating", activate: false);
        main.Placement = new WorkspaceWindowPlacement(10, 20, 1200, 800, IsMaximized: true);

        var pinned = new WorkspaceTab(
            "tab-pinned", "Pinned", "screen.home", state: new object(),
            isPinned: true, tabKey: "home");
        var customer = new WorkspaceTab(
            "tab-customer", "Customer 42", "customers.details", state: new Dictionary<string, object>
            {
                ["secret"] = "must-not-be-serialized"
            },
            tabKey: "customer:42");
        main.TabManager.Add(pinned, activate: false);
        main.TabManager.Add(customer);
        var report = new WorkspaceTab("tab-report", "Report", "reports.view", tabKey: "report:weekly");
        floating.TabManager.Add(report);
        workspace.ActivateWindow(floating.Id);

        var json = WorkspaceLayoutSerializer.Serialize(workspace);
        Assert.DoesNotContain("must-not-be-serialized", json);
        Assert.DoesNotContain("secret", json);

        var restored = WorkspaceLayoutSerializer.Restore(
            WorkspaceLayoutSerializer.Deserialize(json));

        Assert.Equal(new[] { "main", "floating" }, restored.Windows.Select(window => window.Id));
        Assert.Equal("floating", restored.ActiveWindow!.Id);
        Assert.Equal("tab-customer", restored.Windows[0].TabManager.ActiveTab!.Id);
        Assert.Equal("customer:42", restored.Windows[0].TabManager.ActiveTab!.TabKey);
        Assert.Null(restored.Windows[0].TabManager.ActiveTab!.State);
        Assert.Equal(new WorkspaceWindowPlacement(10, 20, 1200, 800, true), restored.Windows[0].Placement);
        Assert.True(restored.Windows[0].TabManager.Tabs[0].IsPinned);
        Assert.Equal("tab-report", restored.Windows[1].TabManager.ActiveTab!.Id);
    }

    [Fact]
    public void Restore_UsesConsumerFactoryToRehydrateApplicationOwnedState()
    {
        var workspace = new WorkspaceManager();
        var main = workspace.CreateWindow("main");
        main.TabManager.Add(new WorkspaceTab("customer-7", "Customer 7", "customers.details", tabKey: "customer:7"));

        var document = WorkspaceLayoutSerializer.Capture(workspace);
        var restored = WorkspaceLayoutSerializer.Restore(document, layout =>
            new WorkspaceTab(
                layout.Id,
                layout.Title,
                layout.ContentKey,
                state: $"rehydrated:{layout.TabKey}",
                isPinned: layout.IsPinned,
                canClose: layout.CanClose,
                tabKey: layout.TabKey));

        Assert.Equal("rehydrated:customer:7", restored.Windows[0].TabManager.ActiveTab!.State);
    }

    [Fact]
    public void Deserialize_RejectsUnsupportedSchemaAndDuplicateTabIds()
    {
        var unsupported = new WorkspaceLayoutDocument { SchemaVersion = 99 };
        Assert.Throws<NotSupportedException>(() => WorkspaceLayoutSerializer.Validate(unsupported));

        var duplicateIds = new WorkspaceLayoutDocument
        {
            Windows =
            [
                new WorkspaceWindowLayout
                {
                    Id = "main",
                    Tabs =
                    [
                        new WorkspaceTabLayout { Id = "duplicate", TabKey = "one", Title = "One", ContentKey = "one" }
                    ]
                },
                new WorkspaceWindowLayout
                {
                    Id = "floating",
                    Tabs =
                    [
                        new WorkspaceTabLayout { Id = "duplicate", TabKey = "two", Title = "Two", ContentKey = "two" }
                    ]
                }
            ]
        };

        Assert.Throws<InvalidDataException>(() => WorkspaceLayoutSerializer.Validate(duplicateIds));
    }

    [Fact]
    public async Task FileStore_SaveIsAtomicAndLoadRecoversFromBackup()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"TabbedWorkspace-{Guid.NewGuid():N}");
        Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, "workspace.json");

        try
        {
            var store = new WorkspaceLayoutFileStore();
            var firstWorkspace = new WorkspaceManager();
            var firstWindow = firstWorkspace.CreateWindow("first");
            firstWindow.TabManager.Add(new WorkspaceTab("first-tab", "First", "screen.first"));
            await store.SaveAsync(path, firstWorkspace);

            var secondWorkspace = new WorkspaceManager();
            var secondWindow = secondWorkspace.CreateWindow("second");
            secondWindow.TabManager.Add(new WorkspaceTab("second-tab", "Second", "screen.second"));
            await store.SaveAsync(path, secondWorkspace);

            Assert.True(File.Exists(path));
            Assert.True(File.Exists(path + ".bak"));
            await File.WriteAllTextAsync(path, "{ invalid json");

            // A save made while the primary is corrupt must not replace the valid backup with corrupt bytes.
            await store.SaveAsync(path, secondWorkspace);
            await File.WriteAllTextAsync(path, "{ invalid again");

            var result = await store.LoadAsync(path);

            Assert.True(result.Succeeded);
            Assert.Equal(WorkspaceLayoutLoadStatus.RecoveredFromBackup, result.Status);
            Assert.NotNull(result.PrimaryError);
            Assert.Equal("first", result.Workspace!.Windows.Single().Id);
            Assert.Equal("first-tab", result.Workspace.Windows[0].TabManager.ActiveTab!.Id);
        }
        finally
        {
            if (Directory.Exists(directory))
                Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public async Task AutoSave_DebouncesWorkspaceChangesAndPersistsLatestSnapshot()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"TabbedWorkspace-{Guid.NewGuid():N}");
        Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, "workspace.json");

        try
        {
            var workspace = new WorkspaceManager();
            var window = workspace.CreateWindow("main");
            var saved = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            await using var autoSave = new WorkspaceLayoutAutoSave(
                workspace,
                path,
                TimeSpan.FromMilliseconds(30));
            autoSave.Saved += (_, _) => saved.TrySetResult();

            window.TabManager.Add(new WorkspaceTab("first", "First", "screen.first"));
            window.TabManager.Add(new WorkspaceTab("second", "Second", "screen.second"));

            await saved.Task.WaitAsync(TimeSpan.FromSeconds(5));
            window.TabManager.Tabs[0].Rename("Renamed first");
            await autoSave.FlushAsync();
            var loaded = await new WorkspaceLayoutFileStore().LoadAsync(path);

            Assert.True(loaded.Succeeded);
            Assert.Equal(new[] { "first", "second" },
                loaded.Workspace!.Windows.Single().TabManager.Tabs.Select(tab => tab.Id));
            Assert.Equal("Renamed first", loaded.Workspace.Windows.Single().TabManager.Tabs[0].Title);
        }
        finally
        {
            if (Directory.Exists(directory))
                Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public async Task AutoSave_FlushPersistsCurrentSnapshotAndDisposeCancelsPendingWrite()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"TabbedWorkspace-{Guid.NewGuid():N}");
        Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, "workspace.json");

        try
        {
            var workspace = new WorkspaceManager();
            var window = workspace.CreateWindow("main");
            await using (var autoSave = new WorkspaceLayoutAutoSave(
                workspace,
                path,
                TimeSpan.FromMinutes(1)))
            {
                window.TabManager.Add(new WorkspaceTab("flushed", "Flushed", "screen.flushed"));
                await autoSave.FlushAsync();
            }

            var loaded = await new WorkspaceLayoutFileStore().LoadAsync(path);
            Assert.True(loaded.Succeeded);
            Assert.Equal("flushed", loaded.Workspace!.Windows.Single().TabManager.ActiveTab!.Id);

            var canceledPath = Path.Combine(directory, "canceled.json");
            await using (var canceledAutoSave = new WorkspaceLayoutAutoSave(
                workspace,
                canceledPath,
                TimeSpan.FromMinutes(1)))
            {
                window.TabManager.Add(new WorkspaceTab("not-written", "Not written", "screen.not-written"));
            }

            Assert.False(File.Exists(canceledPath));
        }
        finally
        {
            if (Directory.Exists(directory))
                Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public async Task FileStore_ReturnsNotFoundWithoutCreatingAWorkspace()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"TabbedWorkspace-{Guid.NewGuid():N}");
        Directory.CreateDirectory(directory);
        try
        {
            var result = await new WorkspaceLayoutFileStore().LoadAsync(Path.Combine(directory, "missing.json"));
            Assert.Equal(WorkspaceLayoutLoadStatus.NotFound, result.Status);
            Assert.False(result.Succeeded);
            Assert.Null(result.Workspace);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }
}
