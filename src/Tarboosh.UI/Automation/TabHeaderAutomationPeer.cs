using System.Collections.Generic;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using Tarboosh.UI.Controls;

namespace Tarboosh.UI.Automation;

/// <summary>Exposes a tab header as an invokable UI Automation tab item.</summary>
internal sealed class TabHeaderAutomationPeer(TabHeader owner)
    : FrameworkElementAutomationPeer(owner), IInvokeProvider
{
    protected override AutomationControlType GetAutomationControlTypeCore() =>
        AutomationControlType.TabItem;

    protected override string GetClassNameCore() => nameof(TabHeader);

    protected override string GetNameCore() =>
        owner.Tab?.Title ?? base.GetNameCore();

    protected override string GetItemStatusCore()
    {
        var statuses = new List<string>(2);
        if (owner.Tab?.IsPinned == true)
            statuses.Add(owner.TryFindResource("Workspace.String.TabStatusPinned") as string ?? "Pinned");
        if (owner.Tab?.HasUnsavedChanges == true)
            statuses.Add(owner.TryFindResource("Workspace.String.TabStatusUnsaved") as string ?? "Unsaved changes");

        var separator = owner.FlowDirection == FlowDirection.RightToLeft ? "؛ " : "; ";
        return string.Join(separator, statuses);
    }

    protected override bool IsControlElementCore() => true;
    protected override bool IsContentElementCore() => true;

    public override object? GetPattern(PatternInterface patternInterface) =>
        patternInterface == PatternInterface.Invoke
            ? this
            : base.GetPattern(patternInterface);

    public void Invoke()
    {
        if (!IsEnabled())
            throw new ElementNotEnabledException();

        owner.InvokeAutomationActivate();
    }
}
