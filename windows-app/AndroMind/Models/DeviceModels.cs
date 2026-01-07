using System.ComponentModel;

namespace AndroMind.Models;

/// <summary>
/// Represents an Android device connected to the system.
/// </summary>
public class AndroidDevice : INotifyPropertyChanged
{
    private bool _isConnected;
    private bool _isPortalReady;
    private DeviceSetupStatus _setupStatus;

    public string DeviceId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public DateTime ConnectedAt { get; set; }

    public bool IsConnected
    {
        get => _isConnected;
        set
        {
            if (_isConnected != value)
            {
                _isConnected = value;
                OnPropertyChanged(nameof(IsConnected));
            }
        }
    }

    public bool IsPortalReady
    {
        get => _isPortalReady;
        set
        {
            if (_isPortalReady != value)
            {
                _isPortalReady = value;
                OnPropertyChanged(nameof(IsPortalReady));
            }
        }
    }

    public DeviceSetupStatus SetupStatus
    {
        get => _setupStatus;
        set
        {
            if (_setupStatus != value)
            {
                _setupStatus = value;
                OnPropertyChanged(nameof(SetupStatus));
            }
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    protected virtual void OnPropertyChanged(string propertyName)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    public override string ToString() => $"{Name} ({DeviceId})";
}

/// <summary>
/// Represents the current state of an Android device.
/// </summary>
public class DeviceState
{
    public bool IsConnected { get; set; }
    public bool IsPortalReady { get; set; }
    public DateTime LastUpdated { get; set; }
    public Dictionary<string, object>? RawState { get; set; }
    public string? CurrentApp { get; set; }
    public string? CurrentActivity { get; set; }
    public List<UIElement>? UIElements { get; set; }
}

/// <summary>
/// Represents a UI element on the Android screen.
/// </summary>
public class UIElement
{
    public string Id { get; set; } = string.Empty;
    public string Text { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public Rectangle Bounds { get; set; }
    public bool IsClickable { get; set; }
    public bool IsEditable { get; set; }
    public bool IsScrollable { get; set; }
    public string ElementType { get; set; } = string.Empty;
}

/// <summary>
/// Represents a rectangle for UI element bounds.
/// </summary>
public struct Rectangle
{
    public int X { get; set; }
    public int Y { get; set; }
    public int Width { get; set; }
    public int Height { get; set; }

    public Rectangle(int x, int y, int width, int height)
    {
        X = x;
        Y = y;
        Width = width;
        Height = height;
    }
}

/// <summary>
/// Represents an action plan for achieving a goal.
/// </summary>
public class ActionPlan
{
    public string Goal { get; set; } = string.Empty;
    public List<ActionStep> Steps { get; set; } = new();
    public TimeSpan EstimatedDuration { get; set; }
    public double Confidence { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}

/// <summary>
/// Represents a single step in an action plan.
/// </summary>
public class ActionStep
{
    public int Id { get; set; }
    public string Action { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public Dictionary<string, object> Parameters { get; set; } = new();
    public bool IsCompleted { get; set; }
    public DateTime? CompletedAt { get; set; }
    public string? Result { get; set; }
}

/// <summary>
/// Setup status of a device.
/// </summary>
public enum DeviceSetupStatus
{
    NotStarted,
    Installing,
    WaitingForAccessibility,
    Complete,
    Failed
}

/// <summary>
/// Event arguments for device-related events.
/// </summary>
public class DeviceEventArgs : EventArgs
{
    public AndroidDevice Device { get; }

    public DeviceEventArgs(AndroidDevice device)
    {
        Device = device;
    }
}

/// <summary>
/// Event arguments for device state changes.
/// </summary>
public class DeviceStateChangedEventArgs : EventArgs
{
    public string DeviceId { get; }
    public DeviceState NewState { get; }
    public DeviceState? PreviousState { get; }

    public DeviceStateChangedEventArgs(string deviceId, DeviceState newState, DeviceState? previousState = null)
    {
        DeviceId = deviceId;
        NewState = newState;
        PreviousState = previousState;
    }
}