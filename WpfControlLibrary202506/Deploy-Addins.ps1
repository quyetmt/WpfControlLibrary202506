# Deploy Revit Add-ins to ProgramData
# This script copies the built add-ins to the Revit Addins folders

$projectRoot = Split-Path -Parent $MyInvocation.MyCommand.Path
$programData = "C:\ProgramData\Autodesk\Revit\Addins"

# Define versions to deploy
$versions = @(
    @{ Version = "2022"; AddinFolder = "Addin2022" },
    @{ Version = "2024"; AddinFolder = "Addin2024" },
    @{ Version = "2025"; AddinFolder = "Addin2025" },
    @{ Version = "2026"; AddinFolder = "Addin2026" },
    @{ Version = "2027"; AddinFolder = "Addin2027" }
)

foreach ($versionInfo in $versions) {
    $version = $versionInfo.Version
    $addinFolder = $versionInfo.AddinFolder
    
    $sourceAddin = Join-Path $projectRoot "WpfControlLibrary202506\$addinFolder\WpfControlLibrary202506.addin"
    $sourceDll = Join-Path $projectRoot "WpfControlLibrary202506\bin\Revit$version\WpfControlLibrary202506.dll"
    $targetFolder = Join-Path $programData $version
    
    Write-Host "Deploying Revit $version..." -ForegroundColor Green
    
    # Check if source files exist
    if (-not (Test-Path $sourceAddin)) {
        Write-Host "  ❌ .addin file not found: $sourceAddin" -ForegroundColor Red
        continue
    }
    
    if (-not (Test-Path $sourceDll)) {
        Write-Host "  ❌ DLL file not found: $sourceDll" -ForegroundColor Red
        continue
    }
    
    # Create target folder if it doesn't exist
    if (-not (Test-Path $targetFolder)) {
        New-Item -ItemType Directory -Path $targetFolder -Force | Out-Null
        Write-Host "  📁 Created folder: $targetFolder"
    }
    
    # Copy files
    Copy-Item -Path $sourceAddin -Destination $targetFolder -Force
    Copy-Item -Path $sourceDll -Destination $targetFolder -Force
    
    Write-Host "  ✅ Deployed to: $targetFolder" -ForegroundColor Green
}

Write-Host "`n✨ Deployment completed! Restart Revit to load the add-ins." -ForegroundColor Yellow

Visual Studio → Chọn Revit2022 config → Build
Visual Studio → Chọn Revit2024 config → Build
Visual Studio → Chọn Revit2025 config → Build
Visual Studio → Chọn Revit2026 config → Build
Visual Studio → Chọn Revit2027 config → Build

cd "D:\!!!Others\GitHub\WpfControlLibrary202506"
.\Deploy-Addins.ps1
