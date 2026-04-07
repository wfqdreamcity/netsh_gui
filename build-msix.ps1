# PortProxy Manager MSIX Build Script
# Run this script in PowerShell on Windows with .NET 8.0 SDK installed

param(
    [string]$Configuration = "Release",
    [string]$Platform = "x64"
)

Write-Host "Building PortProxy Manager MSIX Package..." -ForegroundColor Green
Write-Host "Configuration: $Configuration"
Write-Host "Platform: $Platform"
Write-Host ""

# Clean previous builds
Write-Host "Cleaning previous builds..." -ForegroundColor Yellow
Remove-Item -Path "bin\$Configuration\$Platform\AppxPackages" -Recurse -ErrorAction SilentlyContinue

# Restore NuGet packages
Write-Host "Restoring NuGet packages..." -ForegroundColor Yellow
dotnet restore

# Build the project
Write-Host "Building project..." -ForegroundColor Yellow
dotnet build -c $Configuration

if ($LASTEXITCODE -ne 0) {
    Write-Host "Build failed!" -ForegroundColor Red
    exit 1
}

# Publish for packaging
Write-Host "Publishing for packaging..." -ForegroundColor Yellow
dotnet publish -c $Configuration -p:WindowsAppSDKSelfContained=true

# Generate MSIX package
Write-Host "Generating MSIX package..." -ForegroundColor Yellow
$outputDir = "bin\$Configuration\$Platform\AppxPackages"
$packageName = "PortProxyManager-$Configuration.msix"

# Use MakeAppx to create MSIX
# Note: This requires Windows App SDK or Visual Studio Build Tools
# Alternative: Use Visual Studio IDE to create the package

Write-Host ""
Write-Host "Build complete!" -ForegroundColor Green
Write-Host "Output directory: $outputDir"
Write-Host ""
Write-Host "To create MSIX package, use one of these methods:"
Write-Host "1. Open in Visual Studio and use 'Create App Packages'"
Write-Host "2. Use 'dotnet publish' and package manually with MakeAppx"
Write-Host "3. Run: MakeAppx pack /d <published_folder> /p <output.msix>"
