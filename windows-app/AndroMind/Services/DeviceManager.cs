using System.ComponentModel;
using AndroMind.Models;

namespace AndroMind.Services;

/// <summary>
/// Interface for managing Android device connections and state.
/// </summary>
public interface IDeviceManager : INotifyPropertyChanged, IDisposable
{
    event EventHandler<DeviceEventArgs>? DeviceConnected;
    event EventHandler<DeviceEventArgs>? DeviceDisconnected;
    event EventHandler<DeviceStateChangedEventArgs>? DeviceStateChanged;

    IReadOnlyList<AndroidDevice> ConnectedDevices { get; }
    AndroidDevice? CurrentDevice { get; }
    bool IsScanning { get; }

    Task StartDeviceScanningAsync();
    Task StopDeviceScanningAsync();
    Task<bool> SelectDeviceAsync(string deviceId);
    Task<bool> SetupDeviceAsync(string deviceId);
    Task<DeviceState> GetDeviceStateAsync(string? deviceId = null);
    Task RefreshDeviceListAsync();
}

/// <summary>
/// Service for managing Android device connections and monitoring.
/// </summary>
public class DeviceManager : IDeviceManager, IDisposable
{
    private readonly IAdbService _adbService;
    private readonly List<AndroidDevice> _connectedDevices = new();
    private readonly System.Threading.Timer _scanTimer;
    private AndroidDevice? _currentDevice;
    private bool _isScanning;
    private bool _disposed;

    public event PropertyChangedEventHandler? PropertyChanged;
    public event EventHandler<DeviceEventArgs>? DeviceConnected;
    public event EventHandler<DeviceEventArgs>? DeviceDisconnected;
    public event EventHandler<DeviceStateChangedEventArgs>? DeviceStateChanged;

    public IReadOnlyList<AndroidDevice> ConnectedDevices => _connectedDevices.AsReadOnly();
    public AndroidDevice? CurrentDevice 
    { 
        get => _currentDevice;
        private set
        {
            if (_currentDevice != value)
            {
                _currentDevice = value;
                OnPropertyChanged(nameof(CurrentDevice));
            }
        }
    }

    public bool IsScanning 
    { 
        get => _isScanning;
        private set
        {
            if (_isScanning != value)
            {
                _isScanning = value;
                OnPropertyChanged(nameof(IsScanning));
            }
        }
    }

    public DeviceManager(IAdbService adbService)
    {
        _adbService = adbService;
        _scanTimer = new System.Threading.Timer(ScanForDevices, null, Timeout.Infinite, Timeout.Infinite);
    }

    /// <summary>
    /// Starts continuous device scanning.
    /// </summary>
    public async Task StartDeviceScanningAsync()
    {
        if (IsScanning) return;

        IsScanning = true;
        await RefreshDeviceListAsync();
        
        // Start periodic scanning every 3 seconds
        _scanTimer.Change(TimeSpan.FromSeconds(3), TimeSpan.FromSeconds(3));
    }

    /// <summary>
    /// Stops device scanning.
    /// </summary>
    public async Task StopDeviceScanningAsync()
    {
        if (!IsScanning) return;

        IsScanning = false;
        _scanTimer.Change(Timeout.Infinite, Timeout.Infinite);
        await Task.CompletedTask;
    }

    /// <summary>
    /// Selects a device as the current active device.
    /// </summary>
    public async Task<bool> SelectDeviceAsync(string deviceId)
    {
        var device = _connectedDevices.FirstOrDefault(d => d.DeviceId == deviceId);
        if (device == null) return false;

        // Test portal connection
        var isPortalReady = await _adbService.TestPortalConnectionAsync(deviceId);
        device.IsPortalReady = isPortalReady;

        CurrentDevice = device;
        return true;
    }

