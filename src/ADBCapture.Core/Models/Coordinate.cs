namespace ADBCapture.Core.Models;

/// <summary>
/// Represents a 2D coordinate point for screen interactions.
/// Using record struct for immutability and AOT-safe value semantics.
/// </summary>
/// <param name="X">X coordinate (horizontal position)</param>
/// <param name="Y">Y coordinate (vertical position)</param>
public readonly record struct Coordinate(int X, int Y)
{
    /// <summary>
    /// Origin point (0, 0)
    /// </summary>
    public static Coordinate Origin => new(0, 0);
    
    /// <summary>
    /// Calculates the offset from this coordinate to another.
    /// </summary>
    public Coordinate OffsetTo(Coordinate target) => new(target.X - X, target.Y - Y);
    
    /// <summary>
    /// Adds an offset to this coordinate.
    /// </summary>
    public Coordinate Add(int offsetX, int offsetY) => new(X + offsetX, Y + offsetY);
    
    public override string ToString() => $"({X}, {Y})";
}
