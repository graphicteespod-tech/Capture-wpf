using System.Text.Json.Serialization;

namespace ADBCapture.Core.Macro;

/// <summary>
/// JSON serialization context for Macro types.
/// Uses Source Generator for AOT-safe, reflection-free serialization.
/// </summary>
[JsonSourceGenerationOptions(
    WriteIndented = true,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(MacroAction))]
[JsonSerializable(typeof(MacroRecording))]
[JsonSerializable(typeof(List<MacroAction>))]
[JsonSerializable(typeof(List<MacroRecording>))]
public partial class MacroJsonContext : JsonSerializerContext
{
}
