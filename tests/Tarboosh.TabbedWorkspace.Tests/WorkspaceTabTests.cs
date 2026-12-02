using System.ComponentModel;
using Tarboosh.TabbedWorkspace.Models;
using Xunit;

namespace Tarboosh.TabbedWorkspace.Tests;

public sealed class WorkspaceTabTests
{
    [Fact]
    public void Rename_RaisesPropertyChanged()
    {
        var tab = new WorkspaceTab("overview", "Overview", "overview");
        var changed = new List<string?>();
        tab.PropertyChanged += (_, args) => changed.Add(args.PropertyName);

        tab.Rename("Dashboard");

        Assert.Equal("Dashboard", tab.Title);
        Assert.Contains(nameof(WorkspaceTab.Title), changed);
    }

    [Fact]
    public void SetPinned_RaisesPropertyChanged()
    {
        var tab = new WorkspaceTab("overview", "Overview", "overview");
        var changed = new List<string?>();
        tab.PropertyChanged += (_, args) => changed.Add(args.PropertyName);

        tab.SetPinned(true);

        Assert.True(tab.IsPinned);
        Assert.Contains(nameof(WorkspaceTab.IsPinned), changed);
    }

    [Fact]
    public void MutablePresentationState_RaisesPropertyChanged()
    {
        var tab = new WorkspaceTab("overview", "Overview", "overview");
        var changed = new List<string?>();
        tab.PropertyChanged += (_, args) => changed.Add(args.PropertyName);

        tab.CanClose = false;
        tab.HasUnsavedChanges = true;

        Assert.Contains(nameof(WorkspaceTab.CanClose), changed);
        Assert.Contains(nameof(WorkspaceTab.HasUnsavedChanges), changed);
    }

    [Fact]
    public void SettingSameValue_DoesNotRaiseDuplicateNotification()
    {
        var tab = new WorkspaceTab("overview", "Overview", "overview");
        var count = 0;
        tab.PropertyChanged += (_, _) => count++;

        tab.SetPinned(false);
        tab.CanClose = true;
        tab.HasUnsavedChanges = false;

        Assert.Equal(0, count);
    }
}