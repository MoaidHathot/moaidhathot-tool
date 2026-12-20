# Moaid Hathot / a terminal calling card

An animated, colorful .NET calling card for **Moaid Hathot** — Principal Software
Engineer at Microsoft, based in Seattle. C#, .NET, Cloud, AI, and a little aurora.

## The experience

- **Demo 1 / Constellation**: the original gradient lettering, 3D constellation,
  orbital lights, starfield, and quiet aurora ribbons.
- **Demo 2 / Prism — the default**: a solid, beveled 3D **MH** emblem, glossy
  moving highlights, orbiting lights, a reflective floor, and eased light ripples.
  Adaptive quadrant blocks and silhouette supersampling smooth the artwork.
- A framed **profile photo**, **LinkedIn**, project highlights, and an **About**
  view with the biography, speaking/teaching background, and open-source links.
- **Native Sixel portrait** in supported live terminals, including Windows
  Terminal 1.22+. Pixel-size negotiation fits the full-resolution image inside
  its frame; other terminals use the character-art fallback.
- Deadline-based pacing targets **60 FPS**. Palettes crossfade, and compatible
  terminals get synchronized frame updates to reduce tearing.
- Switch designs with **D** or **Left/Right**. Switch palettes independently with
  **T**: **Aurora**, **Ember**, and **Glacier** work with both designs.
- A spacious card, an 80-column layout, and a small-window view with scrolling.
- Keyboard-operated GitHub, website, and LinkedIn links, with native terminal
  hyperlinks where supported.
- Truecolor, 256-color, and 16-color output, plus ASCII and plain-text fallbacks.
- A paused/reduced-motion mode that sends no idle frames.
- Built with **C# / .NET 10** and [Masrah](https://github.com/MoaidHathot/Masrah).
  No runtime image downloads, external image encoder, emoji, or Nerd Font required.

The profile lives in [`src/MoaidHathot/Profile.cs`](src/MoaidHathot/Profile.cs).
Its public sources and portrait preparation are documented in
[`docs/PROFILE-SOURCES.md`](docs/PROFILE-SOURCES.md).

## Run from NuGet

Requires the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0).

```powershell
dnx MoaidHathot
```

