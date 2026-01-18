using System.Diagnostics;
using System.Text;

namespace ADBCapture.AdbHandler;

/// <summary>
/// ADB Client implementation using command-line adb.
/// Provides device listing and screen capture functionality.
/// </summary>
public sealed class AdbClient
{
    private const int AdbServerPort = 5037;
    private const string DefaultHost = "127.0.0.1";
    private readonly string _adbPath;
    
    /// <summary>
    /// Creates a new ADB client instance.
    /// </summary>
    /// <param name="adbPath">Path to adb executable. Defaults to "adb" (uses PATH).</param>
    /// <param name="host">ADB server host.</param>
    /// <param name="port">ADB server port.</param>
    public AdbClient(string? adbPath = null, string host = DefaultHost, int port = AdbServerPort)
    {
        _adbPath = adbPath ?? "adb";
        Host = host;
        Port = port;
    }
    
    public string Host { get; }
    public int Port { get; }
    
    /// <summary>
    /// Gets a list of connected devices.
    /// </summary>
    /// <returns>List of device information (serial, status, model name).</returns>
    public async Task<List<DeviceInfo>> GetDevicesAsync(CancellationToken cancellationToken = default)
    {
        var output = await RunAdbCommandAsync("devices -l", cancellationToken);
        var devices = new List<DeviceInfo>();
        
        var lines = output.Split('\n', StringSplitOptions.RemoveEmptyEntries);
        foreach (var line in lines.Skip(1)) // Skip header "List of devices attached"
        {
            var trimmed = line.Trim();
            if (string.IsNullOrEmpty(trimmed)) continue;
            
            // Parse: "emulator-5554          device product:sdk_gphone64_x86_64 model:sdk_gphone64_x86_64 device:emu64x transport_id:1"
            var parts = trimmed.Split([' ', '\t'], StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length >= 2)
            {
                var serial = parts[0];
                var status = parts[1];
                
                // Extract model name if available
                var modelName = "Unknown Device";
                foreach (var part in parts.Skip(2))
                {
                    if (part.StartsWith("model:", StringComparison.OrdinalIgnoreCase))
                    {
                        modelName = part[6..].Replace('_', ' ');
                        break;
                    }
                }
                
                devices.Add(new DeviceInfo(serial, status, modelName));
            }
        }
        
        return devices;
    }
    
    /// <summary>
    /// Captures a screenshot from the specified device.
    /// </summary>
    /// <param name="serial">Device serial number.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>PNG image data.</returns>
    public async Task<byte[]> CaptureScreenAsync(string serial, CancellationToken cancellationToken = default)
    {
        return await RunAdbCommandBinaryAsync($"-s {serial} exec-out screencap -p", cancellationToken);
    }
    
    /// <summary>
    /// Sends a tap event to the device.
    /// </summary>
    public async Task TapAsync(string serial, int x, int y, CancellationToken cancellationToken = default)
    {
        await RunAdbCommandAsync($"-s {serial} shell input tap {x} {y}", cancellationToken);
    }
    
    /// <summary>
    /// Sends a swipe event to the device.
    /// </summary>
    public async Task SwipeAsync(string serial, int x1, int y1, int x2, int y2, int durationMs = 300, CancellationToken cancellationToken = default)
    {
        await RunAdbCommandAsync($"-s {serial} shell input swipe {x1} {y1} {x2} {y2} {durationMs}", cancellationToken);
    }
    
    /// <summary>
    /// Sends text input to the device.
    /// </summary>
    public async Task InputTextAsync(string serial, string text, CancellationToken cancellationToken = default)
    {
        // Escape special characters for shell
        var escaped = text.Replace(" ", "%s").Replace("\"", "\\\"");
        await RunAdbCommandAsync($"-s {serial} shell input text \"{escaped}\"", cancellationToken);
    }
    
    /// <summary>
    /// Sends a key event to the device.
    /// </summary>
    public async Task KeyEventAsync(string serial, int keyCode, CancellationToken cancellationToken = default)
    {
        await RunAdbCommandAsync($"-s {serial} shell input keyevent {keyCode}", cancellationToken);
    }
    
    private async Task<string> RunAdbCommandAsync(string arguments, CancellationToken cancellationToken)
    {
        using var process = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = _adbPath,
                Arguments = arguments,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
                StandardOutputEncoding = Encoding.UTF8
            }
        };
        
        process.Start();
        
        var output = await process.StandardOutput.ReadToEndAsync(cancellationToken);
        await process.WaitForExitAsync(cancellationToken);
        
        return output;
    }
    
    private async Task<byte[]> RunAdbCommandBinaryAsync(string arguments, CancellationToken cancellationToken)
    {
        using var process = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = _adbPath,
                Arguments = arguments,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            }
        };
        
        process.Start();
        
        using var memoryStream = new MemoryStream();
        await process.StandardOutput.BaseStream.CopyToAsync(memoryStream, cancellationToken);
        await process.WaitForExitAsync(cancellationToken);
        
        return memoryStream.ToArray();
    }
}

/// <summary>
/// Represents information about a connected Android device.
/// </summary>
/// <param name="Serial">Device serial number (e.g., "emulator-5554").</param>
/// <param name="Status">Device status ("device", "offline", "unauthorized").</param>
/// <param name="ModelName">Device model name.</param>
public record DeviceInfo(string Serial, string Status, string ModelName);
