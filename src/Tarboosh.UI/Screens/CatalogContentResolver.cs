using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Threading;
using Tarboosh.TabbedWorkspace;
using Tarboosh.TabbedWorkspace.Events;
using Tarboosh.TabbedWorkspace.Models;
using Tarboosh.UI.Content;

namespace Tarboosh.UI;

/// <summary>
/// Workspace-scoped Screen Catalog integration. The shared ScreenCatalog remains definitions-only;
/// tab bindings, restore coordination, and state lifetime belong to this workspace instance.
/// </summary>
internal sealed class CatalogContentResolver : IAsyncDisposable
{
    private static readonly ConditionalWeakTable<WorkspaceManager, CatalogContentResolver> Instances = new();
    private static readonly object InstancesSync = new();

    private readonly WorkspaceManager _workspace;
    private readonly object _sync = new();
    private readonly Dictionary<string, RegistrationBinding> _bindings = new(StringComparer.Ordinal);
    private readonly Dictionary<string, RestoreOperation> _restores = new(StringComparer.Ordinal);
    private readonly CancellationTokenSource _lifetime = new();
    private readonly CancellationToken _lifetimeToken;
    private readonly ScreenStateLifetimeTracker _stateTracker;
    private readonly ScreenCatalog _catalog;
    private bool _disposed;

    internal bool IsShuttingDown => _disposed || _lifetime.IsCancellationRequested;

    private CatalogContentResolver(WorkspaceManager workspace, ScreenCatalog catalog)
    {
        _workspace = workspace;
        _catalog = catalog;
        _lifetimeToken = _lifetime.Token;
        _stateTracker = new ScreenStateLifetimeTracker(workspace, catalog);
        _workspace.TabClosed += OnTabClosed;
        _workspace.RecentlyClosedTabsChanged += OnRecentlyClosedTabsChanged;
        _workspace.WindowRemoved += OnWindowRemoved;
    }

    internal static CatalogContentResolver GetOrCreate(WorkspaceManager workspace, ScreenCatalog catalog)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        ArgumentNullException.ThrowIfNull(catalog);

