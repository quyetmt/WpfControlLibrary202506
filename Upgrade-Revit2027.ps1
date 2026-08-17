$ErrorActionPreference = "Stop"

Write-Host "=========================================" -ForegroundColor Cyan
Write-Host " Upgrade Revit Add-in -> Revit 2027" -ForegroundColor Cyan
Write-Host " .NET 10 + Revit API 2027" -ForegroundColor Cyan
Write-Host "=========================================" -ForegroundColor Cyan

$Root = Get-Location

# --------------------------------------------------
# 1. Check .NET SDK
# --------------------------------------------------

Write-Host "`n[1/7] Checking .NET SDK..." -ForegroundColor Yellow

$sdkList = dotnet --list-sdks

$net10 = $sdkList | Select-String '^\s*10\.0\.'

if (-not $net10) {
    Write-Host "ERROR: .NET 10 SDK was not found." -ForegroundColor Red
    Write-Host "Install .NET 10 SDK first." -ForegroundColor Red
    exit 1
}

Write-Host "OK: .NET 10 SDK detected." -ForegroundColor Green
Write-Host $net10

Write-Host "OK: .NET 10 SDK detected." -ForegroundColor Green


# --------------------------------------------------
# 2. Check Revit 2027
# --------------------------------------------------

Write-Host "`n[2/7] Checking Revit 2027..." -ForegroundColor Yellow

$RevitPath = "C:\Program Files\Autodesk\Revit 2027"

$RevitAPI = Join-Path $RevitPath "RevitAPI.dll"
$RevitAPIUI = Join-Path $RevitPath "RevitAPIUI.dll"

if (!(Test-Path $RevitAPI)) {
    Write-Host "ERROR: RevitAPI.dll not found:" -ForegroundColor Red
    Write-Host $RevitAPI
    exit 1
}

if (!(Test-Path $RevitAPIUI)) {
    Write-Host "ERROR: RevitAPIUI.dll not found:" -ForegroundColor Red
    Write-Host $RevitAPIUI
    exit 1
}

Write-Host "OK: Revit 2027 detected." -ForegroundColor Green


# --------------------------------------------------
# 3. Find 2027 project
# --------------------------------------------------

Write-Host "`n[3/7] Finding 2027 project..." -ForegroundColor Yellow

$Projects = Get-ChildItem -Path $Root -Filter "*_2027.csproj" -Recurse

if ($Projects.Count -eq 0) {
    Write-Host "ERROR: *_2027.csproj not found." -ForegroundColor Red
    exit 1
}

foreach ($Project in $Projects) {

    Write-Host "`nProcessing:" -ForegroundColor Cyan
    Write-Host $Project.FullName

    $Csproj = Get-Content $Project.FullName -Raw


    # --------------------------------------------------
    # 4. Backup
    # --------------------------------------------------

    $Backup = "$($Project.FullName).backup"

    Copy-Item $Project.FullName $Backup -Force

    Write-Host "Backup created:" -ForegroundColor Green
    Write-Host $Backup


    # --------------------------------------------------
    # 5. Change TargetFramework -> net10.0-windows
    # --------------------------------------------------

    if ($Csproj -match "<TargetFramework>") {

        $Csproj = [regex]::Replace(
            $Csproj,
            "<TargetFramework>.*?</TargetFramework>",
            "<TargetFramework>net10.0-windows</TargetFramework>",
            1
        )

    }
    else {

        $Csproj = $Csproj -replace `
            "</PropertyGroup>",
            @"
    <TargetFramework>net10.0-windows</TargetFramework>
</PropertyGroup>
"@,
            1
    }


    # --------------------------------------------------
    # 6. WPF + x64
    # --------------------------------------------------

    if ($Csproj -notmatch "<UseWPF>") {

        $Csproj = $Csproj -replace `
            "</PropertyGroup>",
            @"
    <UseWPF>true</UseWPF>
</PropertyGroup>
"@,
            1
    }

    if ($Csproj -notmatch "<PlatformTarget>") {

        $Csproj = $Csproj -replace `
            "</PropertyGroup>",
            @"
    <PlatformTarget>x64</PlatformTarget>
</PropertyGroup>
"@,
            1
    }


    # --------------------------------------------------
    # Revit references
    # --------------------------------------------------

    $Csproj = [regex]::Replace(
        $Csproj,
        '(?s)<Reference Include="RevitAPI".*?</Reference>',
@"
<Reference Include="RevitAPI">
    <HintPath>$RevitAPI</HintPath>
    <Private>False</Private>
</Reference>
"@
    )

    $Csproj = [regex]::Replace(
        $Csproj,
        '(?s)<Reference Include="RevitAPIUI".*?</Reference>',
@"
<Reference Include="RevitAPIUI">
    <HintPath>$RevitAPIUI</HintPath>
    <Private>False</Private>
</Reference>
"@
    )


    # --------------------------------------------------
    # If Revit references don't exist, add them
    # --------------------------------------------------

    if ($Csproj -notmatch 'Reference Include="RevitAPI"') {

        $Csproj = $Csproj -replace `
            "</Project>",
@"
  <ItemGroup>

    <Reference Include="RevitAPI">
      <HintPath>$RevitAPI</HintPath>
      <Private>False</Private>
    </Reference>

    <Reference Include="RevitAPIUI">
      <HintPath>$RevitAPIUI</HintPath>
      <Private>False</Private>
    </Reference>

  </ItemGroup>

</Project>
"@
    }


    # --------------------------------------------------
    # 7. Save
    # --------------------------------------------------

    Set-Content `
        -Path $Project.FullName `
        -Value $Csproj `
        -Encoding UTF8

    Write-Host "Project updated successfully." -ForegroundColor Green
}


# --------------------------------------------------
# Clean bin / obj
# --------------------------------------------------

Write-Host "`n[4/7] Cleaning bin / obj..." -ForegroundColor Yellow

Get-ChildItem `
    -Path $Root `
    -Directory `
    -Recurse `
    -Force `
    -ErrorAction SilentlyContinue |
    Where-Object {
        $_.Name -eq "bin" -or $_.Name -eq "obj"
    } |
    ForEach-Object {

        Write-Host "Deleting $($_.FullName)"

        Remove-Item `
            $_.FullName `
            -Recurse `
            -Force `
            -ErrorAction SilentlyContinue
    }


# --------------------------------------------------
# Clear NuGet cache
# --------------------------------------------------

Write-Host "`n[5/7] Clearing NuGet cache..." -ForegroundColor Yellow

dotnet nuget locals all --clear


# --------------------------------------------------
# Restore
# --------------------------------------------------

Write-Host "`n[6/7] Restoring..." -ForegroundColor Yellow

dotnet restore


# --------------------------------------------------
# Build
# --------------------------------------------------

Write-Host "`n[7/7] Building Revit 2027 project..." -ForegroundColor Yellow

$Projects = Get-ChildItem `
    -Path $Root `
    -Filter "*_2027.csproj" `
    -Recurse

foreach ($Project in $Projects) {

    Write-Host "`nBUILD:" -ForegroundColor Cyan
    Write-Host $Project.FullName

    dotnet build `
        $Project.FullName `
        -c Debug `
        --no-restore
}


Write-Host "`n=========================================" -ForegroundColor Green
Write-Host " DONE" -ForegroundColor Green
Write-Host " Revit 2027 / .NET 10 upgrade completed" -ForegroundColor Green
Write-Host "=========================================" -ForegroundColor Green

