# TabbedWorkspace Consumer MVVM Sample

A standalone WPF host that consumes the public `TabbedWorkspace` control through an application-owned MVVM collection. It uses the browser-style `ChromelessWindow` frame, with tabs and window commands integrated into the caption row.

## Run

```powershell
dotnet run --project samples/TabbedWorkspace.ConsumerSample/TabbedWorkspace.ConsumerSample.csproj
```

## Demonstrated contracts

- Application-owned `ObservableCollection<DocumentTabViewModel>`.
- `DelegateWorkspaceTabItemAdapter<TItem>` mapping without library base-class inheritance.
- Two-way selection binding to the logical `WorkspaceTab`.
- Custom tab-header and active-content `DataTemplate` instances.
- Multiple consumer-owned content items and adapter-driven title/dirty-state updates.
- Consumer-triggered additions and asynchronous close confirmation for modified tabs.

The sample uses project references because NuGet packages are not published yet. It consumes the public control and adapter surface and does not use `TabStrip` internals. The application owns `OpenTabs`; the bridge synchronizes it with the Core `TabManager`. Active content templates receive the object stored in `WorkspaceTab.State`.
