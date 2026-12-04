using System.Collections.ObjectModel;
using System.ComponentModel;
using Tarboosh.TabbedWorkspace;
using Tarboosh.TabbedWorkspace.Models;
using Tarboosh.UI.Adapters;
using TabbedWorkspaceControl = Tarboosh.UI.Controls.TabbedWorkspace;
using Xunit;

namespace Tarboosh.TabbedWorkspace.IntegrationTests;

public sealed class TabbedWorkspaceItemsSourceTests
{
    [Fact]
    public void ObservableCollection_AddRemoveAndMove_AreSynchronizedWithManager()
    {
        RunOnStaThread(() =>
        {
            var manager = new TabManager();
            var first = CreateTab("first");
            var second = CreateTab("second");
            var third = CreateTab("third");
            var source = new ObservableCollection<WorkspaceTab> { first, second, third };
            var workspace = new TabbedWorkspaceControl { Manager = manager, ItemsSource = source };

            Assert.Equal(new[] { first, second, third }, manager.Tabs);

            source.Move(2, 0);
            Assert.Equal(new[] { third, first, second }, manager.Tabs);

            Assert.True(manager.Move(second.Id, 0));
            Assert.Equal(new[] { second, third, first }, source);

            source.Remove(first);
            Assert.Equal(new[] { second, third }, manager.Tabs);
        });
    }

    [Fact]
    public void ManagerAdd_UpdatesTheConsumerCollection()
    {
        RunOnStaThread(() =>
        {
            var manager = new TabManager();
            var source = new ObservableCollection<WorkspaceTab>();
            _ = new TabbedWorkspaceControl { Manager = manager, ItemsSource = source };
            var added = CreateTab("added");

            manager.Add(added);

            Assert.Same(added, Assert.Single(source));
            Assert.Same(added, manager.ActiveTab);
        });
    }

    [Fact]
    public void ManagerClose_RemovesTheConsumerItem()
    {
        RunOnStaThread(() =>
        {
            var manager = new TabManager();
            var first = CreateTab("first");
            var second = CreateTab("second");
            var source = new ObservableCollection<WorkspaceTab> { first, second };
            _ = new TabbedWorkspaceControl { Manager = manager, ItemsSource = source };

            var closed = manager.CloseAsync(first.Id).AsTask().GetAwaiter().GetResult();

            Assert.True(closed);
            Assert.DoesNotContain(first, source);
            Assert.Equal(new[] { second }, source);
        });
    }

    [Fact]
    public void RemovingDirtyTabFromItemsSource_RestoresTheConsumerItem()
    {
        RunOnStaThread(() =>
        {
            var manager = new TabManager();
            var dirty = CreateTab("dirty");
            dirty.HasUnsavedChanges = true;
            var source = new ObservableCollection<WorkspaceTab> { dirty };
            var workspace = new TabbedWorkspaceControl { Manager = manager, ItemsSource = source };
            Exception? synchronizationFailure = null;
            workspace.ItemsSourceSynchronizationFailed += (_, exception) => synchronizationFailure = exception;

            source.RemoveAt(0);

            Assert.Single(source);
            Assert.Same(dirty, source[0]);
            Assert.Same(dirty, manager.ActiveTab);
            Assert.IsType<InvalidOperationException>(synchronizationFailure);
        });
    }

    [Fact]
    public void Replace_ReplacesTheLogicalTabAtTheSamePosition()
    {
        RunOnStaThread(() =>
        {
            var manager = new TabManager();
            var original = CreateTab("original");
            var replacement = CreateTab("replacement");
            var source = new ObservableCollection<WorkspaceTab> { original };
            _ = new TabbedWorkspaceControl { Manager = manager, ItemsSource = source };

            source[0] = replacement;

            Assert.Same(replacement, Assert.Single(manager.Tabs));
            Assert.Same(replacement, manager.ActiveTab);
        });
    }

