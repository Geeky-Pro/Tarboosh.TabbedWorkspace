using System.Collections.ObjectModel;
using System.Windows;
using Tarboosh.TabbedWorkspace;

namespace Tarboosh.UI;

/// <summary>
/// Application-level registry of screen definitions. A catalog can be shared by independent workspaces;
/// it deliberately does not retain tabs, views, or document state.
/// </summary>
public sealed class ScreenCatalog
{
    private readonly Dictionary<string, ScreenRegistration> _byKey = new(StringComparer.Ordinal);
    private readonly Dictionary<string, ScreenRegistration> _byContentKey = new(StringComparer.Ordinal);

    public event EventHandler<ScreenRegistration>? ScreenRegistered;

    /// <summary>Raised when catalog integration encounters a recoverable lifecycle or resolution problem.</summary>
    public event EventHandler<ScreenCatalogDiagnostic>? Diagnostic;

    internal void ReportDiagnostic(ScreenCatalogDiagnostic diagnostic)
    {
        ArgumentNullException.ThrowIfNull(diagnostic);
        var handlers = Diagnostic?.GetInvocationList();
        if (handlers is null)
            return;

        foreach (EventHandler<ScreenCatalogDiagnostic> handler in handlers)
        {
            try { handler(this, diagnostic); }
            catch { /* Diagnostics must never interrupt workspace lifecycle operations. */ }
        }
    }

    public int Count => _byKey.Count;
    public IReadOnlyCollection<ScreenRegistration> Registrations =>
        new ReadOnlyCollection<ScreenRegistration>(_byKey.Values.ToArray());

    public void Register(ScreenRegistration registration)
    {
        ArgumentNullException.ThrowIfNull(registration);
        var key = registration.Key.Value;
        var contentKey = registration.ContentKey.Value;

        if (string.IsNullOrWhiteSpace(registration.Title) && registration.TitleSelector is null)
            throw new ArgumentException(
                $"Screen '{key}' must provide a Title or TitleSelector.", nameof(registration));

        if (_byKey.ContainsKey(key))
            throw new InvalidOperationException($"A screen with key '{key}' is already registered.");
        if (_byContentKey.TryGetValue(contentKey, out var existing))
            throw new InvalidOperationException(
                $"ContentKey '{contentKey}' is already used by screen '{existing.Key}'.");

        if (registration.DuplicatePolicy.HasValue &&
            registration.DuplicatePolicy.Value != DuplicateTabPolicy.AllowMultiple &&
            registration.DuplicatePolicy.Value != DuplicateTabPolicy.ActivateExisting &&
            registration.DuplicatePolicy.Value != DuplicateTabPolicy.RejectDuplicate)
            throw new ArgumentOutOfRangeException(nameof(registration), "The duplicate policy is invalid.");

        _byKey.Add(key, registration);
        _byContentKey.Add(contentKey, registration);
        ScreenRegistered?.Invoke(this, registration);
    }

    public void RegisterScreen<TView>(
        string key,
        Action<ScreenRegistrationBuilder>? configure = null)
        where TView : FrameworkElement, new()
    {
        var builder = new ScreenRegistrationBuilder(_ => new TView());
        configure?.Invoke(builder);
        Register(builder.Build(key));
    }

    public void RegisterScreen<TParameters, TView>(
        string key,
        Action<ScreenRegistrationBuilder<TParameters>> configure)
        where TView : FrameworkElement, new()
    {
        ArgumentNullException.ThrowIfNull(configure);
        var builder = new ScreenRegistrationBuilder<TParameters>();
        configure(builder);
        Register(builder.Build(key, _ => new TView()));
    }

    public bool Contains(string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        return _byKey.ContainsKey(key);
    }

    public bool Contains(ScreenKey key) => Contains(key.Value);

    public bool TryGet(string key, out ScreenRegistration? registration)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        return _byKey.TryGetValue(key, out registration);
    }

    public bool TryGet(ScreenKey key, out ScreenRegistration? registration) =>
        TryGet(key.Value, out registration);

    public ScreenRegistration Get(string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        return _byKey.TryGetValue(key, out var registration)
            ? registration
            : throw new KeyNotFoundException($"Screen '{key}' is not registered.");
    }

    public ScreenRegistration Get(ScreenKey key) => Get(key.Value);

    public bool TryGetByContentKey(string contentKey, out ScreenRegistration? registration)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(contentKey);
        return _byContentKey.TryGetValue(contentKey, out registration);
    }

    public bool TryGetByContentKey(ContentKey contentKey, out ScreenRegistration? registration) =>
        TryGetByContentKey(contentKey.Value, out registration);
}
