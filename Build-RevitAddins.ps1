[CmdletBinding()]
param(
    [ValidateSet(2022, 2024, 2025, 2026, 2027)]
    [int[]]$RevitVersion,

    [switch]$BuildOnly,

    # Reuse the existing project assets file. Useful in restricted/offline
    # environments where dotnet restore cannot read the user NuGet settings.
    [switch]$SkipRestore,

    # Optional output directory. Useful for CI or when the default bin folder is locked by another process.
    [string]$OutputRoot
)

$ErrorActionPreference = 'Stop'

$repoRoot = [System.IO.Path]::GetFullPath($PSScriptRoot)
$assemblyName = 'WpfControlLibrary202506.dll'
$project = Join-Path $repoRoot 'WpfControlLibrary202506\WpfControlLibrary202506.csproj'
$supportedVersions = @(2022, 2024, 2025, 2026, 2027)

# Resolve a relative -OutputRoot from the repository root. Passing the raw
# relative value to MSBuild makes it relative to the project directory, while
# the verification below would still resolve it from the caller's directory.
if (-not [string]::IsNullOrWhiteSpace($OutputRoot)) {
    $OutputRoot = if ([System.IO.Path]::IsPathRooted($OutputRoot)) {
        [System.IO.Path]::GetFullPath($OutputRoot)
    }
    else {
        [System.IO.Path]::GetFullPath((Join-Path $repoRoot $OutputRoot))
    }

    $projectDirectory = [System.IO.Path]::GetFullPath((Split-Path -Parent $project))
    $projectPrefix = $projectDirectory.TrimEnd([System.IO.Path]::DirectorySeparatorChar) +
        [System.IO.Path]::DirectorySeparatorChar
    if ($OutputRoot.Equals($projectDirectory, [System.StringComparison]::OrdinalIgnoreCase) -or
        $OutputRoot.StartsWith($projectPrefix, [System.StringComparison]::OrdinalIgnoreCase)) {
        throw "OutputRoot must be outside the project source directory: '$projectDirectory'."
    }
}

