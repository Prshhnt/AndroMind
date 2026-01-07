# AndroMind - Intelligent Android Automation Platform

[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](https://opensource.org/licenses/MIT)
[![.NET](https://img.shields.io/badge/.NET-8.0-purple.svg)](https://dotnet.microsoft.com/)
[![Android](https://img.shields.io/badge/Android-API%2030+-green.svg)](https://developer.android.com/)

> Professional Windows desktop application for controlling Android devices through natural language commands, powered by AI.

## 🚀 Features

- **Natural Language Control**: Control your Android device using plain English commands
- **AI-Powered**: Integrated with OpenAI, Google Gemini, and Anthropic Claude
- **Visual Feedback**: Real-time device screen monitoring and element highlighting
- **Multi-Device Support**: Manage multiple Android devices simultaneously  
- **Command History**: Save, replay, and organize your automation workflows
- **Professional UI**: Native Windows application with modern WinUI3 interface

## 🏗️ Architecture

```
Windows .NET App ←→ ADB ←→ AndroMind Portal APK ←→ Android System
```

- **Windows App**: WinUI3 desktop application (this repository)
- **Portal APK**: Custom Android accessibility service (based on droidrun-portal)
- **Communication**: ADB (Android Debug Bridge) for secure device communication

## 📦 Installation

### Prerequisites
- Windows 10/11 (x64)
- Android device with USB debugging enabled
- ADB drivers installed

### Quick Start
1. Download the latest release from [Releases](https://github.com/yourusername/AndroMind/releases)
2. Run `AndroMind.exe`
3. Follow the setup wizard to install the Portal APK on your device
4. Start automating with natural language commands!

## 🛠️ Development

### Windows App
```bash
cd windows-app
dotnet restore
dotnet build
dotnet run
```

### Android Portal
```bash
cd android-portal
./gradlew assembleRelease
```

### Build Pipeline
```bash
# Build everything
.\scripts\build-all.ps1

# Release build
.\scripts\release.ps1
```

## 📄 License

This project is licensed under the MIT License - see the [LICENSE](LICENSE) file for details.

### Acknowledgments
- Based on [DroidRun Portal](https://github.com/droidrun/droidrun-portal) (MIT License)
- Powered by various AI providers (OpenAI, Google, Anthropic)

## 🤝 Contributing

Contributions are welcome! Please read our [Contributing Guide](docs/contributing.md) for details.

## 📞 Support

- 📖 [Documentation](docs/)
- 🐛 [Issue Tracker](https://github.com/yourusername/AndroMind/issues)
- 💬 [Discussions](https://github.com/yourusername/AndroMind/discussions)