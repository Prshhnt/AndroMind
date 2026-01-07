# Development Setup Guide

## Prerequisites Installation

### 1. Install .NET 8 SDK

Download and install .NET 8 SDK from:
- **Direct Link**: https://dotnet.microsoft.com/download/dotnet/8.0
- **Windows x64 Installer**: https://download.visualstudio.microsoft.com/download/pr/5226a5fa-8c0b-474f-b79a-8984ad7c5beb/3113ccbf789c9fd29972835f0f334b7a/dotnet-sdk-8.0.110-win-x64.exe

After installation, verify with:
```bash
dotnet --version
# Should show: 8.0.110 or higher
```

### 2. Install Visual Studio 2022 (Recommended)

For the best development experience:
- **Visual Studio Community 2022** (Free): https://visualstudio.microsoft.com/vs/community/
- **Required Workloads**:
  - .NET desktop development
  - Universal Windows Platform development

**Alternative**: Visual Studio Code with C# extension

### 3. Install Android Development Tools

For the Android Portal development:
- **Android Studio**: https://developer.android.com/studio
- **Java JDK 17**: https://adoptium.net/ (if not included with Android Studio)

### 4. Install ADB (Android Debug Bridge)

Option A - Via Android Studio:
- Install Android Studio
- ADB is included in platform-tools

Option B - Standalone:
- Download platform-tools: https://developer.android.com/studio/releases/platform-tools
- Add to PATH environment variable

Verify ADB installation:
```bash
adb version
# Should show ADB version info
```

### 5. Git (if not already installed)

Download from: https://git-scm.com/download/win

## Quick Setup Commands

After installing the prerequisites above:

```bash
# Navigate to project directory
cd d:\Projects\AndroMind\windows-app

# Create .NET WinUI3 project
dotnet new install Microsoft.ProjectTemplates.WinUI
dotnet new winui3 -n AndroMind

# Restore packages
dotnet restore

# Build project
dotnet build

# Run application
dotnet run
```

## Development Environment Setup

1. **Clone/Setup Project**:
   ```bash
   cd d:\Projects\AndroMind
   git init
   git add .
   git commit -m "Initial project structure"
   ```

2. **Open in Visual Studio**:
   - Open `windows-app/AndroMind.sln`
   - Set AndroMind as startup project
   - Build and run

3. **Configure Android Development**:
   - Open Android Studio
   - Import `android-portal` folder
   - Build APK for testing

## Next Steps

Once prerequisites are installed:
1. Run the setup commands above
2. Follow the main development guide
3. Start with the Windows app development
4. Fork and customize the Android portal

## Troubleshooting

### .NET Issues
- Ensure .NET 8 SDK is installed (not just runtime)
- Check PATH environment variables
- Restart command prompt/IDE after installation

### Android Issues
- Enable Developer Options on device
- Enable USB Debugging
- Install proper USB drivers for your device
- Verify ADB can detect device: `adb devices`

### Build Issues
- Clean and rebuild: `dotnet clean && dotnet build`
- Clear NuGet cache: `dotnet nuget locals all --clear`
- Update Visual Studio to latest version