using System.Text.Json;
using Tarboosh.TabbedWorkspace.Models;

namespace Tarboosh.TabbedWorkspace.Persistence;

/// <summary>Captures, serializes, validates, and restores layout-only workspace snapshots.</summary>
public static class WorkspaceLayoutSerializer
{
    public const int CurrentSchemaVersion = 1;

    private static readonly JsonSerializerOptions DefaultOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        WriteIndented = true
    };

    public static WorkspaceLayoutDocument Capture(WorkspaceManager workspace)
    {
        ArgumentNullException.ThrowIfNull(workspace);

        var document = new WorkspaceLayoutDocument
        {
            SchemaVersion = CurrentSchemaVersion,
            ActiveWindowId = workspace.ActiveWindow?.Id,
            Windows = workspace.Windows.Select(window => new WorkspaceWindowLayout
            {
                Id = window.Id,
                ActiveTabId = window.TabManager.ActiveTab?.Id,
                Placement = window.Placement,
                Tabs = window.TabManager.Tabs.Select(tab => new WorkspaceTabLayout
                {
                    Id = tab.Id,
                    TabKey = tab.TabKey,
                    Title = tab.Title,
                    ContentKey = tab.ContentKey,
                    IsPinned = tab.IsPinned,
                    CanClose = tab.CanClose
                }).ToList()
            }).ToList()
        };

        Validate(document);
        return document;
    }

    public static string Serialize(WorkspaceManager workspace, JsonSerializerOptions? options = null) =>
        JsonSerializer.Serialize(Capture(workspace), options ?? DefaultOptions);

    public static WorkspaceLayoutDocument Deserialize(string json, JsonSerializerOptions? options = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(json);
        var document = JsonSerializer.Deserialize<WorkspaceLayoutDocument>(json, options ?? DefaultOptions)
            ?? throw new InvalidDataException("The workspace layout JSON did not contain a document.");

        Validate(document);
        return document;
    }

    /// <summary>
    /// Restores logical workspace state. The optional factory can rehydrate consumer-owned tab state;
    /// no business state, view model, or WPF visual is read from the serialized layout.
    /// </summary>
    public static WorkspaceManager Restore(
        WorkspaceLayoutDocument document,
        Func<WorkspaceTabLayout, WorkspaceTab>? tabFactory = null)
    {
        ArgumentNullException.ThrowIfNull(document);
        Validate(document);

        var workspace = new WorkspaceManager();
        foreach (var windowLayout in document.Windows)
        {
            var window = workspace.CreateWindow(windowLayout.Id, activate: false);
            window.Placement = windowLayout.Placement;

            foreach (var tabLayout in windowLayout.Tabs)
            {
                var tab = tabFactory?.Invoke(tabLayout) ??
                    new WorkspaceTab(
                        tabLayout.Id,
                        tabLayout.Title,
                        tabLayout.ContentKey,
                        state: null,
                        isPinned: tabLayout.IsPinned,
                        canClose: tabLayout.CanClose,
                        tabKey: tabLayout.TabKey);

                ValidateFactoryResult(tabLayout, tab);
                window.TabManager.Add(tab, activate: false);
            }

            window.TabManager.SetActiveTabForRestore(windowLayout.ActiveTabId);
        }

        workspace.SetActiveWindowForRestore(document.ActiveWindowId);
        return workspace;
    }

    public static void Validate(WorkspaceLayoutDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        if (document.SchemaVersion != CurrentSchemaVersion)
            throw new NotSupportedException(
                $"Workspace layout schema version {document.SchemaVersion} is not supported. Current version is {CurrentSchemaVersion}.");

        if (document.Windows is null)
            throw new InvalidDataException("The workspace layout must contain a windows collection.");

        var windowIds = new HashSet<string>(StringComparer.Ordinal);
        var tabIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var window in document.Windows)
        {
            if (window is null || string.IsNullOrWhiteSpace(window.Id))
                throw new InvalidDataException("Every workspace window must have a non-empty ID.");
            if (!windowIds.Add(window.Id))
                throw new InvalidDataException($"Duplicate workspace window ID '{window.Id}'.");
            if (window.Tabs is null)
                throw new InvalidDataException($"Workspace window '{window.Id}' has no tab collection.");

            ValidatePlacement(window.Placement);
            var tabKeys = new HashSet<string>(StringComparer.Ordinal);
            var foundUnpinned = false;
            foreach (var tab in window.Tabs)
            {
                if (tab is null ||
                    string.IsNullOrWhiteSpace(tab.Id) ||
                    string.IsNullOrWhiteSpace(tab.TabKey) ||
                    string.IsNullOrWhiteSpace(tab.Title) ||
                    string.IsNullOrWhiteSpace(tab.ContentKey))
                    throw new InvalidDataException($"Workspace window '{window.Id}' contains incomplete tab metadata.");

                if (!tabIds.Add(tab.Id))
                    throw new InvalidDataException($"Duplicate workspace tab instance ID '{tab.Id}'.");

                if (tab.IsPinned && foundUnpinned)
                    throw new InvalidDataException($"Pinned tabs must precede unpinned tabs in window '{window.Id}'.");
                if (!tab.IsPinned)
                    foundUnpinned = true;

                tabKeys.Add(tab.TabKey);
            }

            if (window.ActiveTabId is not null &&
                window.Tabs.All(tab => !string.Equals(tab.Id, window.ActiveTabId, StringComparison.Ordinal)))
                throw new InvalidDataException(
                    $"Active tab '{window.ActiveTabId}' does not exist in workspace window '{window.Id}'.");
        }

        if (document.ActiveWindowId is not null && !windowIds.Contains(document.ActiveWindowId))
            throw new InvalidDataException($"Active workspace window '{document.ActiveWindowId}' does not exist.");
    }

    private static void ValidatePlacement(WorkspaceWindowPlacement? placement)
    {
        if (placement is null)
            return;

        if (!double.IsFinite(placement.Left) ||
            !double.IsFinite(placement.Top) ||
            !double.IsFinite(placement.Width) ||
            !double.IsFinite(placement.Height) ||
            placement.Width <= 0 ||
            placement.Height <= 0)
            throw new InvalidDataException("Workspace window placement must contain finite coordinates and positive dimensions.");
    }

    private static void ValidateFactoryResult(WorkspaceTabLayout layout, WorkspaceTab tab)
    {
        ArgumentNullException.ThrowIfNull(tab);
        if (!string.Equals(tab.Id, layout.Id, StringComparison.Ordinal) ||
            !string.Equals(tab.TabKey, layout.TabKey, StringComparison.Ordinal) ||
            !string.Equals(tab.ContentKey, layout.ContentKey, StringComparison.Ordinal) ||
            !string.Equals(tab.Title, layout.Title, StringComparison.Ordinal) ||
            tab.IsPinned != layout.IsPinned ||
            tab.CanClose != layout.CanClose)
            throw new InvalidOperationException(
                $"The tab factory returned metadata that does not match the saved layout for tab '{layout.Id}'.");
    }
}
