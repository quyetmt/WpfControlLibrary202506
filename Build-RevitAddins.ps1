[CmdletBinding()]
param(
    [ValidateSet(2022, 2024, 2025, 2026, 2027)]
    [int[]]$RevitVersion = @(2022, 2024, 2025, 2026, 2027),

    [switch]$BuildOnly
)

$ErrorActionPreference = 'Stop'

$repoRoot = $PSScriptRoot
$assemblyName = 'WpfControlLibrary202506.dll'
$legacyProject = Join-Path $repoRoot 'WpfControlLibrary202506\WpfControlLibrary202506.csproj'
$modernProject = Join-Path $repoRoot 'WpfControlLibrary202506_2027\WpfControlLibrary202506_2027.csproj'

$targets = @{
    2022 = @{ Project = $legacyProject; Configuration = 'Revit2022'; Output = 'WpfControlLibrary202506\bin\x64\Revit2022\WpfControlLibrary202506.dll' }
    2024 = @{ Project = $legacyProject; Configuration = 'Revit2024'; Output = 'WpfControlLibrary202506\bin\x64\Revit2024\WpfControlLibrary202506.dll' }
    2025 = @{ Project = $modernProject; Configuration = 'Revit2025'; Output = 'WpfControlLibrary202506_2027\bin\Revit2025\WpfControlLibrary202506.dll' }
    2026 = @{ Project = $modernProject; Configuration = 'Revit2026'; Output = 'WpfControlLibrary202506_2027\bin\Revit2026\WpfControlLibrary202506.dll' }
    2027 = @{ Project = $modernProject; Configuration = 'Revit2027'; Output = 'WpfControlLibrary202506_2027\bin\Revit2027\WpfControlLibrary202506.dll' }
}

foreach ($version in $RevitVersion) {
    $apiPath = "C:\Program Files\Autodesk\Revit $version\RevitAPI.dll"
    if (-not (Test-Path -LiteralPath $apiPath)) {
        throw "Revit $version was not found at '$apiPath'. Install that Revit version or omit it from -RevitVersion."
    }
}

foreach ($version in $RevitVersion) {
    $target = $targets[$version]
    # TargetFramework changes with the Revit configuration, so force the assets file to refresh for each target.
    & dotnet restore $($target.Project) --configfile (Join-Path $repoRoot 'NuGet.Config') --property:Configuration=$($target.Configuration) --force
    if ($LASTEXITCODE -ne 0) {
        throw "Restore failed for the Revit $version add-in project."
    }

    Write-Host "Building Revit $version ($($target.Configuration))..."
    & dotnet build $($target.Project) --no-restore --configuration $($target.Configuration) --property:Platform=x64 --verbosity:minimal
    if ($LASTEXITCODE -ne 0) {
        throw "Build failed for Revit $version."
    }

    $sourceAssembly = Join-Path $repoRoot $target.Output
    if (-not (Test-Path -LiteralPath $sourceAssembly)) {
        throw "Build completed but the expected assembly was not produced: '$sourceAssembly'."
    }

    if ($BuildOnly) {
        continue
    }

    $addinsDirectory = Join-Path $env:APPDATA "Autodesk\Revit\Addins\$version"
    New-Item -ItemType Directory -Force -Path $addinsDirectory | Out-Null

    $deployedAssembly = Join-Path $addinsDirectory $assemblyName
    Copy-Item -LiteralPath $sourceAssembly -Destination $deployedAssembly -Force
    Unblock-File -LiteralPath $deployedAssembly -ErrorAction SilentlyContinue

    $escapedAssemblyPath = [System.Security.SecurityElement]::Escape($deployedAssembly)
    $manifest = @"
<?xml version="1.0" encoding="utf-8" standalone="no"?>
<RevitAddIns>
  <AddIn Type="Application">
    <Name>WpfControlLibrary202506</Name>
    <FullClassName>WpfControlLibrary202506.Applications.qmt</FullClassName>
    <Text>Change Annotation</Text>
    <Description>Revit Add-in for ARC Drawing Tools</Description>
    <VisibilityMode>AlwaysVisible</VisibilityMode>
    <Assembly>$escapedAssemblyPath</Assembly>
    <AddInId>F81A879D-CB96-45B9-9653-5D2C97941D3F</AddInId>
    <VendorId>QMT1994</VendorId>
    <VendorDescription>Tran Minh Quyet</VendorDescription>
  </AddIn>
</RevitAddIns>
"@
    $manifestPath = Join-Path $addinsDirectory 'WpfControlLibrary202506.addin'
    [System.IO.File]::WriteAllText($manifestPath, $manifest, [System.Text.UTF8Encoding]::new($false))
    Write-Host "Installed Revit $version add-in to '$addinsDirectory'."
}

if (-not $BuildOnly) {
    Write-Host 'Installation complete. Close and reopen each affected Revit version before testing the add-in.'
}
