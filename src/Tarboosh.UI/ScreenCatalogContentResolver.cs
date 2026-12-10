using System;
using System.Threading;
using System.Threading.Tasks;
using Tarboosh.TabbedWorkspace.Models;
using Tarboosh.UI.Content;

namespace Tarboosh.UI;

/// <summary>Resolves registered screen content and delegates non-catalog tabs to an optional resolver.</summary>
internal sealed class ScreenCatalogContentResolver(
    ScreenCatalog catalog,
    IWorkspaceContentResolver? innerResolver) : IWorkspaceContentResolver
{
    public ScreenCatalog Catalog { get; } = catalog;
    public IWorkspaceContentResolver? InnerResolver { get; } = innerResolver;

    public async ValueTask<WorkspaceContentResolution> ResolveAsync(
        WorkspaceContentRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        cancellationToken.ThrowIfCancellationRequested();

        if (Catalog.TryGetByContentKey(request.Tab.ContentKey, out var registration))
        {
            var context = new ScreenContentContext(
                request.Tab,
                request.Tab.State,
                request.WorkspaceWindowId,
                request.HostDispatcher);
            var view = registration.ViewFactory(context) ??
                throw new InvalidOperationException(
                    $"The view factory for screen '{registration.Key}' returned null.");
            return new WorkspaceContentResolution(view, WorkspaceContentOwnership.Host);
        }

        if (InnerResolver is not null)
            return await InnerResolver.ResolveAsync(request, cancellationToken).ConfigureAwait(true);

        return new WorkspaceContentResolution(request.Tab.State, WorkspaceContentOwnership.Consumer);
    }
}
