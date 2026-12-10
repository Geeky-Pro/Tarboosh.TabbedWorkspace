using System.Windows.Threading;
using Tarboosh.TabbedWorkspace.Models;

namespace Tarboosh.UI;

/// <summary>Per-host context supplied when a registered screen view is created.</summary>
public sealed record ScreenContentContext(
    WorkspaceTab Tab,
    object? Parameters,
    object? State,
    string? WorkspaceWindowId,
    Dispatcher HostDispatcher);

/// <summary>Strongly typed counterpart used by typed screen registrations.</summary>
public sealed record ScreenContentContext<TParameters>(
    WorkspaceTab Tab,
    TParameters Parameters,
    object? State,
    string? WorkspaceWindowId,
    Dispatcher HostDispatcher);
