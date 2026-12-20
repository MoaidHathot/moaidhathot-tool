# Changelog

## 2.0.1 — 2026-12-20

- Bundle Masrah 0.5.0-alpha.2 in both `MoaidHathot` and `MoaidHathot.Tool`.
  The `moaid` command uses the engine for animation timing, keyboard input,
  canvas rendering, terminal cleanup and Sixel portraits.
- Preserve the Prism and Constellation layouts, three palettes, embedded photo,
  keyboard controls and text/JSON exports. Automatic portraits use negotiated
  Sixel with a block fallback, including during terminal resizes.

## 2.0.0 — 2026-10-28

- Replace the original profile table with an animated terminal calling card.
- Make Prism the default, with a shaded 3D monogram, a reflective floor, and
  smooth palette transitions. Keep Constellation available through **D**.
- Add three palettes: Aurora, Ember, and Glacier.
- Render the portrait as a native Sixel image in supported live terminals,
  including Windows Terminal 1.22+, with automatic capability/size detection
  and character-art fallback.
- Add the embedded portrait, LinkedIn, extended biography, and open-source
  project highlights. **A** opens the full profile; **L** opens LinkedIn.
- Add responsive layouts, keyboard link navigation, reduced motion, ASCII,
  plain-text, JSON, timed tours, and clean terminal-state restoration.
- Target .NET 10 with no runtime package dependencies.
- Ship the same application as `MoaidHathot` and `MoaidHathot.Tool`; both expose
  the `moaid` command.

The interactive card stays open until **Q**, **Esc**, or **Ctrl+C**. Use
`--once` for a one-shot card or `--plain` for text. Redirected output is plain
and exits immediately.