        lock (InstancesSync)
        {
            if (!Instances.TryGetValue(workspace, out var integration))
            {
                integration = new CatalogContentResolver(workspace, catalog);
                Instances.Add(workspace, integration);
            }
            else
            {
                integration.EnsureCatalog(catalog);
            }

            return integration;
        }
    }

    internal IWorkspaceContentResolver CreateHostResolver(IWorkspaceContentResolver? innerResolver) =>
        new HostResolver(this, innerResolver);

    internal ScreenOpenResult OpenScreen(
        string windowId,
        string screenKey,
        object? parameters,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(windowId);
        ArgumentException.ThrowIfNullOrWhiteSpace(screenKey);

        var registration = _catalog.Get(screenKey);
        if (_disposed)
            throw new ObjectDisposedException(nameof(CatalogContentResolver));

        if (cancellationToken.IsCancellationRequested)
            return ScreenOpenResult.Cancelled(registration.Key.Value);

        if (registration.ParametersType is null && parameters is not null)
            throw new ArgumentException(
                $"Screen '{registration.Key.Value}' is parameterless and does not accept parameters.",
                nameof(parameters));

        if (parameters is not null && registration.ParametersType is not null &&
            !registration.ParametersType.IsInstanceOfType(parameters))
            throw new ArgumentException(
                $"Screen '{registration.Key.Value}' expects parameters of type '{registration.ParametersType.FullName}'.",
                nameof(parameters));

        var isParameterized = registration.ParametersType is not null;
        var uniqueKey = $"{registration.Key.Value}:{Guid.NewGuid():N}";
        var tabKey = isParameterized && registration.TabKeySelector is not null
            ? registration.TabKeySelector(parameters)
            : registration.GetTabKey(parameters, uniqueKey);
        if (string.IsNullOrWhiteSpace(tabKey))
            throw new InvalidOperationException(
                $"The tab-key selector for screen '{registration.Key.Value}' returned an empty key.");

        var policy = isParameterized && registration.TabKeySelector is null
            ? DuplicateTabPolicy.AllowMultiple
            : registration.ResolveDuplicatePolicy(parameters, _workspace.DuplicatePolicy);

        WorkspaceTab? createdTab = null;
        object? createdState = null;
        ScreenStateSource? stateSource = null;
        try
        {
            var result = _workspace.OpenTab(windowId, tabKey, () =>
            {
                if (cancellationToken.IsCancellationRequested)
                    throw new OperationCanceledException(cancellationToken);

                if (registration.StateFactory is not null)
                {
                    createdState = registration.StateFactory(parameters);
                    stateSource = ScreenStateSource.StateFactory;
                }
                else
                {
                    createdState = parameters;
                    stateSource = ScreenStateSource.Parameters;
                }

                var title = registration.GetTitle(parameters);
                cancellationToken.ThrowIfCancellationRequested();
                createdTab = new WorkspaceTab(
                    Guid.NewGuid().ToString("N"),
                    title,
                    registration.ContentKey.Value,
                    createdState,
                    registration.IsPinned,
                    registration.CanClose,
                    tabKey);

                lock (_sync)
                    _bindings[createdTab.Id] = new RegistrationBinding(createdTab, registration, parameters, isRestored: false, restoreCompleted: true);

                return createdTab;
            }, policy);

            if (result.Status == WorkspaceTabOpenStatus.ActivatedExisting && result.Tab is not null)
                return ScreenOpenResult.ActivatedExisting(registration.Key.Value, result.Tab);

            if (result.Status == WorkspaceTabOpenStatus.Rejected)
                return ScreenOpenResult.Rejected(
                    registration.Key.Value,
                    tabKey,
                    "The workspace duplicate-tab policy rejected this screen.",
                    result.Tab);

            if (result.Status != WorkspaceTabOpenStatus.Added || result.Tab is null)
                return ScreenOpenResult.Failed(
                    registration.Key.Value,
                    tabKey,
                    new InvalidOperationException("The workspace returned an unsupported tab-open result."));

            TrackCommittedTab(result.Tab, registration, stateSource!.Value);
            return ScreenOpenResult.Opened(registration.Key.Value, result.Tab);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            if (createdTab is not null && IsRetainedByWorkspace(createdTab))
            {
                TrackCommittedTab(createdTab, registration, stateSource ?? ScreenStateSource.Parameters);
                return ScreenOpenResult.Opened(registration.Key.Value, createdTab);
            }

            CleanupUncommittedOpen(createdTab, createdState, registration, tabKey, stateSource);
            return ScreenOpenResult.Cancelled(registration.Key.Value, tabKey);
        }
        catch (Exception exception)
        {
            if (createdTab is not null && IsRetainedByWorkspace(createdTab))
            {
                TrackCommittedTab(createdTab, registration, stateSource ?? ScreenStateSource.Parameters);
                _catalog.ReportDiagnostic(new ScreenCatalogDiagnostic(
                    "OpenObserverFailed",
                    registration.Key.Value,
                    createdTab.TabKey,
                    $"A workspace observer failed after screen '{registration.Key.Value}' was committed.",
                    exception));
                return ScreenOpenResult.Opened(registration.Key.Value, createdTab);
            }

            CleanupUncommittedOpen(createdTab, createdState, registration, tabKey, stateSource);
            return ScreenOpenResult.Failed(registration.Key.Value, tabKey, exception);
        }
    }

    private void TrackCommittedTab(
        WorkspaceTab tab,
        ScreenRegistration registration,
        ScreenStateSource source)
    {
        if (!IsRetainedByWorkspace(tab))
        {
            _ = DisposeUntrackedStateAsync(registration, tab.TabKey, tab.State, source);
            return;
        }

        try
        {
            _stateTracker.Track(tab, registration, source);
        }
        catch (Exception trackingException)
        {
            _catalog.ReportDiagnostic(new ScreenCatalogDiagnostic(
                "StateTrackingFailed",
                registration.Key.Value,
                tab.TabKey,
                $"Document state for screen '{registration.Key.Value}' could not be registered for lifetime tracking.",
                trackingException));
        }
    }

    private void CleanupUncommittedOpen(
        WorkspaceTab? tab,
        object? state,
        ScreenRegistration registration,
        string tabKey,
        ScreenStateSource? source)
    {
        if (tab is not null)
        {
            lock (_sync)
            {
                if (_bindings.TryGetValue(tab.Id, out var binding) && ReferenceEquals(binding.Tab, tab))
                    _bindings.Remove(tab.Id);
            }
        }

        if (state is not null && source.HasValue)
            _ = DisposeUntrackedStateAsync(registration, tabKey, state, source.Value);
    }

    internal static ScreenCatalog? TryGetExistingCatalog(WorkspaceManager workspace)
    {
        lock (InstancesSync)
            return Instances.TryGetValue(workspace, out var integration) ? integration._catalog : null;
    }

    internal static void EnsureCatalogIfExists(WorkspaceManager workspace, ScreenCatalog? catalog)
    {
        lock (InstancesSync)
        {
            if (Instances.TryGetValue(workspace, out var integration))
                integration.EnsureCatalog(catalog);
        }
    }

    private void EnsureCatalog(ScreenCatalog? catalog)
    {
        if (!ReferenceEquals(_catalog, catalog))
            throw new InvalidOperationException(
                "A ScreenCatalog cannot be replaced after it is in use by a workspace. All embedded and floating hosts must keep the same ScreenCatalog instance.");
    }

    private async ValueTask<WorkspaceContentResolution> ResolveAsync(
        WorkspaceContentRequest request,
        IWorkspaceContentResolver? innerResolver,
        CancellationToken hostCancellationToken)
    {
        hostCancellationToken.ThrowIfCancellationRequested();

        var binding = GetOrCreateBinding(request.Tab);
        if (binding is null)
        {
            if (innerResolver is not null)
                return await innerResolver.ResolveAsync(request, hostCancellationToken).ConfigureAwait(true);

            return new WorkspaceContentResolution(request.Tab.State, WorkspaceContentOwnership.Consumer);
        }

        var registration = binding.Registration;
        if (binding.IsRestored && request.Tab.State is null && !registration.IsRestorable)
        {
            _catalog.ReportDiagnostic(new ScreenCatalogDiagnostic(
                "ScreenNotRestorable",
                registration.Key.Value,
                request.Tab.TabKey,
                $"Screen '{registration.Key.Value}' is marked non-restorable and must be excluded by the consumer's restore flow."));
            throw new InvalidOperationException(
                $"Screen '{registration.Key.Value}' is not restorable and cannot resolve a restored tab without state.");
        }

        if (binding.IsRestored && request.Tab.State is null && registration.RestoreState is not null)
            await RestoreSingleFlightAsync(request, binding, hostCancellationToken).ConfigureAwait(true);

        hostCancellationToken.ThrowIfCancellationRequested();

        object CreateView() => registration.ViewFactory(new ScreenContentContext(
            request.Tab,
            binding.Parameters,
            request.Tab.State,
            request.WorkspaceWindowId,
            request.HostDispatcher));

        var view = request.HostDispatcher.CheckAccess()
            ? CreateView()
            : await request.HostDispatcher.InvokeAsync(
                CreateView,
                DispatcherPriority.Normal,
                hostCancellationToken).Task.ConfigureAwait(true);

        if (view is null)
            throw new InvalidOperationException(
                $"The view factory for screen '{registration.Key.Value}' returned null.");

        return new WorkspaceContentResolution(view, WorkspaceContentOwnership.Host);
    }

    private RegistrationBinding? GetOrCreateBinding(WorkspaceTab tab)
    {
        lock (_sync)
        {
            if (_bindings.TryGetValue(tab.Id, out var existing))
            {
                if (ReferenceEquals(existing.Tab, tab))
                    return existing;

                // Core can reuse a recently-closed tab ID. The old binding may still be present
                // until the ID-reuse notification is published after activation.
                _bindings.Remove(tab.Id);
            }

            if (!_catalog.TryGetByContentKey(tab.ContentKey, out var registration) || registration is null)
                return null;

            var restored = new RegistrationBinding(
                tab,
                registration,
                null,
                isRestored: true,
                restoreCompleted: tab.State is not null || registration.RestoreState is null);
            _bindings.Add(tab.Id, restored);
            return restored;
        }
    }

    private async Task RestoreSingleFlightAsync(
        WorkspaceContentRequest request,
        RegistrationBinding binding,
        CancellationToken hostCancellationToken)
    {
        RestoreOperation operation;
        lock (_sync)
        {
            if (request.Tab.State is not null || binding.RestoreCompleted)
                return;

            if (!_restores.TryGetValue(request.Tab.Id, out operation!) ||
                !ReferenceEquals(operation.Tab, request.Tab))
            {
                var lazy = new Lazy<Task<object?>>(
                    () => RestoreAndAssignAsync(request.Tab, request.WorkspaceWindowId, binding),
                    LazyThreadSafetyMode.ExecutionAndPublication);
                operation = new RestoreOperation(request.Tab, lazy);
                _restores[request.Tab.Id] = operation;
            }
        }

        var restoreTask = operation.Task.Value;
        _ = restoreTask.ContinueWith(
            completed =>
            {
                _ = completed.Exception;
                lock (_sync)
                {
                    if (_restores.TryGetValue(request.Tab.Id, out var current) && ReferenceEquals(current, operation))
                        _restores.Remove(request.Tab.Id);
                }
            },
            CancellationToken.None,
            TaskContinuationOptions.ExecuteSynchronously,
            TaskScheduler.Default);

        // A host may stop waiting without cancelling the workspace-owned restore shared by other hosts.
        await restoreTask.WaitAsync(hostCancellationToken).ConfigureAwait(true);
    }

    private async Task<object?> RestoreAndAssignAsync(
        WorkspaceTab tab,
        string? workspaceWindowId,
        RegistrationBinding binding)
    {
        var registration = binding.Registration;
        var context = new ScreenRestoreContext(
            registration.Key.Value,
            tab.TabKey,
            tab.ContentKey,
            workspaceWindowId);

        object? restoredState;
        try
        {
            restoredState = await registration.RestoreState!(context, _lifetimeToken).ConfigureAwait(true);
        }
        catch (OperationCanceledException) when (_lifetime.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            _catalog.ReportDiagnostic(new ScreenCatalogDiagnostic(
                "RestoreStateFailed",
                registration.Key.Value,
                tab.TabKey,
                $"Restoring state for screen '{registration.Key.Value}' failed.",
                exception));
            throw;
        }

        var discard = false;
        var alreadyAssigned = false;
        var stillRetained = false;
        lock (_sync)
        {
            stillRetained = IsRetainedByWorkspace(tab);
            if (_disposed || _lifetime.IsCancellationRequested || !stillRetained || tab.State is not null)
            {
                discard = true;
                alreadyAssigned = ReferenceEquals(tab.State, restoredState) ||
                    (restoredState is not null && _stateTracker.IsStateKnown(restoredState));
            }
            else
            {
                tab.State = restoredState;
                binding.RestoreCompleted = true;
                try
                {
                    _stateTracker.Track(tab, registration, ScreenStateSource.RestoreState);
                }
                catch (Exception trackingException)
                {
                    _catalog.ReportDiagnostic(new ScreenCatalogDiagnostic(
                        "StateTrackingFailed",
                        registration.Key.Value,
                        tab.TabKey,
                        $"Restored state for screen '{registration.Key.Value}' could not be registered for lifetime tracking.",
                        trackingException));
                }
            }
        }

        if (discard)
        {
            if (!alreadyAssigned)
                await DisposeUntrackedStateAsync(registration, tab.TabKey, restoredState, ScreenStateSource.RestoreState).ConfigureAwait(true);
            if (_lifetime.IsCancellationRequested || _disposed || !stillRetained)
                throw new OperationCanceledException(_lifetimeToken);
        }

        return restoredState;
    }

    private bool IsRetainedByWorkspace(WorkspaceTab tab) =>
        _workspace.Windows.Any(window =>
            window.TabManager.Tabs.Any(candidate => ReferenceEquals(candidate, tab)) ||
            window.TabManager.RecentlyClosedTabs.Any(candidate => ReferenceEquals(candidate, tab)));

    private async Task DisposeUntrackedStateAsync(
        ScreenRegistration registration,
        string tabKey,
        object? state,
        ScreenStateSource source)
    {
        if (state is null ||
            registration.ResolveStateOwnership(source) != ScreenStateOwnership.Library ||
            !_stateTracker.TryMarkUntrackedStateForDisposal(state))
            return;

        try
        {
            if (state is IAsyncDisposable asyncDisposable)
                await asyncDisposable.DisposeAsync().ConfigureAwait(false);
            else if (state is IDisposable disposable)
                disposable.Dispose();
        }
        catch (Exception exception)
        {
            _catalog.ReportDiagnostic(new ScreenCatalogDiagnostic(
                "StateDisposalFailed",
                registration.Key.Value,
                tabKey,
                $"Disposal of an untracked library-owned state for screen '{registration.Key.Value}' failed.",
                exception));
        }
    }

    private void OnTabClosed(object? sender, WorkspaceTabEventArgs args) =>
        ReconcileBinding(args.Tab);

    private void OnRecentlyClosedTabsChanged(
        object? sender,
        WorkspaceRecentlyClosedTabsChangedEventArgs args)
    {
        foreach (var tab in args.AffectedTabs)
            ReconcileBinding(tab);
    }

    private void OnWindowRemoved(object? sender, WorkspaceWindow window)
    {
        RegistrationBinding[] bindings;
        lock (_sync)
            bindings = _bindings.Values.ToArray();

        foreach (var binding in bindings)
            ReconcileBinding(binding.Tab);

        if (_workspace.Windows.Count == 0)
            _ = ShutdownAsync(_workspace);
    }

    private void ReconcileBinding(WorkspaceTab tab)
    {
        lock (_sync)
        {
            if (!_bindings.TryGetValue(tab.Id, out var binding) ||
                !ReferenceEquals(binding.Tab, tab) ||
                IsRetainedByWorkspace(tab))
                return;

            _bindings.Remove(tab.Id);
        }
    }

    public async ValueTask DisposeAsync()
    {
        lock (_sync)
        {
            if (_disposed)
                return;
            _disposed = true;
        }

        _workspace.TabClosed -= OnTabClosed;
        _workspace.RecentlyClosedTabsChanged -= OnRecentlyClosedTabsChanged;
        _workspace.WindowRemoved -= OnWindowRemoved;
        _lifetime.Cancel();
        await _stateTracker.DisposeAsync().ConfigureAwait(false);
        _lifetime.Dispose();

        lock (_sync)
        {
            _bindings.Clear();
            _restores.Clear();
        }
    }

    internal static async Task ShutdownAsync(WorkspaceManager workspace)
    {
        CatalogContentResolver? integration;
        lock (InstancesSync)
        {
            if (!Instances.TryGetValue(workspace, out integration))
                return;
            Instances.Remove(workspace);
        }

        await integration.DisposeAsync().ConfigureAwait(false);
    }

    private sealed record RestoreOperation(WorkspaceTab Tab, Lazy<Task<object?>> Task);

    private sealed class RegistrationBinding(
        WorkspaceTab tab,
        ScreenRegistration registration,
        object? parameters,
        bool isRestored,
        bool restoreCompleted)
    {
        internal WorkspaceTab Tab { get; } = tab;
        internal ScreenRegistration Registration { get; } = registration;
        internal object? Parameters { get; } = parameters;
        internal bool IsRestored { get; } = isRestored;
        internal bool RestoreCompleted { get; set; } = restoreCompleted;
    }

    private sealed class HostResolver(
        CatalogContentResolver owner,
        IWorkspaceContentResolver? innerResolver) : IWorkspaceContentResolver
    {
        public ValueTask<WorkspaceContentResolution> ResolveAsync(
            WorkspaceContentRequest request,
            CancellationToken cancellationToken) =>
            owner.ResolveAsync(request, innerResolver, cancellationToken);
    }
}
