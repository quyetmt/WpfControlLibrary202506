# ============================================================================
# Complete Build and Deploy Script for Revit Add-ins (2022, 2024-2027)
# ============================================================================
# This script automatically builds all versions and deploys to Revit addins

param(
    [switch]$BuildOnly = $false,
    [switch]$DeployOnly = $false
)

# Get project root
$projectRoot = Split-Path -Parent $MyInvocation.MyCommand.Path
$projectPath = Join-Path $projectRoot "WpfControlLibrary202506"
$csprojFile = Join-Path $projectPath "WpfControlLibrary202506.csproj"
$programData = "C:\ProgramData\Autodesk\Revit\Addins"

# Color configuration
$successColor = "Green"
$errorColor = "Red"
$warningColor = "Yellow"
$infoColor = "Cyan"

# Define versions to build and deploy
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

# ============================================================================
# STEP 1: BUILD SECTION
# ============================================================================
if (-not $DeployOnly) {
    Write-Host "📦 STEP 1: Building Add-ins..." -ForegroundColor $infoColor
    Write-Host "============================================================================" -ForegroundColor $infoColor
    
    $buildFailed = $false
    
    foreach ($versionInfo in $versions) {
        $version = $versionInfo.Version
        $config = $versionInfo.Config
        
        Write-Host "`n🔨 Building Revit $version ($config)..." -ForegroundColor $warningColor
        
        # Build command
        $buildCmd = "msbuild `"$csprojFile`" /p:Configuration=$config /p:Platform=AnyCPU /p:RestorePackages=true"
        
        Write-Host "  Command: $buildCmd" -ForegroundColor Gray
        
        try {
            # Execute build
            $output = Invoke-Expression $buildCmd 2>&1
            
            # Check if build succeeded
            if ($LASTEXITCODE -eq 0) {
                Write-Host "  ✅ Build successful for Revit $version" -ForegroundColor $successColor
            } else {
                Write-Host "  ❌ Build failed for Revit $version" -ForegroundColor $errorColor
                Write-Host "  Error output:" -ForegroundColor $errorColor
                Write-Host $output -ForegroundColor $errorColor
                $buildFailed = $true
            }
        } catch {
            Write-Host "  ❌ Exception during build: $_" -ForegroundColor $errorColor
            $buildFailed = $true
        }
    }
    
    if ($buildFailed) {
        Write-Host "`n⚠️  Some builds failed. Please check the errors above." -ForegroundColor $errorColor
        Write-Host "Continuing with deployment of successful builds..." -ForegroundColor $warningColor
    } else {
        Write-Host "`n✨ All builds completed successfully!" -ForegroundColor $successColor
    }
    
    Write-Host ""
}

# ============================================================================
# STEP 2: DEPLOY SECTION
# ============================================================================
if (-not $BuildOnly) {
    Write-Host "🚀 STEP 2: Deploying Add-ins..." -ForegroundColor $infoColor
    Write-Host "============================================================================" -ForegroundColor $infoColor
    
    # Check if running as admin
    $isAdmin = ([Security.Principal.WindowsPrincipal] [Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole] "Administrator")
    
    if (-not $isAdmin) {
        Write-Host "`n⚠️  WARNING: This script should be run as Administrator!" -ForegroundColor $warningColor
        Write-Host "  Some deployments may fail due to permission issues." -ForegroundColor $warningColor
        Write-Host ""
    }
    
    $deployFailed = $false
    
    foreach ($versionInfo in $versions) {
        $version = $versionInfo.Version
        $addinFolder = $versionInfo.AddinFolder
        $config = $versionInfo.Config
        
        Write-Host "`n📂 Deploying Revit $version..." -ForegroundColor $warningColor
        
        # Define source and target paths
        $sourceAddin = Join-Path $projectPath "$addinFolder\WpfControlLibrary202506.addin"
        $sourceDll = Join-Path $projectPath "bin\$config\WpfControlLibrary202506.dll"
        $targetFolder = Join-Path $programData $version
        
        # Check if source files exist
        if (-not (Test-Path $sourceAddin)) {
            Write-Host "  ❌ .addin file not found: $sourceAddin" -ForegroundColor $errorColor
            $deployFailed = $true
            continue
        }
        
        if (-not (Test-Path $sourceDll)) {
            Write-Host "  ❌ DLL file not found: $sourceDll" -ForegroundColor $errorColor
            Write-Host "     Make sure you built this version first." -ForegroundColor $errorColor
            $deployFailed = $true
            continue
        }
        
        # Create target folder if it doesn't exist
        if (-not (Test-Path $targetFolder)) {
            try {
                New-Item -ItemType Directory -Path $targetFolder -Force | Out-Null
                Write-Host "  📁 Created folder: $targetFolder" -ForegroundColor $infoColor
            } catch {
                Write-Host "  ❌ Failed to create folder: $_" -ForegroundColor $errorColor
                $deployFailed = $true
                continue
            }
        }
        
        # Copy files
        try {
            Copy-Item -Path $sourceAddin -Destination $targetFolder -Force
            Write-Host "  ✅ Copied .addin file" -ForegroundColor $successColor
            
            Copy-Item -Path $sourceDll -Destination $targetFolder -Force
            Write-Host "  ✅ Copied DLL file" -ForegroundColor $successColor
            
            Write-Host "  ✅ Deployment successful for Revit $version" -ForegroundColor $successColor
        } catch {
            Write-Host "  ❌ Failed to copy files: $_" -ForegroundColor $errorColor
            $deployFailed = $true
        }
    }
    
    Write-Host ""
    if ($deployFailed) {
        Write-Host "⚠️  Some deployments failed. Please check the errors above." -ForegroundColor $errorColor
    } else {
        Write-Host "✨ All deployments completed successfully!" -ForegroundColor $successColor
    }
}

# ============================================================================
# FINAL SUMMARY
# ============================================================================
Write-Host ""
Write-Host "============================================================================" -ForegroundColor $infoColor
Write-Host "📋 SUMMARY" -ForegroundColor $infoColor
Write-Host "============================================================================" -ForegroundColor $infoColor

Write-Host ""
Write-Host "✅ Complete! Here's what was done:" -ForegroundColor $successColor
Write-Host ""

if (-not $DeployOnly) {
    Write-Host "BUILD RESULTS:" -ForegroundColor $infoColor
    Write-Host "  - Built configurations for Revit 2022, 2024, 2025, 2026, 2027" -ForegroundColor Gray
    Write-Host "  - Output folders: bin\Revit20XX\" -ForegroundColor Gray
    Write-Host ""
}

if (-not $BuildOnly) {
    Write-Host "DEPLOYMENT RESULTS:" -ForegroundColor $infoColor
    Write-Host "  - Deployed to: C:\ProgramData\Autodesk\Revit\Addins\20XX\" -ForegroundColor Gray
    Write-Host ""
    Write-Host "🔄 NEXT STEPS:" -ForegroundColor $warningColor
    Write-Host "  1. Close Revit if it's running" -ForegroundColor Gray
    Write-Host "  2. Restart Revit 2022, 2024, 2025, 2026, or 2027" -ForegroundColor Gray
    Write-Host "  3. Look for the 'qmtran_ARC' tab in the Ribbon" -ForegroundColor Gray
    Write-Host ""
}

Write-Host "============================================================================" -ForegroundColor $infoColor

# Pause to show results
if ($BuildOnly -or $DeployOnly) {
    Read-Host "Press any key to exit"
}

cd /d "D:\!!!Others\GitHub\WpfControlLibrary202506\WpfControlLibrary202506" && AutoBuildAndDeploy.bat