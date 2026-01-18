namespace ADBCapture.Core.Macro;

/// <summary>
/// Represents a complete macro recording with metadata and actions.
/// </summary>
public sealed class MacroRecording
{
    /// <summary>Unique identifier for this recording.</summary>
    public required string Id { get; init; }
    
    /// <summary>User-friendly name of the macro.</summary>
    public required string Name { get; set; }
    
    /// <summary>Optional description of what this macro does.</summary>
    public string? Description { get; set; }
    
    /// <summary>When this recording was created (UTC).</summary>
    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.UtcNow;
    
    /// <summary>When this recording was last modified (UTC).</summary>
    public DateTimeOffset ModifiedAt { get; set; } = DateTimeOffset.UtcNow;
    
    /// <summary>Target device serial (optional).</summary>
    public string? DeviceSerial { get; set; }
    
    /// <summary>Screen resolution when recorded.</summary>
    public int ScreenWidth { get; set; }
    
    /// <summary>Screen height when recorded.</summary>
    public int ScreenHeight { get; set; }
    
    /// <summary>List of actions in this recording.</summary>
    public List<MacroAction> Actions { get; init; } = [];
    
    /// <summary>
    /// Calculates total duration of this macro in milliseconds.
    /// </summary>
    public int TotalDurationMs => Actions.Sum(a => a.DelayMs);
    
    /// <summary>
    /// Creates a new macro recording with a generated ID.
    /// </summary>
    public static MacroRecording Create(string name)
        => new()
        {
            Id = Guid.NewGuid().ToString("N"),
            Name = name
        };
}
