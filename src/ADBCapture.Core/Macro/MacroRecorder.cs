using System.Diagnostics;
using System.Text.Json;

namespace ADBCapture.Core.Macro;

/// <summary>
/// Records user actions as a macro for playback.
/// Thread-safe recording operations.
/// </summary>
public sealed class MacroRecorder
{
    private MacroRecording? _currentRecording;
    private readonly Stopwatch _stopwatch = new();
    private readonly object _lock = new();
    private int _lastActionTimeMs;
    
    /// <summary>Whether recording is currently active.</summary>
    public bool IsRecording => _currentRecording is not null && _stopwatch.IsRunning;
    
    /// <summary>Current recording in progress (null if not recording).</summary>
    public MacroRecording? CurrentRecording => _currentRecording;
    
    /// <summary>
    /// Starts a new recording session.
    /// </summary>
    /// <param name="name">Name for the new recording</param>
    /// <param name="screenWidth">Screen width for scaling</param>
    /// <param name="screenHeight">Screen height for scaling</param>
    public void StartRecording(string name, int screenWidth = 0, int screenHeight = 0)
    {
        lock (_lock)
        {
            _currentRecording = MacroRecording.Create(name);
            _currentRecording.ScreenWidth = screenWidth;
            _currentRecording.ScreenHeight = screenHeight;
            _lastActionTimeMs = 0;
            _stopwatch.Restart();
        }
    }
    
    /// <summary>
    /// Adds an action to the current recording.
    /// Automatically calculates delay since last action.
    /// </summary>
    public void AddAction(MacroAction action)
    {
        lock (_lock)
        {
            if (_currentRecording is null || !_stopwatch.IsRunning)
                return;
            
            int currentTimeMs = (int)_stopwatch.ElapsedMilliseconds;
            int delay = currentTimeMs - _lastActionTimeMs;
            
            // Add delay action if significant time passed (>50ms)
            if (delay > 50)
            {
                _currentRecording.Actions.Add(MacroAction.Wait(delay));
            }
            
            _currentRecording.Actions.Add(action);
            _lastActionTimeMs = currentTimeMs;
        }
    }
    
    /// <summary>
    /// Records a tap action at the specified coordinates.
    /// </summary>
    public void RecordTap(int x, int y) => AddAction(MacroAction.Tap(x, y));
    
    /// <summary>
    /// Records a swipe action.
    /// </summary>
    public void RecordSwipe(int startX, int startY, int endX, int endY, int durationMs = 300)
        => AddAction(MacroAction.Swipe(startX, startY, endX, endY, durationMs));
    
    /// <summary>
    /// Stops recording and returns the completed recording.
    /// </summary>
    public MacroRecording? StopRecording()
    {
        lock (_lock)
        {
            _stopwatch.Stop();
            var recording = _currentRecording;
            
            if (recording is not null)
            {
                recording.ModifiedAt = DateTimeOffset.UtcNow;
            }
            
            _currentRecording = null;
            return recording;
        }
    }
    
    /// <summary>
    /// Saves a recording to a JSON file using AOT-safe serialization.
    /// </summary>
    public static async Task SaveAsync(MacroRecording recording, string filePath, CancellationToken ct = default)
    {
        await using var stream = File.Create(filePath);
        await JsonSerializer.SerializeAsync(stream, recording, MacroJsonContext.Default.MacroRecording, ct);
    }
    
    /// <summary>
    /// Loads a recording from a JSON file using AOT-safe deserialization.
    /// </summary>
    public static async Task<MacroRecording?> LoadAsync(string filePath, CancellationToken ct = default)
    {
        if (!File.Exists(filePath))
            return null;
        
        await using var stream = File.OpenRead(filePath);
        return await JsonSerializer.DeserializeAsync(stream, MacroJsonContext.Default.MacroRecording, ct);
    }
}
