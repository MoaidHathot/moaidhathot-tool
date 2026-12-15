# NuGet release 2.0.0

Both release packages were built, checked, published, and verified through
NuGet.org's public metadata on October 28, 2026.

| Package | Public listing |
| --- | --- |
| MoaidHathot 2.0.0 | https://www.nuget.org/packages/MoaidHathot/2.0.0 |
| MoaidHathot.Tool 2.0.0 | https://www.nuget.org/packages/MoaidHathot.Tool/2.0.0 |

## Release checks

- 116 .NET tests passed for the release build.
- 12 package-level checks passed against the final 2.0.0 packages, including
  DNX execution, About/LinkedIn, native Sixel payloads, and clean exit.
- Both package IDs contain the identical executable and embedded portrait.
- Package metadata, release notes, public usage instructions, and command name
  (`moaid`) were inspected before uploading.

Uploaded artifact SHA-256 values (before NuGet repository signing):

```text
MoaidHathot.2.0.0.nupkg
CA05245A223EFC7084B8D31290272FC1CCE2ADFEF8918D79584EB505D201BE09

MoaidHathot.Tool.2.0.0.nupkg
A6D80644171BFE1DC7FDA878CC51D78708E79F5527C4242A8BC88712A81F3BA6
```

The public verification report is in `artifacts/release/nuget-2.0.0.json`.
`tools/verify-published.ps1` can repeat the public-listing check.

## Run

```powershell
dnx MoaidHathot
dnx MoaidHathot.Tool
```

To pin this exact release, use `dnx MoaidHathot@2.0.0`.
