# Build script for Android Portal APK
# This script builds the custom Android portal and copies it to Windows app assets

param(
    [string]$Configuration = "Release"
)

Write-Host "🤖 Building AndroMind Portal APK..." -ForegroundColor Green

# Check if Android project exists
$androidPath = Join-Path $PSScriptRoot "..\android-portal"
if (-not (Test-Path $androidPath)) {
    Write-Host "❌ Android portal project not found at: $androidPath" -ForegroundColor Red
    Write-Host "Please ensure you've set up the Android portal project first." -ForegroundColor Yellow
    exit 1
}

# Navigate to Android project
Push-Location $androidPath

try {
    # Clean previous builds
    Write-Host "🧹 Cleaning previous builds..." -ForegroundColor Yellow
    .\gradlew clean

    # Build APK
    Write-Host "🔨 Building APK..." -ForegroundColor Yellow
    if ($Configuration -eq "Release") {
        .\gradlew assembleRelease
        $apkSource = "app\build\outputs\apk\release\app-release.apk"
    } else {
        .\gradlew assembleDebug  
        $apkSource = "app\build\outputs\apk\debug\app-debug.apk"
    }

    # Check if APK was built successfully
    if (-not (Test-Path $apkSource)) {
        Write-Host "❌ APK build failed! APK not found at: $apkSource" -ForegroundColor Red
        exit 1
    }

    # Copy APK to Windows app assets
    $windowsAssetsPath = Join-Path $PSScriptRoot "..\windows-app\AndroMind\Assets"
    $apkDestination = Join-Path $windowsAssetsPath "andromind-portal.apk"

    # Create assets directory if it doesn't exist
    if (-not (Test-Path $windowsAssetsPath)) {
        New-Item -ItemType Directory -Path $windowsAssetsPath -Force | Out-Null
    }

    # Copy APK
    Write-Host "📦 Copying APK to Windows app assets..." -ForegroundColor Yellow
    Copy-Item $apkSource $apkDestination -Force

    # Get APK info
    $apkSize = (Get-Item $apkDestination).Length / 1MB
    Write-Host "✅ APK built successfully!" -ForegroundColor Green
    Write-Host "📍 Location: $apkDestination" -ForegroundColor Cyan
    Write-Host "📊 Size: $([math]::Round($apkSize, 2)) MB" -ForegroundColor Cyan

} catch {
    Write-Host "❌ Build failed: $($_.Exception.Message)" -ForegroundColor Red
    exit 1
} finally {
    Pop-Location
}

Write-Host "🎉 Android Portal build complete!" -ForegroundColor Green