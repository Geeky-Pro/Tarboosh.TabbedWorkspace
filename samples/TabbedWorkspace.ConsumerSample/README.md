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
- Adapter-driven title and dirty-state updates.
- Consumer-triggered additions and asynchronous close confirmation for modified tabs.
- A practical Arabic RTL menu action that opens `بيانات الشركة` once per `TabKey`, activates an existing tab on repeat selection, and presents editable company fields through a dedicated content template.
- A reusable orange application header with a working hamburger toggle and a `ملف` submenu; each floating host gets its own header instance, and menu actions target the workspace where they were invoked.
- Application-owned company data state with save/cancel and close-tab behavior; edited fields show an accent dot on the company tab, cleared by Save or Cancel, in both primary and floating hosts.
- Closing a primary or floating host runs the workspace's unsaved-change guard before removing logical windows; declining leaves the hosts and edits intact, while confirming discards company edits and allows the page to be opened again from the primary menu.

## Placeholder scope

The menu and company screen are a visual integration demonstration; they are not the actual accounting application's `Frm_Company_Info`. The company ViewModel fields and save/cancel handlers are sample placeholders, not real database or ERP services. Other menu groups are currently navigation placeholders unless explicitly wired in the sample.

- Shared `WorkspaceManager` and `FloatingWindowManager` composition.
- Browser-style live tab dragging: reorder within the primary strip, tear off into a floating chromeless window, and drag/reattach or merge tabs between participating windows.

The sample uses project references because NuGet packages are not published yet. The primary host consumes the public `TabbedWorkspace` control and does not use `TabStrip` internals. Floating hosts are also composed with `TabbedWorkspace`, sharing the same logical `WorkspaceManager` and `FloatingWindowManager`. The application owns `OpenTabs`; its primary-host bridge mirrors tab removals/additions caused by cross-window transfers. Active content templates receive the object stored in `WorkspaceTab.State`.

The floating host intentionally uses the logical tab state retained in `WorkspaceTab.State` and does not bind a second consumer collection. This avoids creating competing collection ownership for the same logical tab while it is hosted in another window. Its application header is a fresh `ConsumerApplicationHeader` instance rather than a reparented WPF visual, so the menu and theme toggle remain available in every host.
