namespace Tarboosh.TabbedWorkspace.Events;

/// <summary>Describes why one or more tabs were removed from recently closed history.</summary>
public enum RecentlyClosedTabsChangeReason
{
    EvictedByLimit,
    Cleared,
    Reopened,
    InvalidatedByTabIdReuse
}
