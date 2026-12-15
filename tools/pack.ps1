param(
    [ValidatePattern('^\d+\.\d+\.\d+(-[0-9A-Za-z.-]+)?$')]
    [string] $Version = '2.0.0'
)

$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$project = Join-Path $root 'src/MoaidHathot/MoaidHathot.csproj'
$output = Join-Path $root 'artifacts/packages'

foreach ($id in @('MoaidHathot', 'MoaidHathot.Tool')) {
    & dotnet pack $project -c Release -o $output "-p:PackageId=$id" "-p:Version=$Version"
    if ($LASTEXITCODE -ne 0) { throw "Packing $id failed." }
}

Write-Host "Local packages are ready in $output"
Write-Host "dnx --source `"$output`" MoaidHathot@$Version"