    [Fact]
    public void CloseTabAsync_UsesHostGuardAndRemovesConsumerItem()
    {
        RunOnStaThread(() =>
        {
            var manager = new TabManager();
            var dirty = CreateTab("dirty");
            dirty.HasUnsavedChanges = true;
            var source = new ObservableCollection<WorkspaceTab> { dirty };
            var workspace = new TabbedWorkspaceControl
            {
                Manager = manager,
                ItemsSource = source,
                ConfirmUnsavedChangesAsync = (_, _) => ValueTask.FromResult(true)
            };

            var closed = workspace.CloseTabAsync(dirty.Id).AsTask().GetAwaiter().GetResult();

            Assert.True(closed);
            Assert.Empty(source);
            Assert.Empty(manager.Tabs);
        });
    }

    [Fact]
    public void Reset_RemovesAllCleanTabsFromManager()
    {
        RunOnStaThread(() =>
        {
            var manager = new TabManager();
            var source = new ObservableCollection<WorkspaceTab>
            {
                CreateTab("first"),
                CreateTab("second")
            };
            _ = new TabbedWorkspaceControl { Manager = manager, ItemsSource = source };

            source.Clear();

            Assert.Empty(manager.Tabs);
            Assert.Null(manager.ActiveTab);
        });
    }

    [Fact]
    public void DelegateAdapter_MapsApplicationItemsAndUpdatesTabMetadata()
    {
        RunOnStaThread(() =>
        {
            var manager = new TabManager();
            var item = new SampleTabItem("sample", "Initial");
            var source = new ObservableCollection<SampleTabItem> { item };
            var adapter = new DelegateWorkspaceTabItemAdapter<SampleTabItem>(
                value => new WorkspaceTab(value.Id, value.Title, "sample", value),
                tab => (SampleTabItem)tab.State!,
                (value, tab, propertyName) =>
                {
                    if (propertyName == nameof(SampleTabItem.Title))
                        tab.Rename(value.Title);
                });
            _ = new TabbedWorkspaceControl
            {
                Manager = manager,
                ItemAdapter = adapter,
                ItemsSource = source
            };

            var tab = Assert.Single(manager.Tabs);
            Assert.Same(item, tab.State);

            item.Title = "Updated";

            Assert.Equal("Updated", tab.Title);
            Assert.Same(item, Assert.Single(source));
        });
    }

    [Fact]
    public void RemovingItem_DetachesItsPropertyChangedSubscription()
    {
        RunOnStaThread(() =>
        {
            var manager = new TabManager();
            var item = new SampleTabItem("sample", "Initial");
            var source = new ObservableCollection<SampleTabItem> { item };
            var adapter = new DelegateWorkspaceTabItemAdapter<SampleTabItem>(
                value => new WorkspaceTab(value.Id, value.Title, "sample", value),
                tab => (SampleTabItem)tab.State!,
                (value, tab, _) => tab.Rename(value.Title));
            _ = new TabbedWorkspaceControl
            {
                Manager = manager,
                ItemAdapter = adapter,
                ItemsSource = source
            };
            var tab = Assert.Single(manager.Tabs);

            source.Remove(item);
            item.Title = "Changed after removal";

            Assert.Equal("Initial", tab.Title);
            Assert.Empty(manager.Tabs);
        });
    }

    private static WorkspaceTab CreateTab(string id) =>
        new(id, id, $"content.{id}");

    private static void RunOnStaThread(Action action)
    {
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                action();
            }
            catch (Exception exception)
            {
                failure = exception;
            }
        });

        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();

        if (failure is not null)
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure).Throw();
    }

    private sealed class SampleTabItem : INotifyPropertyChanged
    {
        private string _title;

        public SampleTabItem(string id, string title)
        {
            Id = id;
            _title = title;
        }

        public string Id { get; }

        public string Title
        {
            get => _title;
            set
            {
                if (_title == value)
                    return;
                _title = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Title)));
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;
    }
}
