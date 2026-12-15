# Product screenshots and GIFs

Clean captures for the README and NuGet page are produced on Windows from
`samples/TabbedWorkspace.ConsumerSample` (dark and light) — never phone
photos of a screen. Planned assets, in priority order:

| File | Content | Spec |
|---|---|---|
| `hero-dark.png` | Main window, dark theme, several tabs, pinned home tab active | 1600x1000 PNG |
| `hero-light.png` | Same scene, light theme | 1600x1000 PNG |
| `tear-off.gif` | Drag a tab out into a floating window and back | 1280 wide, < 10 MB, ~6 s loop |
| `context-menu.png` | Right-click tab menu open | 1200x800 PNG |
| `rtl-arabic.png` | Arabic RTL shell with the application menu | 1600x1000 PNG |

Capture rules:

- Use sample/demo data only — no real company or customer data.
- Window at 100% scaling, no desktop or taskbar in frame.
- Same window size and tab set for the dark/light pair.
- Compress PNGs before committing; keep the GIF under 10 MB so the
  README stays fast on GitHub and NuGet.

Once the files land here, reference them from the root README
"Screenshots" section and the NuGet package README inherits them.
