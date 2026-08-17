#Requires -RunAsAdministrator
[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'

if (Get-Process -Name Revit -ErrorAction SilentlyContinue) {
    throw 'Close every Revit session before installing the add-in.'
}

$addInName = 'WpfControlLibrary202506'
$addInId = 'B0D06417-D657-4FB8-9903-3E8FE1C2D76B'
$userAddinsRoot = Join-Path $env:APPDATA 'Autodesk\Revit\Addins\2027'
$sourceDirectory = Join-Path $userAddinsRoot $addInName
$sourceAssembly = Join-Path $sourceDirectory "$addInName.dll"
$sourceDepsFile = Join-Path $sourceDirectory "$addInName.deps.json"
$allUsersRoot = 'C:\Program Files\Autodesk\Revit\Addins\2027'
$destinationDirectory = Join-Path $allUsersRoot $addInName
$destinationAssembly = Join-Path $destinationDirectory "$addInName.dll"
$destinationManifest = Join-Path $allUsersRoot "$addInName.addin"
$userManifest = Join-Path $userAddinsRoot "$addInName.addin"
$disabledUserManifest = "$userManifest.disabled"

if (-not (Test-Path -LiteralPath $sourceAssembly)) {
    throw "The Revit 2027 DLL was not found: '$sourceAssembly'. Run Build-RevitAddins.ps1 first."
}

if (-not (Test-Path -LiteralPath $sourceDepsFile)) {
    throw "The Revit 2027 dependency manifest was not found: '$sourceDepsFile'. Run Build-RevitAddins.ps1 first."
}

if ((Test-Path -LiteralPath $userManifest) -and (Test-Path -LiteralPath $disabledUserManifest)) {
    throw "Both active and disabled per-user manifests exist. Resolve this before continuing: '$disabledUserManifest'."
}

New-Item -ItemType Directory -Force -Path $destinationDirectory | Out-Null
Copy-Item -LiteralPath $sourceAssembly -Destination $destinationAssembly -Force
Copy-Item -LiteralPath $sourceDepsFile -Destination (Join-Path $destinationDirectory "$addInName.deps.json") -Force
Unblock-File -LiteralPath $destinationAssembly -ErrorAction SilentlyContinue

$manifest = @"
<?xml version="1.0" encoding="utf-8" standalone="no"?>
<RevitAddIns>
  <AddIn Type="Application">
    <Name>QMT ARC Tools</Name>
    <Assembly>$destinationAssembly</Assembly>
    <ClientId>$addInId</ClientId>
    <FullClassName>WpfControlLibrary202506.Applications.qmt</FullClassName>
    <VendorId>QMT1994</VendorId>
    <VendorDescription>Tran Minh Quyet</VendorDescription>
  </AddIn>
</RevitAddIns>
"@

[System.IO.File]::WriteAllText($destinationManifest, $manifest, [System.Text.UTF8Encoding]::new($false))
[xml](Get-Content -LiteralPath $destinationManifest) | Out-Null

if (Test-Path -LiteralPath $userManifest) {
    Rename-Item -LiteralPath $userManifest -NewName "$addInName.addin.disabled"
}

$sourceHash = (Get-FileHash -LiteralPath $sourceAssembly -Algorithm SHA256).Hash
$destinationHash = (Get-FileHash -LiteralPath $destinationAssembly -Algorithm SHA256).Hash
if ($sourceHash -ne $destinationHash) {
    throw 'The installed DLL does not match the source DLL.'
}

Write-Host "Installed Revit 2027 add-in to '$destinationDirectory'."
Write-Host "Manifest: '$destinationManifest'."
Write-Host 'Close and reopen Revit 2027.2, then look for the qmtran_ARC tab.'
