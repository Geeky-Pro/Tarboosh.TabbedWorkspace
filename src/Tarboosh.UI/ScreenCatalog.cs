using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Tarboosh.TabbedWorkspace;
using Tarboosh.TabbedWorkspace.Models;

namespace Tarboosh.UI;

/// <summary>Application-level registry of screen definitions. It never owns open tab state.</summary>
public sealed class ScreenCatalog
{
    private readonly Dictionary<string, ScreenRegistration> _byKey = new(StringComparer.Ordinal);
    private readonly Dictionary<string, ScreenRegistration> _byContentKey = new(StringComparer.Ordinal);

    public event EventHandler<ScreenCatalogDiagnosticEventArgs>? Diagnostic;

    public int Count => _byKey.Count;
    public IReadOnlyCollection<ScreenRegistration> Registrations => _byKey.Values.ToArray();

    public void Register(ScreenRegistration registration)
    {
        ArgumentNullException.ThrowIfNull(registration);
        registration.Validate();

        if (_byKey.ContainsKey(registration.Key))
            throw new InvalidOperationException($"A screen with key '{registration.Key}' is already registered.");
        if (_byContentKey.ContainsKey(registration.EffectiveContentKey))
            throw new InvalidOperationException($"A screen with content key '{registration.EffectiveContentKey}' is already registered.");

        _byKey.Add(registration.Key, registration);
        _byContentKey.Add(registration.EffectiveContentKey, registration);
    }

    public void RegisterScreen<TView>(
        string key,
        Action<ScreenRegistrationBuilder>? configure = null)
        where TView : FrameworkElement, new()
    {
        var builder = new ScreenRegistrationBuilder();
        configure?.Invoke(builder);
        Register(builder.Build(key, context => new TView()));
    }

    public void RegisterScreen<TParameters, TView>(
        string key,
        Action<ScreenRegistrationBuilder<TParameters>> configure)
        where TView : FrameworkElement, new()
    {
        ArgumentNullException.ThrowIfNull(configure);
        var builder = new ScreenRegistrationBuilder<TParameters>();
        configure(builder);
        Register(builder.Build<TView>(key, context => new TView()));
    }

    public bool TryGet(string key, out ScreenRegistration registration)
    {
        ArgumentNullException.ThrowIfNull(key);
        return _byKey.TryGetValue(key, out registration!);
    }

    public bool TryGetByContentKey(string contentKey, out ScreenRegistration registration)
    {
        ArgumentNullException.ThrowIfNull(contentKey);
        return _byContentKey.TryGetValue(contentKey, out registration!);
    }

    public ScreenRegistration GetRequired(string key)
    {
        ArgumentNullException.ThrowIfNull(key);
        return _byKey.TryGetValue(key, out var registration)
            ? registration
            : throw new KeyNotFoundException($"No screen is registered with key '{key}'.");
    }

    internal void ReportDiagnostic(ScreenCatalogDiagnosticEventArgs diagnostic)
    {
        var handlers = Diagnostic;
        if (handlers is null)
            return;

        foreach (EventHandler<ScreenCatalogDiagnosticEventArgs> handler in handlers.GetInvocationList())
        {
            try { handler(this, diagnostic); }
            catch { /* Diagnostics must never block screen opening or content resolution. */ }
        }
    }
}

/// <summary>Immutable metadata and factories describing one screen registration.</summary>
public sealed class ScreenRegistration
{
    public required string Key { get; init; }
    public string? ContentKey { get; init; }
    public string? Title { get; init; }
    public Func<object?, string>? TitleSelector { get; init; }
    public Func<object?, string>? TabKeySelector { get; init; }
    public ScreenIcon? Icon { get; init; }
    public DuplicateTabPolicy? DuplicatePolicy { get; init; }
    public bool IsPinned { get; init; }
    public bool CanClose { get; init; } = true;
    public bool IsRestorable { get; init; } = true;
    public ScreenStateOwnership? StateOwnership { get; init; }
    public Func<object?, object?>? StateFactory { get; init; }
    public required Func<ScreenContentContext, object> ViewFactory { get; init; }

    internal string EffectiveContentKey => string.IsNullOrWhiteSpace(ContentKey) ? Key : ContentKey;

