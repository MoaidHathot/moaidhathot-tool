# Profile content and portrait

The card uses a local snapshot of Moaid's public profile. Sources were checked
on October 27–28, 2026. Launching the card does not fetch profile data or images.

| Content | Public source |
| --- | --- |
| Principal Software Engineer at Microsoft; Seattle; former Azure MVP; instructor | [GitHub profile](https://github.com/MoaidHathot), [public profile API](https://api.github.com/users/MoaidHathot) |
| LinkedIn URL | Canonical URL supplied by Moaid on October 28, 2026 |
| Public speaking, software craftsmanship, Code.Digest() co-founder | [moaid.codes](https://moaid.codes) |
| Portrait | [GitHub avatar](https://avatars.githubusercontent.com/u/8770486?v=4) |
| Dumpify | [Repository](https://github.com/MoaidHathot/Dumpify) |
| Zakira.Imprint | [Repository](https://github.com/MoaidHathot/Zakira.Imprint), [author's article](https://moaid.codes/post/imprint/) |

LinkedIn uses the canonical profile URL supplied by Moaid:

```text
https://www.linkedin.com/in/moaid-hathot/
```

Role and location follow the current GitHub profile. "Engineer. Builder.
Speaker." is a short editorial tagline summarizing the sourced profile.
The card includes selected projects without live follower/star counts.

## Updating the text

Edit `src/MoaidHathot/Profile.cs`. The main card, About view, plain-text output,
JSON export, and keyboard link actions share this data. `G`, `W`, and `L` open
GitHub, the website, and LinkedIn respectively.

## Updating the portrait

The public profile photo is cropped to a square close-up and resized to 384×384.
The cropped JPEG is retained in `src/MoaidHathot/Assets/portrait.jpg` for review.
The executable embeds `portrait.rgb.gz`: an eight-byte little-endian width/height
header followed by RGB pixels, compressed with gzip. .NET's built-in decompressor
loads it, so no platform-specific image codec or runtime image library is needed.

With Python and Pillow available, run:

```powershell
python tools/prepare-portrait.py path/to/profile-photo.jpg
```

The optional `--crop LEFT TOP RIGHT BOTTOM` takes normalized coordinates. The
default close-up is `0.11 0.04 0.89 0.82`; use `--crop 0 0 1 1` for the whole image.
`--size` controls the prepared image resolution (default 384).
Both generated assets are included in the source tree, and builds work offline.

The photo is a native Sixel image in supported live terminals, with an animated
text frame. A 256-color adaptive palette preserves the original color detail.
Cell-size reports determine the image resolution; Windows Terminal typically
uses 220×220 Sixel pixels in the main card and 280×280 in About, then scales with
its font. Character artwork remains the fallback for other terminals and snapshots.
Profile links stay on text/buttons so terminal hyperlink underlines do not stripe
the photo.
