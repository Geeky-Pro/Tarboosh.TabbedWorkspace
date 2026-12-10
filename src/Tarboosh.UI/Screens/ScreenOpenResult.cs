using Tarboosh.TabbedWorkspace.Models;

namespace Tarboosh.UI;

/// <summary>Outcome of a screen-opening request.</summary>
public enum ScreenOpenStatus
{
    Opened,
    ActivatedExisting,
    Rejected,
    Cancelled,
    Failed
}

/// <summary>Describes the outcome and any logical tab produced by a screen-opening request.</summary>
public sealed record ScreenOpenResult(
    ScreenOpenStatus Status,
    string ScreenKey,
    string? TabKey,
    WorkspaceTab? Tab,
    string? RejectionReason,
    Exception? Exception)
{
    public static ScreenOpenResult Opened(string screenKey, WorkspaceTab tab) =>
        new(ScreenOpenStatus.Opened, screenKey, tab.TabKey, tab, null, null);

    public static ScreenOpenResult ActivatedExisting(string screenKey, WorkspaceTab tab) =>
        new(ScreenOpenStatus.ActivatedExisting, screenKey, tab.TabKey, tab, null, null);

    public static ScreenOpenResult Rejected(
        string screenKey,
        string tabKey,
        string? reason = null,
        WorkspaceTab? existingTab = null) =>
        new(ScreenOpenStatus.Rejected, screenKey, existingTab?.TabKey ?? tabKey, existingTab, reason, null);

    public static ScreenOpenResult Cancelled(string screenKey, string? tabKey = null) =>
        new(ScreenOpenStatus.Cancelled, screenKey, tabKey, null, null, null);

    public static ScreenOpenResult Failed(string screenKey, string? tabKey, Exception exception) =>
        new(ScreenOpenStatus.Failed, screenKey, tabKey, null, null, exception ?? throw new ArgumentNullException(nameof(exception)));
}
