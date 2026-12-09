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
