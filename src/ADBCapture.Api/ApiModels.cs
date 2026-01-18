using System.Text.Json.Serialization;
using ADBCapture.Core.Macro;

namespace ADBCapture.Api;

/// <summary>
/// JSON Source Generator for API DTOs - AOT-safe serialization.
/// </summary>
[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(DeviceDto))]
[JsonSerializable(typeof(DeviceDto[]))]
[JsonSerializable(typeof(CaptureResult))]
[JsonSerializable(typeof(TapRequest))]
[JsonSerializable(typeof(SwipeRequest))]
[JsonSerializable(typeof(MacroRecording))]
[JsonSerializable(typeof(ApiResponse))]
[JsonSerializable(typeof(ApiResponse<DeviceDto[]>))]
[JsonSerializable(typeof(ApiResponse<CaptureResult>))]
public partial class ApiJsonContext : JsonSerializerContext { }

/// <summary>Device information DTO.</summary>
public record DeviceDto(string Serial, string Name, string Status, bool IsConnected);

/// <summary>Screen capture result.</summary>
public record CaptureResult(int Width, int Height, int DataSize, string? Base64Data = null);

/// <summary>Tap action request.</summary>
public record TapRequest(int X, int Y);

/// <summary>Swipe action request.</summary>
public record SwipeRequest(int StartX, int StartY, int EndX, int EndY, int DurationMs = 300);

/// <summary>Generic API response wrapper.</summary>
public record ApiResponse(bool Success, string? Message = null, string? Error = null);

/// <summary>Generic API response with data.</summary>
public record ApiResponse<T>(bool Success, T? Data, string? Error = null) : ApiResponse(Success, null, Error);
