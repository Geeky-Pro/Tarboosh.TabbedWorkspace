using System.Threading;
using System.Windows;
using System.Windows.Controls;
using Tarboosh.TabbedWorkspace;
using Tarboosh.TabbedWorkspace.Models;
using TabbedWorkspaceControl = Tarboosh.UI.Controls.TabbedWorkspace;
using TabStripControl = Tarboosh.UI.Controls.TabStrip;
using TabHeaderControl = Tarboosh.UI.Controls.TabHeader;
using Xunit;

namespace Tarboosh.TabbedWorkspace.IntegrationTests;

public sealed class TabbedWorkspaceControlTests
{
    [Fact]
    public void Control_UsesManagerAsSourceOfTruthAndSynchronizesSelection()
    {
        RunOnStaThread(() =>
        {
            var manager = new TabManager();
            var firstState = new object();
            var first = new WorkspaceTab("first", "First", "screen.first", firstState);
            var second = new WorkspaceTab("second", "Second", "screen.second");
            manager.Add(first);
            manager.Add(second, activate: false);

            var workspace = new TabbedWorkspaceControl { Manager = manager };

            Assert.Same(first, workspace.SelectedItem);
            Assert.Equal(0, workspace.SelectedIndex);

            workspace.SelectedIndex = 1;

            Assert.Same(second, manager.ActiveTab);
            Assert.Same(second, workspace.SelectedItem);
            Assert.Equal(1, workspace.SelectedIndex);

            manager.Activate(first.Id);

            Assert.Same(first, workspace.SelectedItem);
            Assert.Equal(0, workspace.SelectedIndex);
            Assert.Same(firstState, workspace.SelectedContent);

            Assert.True(manager.Move(first.Id, 1));
            Assert.Equal(1, workspace.SelectedIndex);
        });
    }

    [Fact]
    public void Control_SelectionCanBeChangedBySelectedItem()
    {
        RunOnStaThread(() =>
        {
            var manager = new TabManager();
            var first = new WorkspaceTab("first", "First", "screen.first");
            var second = new WorkspaceTab("second", "Second", "screen.second");
            manager.Add(first);
            manager.Add(second, activate: false);

            var workspace = new TabbedWorkspaceControl { Manager = manager };
            workspace.SelectedItem = second;

            Assert.Same(second, manager.ActiveTab);
            Assert.Equal(1, workspace.SelectedIndex);
        });
    }

    [Fact]
    public void Control_ForwardsHeaderTemplateSelectorAndContainerStyle()
    {
        RunOnStaThread(() =>
        {
            var workspace = new TabbedWorkspaceControl();
            var template = new DataTemplate();
            var selector = new SampleHeaderTemplateSelector();
            var style = new Style(typeof(TabHeaderControl));

            workspace.ItemTemplate = template;
            workspace.ItemTemplateSelector = selector;
            workspace.ItemContainerStyle = style;

            var strip = Assert.IsType<TabStripControl>(workspace.FindName("PART_TabStrip"));
            Assert.Same(template, workspace.ItemTemplate);
            Assert.Same(selector, workspace.ItemTemplateSelector);
            Assert.Same(style, workspace.ItemContainerStyle);
            Assert.NotNull(strip.GetBindingExpression(TabStripControl.ItemTemplateProperty));
            Assert.NotNull(strip.GetBindingExpression(TabStripControl.ItemTemplateSelectorProperty));
            Assert.NotNull(strip.GetBindingExpression(TabStripControl.ItemContainerStyleProperty));
        });
    }

    [Fact]
    public void Control_OptionallyShowsWindowChromeCommandsForChromelessHosts()
    {
        RunOnStaThread(() =>
        {
            var workspace = new TabbedWorkspaceControl();

            Assert.False(workspace.ShowWindowChromeControls);
            workspace.ShowWindowChromeControls = true;

            Assert.True(workspace.ShowWindowChromeControls);
            Assert.IsType<Tarboosh.UI.Controls.WindowChromeControls>(
                workspace.FindName("PART_WindowChromeControls"));
        });
    }

    private sealed class SampleHeaderTemplateSelector : DataTemplateSelector
    {
        public override DataTemplate? SelectTemplate(object item, DependencyObject container) => null;
    }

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
}
