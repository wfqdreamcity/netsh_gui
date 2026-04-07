# Building PortProxy Manager MSIX Package

## Prerequisites

- **Windows 10** (version 1809 or later) or **Windows 11**
- **.NET 8.0 SDK** - [Download](https://dotnet.microsoft.com/download/dotnet/8.0)
- **Visual Studio 2022** (recommended) OR **Visual Studio Build Tools**
  - Include: Windows App SDK development tools
  - Include: .NET Desktop development tools

## Quick Build (Visual Studio)

1. Open `PortProxyManager.csproj` in Visual Studio 2022
2. Right-click project → **Publish** → **Create App Packages**
3. Choose configuration (Debug/Release) and platform (x64)
4. Visual Studio generates the .msix file in `bin\Release\x64\AppxPackages\`

## Command-Line Build

### PowerShell (Recommended)

```powershell
# Run in repository root with PowerShell (Admin)
.\build-msix.ps1 -Configuration Release -Platform x64
```

### Manual dotnet commands

```bash
# Restore dependencies
dotnet restore

# Build the project
dotnet build -c Release

# Publish for packaging
dotnet publish -c Release -p:WindowsAppSDKSelfContained=true

# Create MSIX with MakeAppx (Windows 10+ SDK required)
$publishedDir = "bin\Release\net8.0-windows10.0.19041.0\publish"
MakeAppx pack /d $publishedDir /p PortProxyManager.msix
```

## Package Output

- **Location:** `bin\Release\x64\AppxPackages\PortProxyManager_1.0.0.0_x64.msix`
- **Installation:** Double-click the .msix file or use Windows Package Manager
- **Requirements:** Admin privileges required for installation
- **Size:** ~50-100 MB (includes Windows App SDK runtime)

## Signing (for Distribution)

For public distribution, sign the MSIX package:

```powershell
# Create a self-signed certificate
New-SelfSignedCertificate -Type Custom `
  -Subject "CN=PortProxyManager" `
  -KeyUsage DigitalSignature `
  -FriendlyName "PortProxyManager" `
  -CertStoreLocation "Cert:\CurrentUser\My"

# Sign the MSIX
$cert = Get-ChildItem -Path Cert:\CurrentUser\My -FriendlyName "PortProxyManager"
signtool sign /fd SHA256 /f $cert.PSPath /p YourPassword PortProxyManager.msix
```

## Troubleshooting

### "dotnet: command not found"
- Install .NET 8.0 SDK from https://dotnet.microsoft.com/download

### "MakeAppx not found"
- Install Windows 10 SDK or Visual Studio Build Tools with "Windows App SDK" component

### "Cannot create MSIX on non-Windows platform"
- MSIX packaging requires Windows 10 or later
- Consider using a Windows VM if building on macOS/Linux

### Build fails with "Cannot find required resource"
- Ensure all Assets files exist in `Assets/` directory
- Run `dotnet restore` to restore missing dependencies

## Deployment

### Local Installation
```powershell
# Double-click the .msix file or
Add-AppxPackage -Path .\PortProxyManager.msix
```

### Windows Package Manager
```powershell
# Once registered with Microsoft Store partner center
winget install PortProxyManager
```

### Group Policy / MDM
Deploy via corporate imaging/MDM solutions for enterprise environments.

## Next Steps

- Test the installation on a clean Windows 10/11 system
- Verify admin privilege prompts work correctly
- Test all features: add/edit/delete rules, firewall integration
- Register with Microsoft Store for broader distribution (optional)
