using ADBCapture.Api;
using ADBCapture.AdbHandler;
using Microsoft.AspNetCore.Http.Json;

var builder = WebApplication.CreateSlimBuilder(args);

// Configure JSON serialization with Source Generator (AOT-safe)
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.TypeInfoResolverChain.Insert(0, ApiJsonContext.Default);
    options.SerializerOptions.TypeInfoResolverChain.Insert(1, ADBCapture.Core.Macro.MacroJsonContext.Default);
});

// Register services
builder.Services.AddSingleton<AdbClient>();

var app = builder.Build();

// ==================== Device Endpoints ====================

app.MapGet("/api/devices", (AdbClient client) =>
{
    // TODO: Implement real device listing
    var devices = new[]
    {
        new DeviceDto("emulator-5554", "Android Emulator", "device", true),
    };
    
    return Results.Json(new ApiResponse<DeviceDto[]>(true, devices), ApiJsonContext.Default.ApiResponseDeviceDtoArray);
});

app.MapGet("/api/devices/{serial}", (string serial, AdbClient client) =>
{
    // TODO: Get specific device info
    var device = new DeviceDto(serial, "Device", "device", true);
    return Results.Json(device, ApiJsonContext.Default.DeviceDto);
});

// ==================== Capture Endpoints ====================

app.MapPost("/api/capture/{serial}", async (string serial, AdbClient client) =>
{
    // TODO: Implement real capture
    await Task.Delay(100);
    
    var result = new CaptureResult(1080, 1920, 1080 * 1920 * 4);
    return Results.Json(new ApiResponse<CaptureResult>(true, result), ApiJsonContext.Default.ApiResponseCaptureResult);
});

app.MapPost("/api/capture/{serial}/base64", async (string serial, AdbClient client) =>
{
    // TODO: Capture and return base64 encoded image
    await Task.Delay(100);
    
    var result = new CaptureResult(1080, 1920, 100, "iVBORw0KGgo="); // Placeholder
    return Results.Json(new ApiResponse<CaptureResult>(true, result), ApiJsonContext.Default.ApiResponseCaptureResult);
});

// ==================== Action Endpoints ====================

app.MapPost("/api/tap/{serial}", async (string serial, TapRequest request, AdbClient client) =>
{
    // TODO: Execute tap
    await Task.Delay(50);
    
    return Results.Json(new ApiResponse(true, $"Tapped at ({request.X}, {request.Y})"), ApiJsonContext.Default.ApiResponse);
});

app.MapPost("/api/swipe/{serial}", async (string serial, SwipeRequest request, AdbClient client) =>
{
    // TODO: Execute swipe
    await Task.Delay(request.DurationMs);
    
    return Results.Json(new ApiResponse(true, "Swipe executed"), ApiJsonContext.Default.ApiResponse);
});

app.MapPost("/api/text/{serial}", async (string serial, string text, AdbClient client) =>
{
    // TODO: Input text
    await Task.Delay(100);
    
    return Results.Json(new ApiResponse(true, $"Text input: {text}"), ApiJsonContext.Default.ApiResponse);
});

// ==================== Macro Endpoints ====================

app.MapGet("/api/macros", () =>
{
    // TODO: List saved macros
    return Results.Json(new ApiResponse(true, "Macro list"), ApiJsonContext.Default.ApiResponse);
});

app.MapPost("/api/macros/{name}/run", async (string name, string serial, AdbClient client) =>
{
    // TODO: Run macro by name
    await Task.Delay(100);
    
    return Results.Json(new ApiResponse(true, $"Running macro: {name}"), ApiJsonContext.Default.ApiResponse);
});

// Health check
app.MapGet("/health", () => Results.Ok("ADB Capture API is running"));

app.Run();
