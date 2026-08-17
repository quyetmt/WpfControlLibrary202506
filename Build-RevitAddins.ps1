[CmdletBinding()]
param(
    [ValidateSet(2022, 2024, 2025, 2026, 2027)]
    [int[]]$RevitVersion = @(2022, 2024, 2025, 2026, 2027),

    [switch]$BuildOnly,

    # Reuse the existing project assets file. Useful in restricted/offline
    # environments where dotnet restore cannot read the user NuGet settings.
    [switch]$SkipRestore,

    # Optional output directory. Useful for CI or when the default bin folder is locked by another process.
    [string]$OutputRoot
)

$ErrorActionPreference = 'Stop'

$repoRoot = $PSScriptRoot
$assemblyName = 'WpfControlLibrary202506.dll'
$legacyProject = Join-Path $repoRoot 'WpfControlLibrary202506\WpfControlLibrary202506.csproj'
$modernProject = Join-Path $repoRoot 'WpfControlLibrary202506_2027\WpfControlLibrary202506_2027.csproj'

$targets = @{
    2022 = @{ Project = $legacyProject; Configuration = 'Revit2022' }
    2024 = @{ Project = $legacyProject; Configuration = 'Revit2024' }
    2025 = @{ Project = $modernProject; Configuration = 'Revit2025' }
    2026 = @{ Project = $modernProject; Configuration = 'Revit2026' }
    2027 = @{ Project = $modernProject; Configuration = 'Revit2027' }
}

# Revit 2027 has its own add-in registration so an earlier failed load cannot
# remain associated with the registrations used by the other Revit versions.
$addInIds = @{
    2022 = 'F81A879D-CB96-45B9-9653-5D2C97941D3F'
    2024 = 'F81A879D-CB96-45B9-9653-5D2C97941D3F'
    2025 = 'F81A879D-CB96-45B9-9653-5D2C97941D3F'
    2026 = 'F81A879D-CB96-45B9-9653-5D2C97941D3F'
    2027 = 'B0D06417-D657-4FB8-9903-3E8FE1C2D76B'
}

foreach ($version in $RevitVersion) {
    $apiPath = "C:\Program Files\Autodesk\Revit $version\RevitAPI.dll"
    if (-not (Test-Path -LiteralPath $apiPath)) {
        throw "Revit $version was not found at '$apiPath'. Install that Revit version or omit it from -RevitVersion."
    }
}

foreach ($version in $RevitVersion) {
    $target = $targets[$version]
    $projectDirectory = Split-Path -Parent $target.Project
    $buildOutputDirectory = if ([string]::IsNullOrWhiteSpace($OutputRoot)) {
        Join-Path $projectDirectory (Join-Path 'bin' $target.Configuration)
    }
    else {
        Join-Path $OutputRoot "Revit$version"
    }
    $buildOutputProperty = $buildOutputDirectory + [System.IO.Path]::DirectorySeparatorChar
    $intermediateRoot = if ([string]::IsNullOrWhiteSpace($OutputRoot)) {
        Join-Path $repoRoot 'artifacts\obj'
    }
    else {
        Join-Path $OutputRoot 'obj'
    }
    $buildIntermediateDirectory = Join-Path $intermediateRoot "Revit$version"
    $buildIntermediateProperty = $buildIntermediateDirectory + [System.IO.Path]::DirectorySeparatorChar

    # TargetFramework changes with the Revit configuration, so force the assets file to refresh for each target.
    if (-not $SkipRestore) {
        # Keep NuGet's per-user configuration lookup inside the repository's
        # artifacts directory. The repository supplies its own NuGet.Config and
        # has no package dependencies, so this is also safe for offline builds.
        $restoreAppData = Join-Path $repoRoot 'artifacts\dotnet-appdata'
        New-Item -ItemType Directory -Force -Path $restoreAppData | Out-Null
        $previousAppData = $env:APPDATA
        try {
            $env:APPDATA = $restoreAppData
            & dotnet restore $($target.Project) --configfile (Join-Path $repoRoot 'NuGet.Config') --property:Configuration=$($target.Configuration) --force
            $restoreExitCode = $LASTEXITCODE
        }
        finally {
            $env:APPDATA = $previousAppData
        }
        if ($restoreExitCode -ne 0) {
            throw "Restore failed for the Revit $version add-in project."
        }
    }

    Write-Host "Building Revit $version ($($target.Configuration))..."
    & dotnet build $($target.Project) --no-restore --configuration $($target.Configuration) --property:Platform=x64 --property:OutputPath=$buildOutputProperty --property:IntermediateOutputPath=$buildIntermediateProperty --verbosity:minimal
    if ($LASTEXITCODE -ne 0) {
        throw "Build failed for Revit $version."
    }

    $sourceAssembly = Join-Path $buildOutputDirectory $assemblyName
    if (-not (Test-Path -LiteralPath $sourceAssembly)) {
        throw "Build completed but the expected assembly was not produced: '$sourceAssembly'."
    }

    if ($BuildOnly) {
        continue
    }

    $addinsRoot = Join-Path $env:APPDATA "Autodesk\Revit\Addins\$version"
    # Use a dedicated folder for the .NET 10 deployment and keep the manifest
    # in Revit's scanned per-user add-in root.
    $addinsDirectory = if ($version -eq 2027) {
        Join-Path $addinsRoot 'WpfControlLibrary202506'
    }
    else {
        $addinsRoot
    }
    New-Item -ItemType Directory -Force -Path $addinsDirectory | Out-Null

    $deployedAssembly = Join-Path $addinsDirectory $assemblyName
    Copy-Item -LiteralPath $sourceAssembly -Destination $deployedAssembly -Force
    Unblock-File -LiteralPath $deployedAssembly -ErrorAction SilentlyContinue

    # .NET 8/10 add-ins carry a dependency manifest. Revit does not need one for net48.
    $sourceDepsFile = Join-Path $buildOutputDirectory 'WpfControlLibrary202506.deps.json'
    if (Test-Path -LiteralPath $sourceDepsFile) {
        Copy-Item -LiteralPath $sourceDepsFile -Destination (Join-Path $addinsDirectory 'WpfControlLibrary202506.deps.json') -Force
    }

    $escapedAssemblyPath = [System.Security.SecurityElement]::Escape($deployedAssembly)
    $addInIdentity = if ($version -eq 2027) {
        "<ClientId>$($addInIds[$version])</ClientId>"
    }
    else {
        "<AddInId>$($addInIds[$version])</AddInId>"
    }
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
    $addInIdentity
    <VendorId>QMT1994</VendorId>
    <VendorDescription>Tran Minh Quyet</VendorDescription>
  </AddIn>
</RevitAddIns>
"@
    $manifestPath = Join-Path $addinsRoot 'WpfControlLibrary202506.addin'
    [System.IO.File]::WriteAllText($manifestPath, $manifest, [System.Text.UTF8Encoding]::new($false))
    Write-Host "Installed Revit $version add-in to '$addinsDirectory'."
}

if (-not $BuildOnly) {
    Write-Host 'Installation complete. Close and reopen each affected Revit version before testing the add-in.'
}
