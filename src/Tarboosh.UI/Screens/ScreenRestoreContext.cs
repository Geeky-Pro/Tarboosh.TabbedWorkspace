namespace Tarboosh.UI;

/// <summary>Stable metadata supplied when a persisted screen tab needs its document state reconstructed.</summary>
public sealed record ScreenRestoreContext(
    string ScreenKey,
    string TabKey,
    string ContentKey,
    string? WorkspaceWindowId);