$targets = @{
    2022 = @{ Project = $project; Configuration = 'Revit2022' }
    2024 = @{ Project = $project; Configuration = 'Revit2024' }
    2025 = @{ Project = $project; Configuration = 'Revit2025' }
    2026 = @{ Project = $project; Configuration = 'Revit2026' }
    2027 = @{ Project = $project; Configuration = 'Revit2027' }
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

# With no -RevitVersion argument, build every supported Revit version that is
# actually installed. A version is considered installed when its Revit API is
# present in the standard Autodesk installation directory.
if (-not $PSBoundParameters.ContainsKey('RevitVersion')) {
    $RevitVersion = @(
        $supportedVersions | Where-Object {
            Test-Path -LiteralPath "C:\Program Files\Autodesk\Revit $_\RevitAPI.dll"
        }
    )
}

if ($RevitVersion.Count -eq 0) {
    throw 'No supported Revit installation was found (supported: 2022, 2024, 2025, 2026, 2027).'
}

$RevitVersion = @($RevitVersion | Sort-Object -Unique)
Write-Host "Revit versions selected: $($RevitVersion -join ', ')."

if (-not $BuildOnly -and (Get-Process -Name Revit -ErrorAction SilentlyContinue)) {
    throw 'Close every Revit session before deploying the add-in.'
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

    $addinsRoot = Join-Path $env:APPDATA "Autodesk\Revit\Addins\$version"
    # Use a dedicated folder for the .NET 10 deployment and keep the manifest
    # in Revit's scanned per-user add-in root.
    $addinsDirectory = if ($version -eq 2027) {
        Join-Path $addinsRoot 'WpfControlLibrary202506'
    }
    else {
        $addinsRoot
    }
    $deployedAssembly = Join-Path $addinsDirectory $assemblyName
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
    $sourceManifest = Join-Path $buildOutputDirectory 'WpfControlLibrary202506.addin'
    [System.IO.File]::WriteAllText($sourceManifest, $manifest, [System.Text.UTF8Encoding]::new($false))
    Write-Host "Built Revit $version manifest: '$sourceManifest'."

    if ($BuildOnly) {
        continue
    }

    New-Item -ItemType Directory -Force -Path $addinsDirectory | Out-Null

    if ($version -eq 2027) {
        foreach ($bundleName in @('AAA_QmtranARC.bundle', 'QmtranARC.bundle', 'QmtranBridge.bundle.disabled')) {
            $bundlePath = Join-Path $env:APPDATA "Autodesk\ApplicationPlugins\$bundleName"
            if (Test-Path -LiteralPath $bundlePath) {
                Remove-Item -LiteralPath $bundlePath -Recurse -Force
            }
        }
    }

    Copy-Item -LiteralPath $sourceAssembly -Destination $deployedAssembly -Force
    Unblock-File -LiteralPath $deployedAssembly -ErrorAction SilentlyContinue

    # .NET 8/10 add-ins carry a dependency manifest. Revit does not need one for net48.
    $sourceDepsFile = Join-Path $buildOutputDirectory 'WpfControlLibrary202506.deps.json'
    if (Test-Path -LiteralPath $sourceDepsFile) {
        Copy-Item -LiteralPath $sourceDepsFile -Destination (Join-Path $addinsDirectory 'WpfControlLibrary202506.deps.json') -Force
    }

    $manifestPath = Join-Path $addinsRoot 'WpfControlLibrary202506.addin'
    Copy-Item -LiteralPath $sourceManifest -Destination $manifestPath -Force

    if ($version -eq 2027) {
        $bridgeProject = Join-Path $repoRoot 'QmtranBridge\QmtranBridge.csproj'
        $bridgeOutDir = Join-Path $repoRoot 'QmtranBridge\bin\Release\'
        Write-Host 'Building QmtranBridge (Revit 2027 delayed loader)...'
        & dotnet build $bridgeProject --configuration Release --verbosity:minimal --property:OutputPath=$bridgeOutDir
        if ($LASTEXITCODE -ne 0) {
            throw 'Build failed for QmtranBridge.'
        }
        $bridgeDll = Join-Path $bridgeOutDir 'QmtranBridge.dll'
        if (-not (Test-Path -LiteralPath $bridgeDll)) {
            throw "QmtranBridge.dll was not produced: '$bridgeDll'."
        }

        $bundleRoot = Join-Path $env:APPDATA 'Autodesk\ApplicationPlugins\QmtranBridge.bundle'
        $bundle2027 = Join-Path $bundleRoot 'Contents\2027'
        New-Item -ItemType Directory -Force -Path $bundle2027 | Out-Null
        Copy-Item -LiteralPath $bridgeDll -Destination (Join-Path $bundle2027 'QmtranBridge.dll') -Force

        $packageContents = @"
<?xml version="1.0" encoding="utf-8"?>
<ApplicationPackage SchemaVersion="1.0" AutodeskProduct="Revit" Name="QmtranBridge" Description="Loads qmtran_ARC after other add-ins" AppVersion="1.0.0" FriendlyVersion="1.0.0" ProductType="Application" SupportedLocales="Enu" Author="QMT1994" ProductCode="{C3A7E2B1-4D8F-4A91-9C2E-7B6F1A0D4E33}" UpgradeCode="{C3A7E2B1-4D8F-4A91-9C2E-7B6F1A0D4E33}">
  <CompanyDetails Name="QMT1994" Email="" Url="" />
  <RuntimeRequirements OS="Win64" Platform="Revit" SeriesMin="R2027" SeriesMax="R2027" />
  <Components Description="Parts 2027">
    <RuntimeRequirements OS="Win64" Platform="Revit" SeriesMin="R2027" SeriesMax="R2027" />
    <ComponentEntry AppName="QmtranBridge" Version="1.0.0" ModuleName="./Contents/2027/QmtranBridge.addin" AppDescription="Delayed loader for qmtran_ARC" />
  </Components>
</ApplicationPackage>
"@
        [System.IO.File]::WriteAllText((Join-Path $bundleRoot 'PackageContents.xml'), $packageContents, [System.Text.UTF8Encoding]::new($false))

        $bridgeManifest = @"
<?xml version="1.0" encoding="utf-8"?>
<RevitAddIns>
  <AddIn Type="Application">
    <Name>QmtranBridge</Name>
    <AddInId>C3A7E2B1-4D8F-4A91-9C2E-7B6F1A0D4E33</AddInId>
    <Assembly>QmtranBridge.dll</Assembly>
    <FullClassName>QmtranBridge.App</FullClassName>
    <VendorId>QMT1994</VendorId>
    <VendorDescription>Tran Minh Quyet</VendorDescription>
  </AddIn>
</RevitAddIns>
"@
        [System.IO.File]::WriteAllText((Join-Path $bundle2027 'QmtranBridge.addin'), $bridgeManifest, [System.Text.UTF8Encoding]::new($false))
        Write-Host "Installed Revit 2027 bridge: '$(Join-Path $bundle2027 'QmtranBridge.addin')'."

        $settingsPath = Join-Path $env:APPDATA 'Autodesk\Revit\Autodesk Revit 2027\AddinsData\AddInsSettings.json'
        if (Test-Path -LiteralPath $settingsPath) {
            $settings = [System.IO.File]::ReadAllText($settingsPath, [System.Text.UTF8Encoding]::new($false))
            $settings = $settings.Replace(
                '"Disabled":true,"GUID":"a1b2c3d4-e5f6-7890-abcd-ef1234567890"',
                '"Disabled":false,"GUID":"a1b2c3d4-e5f6-7890-abcd-ef1234567890"')
            [System.IO.File]::WriteAllText($settingsPath, $settings, [System.Text.UTF8Encoding]::new($false))
        }
    }

    if (-not (Test-Path -LiteralPath $manifestPath)) {
        throw "Deployment did not produce the Revit $version manifest: '$manifestPath'."
    }
    if (-not (Test-Path -LiteralPath $deployedAssembly)) {
        throw "Deployment did not produce the Revit $version assembly: '$deployedAssembly'."
    }
    $sourceHash = (Get-FileHash -LiteralPath $sourceAssembly -Algorithm SHA256).Hash
    $deployedHash = (Get-FileHash -LiteralPath $deployedAssembly -Algorithm SHA256).Hash
    if ($sourceHash -ne $deployedHash) {
        throw "The deployed Revit $version DLL does not match the built DLL."
    }

    $sourceManifestHash = (Get-FileHash -LiteralPath $sourceManifest -Algorithm SHA256).Hash
    $deployedManifestHash = (Get-FileHash -LiteralPath $manifestPath -Algorithm SHA256).Hash
    if ($sourceManifestHash -ne $deployedManifestHash) {
        throw "The deployed Revit $version .addin does not match the built .addin."
    }
    Write-Host "Installed Revit $version manifest: '$manifestPath'."
    Write-Host "Installed Revit $version assembly: '$deployedAssembly'."
}

if (-not $BuildOnly) {
    Write-Host 'Installation complete. Close and reopen each affected Revit version before testing the add-in.'
}
