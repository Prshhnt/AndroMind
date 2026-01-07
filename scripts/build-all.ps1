# Complete build script for AndroMind project
# Builds both Android APK and Windows application

param(
    [string]$Configuration = "Release",
    [switch]$SkipAndroid = $false,
    [switch]$SkipWindows = $false
)

Write-Host "🚀 Building AndroMind Complete Solution..." -ForegroundColor Green
Write-Host "Configuration: $Configuration" -ForegroundColor Cyan

$ErrorActionPreference = "Stop"
$startTime = Get-Date

try {
    # Build Android Portal APK
    if (-not $SkipAndroid) {
        Write-Host "`n📱 Step 1: Building Android Portal..." -ForegroundColor Magenta
        & "$PSScriptRoot\build-android.ps1" -Configuration $Configuration
        if ($LASTEXITCODE -ne 0) {
            throw "Android build failed"
        }
    } else {
        Write-Host "`n📱 Step 1: Skipping Android build" -ForegroundColor Yellow
    }

    # Build Windows Application
    if (-not $SkipWindows) {
        Write-Host "`n🖥️ Step 2: Building Windows Application..." -ForegroundColor Magenta
        
        $windowsPath = Join-Path $PSScriptRoot "..\windows-app"
        Push-Location $windowsPath

        try {
            # Restore packages
            Write-Host "📦 Restoring NuGet packages..." -ForegroundColor Yellow
            dotnet restore

            # Clean previous builds
            Write-Host "🧹 Cleaning previous builds..." -ForegroundColor Yellow
            dotnet clean --configuration $Configuration

            # Build application
            Write-Host "🔨 Building Windows application..." -ForegroundColor Yellow
            dotnet build --configuration $Configuration --no-restore

            # Publish self-contained executable
            Write-Host "📦 Publishing self-contained executable..." -ForegroundColor Yellow
            dotnet publish --configuration $Configuration --runtime win-x64 --self-contained true --output "bin\publish"

            $exePath = "bin\publish\AndroMind.exe"
            if (Test-Path $exePath) {
                $exeSize = (Get-Item $exePath).Length / 1MB
                Write-Host "✅ Windows app built successfully!" -ForegroundColor Green
                Write-Host "📍 Location: $exePath" -ForegroundColor Cyan
                Write-Host "📊 Size: $([math]::Round($exeSize, 2)) MB" -ForegroundColor Cyan
            } else {
                throw "Windows executable not found at expected location"
            }

        } finally {
            Pop-Location
        }
    } else {
        Write-Host "`n🖥️ Step 2: Skipping Windows build" -ForegroundColor Yellow
    }

    # Build summary
    $duration = (Get-Date) - $startTime
    Write-Host "`n🎉 Build Complete!" -ForegroundColor Green
    Write-Host "⏱️ Total time: $($duration.ToString('mm\:ss'))" -ForegroundColor Cyan
    
    Write-Host "`n📋 Build Artifacts:" -ForegroundColor Cyan
    if (-not $SkipAndroid) {
        Write-Host "  📱 Android APK: windows-app\AndroMind\Assets\andromind-portal.apk" -ForegroundColor White
    }
    if (-not $SkipWindows) {
        Write-Host "  🖥️ Windows EXE: windows-app\bin\publish\AndroMind.exe" -ForegroundColor White
    }

} catch {
    Write-Host "`n❌ Build failed: $($_.Exception.Message)" -ForegroundColor Red
    exit 1
}

Write-Host "`n🚀 Ready for deployment!" -ForegroundColor Green