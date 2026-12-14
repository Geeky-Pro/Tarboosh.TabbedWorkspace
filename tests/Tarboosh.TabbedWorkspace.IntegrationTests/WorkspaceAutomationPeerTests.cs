using System;
using System.Threading;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using Tarboosh.TabbedWorkspace;
using Tarboosh.TabbedWorkspace.Models;
using Tarboosh.UI;
using Tarboosh.UI.Controls;
using Xunit;

namespace Tarboosh.TabbedWorkspace.IntegrationTests;

public sealed class WorkspaceAutomationPeerTests
{
    [Fact]
    public void TabHeaderPeer_ExposesTabItemNameAndInvokePattern()
    {
        RunOnStaThread(() =>
        {
            var manager = new TabManager();
            var tab = new WorkspaceTab("customer-42", "Customer 42", "customers.details");
            manager.Add(tab);
            var header = new TabHeader { Tab = tab, Manager = manager };
            var activationRequests = 0;
            header.ActivateRequested += (_, _) => activationRequests++;

            var peer = UIElementAutomationPeer.CreatePeerForElement(header)!;

            Assert.Equal(AutomationControlType.TabItem, peer.GetAutomationControlType());
            Assert.Equal("Customer 42", peer.GetName());
            var invoke = Assert.IsAssignableFrom<IInvokeProvider>(
                peer.GetPattern(PatternInterface.Invoke));

            invoke.Invoke();

            Assert.Equal(1, activationRequests);
        });
    }

    [Fact]
    public void TabHeaderPeer_ExposesPinnedAndUnsavedStateInItemStatus()
    {
        RunOnStaThread(() =>
        {
            var tab = new WorkspaceTab("dirty-pinned", "Dirty pinned tab", "documents.dirty",
                isPinned: true);
            tab.HasUnsavedChanges = true;
            var header = new TabHeader { Tab = tab };

            LocalizationManager.ApplyLanguage(header.Resources, WorkspaceLanguage.English);
            var peer = UIElementAutomationPeer.CreatePeerForElement(header)!;

            Assert.Equal("Dirty pinned tab", peer.GetName());
            Assert.Equal("Pinned; Unsaved changes", peer.GetItemStatus());

            header.FlowDirection = System.Windows.FlowDirection.RightToLeft;
            LocalizationManager.ApplyLanguage(header.Resources, WorkspaceLanguage.Arabic);
            Assert.Equal("مثبتة؛ تغييرات غير محفوظة", peer.GetItemStatus());
        });
    }

    [Fact]
    public void TabStripPeer_ExposesTabControlRoleAndAccessibleName()
    {
        RunOnStaThread(() =>
        {
            var strip = new TabStrip();
            var peer = UIElementAutomationPeer.CreatePeerForElement(strip)!;

            Assert.Equal(AutomationControlType.Tab, peer.GetAutomationControlType());
            Assert.Equal("Workspace tabs", peer.GetName());
        });
    }

    private static void RunOnStaThread(Action action)
    {
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try { action(); }
            catch (Exception exception) { failure = exception; }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();

        if (failure is not null)
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure).Throw();
    }
}