    /// <summary>
    /// Sets up a device by installing the Portal APK and configuring it.
    /// </summary>
    public async Task<bool> SetupDeviceAsync(string deviceId)
    {
        try
        {
            var device = _connectedDevices.FirstOrDefault(d => d.DeviceId == deviceId);
            if (device == null) return false;

            device.SetupStatus = DeviceSetupStatus.Installing;

            // Get embedded APK path
            var apkPath = GetEmbeddedApkPath();
            if (string.IsNullOrEmpty(apkPath)) return false;

            // Install APK
            var installSuccess = await _adbService.InstallApkAsync(apkPath, deviceId);
            if (!installSuccess)
            {
                device.SetupStatus = DeviceSetupStatus.Failed;
                return false;
            }

            device.SetupStatus = DeviceSetupStatus.WaitingForAccessibility;

            // Wait for user to enable accessibility service (we'll check periodically)
            for (int i = 0; i < 30; i++) // Wait up to 30 seconds
            {
                await Task.Delay(1000);
                var isReady = await _adbService.TestPortalConnectionAsync(deviceId);
                if (isReady)
                {
                    device.IsPortalReady = true;
                    device.SetupStatus = DeviceSetupStatus.Complete;
                    return true;
                }
            }

            device.SetupStatus = DeviceSetupStatus.Failed;
            return false;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Gets the current state of a device.
    /// </summary>
    public async Task<DeviceState> GetDeviceStateAsync(string? deviceId = null)
    {
        deviceId ??= CurrentDevice?.DeviceId;
        if (string.IsNullOrEmpty(deviceId))
            return new DeviceState { IsConnected = false };

        try
        {
            var stateData = await _adbService.QueryPortalAsync<Dictionary<string, object>>("state", deviceId);
            
            return new DeviceState
            {
                IsConnected = true,
                IsPortalReady = stateData != null,
                LastUpdated = DateTime.Now,
                RawState = stateData
            };
        }
        catch
        {
            return new DeviceState { IsConnected = false };
        }
    }

    /// <summary>
    /// Refreshes the list of connected devices.
    /// </summary>
    public async Task RefreshDeviceListAsync()
    {
        try
        {
            var deviceIds = await _adbService.GetConnectedDevicesAsync();
            var currentDeviceIds = _connectedDevices.Select(d => d.DeviceId).ToHashSet();

            // Add new devices
            foreach (var deviceId in deviceIds)
            {
                if (!currentDeviceIds.Contains(deviceId))
                {
                    var device = new AndroidDevice
                    {
                        DeviceId = deviceId,
                        Name = await GetDeviceNameAsync(deviceId),
                        IsConnected = true,
                        ConnectedAt = DateTime.Now
                    };

                    // Check if portal is already installed and ready
                    device.IsPortalReady = await _adbService.TestPortalConnectionAsync(deviceId);
                    device.SetupStatus = device.IsPortalReady ? DeviceSetupStatus.Complete : DeviceSetupStatus.NotStarted;

                    _connectedDevices.Add(device);
                    DeviceConnected?.Invoke(this, new DeviceEventArgs(device));
                }
            }

            // Remove disconnected devices
            var disconnectedDevices = _connectedDevices.Where(d => !deviceIds.Contains(d.DeviceId)).ToList();
            foreach (var device in disconnectedDevices)
            {
                _connectedDevices.Remove(device);
                if (CurrentDevice?.DeviceId == device.DeviceId)
                {
                    CurrentDevice = null;
                }
                DeviceDisconnected?.Invoke(this, new DeviceEventArgs(device));
            }

            OnPropertyChanged(nameof(ConnectedDevices));
        }
        catch
        {
            // Silently handle scan failures
        }
    }

    private async void ScanForDevices(object? state)
    {
        if (_disposed) return;
        await RefreshDeviceListAsync();
    }

    private async Task<string> GetDeviceNameAsync(string deviceId)
    {
        try
        {
            var model = await _adbService.ExecuteCommandAsync("shell getprop ro.product.model", deviceId);
            var manufacturer = await _adbService.ExecuteCommandAsync("shell getprop ro.product.manufacturer", deviceId);
            
            return $"{manufacturer?.Trim()} {model?.Trim()}".Trim();
        }
        catch
        {
            return deviceId;
        }
    }

    private string? GetEmbeddedApkPath()
    {
        // In a real implementation, this would extract the embedded APK to a temp location
        // For now, return the expected path
        var assetsPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Assets", "andromind-portal.apk");
        return File.Exists(assetsPath) ? assetsPath : null;
    }

    protected virtual void OnPropertyChanged(string propertyName)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    public void Dispose()
    {
        if (_disposed) return;
        
        _disposed = true;
        _scanTimer?.Dispose();
        _ = StopDeviceScanningAsync();
    }
}