    internal void Validate()
    {
        if (string.IsNullOrWhiteSpace(Key))
            throw new ArgumentException("A screen key is required.", nameof(Key));
        if (ContentKey is not null && string.IsNullOrWhiteSpace(ContentKey))
            throw new ArgumentException("ContentKey cannot be empty when specified.", nameof(ContentKey));
        if (Title is not null && string.IsNullOrWhiteSpace(Title))
            throw new ArgumentException("Title cannot be empty when specified.", nameof(Title));
        ArgumentNullException.ThrowIfNull(ViewFactory);
    }

    internal string GetTitle(object? parameters)
    {
        var title = TitleSelector?.Invoke(parameters) ?? Title ?? Key;
        if (string.IsNullOrWhiteSpace(title))
            throw new InvalidOperationException($"The title selector for screen '{Key}' returned an empty title.");
        return title;
    }

    internal object? CreateState(object? parameters) => StateFactory is null
        ? parameters
        : StateFactory(parameters);
}

/// <summary>Builder for an untyped, singleton screen registration.</summary>
public sealed class ScreenRegistrationBuilder
{
    public string? ContentKey { get; set; }
    public string? Title { get; set; }
    public Func<object?, string>? TitleSelector { get; set; }
    public Func<object?, string>? TabKeySelector { get; set; }
    public ScreenIcon? Icon { get; set; }
    public DuplicateTabPolicy? DuplicatePolicy { get; set; }
    public bool IsPinned { get; set; }
    public bool CanClose { get; set; } = true;
    public bool IsRestorable { get; set; } = true;
    public ScreenStateOwnership? StateOwnership { get; set; }
    public Func<object?, object?>? StateFactory { get; set; }
    public Func<ScreenContentContext, object>? ViewFactory { get; set; }

    internal ScreenRegistration Build(string key, Func<ScreenContentContext, object> defaultFactory) =>
        new()
        {
            Key = key,
            ContentKey = ContentKey,
            Title = Title,
            TitleSelector = TitleSelector,
            TabKeySelector = TabKeySelector,
            Icon = Icon,
            DuplicatePolicy = DuplicatePolicy,
            IsPinned = IsPinned,
            CanClose = CanClose,
            IsRestorable = IsRestorable,
            StateOwnership = StateOwnership,
            StateFactory = StateFactory,
            ViewFactory = ViewFactory ?? defaultFactory
        };
}

/// <summary>Builder for a parameterized screen with compile-time checked parameters.</summary>
public sealed class ScreenRegistrationBuilder<TParameters>
{
    public string? ContentKey { get; set; }
    public string? Title { get; set; }
    public Func<TParameters, string>? TitleSelector { get; set; }
    public Func<TParameters, string>? TabKeySelector { get; set; }
    public ScreenIcon? Icon { get; set; }
    public DuplicateTabPolicy? DuplicatePolicy { get; set; }
    public bool IsPinned { get; set; }
    public bool CanClose { get; set; } = true;
    public bool IsRestorable { get; set; } = true;
    public ScreenStateOwnership? StateOwnership { get; set; }
    public Func<TParameters, object?>? StateFactory { get; set; }
    public Func<ScreenContentContext, object>? ViewFactory { get; set; }

    internal ScreenRegistration Build<TView>(
        string key,
        Func<ScreenContentContext, object> defaultFactory)
        where TView : FrameworkElement, new() =>
        new()
        {
            Key = key,
            ContentKey = ContentKey,
            Title = Title,
            TitleSelector = TitleSelector is null ? null : value => TitleSelector(Cast(value)),
            TabKeySelector = TabKeySelector is null ? null : value => TabKeySelector(Cast(value)),
            Icon = Icon,
            DuplicatePolicy = DuplicatePolicy,
            IsPinned = IsPinned,
            CanClose = CanClose,
            IsRestorable = IsRestorable,
            StateOwnership = StateOwnership,
            StateFactory = StateFactory is null ? null : value => StateFactory(Cast(value)),
            ViewFactory = ViewFactory ?? defaultFactory
        };

    private static TParameters Cast(object? value)
    {
        if (value is TParameters typed)
            return typed;
        if (value is null && default(TParameters) is null)
            return default!;
        throw new ArgumentException($"Screen parameters must be of type '{typeof(TParameters).FullName}'.", nameof(value));
    }
}

