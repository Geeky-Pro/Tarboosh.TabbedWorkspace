# Embedding TabbedWorkspace

The initial public WPF entry point is `TabbedWorkspace`, a control that can be placed inside an existing application `Window`. It does not impose a custom or chromeless window frame.

## Minimal XAML

```xml
<Window
    ...
    xmlns:controls="clr-namespace:Tarboosh.UI.Controls;assembly=Tarboosh.UI">
    <controls:TabbedWorkspace
        Manager="{Binding TabManager}"
        SelectedItem="{Binding ActiveTab, Mode=TwoWay}"
        ActiveContentTemplate="{StaticResource WorkspaceContentTemplate}" />
</Window>
```

## Supplying logical tabs

The host creates a Core `TabManager` and adds `WorkspaceTab` descriptors. The descriptor's `State` is the data object supplied to the active content template.

```csharp
public sealed class ShellViewModel
{
    public TabManager TabManager { get; } = new();

    public ShellViewModel()
    {
        var dashboard = new DashboardViewModel();
        TabManager.Add(new WorkspaceTab(
            id: "dashboard-instance",
            title: "Dashboard",
            contentKey: "dashboard",
            state: dashboard));
    }
}
```

The control exposes:

- `Manager`: the existing Core `TabManager`; it remains the logical source of truth.
- `SelectedItem` and `SelectedIndex`: two-way dependency properties synchronized with the active tab.
- `SelectedContent`: read-only dependency property containing the active tab's `State`.
- `ActiveContentTemplate` and `ActiveContentTemplateSelector`: templates for the active tab's state object.
- `WorkspaceWindowId` and `FloatingWindowManager`: optional integration with the existing floating-window coordinator.
- `EnableTearOff` and `EnableWindowShortcuts`: interaction switches.
- `NewTabRequested`, `TabActivated`, and `CloseFailed`: host notifications.

The control composes the existing `TabStrip`; it does not replace or duplicate Core tab lifecycle behavior. It also does not move WPF visuals between windows.

## Floating-window integration

Tear-off is enabled only when the host supplies both a workspace window ID and the shared `FloatingWindowManager`. The manager must be shared by the participating WPF hosts. The destination host resolves/presents its own view.

## Current prototype boundaries

This is the first thin-slice API, not the final stable consumer contract:

- Generic application `ItemsSource` adaptation and collection ownership rules are not implemented.
- Header `ItemTemplate` / selector and item-container customization are not implemented.
- The active content template receives `WorkspaceTab.State`; a separate async `ContentKey` resolver and view lifetime contract are not implemented.
- The optional `TabbedWindow` façade and a full MVVM consumer sample are not implemented.
- Public API names may evolve before the first stable NuGet release.

See [the public API specification](../specifications/product-requirements-and-public-api.md) and [ADR-0004](../architecture/decisions/0004-public-api-composition-and-mvvm.md).
