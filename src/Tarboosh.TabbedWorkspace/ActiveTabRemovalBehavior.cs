namespace Tarboosh.TabbedWorkspace;

/// <summary>Determines which tab becomes active when the current tab is removed.</summary>
public enum ActiveTabRemovalBehavior
{
    /// <summary>Select the tab now occupying the removed tab's index, or the previous tab when removing the last tab.</summary>
    Next,
    /// <summary>Select the previous tab, or the next tab when removing the first tab.</summary>
    Previous,
    /// <summary>Select the first remaining tab.</summary>
    First,
    /// <summary>Select the most recently activated remaining tab.</summary>
    MostRecentlyUsed,
    /// <summary>Leave the workspace without an active tab.</summary>
    None
}
