param(
    [ValidatePattern('^\d+\.\d+\.\d+(-[0-9A-Za-z.-]+)?$')]
    [string] $Version,
    [ValidateRange(1, 15)] [int] $TimeoutMinutes = 10
)

$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$project = Join-Path $root 'src/MoaidHathot/MoaidHathot.csproj'
if (!$Version) { $Version = ([xml](Get-Content -Raw -LiteralPath $project)).Project.PropertyGroup.Version }
$pending = [Collections.Generic.HashSet[string]]::new([StringComparer]::OrdinalIgnoreCase)
$pending.Add('MoaidHathot') | Out-Null
$pending.Add('MoaidHathot.Tool') | Out-Null
$verified = [Collections.Generic.List[object]]::new()
$deadline = [DateTime]::UtcNow.AddMinutes($TimeoutMinutes)

while ($pending.Count -gt 0 -and [DateTime]::UtcNow -lt $deadline) {
    foreach ($id in @($pending)) {
        $url = "https://www.nuget.org/api/v2/Packages(Id='$id',Version='$Version')"
        try {
            $response = Invoke-WebRequest -Uri $url -TimeoutSec 20 -SkipHttpErrorCheck
            if ([int]$response.StatusCode -ne 200) { continue }
            [xml] $metadata = $response.Content
            $actualId = $metadata.SelectSingleNode("//*[local-name()='properties']/*[local-name()='Id']").InnerText
            $actualVersion = $metadata.SelectSingleNode("//*[local-name()='properties']/*[local-name()='Version']").InnerText
            if ($actualId -ne $id -or $actualVersion -ne $Version) { continue }
            $published = $metadata.SelectSingleNode("//*[local-name()='properties']/*[local-name()='Published']").InnerText
            $verified.Add([pscustomobject]@{
                Package = $id
                Version = $Version
                Published = $published
                Url = "https://www.nuget.org/packages/$id/$Version"
            })
            $pending.Remove($id) | Out-Null
            Write-Output "Verified public package: $id $Version"
        } catch {
            # Network failures and NuGet validation delays are retried within
            # the bounded verification window. No credentials are sent here.
        }
    }
    if ($pending.Count -gt 0) { Start-Sleep -Seconds 15 }
}

if ($pending.Count -gt 0) {
    throw "Public package metadata is not available yet: $($pending -join ', '). Upload acceptance and indexing are separate steps."
}

$directory = Join-Path $root 'artifacts/release'
[IO.Directory]::CreateDirectory($directory) | Out-Null
$report = Join-Path $directory "nuget-$Version.json"
[IO.File]::WriteAllText($report, ($verified.ToArray() | ConvertTo-Json -Depth 4).Replace("`r`n", "`n") + "`n")
Write-Output "Publication verified. Report: $report"
