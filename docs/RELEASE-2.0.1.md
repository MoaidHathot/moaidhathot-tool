# MoaidHathot and MoaidHathot.Tool 2.0.1

Both tools use the same `moaid` entry point and bundle Masrah 0.5.0-alpha.2.
The [tagged source](https://github.com/MoaidHathot/moaidhathot-tool/tree/v2.0.1)
is commit `f3a4e245a01746bb88be726a967a14b874924a77`.

## Verification

- [Main CI](https://github.com/MoaidHathot/moaidhathot-tool/actions/runs/50631227503):
  117 .NET tests, 77 terminal checks, 10 native Sixel checks and 14 DNX checks
  on each of Windows, Linux and macOS.
- Compared the 2.0.0 NuGet executable with the port across both designs, three
  themes, three sizes, card/About and four output modes. All 144 pairs retained
  text and text styles; 48 matched byte for byte. Changes were confined to art
  cells and colors. Plain text and JSON were byte-identical.
- On the same Windows host, warm P95 rendering plus ANSI encoding went from
  12.38 to 10.45 ms at 119×40 and from 2.28 to 1.41 ms at 79×24. These are local
  CPU measurements, excluding terminal transport and display.

## Tested release assets

| Package | SHA-256 before NuGet repository signing |
| --- | --- |
| `MoaidHathot.2.0.1.nupkg` | `F058A99E878527C6E27A5588EEC28F47625A336943123A930B6605520FB862D3` |
| `MoaidHathot.Tool.2.0.1.nupkg` | `5612D69F287A60608BC889218751A72CA663E3E7FAE32F6666A59C4075E50764` |

`release.yml` runs manually on `main`. Supply the version without `v` and
both SHA-256 values from the tested archives attached to the corresponding
GitHub release. The workflow checks CI for the tagged commit, the archive
hashes and the package metadata before requesting a NuGet.org trusted
publishing identity for the `nuget.org` environment. It does not rebuild.

Run `./tools/verify-published.ps1 -Version 2.0.1` to check both NuGet.org listings.
To exercise signed downloads locally, put both files in a fresh directory,
set `MOAID_PACKAGE_FEED` to its absolute path and `MOAID_PACKAGE_VERSION` to
`2.0.1`, then run `npm run test:packages` in `tools/terminal-tests` using a fresh
DNX cache.
