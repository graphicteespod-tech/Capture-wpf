namespace ADBCapture.Core.Macro;

/// <summary>
/// Types of macro actions that can be recorded and played back.
/// </summary>
public enum MacroActionType
{
    /// <summary>Single tap at a coordinate</summary>
    Tap,
    
    /// <summary>Long press at a coordinate</summary>
    LongPress,
    
    /// <summary>Swipe from one point to another</summary>
    Swipe,
    
    /// <summary>Wait for specified duration</summary>
    Delay,
    
    /// <summary>Text input action</summary>
    TextInput
}

/// <summary>
/// Represents a single action in a macro recording.
/// Using record struct for immutability and AOT-safe value semantics.
/// </summary>
/// <param name="Type">Type of action</param>
/// <param name="X">X coordinate (for tap/swipe start)</param>
/// <param name="Y">Y coordinate (for tap/swipe start)</param>
/// <param name="EndX">End X coordinate (for swipe)</param>
/// <param name="EndY">End Y coordinate (for swipe)</param>
/// <param name="DelayMs">Delay in milliseconds</param>
/// <param name="Text">Text content (for TextInput)</param>
public readonly record struct MacroAction(
    MacroActionType Type,
    int X,
    int Y,
    int EndX = 0,
    int EndY = 0,
    int DelayMs = 0,
    string? Text = null)
{
    /// <summary>Creates a tap action at specified position.</summary>
    public static MacroAction Tap(int x, int y) => new(MacroActionType.Tap, x, y);
    
    /// <summary>Creates a long press action at specified position.</summary>
    public static MacroAction LongPress(int x, int y, int durationMs = 500) 
        => new(MacroActionType.LongPress, x, y, DelayMs: durationMs);
    
    /// <summary>Creates a swipe action from start to end position.</summary>
    public static MacroAction Swipe(int startX, int startY, int endX, int endY, int durationMs = 300)
        => new(MacroActionType.Swipe, startX, startY, endX, endY, durationMs);
    
    /// <summary>Creates a delay action.</summary>
    public static MacroAction Wait(int delayMs) => new(MacroActionType.Delay, 0, 0, DelayMs: delayMs);
    
    /// <summary>Creates a text input action.</summary>
    public static MacroAction Input(string text) => new(MacroActionType.TextInput, 0, 0, Text: text);
}
