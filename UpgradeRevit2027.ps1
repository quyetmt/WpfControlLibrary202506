param(
    [string]$OldProject = "WpfControlLibrary202506",
    [string]$NewProject = "WpfControlLibrary202506_2027"
)

$root = Get-Location
$oldPath = Join-Path $root $OldProject
$newPath = Join-Path $root $NewProject

if (!(Test-Path $oldPath)) {
    Write-Host "Project not found: $oldPath" -ForegroundColor Red
    exit
}

Write-Host "Creating new project..." -ForegroundColor Cyan

if (Test-Path $newPath) {
    Remove-Item $newPath -Recurse -Force
}

robocopy $oldPath $newPath *.cs *.xaml *.xaml.cs /E /XD bin obj packages .vs /NFL /NDL /NJH /NJS /nc /ns /np | Out-Null

Get-ChildItem $newPath -Filter packages.config -Recurse | Remove-Item -Force -ErrorAction SilentlyContinue

$csproj = @"
<Project Sdk=""Microsoft.NET.Sdk"">
  <PropertyGroup>
    <TargetFramework>net8.0-windows</TargetFramework>
    <UseWPF>true</UseWPF>
    <EnableDefaultPageItems>true</EnableDefaultPageItems>
    <PlatformTarget>x64</PlatformTarget>
  </PropertyGroup>

  <ItemGroup>
    <Reference Include=""RevitAPI"">
      <HintPath>C:\Program Files\Autodesk\Revit 2027\RevitAPI.dll</HintPath>
      <Private>false</Private>
    </Reference>

    <Reference Include=""RevitAPIUI"">
      <HintPath>C:\Program Files\Autodesk\Revit 2027\RevitAPIUI.dll</HintPath>
      <Private>false</Private>
    </Reference>
  </ItemGroup>
</Project>
"@

Set-Content (Join-Path $newPath "$NewProject.csproj") $csproj -Encoding UTF8

Push-Location $newPath
dotnet restore
dotnet build
Pop-Location

Write-Host "DONE!" -ForegroundColor Green
