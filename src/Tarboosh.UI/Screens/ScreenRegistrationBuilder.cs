using System.Windows;

namespace Tarboosh.UI;

/// <summary>Configures an untyped registration or a registration with no parameters.</summary>
public sealed class ScreenRegistrationBuilder
{
    internal ScreenRegistrationBuilder(Func<ScreenContentContext, object> defaultViewFactory) =>
        ViewFactory = defaultViewFactory;

    public string? ContentKey { get; set; }
    public string? Title { get; set; }
    public Func<object?, string>? TitleSelector { get; set; }
    public Func<object?, string>? TabKeySelector { get; set; }
    public ScreenIcon? Icon { get; set; }
    public Tarboosh.TabbedWorkspace.DuplicateTabPolicy? DuplicatePolicy { get; set; }
    public bool IsPinned { get; set; }
    public bool CanClose { get; set; } = true;
    public bool IsRestorable { get; set; } = true;
    public Func<object?, object?>? StateFactory { get; set; }
    public Func<ScreenRestoreContext, CancellationToken, ValueTask<object?>>? RestoreState { get; set; }
    public ScreenStateOwnership? StateOwnership { get; set; }
    public Func<ScreenContentContext, object> ViewFactory { get; set; }

    internal ScreenRegistration Build(string key) => new(key, ViewFactory, ContentKey)
    {
        Title = Title,
        TitleSelector = TitleSelector,
        TabKeySelector = TabKeySelector,
        Icon = Icon,
        DuplicatePolicy = DuplicatePolicy,
        IsPinned = IsPinned,
        CanClose = CanClose,
        IsRestorable = IsRestorable,
        StateFactory = StateFactory,
        RestoreState = RestoreState,
        StateOwnership = StateOwnership
    };
}

/// <summary>Strongly typed registration builder; delegates receive the original parameter type.</summary>
public sealed class ScreenRegistrationBuilder<TParameters>
{
    public string? ContentKey { get; set; }
    public string? Title { get; set; }
    public Func<TParameters, string>? TitleSelector { get; set; }
    public Func<TParameters, string>? TabKeySelector { get; set; }
    public ScreenIcon? Icon { get; set; }
    public Tarboosh.TabbedWorkspace.DuplicateTabPolicy? DuplicatePolicy { get; set; }
    public bool IsPinned { get; set; }
    public bool CanClose { get; set; } = true;
    public bool IsRestorable { get; set; } = true;
    public Func<TParameters, object?>? StateFactory { get; set; }
    public Func<ScreenRestoreContext, CancellationToken, ValueTask<object?>>? RestoreState { get; set; }
    public ScreenStateOwnership? StateOwnership { get; set; }
    public Func<ScreenContentContext<TParameters>, FrameworkElement>? ViewFactory { get; set; }

    internal ScreenRegistration Build(
        string key,
        Func<ScreenContentContext, object> defaultViewFactory)
    {
        var configuredViewFactory = ViewFactory;
        var configuredTitleSelector = TitleSelector;
        var configuredTabKeySelector = TabKeySelector;
        var configuredStateFactory = StateFactory;
        Func<ScreenContentContext, object> viewFactory = configuredViewFactory is null
            ? defaultViewFactory
            : context =>
            {
                var parameters = Cast(context.Parameters);
                return configuredViewFactory(new ScreenContentContext<TParameters>(
                    context.Tab, parameters, context.State, context.WorkspaceWindowId, context.HostDispatcher));
            };

        return new ScreenRegistration(key, viewFactory, ContentKey)
        {
            Title = Title,
            TitleSelector = configuredTitleSelector is null
                ? null
                : parameters => configuredTitleSelector(Cast(parameters)),
            TabKeySelector = configuredTabKeySelector is null
                ? null
                : parameters => configuredTabKeySelector(Cast(parameters)),
            StateFactory = configuredStateFactory is null
                ? null
                : parameters => configuredStateFactory(Cast(parameters)),
            Icon = Icon,
            DuplicatePolicy = DuplicatePolicy,
            IsPinned = IsPinned,
            CanClose = CanClose,
            IsRestorable = IsRestorable,
            RestoreState = RestoreState,
            StateOwnership = StateOwnership,
            ParametersType = typeof(TParameters)
        };
    }

    private static TParameters Cast(object? parameters) =>
        parameters is null ? default! : parameters is TParameters typed ? typed :
            throw new ArgumentException($"Expected parameters of type '{typeof(TParameters).FullName}'.", nameof(parameters));
}
