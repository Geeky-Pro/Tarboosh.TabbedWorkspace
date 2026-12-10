using System.Windows;
using Tarboosh.TabbedWorkspace;

namespace Tarboosh.UI;

/// <summary>
/// Immutable screen definition. It contains metadata and factories only; it never stores open-tab state.
/// </summary>
public sealed class ScreenRegistration
{
    public ScreenRegistration(string key, Func<ScreenContentContext, object> viewFactory, string? contentKey = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        ArgumentNullException.ThrowIfNull(viewFactory);
        Key = new ScreenKey(key);
        ContentKey = new ContentKey(string.IsNullOrWhiteSpace(contentKey) ? key : contentKey);
        ViewFactory = viewFactory;
    }

    public ScreenKey Key { get; }
    public ContentKey ContentKey { get; }
    public string? Title { get; init; }
    public Func<object?, string>? TitleSelector { get; init; }
    public Func<object?, string>? TabKeySelector { get; init; }
    public ScreenIcon? Icon { get; init; }
    public DuplicateTabPolicy? DuplicatePolicy { get; init; }
    public bool IsPinned { get; init; }
    public bool CanClose { get; init; } = true;
    public bool IsRestorable { get; init; } = true;
    public Func<object?, object?>? StateFactory { get; init; }
    public Func<ScreenRestoreContext, CancellationToken, ValueTask<object?>>? RestoreState { get; init; }
    public ScreenStateOwnership? StateOwnership { get; init; }
    public Func<ScreenContentContext, object> ViewFactory { get; }
    public Type? ParametersType { get; init; }

    internal ScreenStateOwnership ResolveStateOwnership(ScreenStateSource source) =>
        StateOwnership ?? (source switch
        {
            ScreenStateSource.StateFactory => ScreenStateOwnership.Library,
            ScreenStateSource.Parameters => ScreenStateOwnership.Consumer,
            ScreenStateSource.RestoreState => ScreenStateOwnership.Library,
            _ => throw new ArgumentOutOfRangeException(nameof(source))
        });

    internal string GetTitle(object? parameters)
    {
        var title = TitleSelector?.Invoke(parameters) ?? Title;
        if (string.IsNullOrWhiteSpace(title))
            throw new InvalidOperationException($"Screen '{Key}' must provide a non-empty Title or TitleSelector result.");
        return title;
    }

    private bool IsSingleton => ParametersType is null;

    internal DuplicateTabPolicy ResolveDuplicatePolicy(
        object? parameters,
        DuplicateTabPolicy workspacePolicy)
    {
        if (DuplicatePolicy.HasValue)
            return DuplicatePolicy.Value;

        if (IsSingleton)
            return DuplicateTabPolicy.ActivateExisting;

        return workspacePolicy;
    }

    internal string GetTabKey(object? parameters, string uniqueKey)
    {
        if (IsSingleton)
            return Key.Value;

        var selected = TabKeySelector?.Invoke(parameters);
        return string.IsNullOrWhiteSpace(selected) ? uniqueKey : selected;
    }
}
