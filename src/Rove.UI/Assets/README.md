# Rove icons

Background: none, transparent canvas. Palette: panel `#CBD3DB`, needle north
`#2D5DA8`, needle outline `#4E6478`. Grid: 64 units, artwork scaled 1.15x on
the grid (no plate), needle pivot centred on the panel body (tab excluded),
39 degree bearing.

## Files

| File | Use |
| --- | --- |
| `rove.svg` | The master. Wherever SVG is accepted. |
| `rove-16.svg`, `rove-24.svg`, `rove-32.svg` | Redrawn for small sizes: thicker needle outline and a slightly larger panel, because the master's 1.8-unit outline vanishes below ~40px. |
| `rove-symbolic.svg` | 16x16 grid, single colour via `currentColor`, panel at 35% opacity. Titlebars, trays, symbolic contexts. |
| `png/rove-*.png` | Rasterised from the size-matched SVG above. |

`rove.svg`, `rove-symbolic.svg` and every `png/rove-*.png` are
compiled into the binary as plain embedded resources, named
`rove.svg`, `rove-symbolic.svg` and `png/rove-16.png` and so on. The window
icon is read from there, and so are the icons the installer writes into the
hicolor theme on Linux — deliberately not Avalonia resources, because
`--install` runs with no UI and no asset loader to ask. The size-specific SVGs
are sources for the PNGs, not shipped.

## Installing on Linux

Rove installs itself — see `LinuxInstall` and `docs/installing.md`. The entry
points at `Icon=rove`, and the window's `WM_CLASS` is pinned to `rove` in
`Program.cs` so docks match the two up. A packaged install (an entry in
`/usr/share/applications`) is left alone.
