using System.Windows.Automation;
using System.Windows.Automation.Peers;
using Tarboosh.UI.Controls;

namespace Tarboosh.UI.Automation;

/// <summary>Exposes the horizontal workspace tab collection as a UI Automation tab control.</summary>
internal sealed class TabStripAutomationPeer(TabStrip owner)
    : FrameworkElementAutomationPeer(owner)
{
    protected override AutomationControlType GetAutomationControlTypeCore() =>
        AutomationControlType.Tab;

    protected override string GetClassNameCore() => nameof(TabStrip);

    protected override string GetNameCore() =>
        owner.TryFindResource("Workspace.String.TabStrip") as string ?? "Workspace tabs";

    protected override bool IsControlElementCore() => true;
    protected override bool IsContentElementCore() => true;
}