Both [MoaidHathot](https://www.nuget.org/packages/MoaidHathot) and
[MoaidHathot.Tool](https://www.nuget.org/packages/MoaidHathot.Tool) provide the
same application. To select the alias or pin this release:

```powershell
dnx MoaidHathot.Tool
dnx MoaidHathot@2.0.1
```

For a permanent installation:

```powershell
dotnet tool install --global MoaidHathot
moaid
```

A **120 × 40** terminal shows the full composition. Smaller windows adapt
automatically. The card stays open until you press **Q**, **Esc**, or **Ctrl+C**.

Prism opens by default. To open the extended profile directly:

```powershell
dnx MoaidHathot -- --about
```

Press **D** to move between the two designs. Theme, pause state, and selected
link carry across. Use `--tour` for a 12-second, self-closing tour of Prism's
palettes. A bare `--demo` is a shorthand for `--tour`; `--demo 1` selects
Constellation. Press **A** for the extended profile and **L** for LinkedIn.

### Run from source or test local packages

The default build restores [Masrah 0.5.0-alpha.2](https://www.nuget.org/packages/Masrah/0.5.0-alpha.2)
from NuGet and bundles the engine in both tools. To work with a sibling `Masrah`
checkout, pass `-p:UseMasrahSource=true`. `-p:MasrahFeed=<absolute path>` adds a local feed.

```powershell
dotnet run --project src/MoaidHathot -c Release
./tools/pack.ps1
dnx --source ./artifacts/packages MoaidHathot@2.0.1
dnx --source ./artifacts/packages MoaidHathot.Tool@2.0.1
```

DNX may ask to download a package on its first run. The commands with `--source`
use the local package feed for development checks.

Both package IDs contain the same application and expose the command `moaid`.
The pack script builds both `.nupkg` files in `artifacts/packages` and verifies
that their tool contents are identical. Pass `-Version` to build a new preview version when iterating
(DNX caches packages by ID and version).

## Controls

| Key | Action |
| --- | --- |
| **D** / **Right** | Next demo |
| **Left** | Previous demo |
| **T** / **1**, **2**, **3** | Change palette |
| **Space** | Pause / resume animation |
| **A** | Open / close the extended profile |
| **G** | Open GitHub |
| **W** | Open website |
| **L** | Open LinkedIn |
| **Tab** / **Shift+Tab** | Select a link |
| **Enter** | Open the selected link |
| **Up/Down**, **J/K** | Scroll a small window |
| **PgUp/PgDn**, **Home/End** | Navigate longer content |
| **?** | Show keyboard help |
| **Esc** | Close help/About, or quit the card |
| **Q** / **Ctrl+C** | Quit and restore the terminal |

## Options

```text
--demo 1|2                    Choose Constellation or Prism (default: 2)
--theme aurora|ember|glacier   Choose the initial palette
--once                        Print a finished card and exit
--no-motion                   Keep interaction, disable animation
--plain                       Print the complete unstyled profile
--json                        Export the profile as JSON
--ascii                       Use ASCII drawing characters only
--image auto|sixel|blocks      Portrait protocol; default auto
--cell-size WIDTHxHEIGHT      Override image cell dimensions in pixels
--about                       Open the extended profile
--color auto|truecolor|256|16|none
--tour                        Tour this demo's palettes for 12 seconds
--demo                        Without a number: shorthand for --tour
--duration SECONDS            End a preview after 0.1–3600 seconds
--fps 1..60                    Frame cap; default 60
--width N --height N           Dimensions for an --once snapshot
--version                     Print the version
--help                        Show help
```

Examples:

```powershell
dnx MoaidHathot -- --theme ember
dnx MoaidHathot -- --tour
dnx MoaidHathot -- --about
dnx MoaidHathot -- --once
dnx MoaidHathot -- --no-motion
dnx MoaidHathot -- --json
```

`NO_COLOR` (nonempty) and `TERM=dumb` produce plain text, including when a color
mode is explicitly requested. `NO_MOTION=1` and `REDUCE_MOTION=1` start paused.
Pipes and CI get complete plain text and exit immediately. Explicit `--color`
allows a single colored snapshot in redirected output. If a static snapshot is
too small to show every field, the complete plain profile is printed instead.

## Terminal compatibility

The renderer uses standard SGR colors, cursor positioning, and the alternate
screen. Windows virtual-terminal processing is enabled and restored explicitly.
Screen state, color, cursor visibility, synchronized-output state, and output
encoding are restored on exit. Only changed cells are written; paused mode and
the About/help views redraw only in response to input or a resize. A regular,
Unicode-capable monospace font is enough. Use `--fps 30` for a lighter frame cap.

Windows Terminal and xterm.js/ConPTY are exercised by the local checks. There are
color-capability tests for Unix terminals and a CI matrix for Windows, Linux,
and macOS. Use `--ascii` for a limited font, `--color 256` for a restricted
terminal, or `--plain` for a screen reader or log.

### Native portrait images

`--image auto` queries the terminal for Sixel support and character-cell pixel
dimensions. Windows Terminal added Sixel and these size reports in
[version 1.22](https://devblogs.microsoft.com/commandline/windows-terminal-preview-1-22-release/).
The photo is encoded in C# from an embedded 384×384 source, with a 256-color
adaptive palette. It is sent once per placement/size, rather than every animation
frame. About, help, demo changes, and resizing clear obsolete image tiles.

Use `--image blocks` to select the original character artwork. `--ascii`,
`--once`, redirected output, and plain-text modes also use the fallback. For a
Sixel terminal whose capability reports are blocked, `--image sixel` forces the
protocol; `--cell-size 10x20` explicitly supplies Windows Terminal's Sixel cell
units. Normally neither override is needed.

Capability replies are separated from keyboard input, including fragmented and
delayed replies. Cursor position, Sixel display mode, and alternate-screen state
are restored after image operations and on exit.

## Development and verification

```powershell
dotnet test MoaidHathot.slnx -c Release
```

The terminal integration checks launch the actual executable in a pseudoterminal,
send keys, resize the terminal, verify cleanup, and decode its ANSI output in
xterm.js. Browser-rendered screenshots are saved in `artifacts/preview`.
Node.js 22+ and a Playwright Chromium installation are needed for these optional
development checks; neither is needed by the .NET tool itself.

```powershell
cd tools/terminal-tests
npm ci
npx playwright install chromium
npm test
npm run preview
npm run record
npm run record:demo2
npm run test:packages
npm run test:sixel
npm run record:sixel
```

`npm run record` additionally records a real 12-second session and renders
animation frames under `artifacts/preview/frames`. To create the GIF, from the
repository root with FFmpeg installed:

```powershell
ffmpeg -y -framerate 8 -i artifacts/preview/frames/frame-%03d.png -filter_complex "[0:v]scale=960:-1:flags=lanczos,split[a][b];[a]palettegen=max_colors=128[p];[b][p]paletteuse=dither=bayer:bayer_scale=3" -loop 0 artifacts/preview/demo.gif
```

`npm run record:demo2` records the block-fallback path and saves a 20 FPS sampling
in `artifacts/preview/demo2-frames`. `npm run record:sixel` connects the real app
to xterm.js with its image addon, tests native image compositing, and records the
Sixel path to `artifacts/preview/sixel-frames`. To create a native-image animation:

```powershell
ffmpeg -y -framerate 20 -i artifacts/preview/sixel-frames/frame-%03d.png -filter_complex "[0:v]scale=1100:-1:flags=lanczos,split[a][b];[a]palettegen=max_colors=256[p];[b][p]paletteuse=dither=bayer:bayer_scale=3" -loop 0 artifacts/preview/sixel-demo.gif
```

`npm run test:packages` runs both locally packed IDs through DNX in a real PTY,
accepts their local-feed download prompts, and checks the default Prism, embedded
portrait, About view, LinkedIn, demo switching, clean exit, and JSON output.
Run `tools/pack.ps1` first. Set `MOAID_PACKAGE_VERSION` to test a version other
than the project version, or `MOAID_PACKAGE_FEED` to test a different package source.

To capture a real Windows Terminal preview window:

```powershell
./tools/capture-windows-terminal.ps1
./tools/capture-windows-terminal.ps1 -Motion
./tools/capture-windows-terminal.ps1 -About
./tools/capture-windows-terminal.ps1 -PackageReference MoaidHathot@2.0.1
```

Measure CPU rendering and ANSI encoding independently of terminal transport:

```powershell
dotnet run tools/measure-rendering.cs
```

The report is saved to `artifacts/preview/rendering-metrics.json`. It measures
150 frames after 30 warm-up frames. Compare the P95 render/encode time with the
**16.7 ms** frame budget at 60 FPS. Presentation rate also depends on the terminal
and connection.

### Source map

- `moaidhathot.cs` — entry point.
- `src/MoaidHathot/Profile.cs` — the original profile information, in one place.
- `src/MoaidHathot/Rendering/` — layouts, typography, color palettes, 3D art.
- `src/MoaidHathot/Rendering/PrismScene.cs` — the shaded 3D monogram and light trails.
- `Masrah.PixelSurface` — adaptive quadrant-cell image renderer and depth buffer.
- `src/MoaidHathot/Rendering/PortraitRenderer.cs` — cached, offline portrait rendering.
- `Masrah.SixelEncoder` — native pixel-image encoding and palette quantization.
- `Masrah.TerminalInput` — keyboard/terminal-report multiplexing.
- `src/MoaidHathot/Rendering/ProfileDetailsRenderer.cs` — the extended profile.
- `Masrah.Stage` — frame loop, capability detection, ANSI diff writer, terminal lifecycle.
- `tests/MoaidHathot.Tests/` — layout, input, color, accessibility, and rendering regressions.
- `tools/pack.ps1` — builds both NuGet identities from the same project.

Visual inspiration: [Limoni](https://github.com/thebanri/limoni). The C# renderer,
letterforms, and procedural artwork here are independent implementations.
