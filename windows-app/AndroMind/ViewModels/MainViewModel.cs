using System.Collections.ObjectModel;
using System.ComponentModel;
using AndroMind.Services;
using AndroMind.Models;

namespace AndroMind.ViewModels;

/// <summary>
/// Main view model for the AndroMind application.
/// </summary>
public class MainViewModel : INotifyPropertyChanged
{
    private readonly IAdbService _adbService;
    private readonly IDeviceManager _deviceManager;
    private readonly ILLMService _llmService;

    private bool _isInitialized;
    private bool _isConnected;
    private bool _isProcessingCommand;
    private string _statusMessage = "Initializing...";
    private string _currentCommand = string.Empty;

    public event PropertyChangedEventHandler? PropertyChanged;

    // Observable collections for UI binding
    public ObservableCollection<ChatMessage> ChatHistory { get; } = new();
    public ObservableCollection<AndroidDevice> Devices { get; } = new();

    // Properties
    public bool IsInitialized
    {
        get => _isInitialized;
        private set
        {
            if (_isInitialized != value)
            {
                _isInitialized = value;
                OnPropertyChanged(nameof(IsInitialized));
            }
        }
    }

    public bool IsConnected
    {
        get => _isConnected;
        private set
        {
            if (_isConnected != value)
            {
                _isConnected = value;
                OnPropertyChanged(nameof(IsConnected));
                OnPropertyChanged(nameof(StatusColor));
            }
        }
    }

    public bool IsProcessingCommand
    {
        get => _isProcessingCommand;
        private set
        {
            if (_isProcessingCommand != value)
            {
                _isProcessingCommand = value;
                OnPropertyChanged(nameof(IsProcessingCommand));
                OnPropertyChanged(nameof(CanSendCommand));
            }
        }
    }

    public string StatusMessage
    {
        get => _statusMessage;
        private set
        {
            if (_statusMessage != value)
            {
                _statusMessage = value;
                OnPropertyChanged(nameof(StatusMessage));
            }
        }
    }

    public string CurrentCommand
    {
        get => _currentCommand;
        set
        {
            if (_currentCommand != value)
            {
                _currentCommand = value;
                OnPropertyChanged(nameof(CurrentCommand));
                OnPropertyChanged(nameof(CanSendCommand));
            }
        }
    }

    public bool CanSendCommand => !IsProcessingCommand && !string.IsNullOrWhiteSpace(CurrentCommand) && IsConnected;
    public string StatusColor => IsConnected ? "Green" : "Orange";
    public AndroidDevice? CurrentDevice => _deviceManager.CurrentDevice;

    public MainViewModel(IAdbService adbService, IDeviceManager deviceManager, ILLMService llmService)
    {
        _adbService = adbService;
        _deviceManager = deviceManager;
        _llmService = llmService;

        // Subscribe to device manager events
        _deviceManager.PropertyChanged += OnDeviceManagerPropertyChanged;
        _deviceManager.DeviceConnected += OnDeviceConnected;
        _deviceManager.DeviceDisconnected += OnDeviceDisconnected;

        // Add welcome message
        AddSystemMessage("🤖 Welcome to AndroMind! Connect your Android device to get started.");
    }

    /// <summary>
    /// Initializes the view model and starts device scanning.
    /// </summary>
    public async Task InitializeAsync()
    {
        try
        {
            StatusMessage = "Checking ADB connection...";
            
            // Check if ADB is available
            var isAdbAvailable = await _adbService.IsAdbAvailableAsync();
            if (!isAdbAvailable)
            {
                StatusMessage = "ADB not found - Please install Android SDK";
                AddErrorMessage("ADB (Android Debug Bridge) is not available. Please install Android SDK platform tools.");
                return;
            }

            StatusMessage = "Scanning for devices...";
            
            // Start device scanning
            await _deviceManager.StartDeviceScanningAsync();
            
            // Check LLM configuration
            if (!_llmService.IsConfigured)
            {
                AddSystemMessage("⚠️ AI provider not configured. Please set your API keys in settings to enable intelligent commands.");
            }
            else
            {
                AddSystemMessage($"🧠 AI provider ready: {_llmService.CurrentProvider}");
            }

            IsInitialized = true;
            UpdateConnectionStatus();
        }
        catch (Exception ex)
        {
            StatusMessage = "Initialization failed";
            AddErrorMessage($"Failed to initialize: {ex.Message}");
        }
    }

