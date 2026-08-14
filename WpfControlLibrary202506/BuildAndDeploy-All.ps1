# ============================================================================
# Build and Deploy Revit Add-ins (2022, 2024, 2025, 2026, 2027)
# ============================================================================

param(
    [switch]$BuildOnly = $false,
    [switch]$DeployOnly = $false
)

# ----------------------------------------------------------------------------
# Project paths
# ----------------------------------------------------------------------------
$projectRoot = Split-Path -Parent $MyInvocation.MyCommand.Path
$projectPath = $projectRoot
$csprojFile = Join-Path $projectPath "WpfControlLibrary202506.csproj"
$programData = "C:\ProgramData\Autodesk\Revit\Addins"

# ----------------------------------------------------------------------------
# Colors
# ----------------------------------------------------------------------------
$successColor = "Green"
$errorColor   = "Red"
$warningColor = "Yellow"
$infoColor    = "Cyan"

# ----------------------------------------------------------------------------
# Revit versions
# ----------------------------------------------------------------------------
$versions = @(
    @{ Version = "2022"; AddinFolder = "Addin2022"; Config = "Revit2022" },
    @{ Version = "2024"; AddinFolder = "Addin2024"; Config = "Revit2024" },
    @{ Version = "2025"; AddinFolder = "Addin2025"; Config = "Revit2025" },
    @{ Version = "2026"; AddinFolder = "Addin2026"; Config = "Revit2026" },
    @{ Version = "2027"; AddinFolder = "Addin2027"; Config = "Revit2027" }
)

Write-Host "============================================================================" -ForegroundColor $infoColor
Write-Host "Revit Add-in Build and Deploy Tool" -ForegroundColor $infoColor
Write-Host "============================================================================" -ForegroundColor $infoColor
Write-Host ""

# ----------------------------------------------------------------------------
# Find MSBuild automatically
# ----------------------------------------------------------------------------
$msbuild = Get-ChildItem "C:\Program Files\Microsoft Visual Studio" -Recurse -Filter MSBuild.exe -ErrorAction SilentlyContinue |
           Sort-Object FullName -Descending |
           Select-Object -First 1

if (-not $msbuild) {
    Write-Host "❌ MSBuild.exe not found!" -ForegroundColor $errorColor
    Write-Host "Please install Visual Studio 2022 or Build Tools." -ForegroundColor $errorColor
    exit 1
}

Write-Host "MSBuild found:" -ForegroundColor $infoColor
Write-Host $msbuild.FullName -ForegroundColor Gray
Write-Host ""

# ============================================================================
# STEP 1: BUILD
# ============================================================================
if (-not $DeployOnly) {

    Write-Host "📦 STEP 1: Building Add-ins..." -ForegroundColor $infoColor
    Write-Host "============================================================================" -ForegroundColor $infoColor

    $buildFailed = $false

    foreach ($versionInfo in $versions) {

        $version = $versionInfo.Version
        $config  = $versionInfo.Config

        Write-Host "`n🔨 Building Revit $version ($config)..." -ForegroundColor $warningColor

        try {

            $output = & $msbuild.FullName $csprojFile /p:Configuration=$config /p:Platform=AnyCPU /p:RestorePackages=true 2>&1

            if ($LASTEXITCODE -eq 0) {
                Write-Host "  ✅ Build successful for Revit $version" -ForegroundColor $successColor
            }
            else {
                Write-Host "  ❌ Build failed for Revit $version" -ForegroundColor $errorColor
                $output | ForEach-Object { Write-Host $_ -ForegroundColor $errorColor }
                $buildFailed = $true
            }
        }
        catch {
            Write-Host "  ❌ Exception during build: $_" -ForegroundColor $errorColor
            $buildFailed = $true
        }
    }

    Write-Host ""
    if ($buildFailed) {
        Write-Host "⚠️ Some builds failed." -ForegroundColor $warningColor
    }
    else {
        Write-Host "✨ All builds completed successfully!" -ForegroundColor $successColor
    }

    Write-Host ""
}

# ============================================================================
# STEP 2: DEPLOY
# ============================================================================
if (-not $BuildOnly) {

    Write-Host "🚀 STEP 2: Deploying Add-ins..." -ForegroundColor $infoColor
    Write-Host "============================================================================" -ForegroundColor $infoColor

    $deployFailed = $false

    foreach ($versionInfo in $versions) {

        $version     = $versionInfo.Version
        $addinFolder = $versionInfo.AddinFolder
        $config      = $versionInfo.Config

        Write-Host "`n📂 Deploying Revit $version..." -ForegroundColor $warningColor

        $sourceAddin = Join-Path $projectPath "$addinFolder\WpfControlLibrary202506.addin"
        $sourceDll   = Join-Path $projectPath "bin\$config\WpfControlLibrary202506.dll"
        $targetFolder = Join-Path $programData $version

        if (-not (Test-Path $sourceAddin)) {
            Write-Host "  ❌ .addin file not found: $sourceAddin" -ForegroundColor $errorColor
            $deployFailed = $true
            continue
        }

        if (-not (Test-Path $sourceDll)) {
            Write-Host "  ❌ DLL file not found: $sourceDll" -ForegroundColor $errorColor
            $deployFailed = $true
            continue
        }

        if (-not (Test-Path $targetFolder)) {
            New-Item -ItemType Directory -Path $targetFolder -Force | Out-Null
        }

        try {
            Copy-Item $sourceAddin $targetFolder -Force
            Copy-Item $sourceDll $targetFolder -Force

            Write-Host "  ✅ Deployment successful for Revit $version" -ForegroundColor $successColor
        }
        catch {
            Write-Host "  ❌ Failed to deploy: $_" -ForegroundColor $errorColor
            $deployFailed = $true
        }
    }

    Write-Host ""
    if ($deployFailed) {
        Write-Host "⚠️ Some deployments failed." -ForegroundColor $warningColor
    }
    else {
        Write-Host "✨ All deployments completed successfully!" -ForegroundColor $successColor
    }

    Write-Host ""
}

# ============================================================================
# SUMMARY
# ============================================================================
Write-Host "============================================================================" -ForegroundColor $infoColor
Write-Host "📋 SUMMARY" -ForegroundColor $infoColor
Write-Host "============================================================================" -ForegroundColor $infoColor

Write-Host ""
Write-Host "Project:" -ForegroundColor $infoColor
Write-Host "  $projectPath" -ForegroundColor Gray

Write-Host ""
Write-Host "CSProj:" -ForegroundColor $infoColor
Write-Host "  $csprojFile" -ForegroundColor Gray

Write-Host ""
Write-Host "Deploy folder:" -ForegroundColor $infoColor
Write-Host "  $programData" -ForegroundColor Gray

Write-Host ""
Write-Host "Finished." -ForegroundColor $successColor

if ($BuildOnly -or $DeployOnly) {
    Read-Host "Press Enter to exit"
}


Set-Location "D:\!!!Others\GitHub\WpfControlLibrary202506\WpfControlLibrary202506"
.\BuildAndDeploy-All.ps1