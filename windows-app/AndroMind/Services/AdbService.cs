using System.Diagnostics;
using System.Text.Json;

namespace AndroMind.Services;

/// <summary>
/// Interface for ADB (Android Debug Bridge) operations.
/// </summary>
public interface IAdbService
{
    Task<bool> IsAdbAvailableAsync();
    Task<IEnumerable<string>> GetConnectedDevicesAsync();
    Task<bool> IsDeviceConnectedAsync(string deviceId);
    Task<string> ExecuteCommandAsync(string command, string? deviceId = null);
    Task<bool> InstallApkAsync(string apkPath, string? deviceId = null);
    Task<bool> TestPortalConnectionAsync(string? deviceId = null);
    Task<T?> QueryPortalAsync<T>(string endpoint, string? deviceId = null);
    Task<bool> SendPortalCommandAsync(string endpoint, Dictionary<string, object> parameters, string? deviceId = null);
}

/// <summary>
/// Service for managing ADB operations and communication with Android devices.
/// </summary>
public class AdbService : IAdbService
{
    private const string PORTAL_PACKAGE = "com.andromind.portal";
    private const string PORTAL_AUTHORITY = "com.andromind.portal";
    
    /// <summary>
    /// Checks if ADB is available and accessible.
    /// </summary>
    public async Task<bool> IsAdbAvailableAsync()
    {
        try
        {
            var result = await ExecuteAdbCommandAsync("version");
            return !string.IsNullOrEmpty(result) && result.Contains("Android Debug Bridge");
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Gets list of connected Android devices.
    /// </summary>
    public async Task<IEnumerable<string>> GetConnectedDevicesAsync()
    {
        try
        {
            var result = await ExecuteAdbCommandAsync("devices");
            var lines = result.Split('\n', StringSplitOptions.RemoveEmptyEntries);
            
            return lines
                .Skip(1) // Skip "List of devices attached" header
                .Where(line => line.Contains("device") && !line.Contains("offline"))
                .Select(line => line.Split('\t')[0])
                .Where(deviceId => !string.IsNullOrWhiteSpace(deviceId));
        }
        catch
        {
            return Array.Empty<string>();
        }
    }

    /// <summary>
    /// Checks if a specific device is connected.
    /// </summary>
    public async Task<bool> IsDeviceConnectedAsync(string deviceId)
    {
        var connectedDevices = await GetConnectedDevicesAsync();
        return connectedDevices.Contains(deviceId);
    }

    /// <summary>
    /// Executes a generic ADB command.
    /// </summary>
    public async Task<string> ExecuteCommandAsync(string command, string? deviceId = null)
    {
        var fullCommand = string.IsNullOrEmpty(deviceId) 
            ? command 
            : $"-s {deviceId} {command}";
            
        return await ExecuteAdbCommandAsync(fullCommand);
    }

    /// <summary>
    /// Installs an APK file to the specified device.
    /// </summary>
    public async Task<bool> InstallApkAsync(string apkPath, string? deviceId = null)
    {
        try
        {
            if (!File.Exists(apkPath))
            {
                throw new FileNotFoundException($"APK file not found: {apkPath}");
            }

            var command = $"install -r \"{apkPath}\"";
            var result = await ExecuteCommandAsync(command, deviceId);
            
            return result.Contains("Success") || result.Contains("INSTALL_SUCCEEDED");
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Tests connection to the AndroMind Portal app.
    /// </summary>
    public async Task<bool> TestPortalConnectionAsync(string? deviceId = null)
    {
        try
        {
            var result = await QueryPortalAsync<Dictionary<string, object>>("ping", deviceId);
            return result?.ContainsKey("status") == true && 
                   result["status"]?.ToString() == "success";
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Queries the Portal app and returns typed response.
    /// </summary>
    public async Task<T?> QueryPortalAsync<T>(string endpoint, string? deviceId = null)
    {
        try
        {
            var command = $"shell content query --uri content://{PORTAL_AUTHORITY}/{endpoint}";
            var result = await ExecuteCommandAsync(command, deviceId);
            
            if (string.IsNullOrEmpty(result))
                return default;

            // Parse the content provider response
            var jsonStart = result.IndexOf('{');
            if (jsonStart == -1)
                return default;

            var json = result.Substring(jsonStart);
            return JsonSerializer.Deserialize<T>(json);
        }
        catch
        {
            return default;
        }
    }

    /// <summary>
    /// Sends a command to the Portal app.
    /// </summary>
    public async Task<bool> SendPortalCommandAsync(string endpoint, Dictionary<string, object> parameters, string? deviceId = null)
    {
        try
        {
            var bindParams = string.Join(" ", parameters.Select(p => $"--bind {p.Key}:s:\"{p.Value}\""));
            var command = $"shell content insert --uri content://{PORTAL_AUTHORITY}/{endpoint} {bindParams}";
            
            var result = await ExecuteCommandAsync(command, deviceId);
            return !string.IsNullOrEmpty(result);
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Executes an ADB command and returns the output.
    /// </summary>
    private async Task<string> ExecuteAdbCommandAsync(string arguments)
    {
        using var process = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = "adb",
                Arguments = arguments,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            }
        };

        process.Start();
        
        var output = await process.StandardOutput.ReadToEndAsync();
        var error = await process.StandardError.ReadToEndAsync();
        
        await process.WaitForExitAsync();

        if (process.ExitCode != 0 && !string.IsNullOrEmpty(error))
        {
            throw new InvalidOperationException($"ADB command failed: {error}");
        }

        return output;
    }
}