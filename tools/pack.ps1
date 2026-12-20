param(
    [ValidatePattern('^\d+\.\d+\.\d+(-[0-9A-Za-z.-]+)?$')]
    [string] $Version
)

$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$project = Join-Path $root 'src/MoaidHathot/MoaidHathot.csproj'
if (!$Version) { $Version = ([xml](Get-Content -Raw -LiteralPath $project)).Project.PropertyGroup.Version }
$output = Join-Path $root 'artifacts/packages'

function Get-ToolContents([string] $Package) {
    $archive = [IO.Compression.ZipFile]::OpenRead($Package)
    try {
        foreach ($file in 'DotnetToolSettings.xml', 'MoaidHathot.dll', 'Masrah.dll', 'MoaidHathot.deps.json', 'MoaidHathot.runtimeconfig.json') {
            if (!$archive.GetEntry("tools/net10.0/any/$file")) { throw "Missing $file in $Package" }
        }
        foreach ($entry in $archive.Entries | Where-Object FullName -Like 'tools/*' | Sort-Object FullName) {
            $stream = $entry.Open()
            try {
                $hash = [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($stream))
                "$hash $($entry.FullName)"
            } finally { $stream.Dispose() }
        }
    } finally { $archive.Dispose() }
}

foreach ($id in @('MoaidHathot', 'MoaidHathot.Tool')) {
    & dotnet pack $project -c Release -o $output "-p:PackageId=$id" "-p:Version=$Version"
    if ($LASTEXITCODE -ne 0) { throw "Packing $id failed." }
}

# Only the NuGet identity should change, never the installed command or its binaries.
$primary = Get-ToolContents (Join-Path $output "MoaidHathot.$Version.nupkg")
$alias = Get-ToolContents (Join-Path $output "MoaidHathot.Tool.$Version.nupkg")
if (Compare-Object $primary $alias -CaseSensitive) { throw 'The two tool payloads differ.' }

Write-Host "Local packages are ready in $output"
Write-Host "dnx --source `"$output`" MoaidHathot@$Version"