/// <summary>Context passed to a view factory. The tab state is shared across hosts; the view is not.</summary>
public sealed record ScreenContentContext(
    WorkspaceTab Tab,
    object? State,
    string? WorkspaceWindowId,
    System.Windows.Threading.Dispatcher HostDispatcher);

/// <summary>Identifies who owns the lifetime of a screen's document state.</summary>
public enum ScreenStateOwnership
{
    Consumer,
    Library
}

/// <summary>Base type for shareable screen icons; live UIElement instances are not supported.</summary>
public abstract record ScreenIcon
{
    protected ScreenIcon() { }

    public static ScreenIcon FromImage(ImageSource source) =>
        new ImageScreenIcon(source ?? throw new ArgumentNullException(nameof(source)));

    public static ScreenIcon FromResource(object resourceKey) =>
        new ResourceScreenIcon(resourceKey ?? throw new ArgumentNullException(nameof(resourceKey)));

    public static ScreenIcon FromTemplate(DataTemplate template) =>
        new TemplateScreenIcon(template ?? throw new ArgumentNullException(nameof(template)));

    internal FrameworkElement? CreateElement(FrameworkElement host, ScreenCatalog catalog, WorkspaceTab tab, string screenKey)
    {
        switch (this)
        {
            case ImageScreenIcon imageIcon:
                if (imageIcon.Source.IsFrozen)
                    return new Image { Source = imageIcon.Source, Width = 16, Height = 16, Stretch = Stretch.Uniform };
                if (imageIcon.Source is Freezable freezable && freezable.CanFreeze)
                {
                    var clone = (ImageSource)freezable.CloneCurrentValue();
                    clone.Freeze();
                    return new Image { Source = clone, Width = 16, Height = 16, Stretch = Stretch.Uniform };
                }
                catalog.ReportDiagnostic(new ScreenCatalogDiagnosticEventArgs(
                    "ICON_NOT_SHAREABLE", screenKey, tab.TabKey,
                    "The registered ImageSource cannot be frozen or safely shared. The tab will be shown without an icon."));
                return null;

            case ResourceScreenIcon resource:
                var resourceImage = new Image { Width = 16, Height = 16, Stretch = Stretch.Uniform };
                resourceImage.SetResourceReference(Image.SourceProperty, resource.ResourceKey);
                if (resourceImage.Source is null && host.TryFindResource(resource.ResourceKey) is null &&
                    Application.Current?.TryFindResource(resource.ResourceKey) is null)
                {
                    catalog.ReportDiagnostic(new ScreenCatalogDiagnosticEventArgs(
                        "ICON_RESOURCE_NOT_FOUND", screenKey, tab.TabKey,
                        $"The icon resource '{resource.ResourceKey}' was not found. The tab will be shown without an icon."));
                    return null;
                }
                return resourceImage;

            case TemplateScreenIcon template:
                return new ContentPresenter { Content = tab, ContentTemplate = template.Template, Width = 16, Height = 16 };

            default:
                return null;
        }
    }

    private sealed record ImageScreenIcon(ImageSource Source) : ScreenIcon;
    private sealed record ResourceScreenIcon(object ResourceKey) : ScreenIcon;
    private sealed record TemplateScreenIcon(DataTemplate Template) : ScreenIcon;
}

/// <summary>Outcome of an application-level screen open request.</summary>
public enum ScreenOpenStatus
{
    Opened,
    ActivatedExisting,
    Rejected,
    Cancelled,
    Failed
}

/// <summary>Result of opening a registered screen.</summary>
public sealed record ScreenOpenResult(
    ScreenOpenStatus Status,
    string ScreenKey,
    string? TabKey,
    WorkspaceTab? Tab,
    string? RejectionReason,
    Exception? Exception);

/// <summary>Non-fatal diagnostic raised by the screen catalog.</summary>
public sealed class ScreenCatalogDiagnosticEventArgs(
    string code,
    string screenKey,
    string? tabKey,
    string message,
    Exception? exception = null) : EventArgs
{
    public string Code { get; } = code;
    public string ScreenKey { get; } = screenKey;
    public string? TabKey { get; } = tabKey;
    public string Message { get; } = message;
    public Exception? Exception { get; } = exception;
}