    /// <summary>
    /// Sends a command to the connected device.
    /// </summary>
    public async Task SendCommandAsync()
    {
        if (!CanSendCommand) return;

        var command = CurrentCommand;
        CurrentCommand = string.Empty;

        IsProcessingCommand = true;

        try
        {
            // Add user message to chat
            AddUserMessage(command);

            if (!_llmService.IsConfigured)
            {
                AddErrorMessage("AI provider not configured. Please set your API keys to process natural language commands.");
                return;
            }

            // Get current device state
            var deviceState = await _deviceManager.GetDeviceStateAsync();
            
            // Process command with LLM
            AddSystemMessage("🤔 Processing your command...");
            var response = await _llmService.ProcessCommandAsync(command, deviceState);
            
            // Add AI response
            AddBotMessage(response);

            // TODO: Execute the actual device actions based on the response
            
        }
        catch (Exception ex)
        {
            AddErrorMessage($"Failed to process command: {ex.Message}");
        }
        finally
        {
            IsProcessingCommand = false;
        }
    }

    /// <summary>
    /// Sets up the selected device.
    /// </summary>
    public async Task SetupDeviceAsync(AndroidDevice device)
    {
        try
        {
            AddSystemMessage($"🔧 Setting up device: {device.Name}");
            
            var success = await _deviceManager.SetupDeviceAsync(device.DeviceId);
            
            if (success)
            {
                AddSystemMessage($"✅ Device setup complete! {device.Name} is ready for automation.");
                await _deviceManager.SelectDeviceAsync(device.DeviceId);
                UpdateConnectionStatus();
            }
            else
            {
                AddErrorMessage($"❌ Failed to setup device: {device.Name}");
            }
        }
        catch (Exception ex)
        {
            AddErrorMessage($"Setup failed: {ex.Message}");
        }
    }

    /// <summary>
    /// Executes a quick command (predefined commands).
    /// </summary>
    public async Task ExecuteQuickCommandAsync(string command)
    {
        CurrentCommand = command;
        await SendCommandAsync();
    }

    /// <summary>
    /// Refreshes the device list.
    /// </summary>
    public async Task RefreshDevicesAsync()
    {
        await _deviceManager.RefreshDeviceListAsync();
        UpdateConnectionStatus();
    }

    private void OnDeviceManagerPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(_deviceManager.ConnectedDevices))
        {
            // Update devices collection
            Devices.Clear();
            foreach (var device in _deviceManager.ConnectedDevices)
            {
                Devices.Add(device);
            }
            
            UpdateConnectionStatus();
        }
        else if (e.PropertyName == nameof(_deviceManager.CurrentDevice))
        {
            OnPropertyChanged(nameof(CurrentDevice));
            UpdateConnectionStatus();
        }
    }

    private void OnDeviceConnected(object? sender, DeviceEventArgs e)
    {
        AddSystemMessage($"📱 Device connected: {e.Device.Name}");
    }

    private void OnDeviceDisconnected(object? sender, DeviceEventArgs e)
    {
        AddSystemMessage($"📱 Device disconnected: {e.Device.Name}");
    }

    private void UpdateConnectionStatus()
    {
        var connectedDevices = Devices.Count;
        var currentDevice = CurrentDevice;

        if (currentDevice?.IsPortalReady == true)
        {
            IsConnected = true;
            StatusMessage = $"Connected to {currentDevice.Name}";
        }
        else if (connectedDevices > 0)
        {
            IsConnected = false;
            StatusMessage = $"{connectedDevices} device(s) found - Setup required";
        }
        else
        {
            IsConnected = false;
            StatusMessage = "No devices connected";
        }
    }

    private void AddUserMessage(string content)
    {
        ChatHistory.Add(new ChatMessage
        {
            Content = content,
            IsFromUser = true,
            Type = ChatMessageType.Text
        });
    }

    private void AddBotMessage(string content)
    {
        ChatHistory.Add(new ChatMessage
        {
            Content = content,
            IsFromUser = false,
            Type = ChatMessageType.Text
        });
    }

    private void AddSystemMessage(string content)
    {
        ChatHistory.Add(new ChatMessage
        {
            Content = content,
            IsFromUser = false,
            Type = ChatMessageType.System
        });
    }

    private void AddErrorMessage(string content)
    {
        ChatHistory.Add(new ChatMessage
        {
            Content = content,
            IsFromUser = false,
            Type = ChatMessageType.Error
        });
    }

    protected virtual void OnPropertyChanged(string propertyName)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}

/// <summary>
/// Setup wizard view model.
/// </summary>
public class SetupViewModel : INotifyPropertyChanged
{
    // Placeholder for setup wizard functionality
    public event PropertyChangedEventHandler? PropertyChanged;

    protected virtual void OnPropertyChanged(string propertyName)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}