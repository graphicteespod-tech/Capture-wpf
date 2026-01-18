using System.Buffers;

namespace ADBCapture.Core.ImageProcessing;

/// <summary>
/// Manages screenshot history with memory pooling for efficiency.
/// Thread-safe circular buffer implementation.
/// </summary>
public sealed class ScreenshotHistory : IDisposable
{
    private readonly int _maxCount;
    private readonly Queue<ScreenshotEntry> _history = new();
    private readonly object _lock = new();
    private bool _disposed;
    
    public int Count
    {
        get
        {
            lock (_lock) return _history.Count;
        }
    }
    
    public ScreenshotHistory(int maxCount = 20)
    {
        _maxCount = maxCount;
    }
    
    /// <summary>
    /// Adds a screenshot to history.
    /// </summary>
    public void Add(byte[] imageData, int width, int height, string? label = null)
    {
        var entry = new ScreenshotEntry
        {
            Data = imageData,
            Width = width,
            Height = height,
            Timestamp = DateTimeOffset.UtcNow,
            Label = label
        };
        
        lock (_lock)
        {
            // Remove oldest if at capacity
            while (_history.Count >= _maxCount)
            {
                _history.Dequeue();
            }
            
            _history.Enqueue(entry);
        }
    }
    
    /// <summary>
    /// Gets the most recent screenshot.
    /// </summary>
    public ScreenshotEntry? GetLatest()
    {
        lock (_lock)
        {
            return _history.Count > 0 ? _history.ToArray()[^1] : null;
        }
    }
    
    /// <summary>
    /// Gets screenshot at specific index (0 = oldest).
    /// </summary>
    public ScreenshotEntry? GetAt(int index)
    {
        lock (_lock)
        {
            if (index < 0 || index >= _history.Count)
                return null;
            return _history.ToArray()[index];
        }
    }
    
    /// <summary>
    /// Gets all screenshots as array.
    /// </summary>
    public ScreenshotEntry[] GetAll()
    {
        lock (_lock)
        {
            return [.. _history];
        }
    }
    
    /// <summary>
    /// Clears all history.
    /// </summary>
    public void Clear()
    {
        lock (_lock)
        {
            _history.Clear();
        }
    }
    
    /// <summary>
    /// Compares two screenshots from history.
    /// </summary>
    public double CompareScreenshots(int index1, int index2)
    {
        var s1 = GetAt(index1);
        var s2 = GetAt(index2);
        
        if (s1 is null || s2 is null)
            return 0;
        
        if (s1.Value.Width != s2.Value.Width || s1.Value.Height != s2.Value.Height)
            return 0;
        
        return ImageComparer.ComputeSimilarity(
            s1.Value.Data, s2.Value.Data, 
            s1.Value.Width, s1.Value.Height);
    }
    
    public void Dispose()
    {
        if (_disposed) return;
        
        lock (_lock)
        {
            _history.Clear();
            _disposed = true;
        }
    }
}

/// <summary>
/// A single screenshot entry in history.
/// </summary>
public readonly struct ScreenshotEntry
{
    public required byte[] Data { get; init; }
    public required int Width { get; init; }
    public required int Height { get; init; }
    public required DateTimeOffset Timestamp { get; init; }
    public string? Label { get; init; }
    
    public int PixelCount => Width * Height;
    public int ByteSize => Data.Length;
}
