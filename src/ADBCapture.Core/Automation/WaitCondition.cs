namespace ADBCapture.Core.Automation;

/// <summary>
/// Base class for wait conditions in automation.
/// Provides async polling mechanism.
/// </summary>
public abstract class WaitCondition
{
    /// <summary>Default timeout in milliseconds.</summary>
    public int TimeoutMs { get; init; } = 30000;
    
    /// <summary>Polling interval in milliseconds.</summary>
    public int PollIntervalMs { get; init; } = 500;
    
    /// <summary>
    /// Checks if the condition is met.
    /// </summary>
    /// <param name="screenData">Current screen capture (RGBA)</param>
    /// <param name="width">Screen width</param>
    /// <param name="height">Screen height</param>
    /// <returns>True if condition is met</returns>
    public abstract bool Check(ReadOnlySpan<byte> screenData, int width, int height);
    
    /// <summary>
    /// Waits for condition with polling.
    /// </summary>
    /// <param name="captureFunc">Function to capture current screen</param>
    /// <param name="ct">Cancellation token</param>
    /// <returns>True if condition met within timeout, false otherwise</returns>
    public async ValueTask<bool> WaitAsync(
        Func<Task<(byte[] data, int width, int height)>> captureFunc,
        CancellationToken ct = default)
    {
        var deadline = DateTime.UtcNow.AddMilliseconds(TimeoutMs);
        
        while (DateTime.UtcNow < deadline && !ct.IsCancellationRequested)
        {
            var (data, width, height) = await captureFunc();
            
            if (Check(data, width, height))
                return true;
            
            await Task.Delay(PollIntervalMs, ct);
        }
        
        return false;
    }
}

/// <summary>
/// Waits for a template image to appear on screen.
/// </summary>
public sealed class WaitForImage : WaitCondition
{
    private readonly byte[] _template;
    private readonly int _templateWidth;
    private readonly int _templateHeight;
    private readonly double _threshold;
    
    /// <summary>Last match result (if found).</summary>
    public ImageProcessing.MatchResult? LastMatch { get; private set; }
    
    public WaitForImage(
        byte[] templateData, 
        int templateWidth, 
        int templateHeight,
        double threshold = 0.85)
    {
        _template = templateData;
        _templateWidth = templateWidth;
        _templateHeight = templateHeight;
        _threshold = threshold;
    }
    
    public override bool Check(ReadOnlySpan<byte> screenData, int width, int height)
    {
        var result = ImageProcessing.TemplateMatcher.FindTemplate(
            screenData, width, height,
            _template, _templateWidth, _templateHeight,
            _threshold);
        
        LastMatch = result;
        return result.HasValue;
    }
}

/// <summary>
/// Waits for a specific text to appear via OCR.
/// </summary>
public sealed class WaitForText : WaitCondition
{
    private readonly string _expectedText;
    private readonly Ocr.OcrEngine _ocrEngine;
    private readonly bool _contains;
    
    /// <summary>Last OCR result.</summary>
    public string? LastText { get; private set; }
    
    public WaitForText(
        Ocr.OcrEngine ocrEngine,
        string expectedText,
        bool contains = true)
    {
        _ocrEngine = ocrEngine;
        _expectedText = expectedText;
        _contains = contains;
    }
    
    public override bool Check(ReadOnlySpan<byte> screenData, int width, int height)
    {
        LastText = _ocrEngine.RecognizeText(screenData, width, height);
        
        return _contains 
            ? LastText.Contains(_expectedText, StringComparison.OrdinalIgnoreCase)
            : LastText.Equals(_expectedText, StringComparison.OrdinalIgnoreCase);
    }
}

/// <summary>
/// Waits for screen to change (detect loading complete).
/// </summary>
public sealed class WaitForChange : WaitCondition
{
    private byte[]? _previousScreen;
    private int _previousWidth;
    private readonly double _changeThreshold;
    
    public WaitForChange(double changeThreshold = 0.05)
    {
        _changeThreshold = changeThreshold;
    }
    
    public override bool Check(ReadOnlySpan<byte> screenData, int width, int height)
    {
        if (_previousScreen is null)
        {
            _previousScreen = screenData.ToArray();
            _previousWidth = width;
            return false;
        }
        
        double similarity = ImageProcessing.ImageComparer.ComputeSimilarity(
            _previousScreen, screenData, width, height);
        
        // Update previous screen
        screenData.CopyTo(_previousScreen);
        
        // Changed if similarity dropped below threshold
        return similarity < (1.0 - _changeThreshold);
    }
}

/// <summary>
/// Waits for screen to stabilize (stop changing).
/// </summary>
public sealed class WaitForStable : WaitCondition
{
    private byte[]? _previousScreen;
    private int _stableFrames;
    private readonly int _requiredStableFrames;
    private readonly double _stableThreshold;
    
    public WaitForStable(int requiredStableFrames = 3, double stableThreshold = 0.99)
    {
        _requiredStableFrames = requiredStableFrames;
        _stableThreshold = stableThreshold;
    }
    
    public override bool Check(ReadOnlySpan<byte> screenData, int width, int height)
    {
        if (_previousScreen is null)
        {
            _previousScreen = screenData.ToArray();
            return false;
        }
        
        double similarity = ImageProcessing.ImageComparer.ComputeSimilarity(
            _previousScreen, screenData, width, height);
        
        if (similarity >= _stableThreshold)
        {
            _stableFrames++;
        }
        else
        {
            _stableFrames = 0;
            screenData.CopyTo(_previousScreen);
        }
        
        return _stableFrames >= _requiredStableFrames;
    }
}
