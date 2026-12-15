# Preview review — 2.0.0-preview.5

Verified locally on **Windows 11 x64**, with **.NET SDK 10.0.403**, on
**2026-10-28**. Both NuGet identities are local prerelease packages.

The card uses the canonical LinkedIn URL supplied by Moaid:
`https://www.linkedin.com/in/moaid-hathot/`.

## Native Sixel portrait

Preview 5 automatically uses native Sixel images in supported live terminals.
The embedded portrait is now 384×384. The app queries Sixel support and cell
pixel dimensions, then sends a cached pixel image sized to the portrait frame.
Windows Terminal 1.25.2733.0 was verified on this machine; Sixel support was
introduced in Windows Terminal 1.22.

The Sixel path was also tested with an actual PTY connected to xterm.js and its
image addon, checking image pixels rather than just matching escape strings.
Animation and theme changes retain the image without retransmitting it. About,
help, demo switching, resizing, and exit erase/restore image tiles correctly.
The character fallback remains available through `--image blocks`, and is used
for unsupported terminals, ASCII output, and inline snapshots.

## Refined default and richer profile

Prism is now the default. It includes an embedded portrait, LinkedIn, a short
biography, former Azure MVP/instructor highlights, and Dumpify/Zakira.Imprint
project links. **A** opens the complete profile; **L** opens LinkedIn. Content
provenance and portrait regeneration are in [PROFILE-SOURCES.md](PROFILE-SOURCES.md).

Motion now uses a 60 FPS target with deadline-based pacing, smooth palette
crossfades, silhouette supersampling, a soft reflection, and overlapping eased
ripples. Compatible terminals use synchronized output. Photo pixels are plain
artwork so terminal hyperlink underlines cannot stripe the image.

## Two independent demos

- **Demo 1 / Constellation** is the original card.
- **Demo 2 / Prism** adds a beveled 3D MH emblem, moving specular highlights,
  orbiting light trails with depth occlusion, a moving perspective grid,
  light ripples, and a distinct layout. Its adaptive quadrant-cell renderer
  preserves sharper edges than a half-block-only image.

**D**, **Left**, and **Right** switch demos. **T** and **1/2/3** choose the palette.
Theme, pause state, and link selection carry across demo changes. Switching
while paused paints the finished design immediately and then becomes idle.

## Results

| Check | Result |
| --- | --- |
| Release build | Pass, no warnings or errors |
| .NET regression tests | 116 passed |
| Real PTY + xterm.js checks | 77 passed |
| Native Sixel / xterm.js image-addon checks | 10 passed |
| DNX checks for both local packages, including Sixel payloads | 12 passed |
| Actual Windows Terminal visual review | Default card and About view captured in the real terminal |

The CPU renderer/ANSI benchmark measured approximately **4.64 ms median / 5.64 ms
P95** for a 119×40 viewport, compared with a 16.67 ms budget at 60 FPS. This
measurement excludes terminal transport and display. The raw report is in
`artifacts/preview/rendering-metrics.json`.

The terminal checks cover both demos, D and arrow-key navigation, independent
theme changes, switching from help, retaining pause/link focus, animation,
complete profile content, pause with zero idle output, resize between 120×40, 80×24,
and 40×18, small-window scrolling, ASCII, 256 colors, 16 colors, `NO_COLOR`,
reduced motion, redirected/CI output, JSON, invalid options, timed exit,
and screen/cursor restoration after Q, Esc, and Ctrl+C.

Additional regressions cover character-only keyboard events (no virtual-key
code), three-link forward/reverse focus, auto-scrolling focus in the About view,
embedded portrait decoding, overlay nesting, pause/resume without replaying
transitions, frame-deadline drift, and balanced synchronized-output sequences.
Sixel-specific tests independently decode the emitted palette/bit planes and
check image dimensions, color error, row boundaries, RLE, capability detection,
fragmented/delayed replies, native-image damage tracking, and mode restoration.

Both `MoaidHathot` and `MoaidHathot.Tool` were run interactively through
`dotnet tool exec` (the DNX execution path) using only `artifacts/packages`,
with the default Prism and its embedded portrait, opening About/LinkedIn details,
switching to Demo 1 by keyboard, then checking clean exits and valid redirected JSON.

Native Linux/macOS sessions were not available on this machine. Their
capability-detection paths are unit tested, and the repository includes a
Windows/Linux/macOS CI matrix for the same PTY and local-package checks.
That remote matrix has not been run as part of this local preview.

## Look at the result

Generated files in `artifacts/preview/`:

- `sixel-demo.gif` — the native Sixel portrait with the animated Prism card.
- `prism-profile.mp4` — full-color video of the native-image tour.
- `sixel-prism.png`, `sixel-about.png`, `sixel-resized.png` — real Sixel image-addon captures.
- `sixel-checks.json` — native image lifecycle results.
- `demo2.gif` — the earlier character-fallback animation, sampled at 20 FPS.
- `demo.gif` — the earlier Demo 1 animation.
- `windows-terminal-demo2.png` — animated Prism in an actual Windows Terminal window.
- `windows-terminal-profile.png` — the extended profile in Windows Terminal.
- `demo2-default.png`, `demo2-about.png` — default portrait card and full biography.
- `windows-terminal.png` — the earlier Demo 1 Windows Terminal preview.
- `demo2-aurora.png`, `demo2-ember.png`, `demo2-glacier.png` — Prism's full-size designs.
- `demo2-80x24.png`, `demo2-72x24.png`, `demo2-40x18.png` — Prism's responsive layouts.
- `demo2-ascii.png`, `demo2-256.png`, `demo2-16.png` — Prism compatibility views.
- `live-conpty.png` — a live Windows pseudoterminal session rendered by xterm.js.
- `aurora.png`, `ember.png`, `glacier.png` — full-size card designs.
- `compact-80x24.png`, `compact-40x18.png` — responsive layouts.
- `ascii-80x24.png`, `color-256.png`, `color-16.png` — compatibility views.
- `terminal-checks.json`, `package-checks.json` — the check-by-check results.
- `demo2-recording-checks.json` — the additional Prism snapshot/recording checks.

These are local generated artifacts, intentionally kept out of Git and NuGet.

## Try it

From `W:\Github\moaidhathot-tool`:

```powershell
dnx --source ./artifacts/packages MoaidHathot@2.0.0-preview.5
```

Press **A** for the profile, **L** for LinkedIn, **D** to switch demos, **T** for
the palette, **Space** to pause, and **Q** to quit. Append `-- --tour` to the command
above for a self-closing, 12-second palette tour.

The local packages are:

```text
artifacts/packages/MoaidHathot.2.0.0-preview.5.nupkg
artifacts/packages/MoaidHathot.Tool.2.0.0-preview.5.nupkg
```

No package was pushed to NuGet.org and no commit or push was made.
