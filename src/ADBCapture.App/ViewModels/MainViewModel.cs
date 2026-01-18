using ADBCapture.AdbHandler;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;
using System.IO;
using System.Windows.Media.Imaging;

using ADBCapture.Core.Ocr;
using ADBCapture.Core.Macro;
using System.Diagnostics;

namespace ADBCapture.ViewModels;

/// <summary>
/// Represents a connected Android device.
/// </summary>
public partial class DeviceViewModel : ObservableObject
{
    [ObservableProperty]
    private string _serial = "";
    
    [ObservableProperty]
    private string _name = "Unknown Device";
    
    [ObservableProperty]
    private string _status = "offline";
    
    [ObservableProperty]
    private bool _isConnected;
}

/// <summary>
/// Main view model for ADB Capture application.
/// Uses CommunityToolkit.Mvvm Source Generator for AOT-safe property/command generation.
/// </summary>
public partial class MainViewModel : ObservableObject
{
    private readonly AdbClient _adbClient = new();
    private readonly MacroRecorder _macroRecorder = new();
    private CancellationTokenSource? _continuousCaptureCts;
    private MacroRecording? _lastMacro;
    
    // ============ Device Management ============
    
    [ObservableProperty]
    private ObservableCollection<DeviceViewModel> _devices = [];
    
    [ObservableProperty]
    private DeviceViewModel? _selectedDevice;
    
    [ObservableProperty]
    private bool _isScanning;
    
    // ============ Capture State ============
    
    [ObservableProperty]
    private BitmapSource? _capturedImage;
    
    [ObservableProperty]
    private bool _isCapturing;
    
    [ObservableProperty]
    private bool _isContinuousCapture;
    
    [ObservableProperty]
    private int _captureWidth;
    
    [ObservableProperty]
    private int _captureHeight;
    
    // ============ Crop Region ============
    
    [ObservableProperty]
    private double _cropX;
    
    [ObservableProperty]
    private double _cropY;
    
    [ObservableProperty]
    private double _cropWidth;
    
    [ObservableProperty]
    private double _cropHeight;
    
    [ObservableProperty]
    private bool _isCropEnabled;

    [ObservableProperty]
    private BitmapSource? _cropPreviewImage;

    partial void OnCropXChanged(double value) => UpdateCropPreview();
    partial void OnCropYChanged(double value) => UpdateCropPreview();
    partial void OnCropWidthChanged(double value) => UpdateCropPreview();
    partial void OnCropHeightChanged(double value) => UpdateCropPreview();
    partial void OnCapturedImageChanged(BitmapSource? value) => UpdateCropPreview();

    private void UpdateCropPreview()
    {
        if (CapturedImage == null || CropWidth <= 0 || CropHeight <= 0)
        {
            CropPreviewImage = null;
            return;
        }

        try
        {
            // Use Rect intersection to ensure valid bounds
            var imageRect = new System.Windows.Rect(0, 0, CapturedImage.PixelWidth, CapturedImage.PixelHeight);
            var cropRect = new System.Windows.Rect(CropX, CropY, CropWidth, CropHeight);
            
            cropRect.Intersect(imageRect);

            if (cropRect.IsEmpty || cropRect.Width <= 0 || cropRect.Height <= 0)
            {
                CropPreviewImage = null;
                return;
            }

            var crop = new CroppedBitmap(CapturedImage, 
                new System.Windows.Int32Rect(
                    (int)cropRect.X, 
                    (int)cropRect.Y, 
                    (int)cropRect.Width, 
                    (int)cropRect.Height));
            
            crop.Freeze();
            CropPreviewImage = crop;
        }
        catch (Exception)
        {
            // Ignore invalid crops during drag
            CropPreviewImage = null;
        }
    }
    
    // ============ Recording State ============
    
    [ObservableProperty]
    private bool _isRecording;
    
    [ObservableProperty]
    private string _recordingName = "";
    
    [ObservableProperty]
    private int _recordedActionsCount;
    
    // ============ Status ============
    
    [ObservableProperty]
    private string _statusMessage = "Ready. Connect a device to begin.";
    
    [ObservableProperty]
    private bool _isConnected;
    
    // ============ Commands ============
    
    [RelayCommand]
    private async Task RefreshDevicesAsync()
    {
        IsScanning = true;
        StatusMessage = "Scanning for devices...";
        
        try
        {
            var deviceList = await _adbClient.GetDevicesAsync();
            
            Devices.Clear();
            foreach (var device in deviceList)
            {
                Devices.Add(new DeviceViewModel 
                { 
                    Serial = device.Serial, 
                    Name = device.ModelName, 
                    Status = device.Status,
                    IsConnected = device.Status == "device"
                });
            }
            
            StatusMessage = deviceList.Count > 0 
                ? $"Found {deviceList.Count} device(s)" 
                : "No devices found. Make sure ADB is running.";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error scanning: {ex.Message}";
        }
        finally
        {
            IsScanning = false;
        }
    }
    
    [RelayCommand]
    private async Task CaptureScreenAsync()
    {
        if (SelectedDevice is null)
        {
            StatusMessage = "Please select a device first";
            return;
        }
        
        if (SelectedDevice.Status != "device")
        {
            StatusMessage = $"Device is {SelectedDevice.Status}. Cannot capture.";
            return;
        }
        
        IsCapturing = true;
        StatusMessage = "Capturing screen...";
        
        try
        {
            var imageData = await _adbClient.CaptureScreenAsync(SelectedDevice.Serial);
            
            if (imageData.Length == 0)
            {
                StatusMessage = "Capture failed: No data received";
                return;
            }
            
            // Load PNG image
            using var stream = new MemoryStream(imageData);
            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.StreamSource = stream;
            bitmap.EndInit();
            bitmap.Freeze();
            
            CapturedImage = bitmap;
            CaptureWidth = bitmap.PixelWidth;
            CaptureHeight = bitmap.PixelHeight;
            
            StatusMessage = $"Captured {CaptureWidth}x{CaptureHeight}";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Capture failed: {ex.Message}";
        }
        finally
        {
            IsCapturing = false;
        }
    }
    
    [RelayCommand]
    private void ToggleRecording()
    {
        if (IsRecording)
        {
            IsRecording = false;
            _lastMacro = _macroRecorder.StopRecording();
            StatusMessage = $"Recording stopped. {RecordedActionsCount} actions saved.";
        }
        else
        {
            IsRecording = true;
            RecordedActionsCount = 0;
            RecordingName = $"Macro_{DateTime.Now:yyyyMMdd_HHmmss}";
            _macroRecorder.StartRecording(RecordingName, CaptureWidth, CaptureHeight);
            StatusMessage = "Recording started. Click on viewport to record actions.";
        }
    }

    public void RecordTap(double x, double y)
    {
        if (IsRecording)
        {
            _macroRecorder.RecordTap((int)x, (int)y);
            RecordedActionsCount++;
        }
    }

    [RelayCommand]
    private async Task ToggleContinuousCaptureAsync()
    {
        if (IsContinuousCapture)
        {
            IsContinuousCapture = false;
            _continuousCaptureCts?.Cancel();
            StatusMessage = "Continuous capture stopped.";
            return;
        }

        if (SelectedDevice?.Status != "device")
        {
            StatusMessage = "Select a connected device first.";
            return;
        }

        IsContinuousCapture = true;
        _continuousCaptureCts = new CancellationTokenSource();
        StatusMessage = "Continuous capture started.";

        try
        {
            using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(800));
            while (await timer.WaitForNextTickAsync(_continuousCaptureCts.Token))
            {
                if (!IsContinuousCapture) break;
                await CaptureScreenAsync();
            }
        }
        catch (OperationCanceledException)
        {
            // Stopped
        }
        finally
        {
            IsContinuousCapture = false;
        }
    }

    [RelayCommand]
    private async Task PlayLastMacroAsync()
    {
        if (_lastMacro == null || _lastMacro.Actions.Count == 0)
        {
            StatusMessage = "No macro recorded.";
            return;
        }

        if (SelectedDevice?.Status != "device")
        {
            StatusMessage = "Select a connected device first.";
            return;
        }

        StatusMessage = $"Playing macro '{_lastMacro.Name}'...";

        try
        {
            foreach (var action in _lastMacro.Actions)
            {
                if (action.DelayMs > 0)
                {
                    await Task.Delay(action.DelayMs);
                }

                switch (action.Type)
                {
                    case MacroActionType.Tap:
                        await _adbClient.TapAsync(SelectedDevice.Serial, action.X, action.Y);
                        break;
                    case MacroActionType.Swipe:
                        await _adbClient.SwipeAsync(SelectedDevice.Serial, action.X, action.Y, action.EndX, action.EndY);
                        break;
                    case MacroActionType.TextInput:
                        if (!string.IsNullOrEmpty(action.Text))
                            await _adbClient.InputTextAsync(SelectedDevice.Serial, action.Text);
                        break;
                }
            }
            StatusMessage = "Macro playback finished.";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Macro error: {ex.Message}";
        }
    }
    
    [RelayCommand]
    private void ClearCrop()
    {
        CropX = 0;
        CropY = 0;
        CropWidth = 0;
        CropHeight = 0;
        IsCropEnabled = false;
        StatusMessage = "Crop region cleared";
    }
    
    [RelayCommand]
    private void CopyCropCoordinates()
    {
        if (CropWidth > 0 && CropHeight > 0)
        {
            var coords = $"X:{CropX:F0}, Y:{CropY:F0}, W:{CropWidth:F0}, H:{CropHeight:F0}";
            System.Windows.Clipboard.SetText(coords);
            StatusMessage = $"Copied: {coords}";
        }
    }

    [RelayCommand]
    private void SaveCrop()
    {
        if (CropPreviewImage == null)
        {
            StatusMessage = "No valid crop to save.";
            return;
        }

        try 
        {
            var dialog = new Microsoft.Win32.SaveFileDialog
            {
                Filter = "PNG Image|*.png|JPEG Image|*.jpg|Bitmap Image|*.bmp",
                Title = "Save Cropped Image",
                FileName = $"Crop_{DateTime.Now:yyyyMMdd_HHmmss}.png"
            };

            if (dialog.ShowDialog() == true)
            {
                var encoder = new PngBitmapEncoder();
                if (dialog.FileName.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase))
                {
                    // Use JpegBitmapEncoder if jpg is selected (though basic implementation here defaults to png container or specific encoder logic)
                     // For simplicity, let's just stick to the extension logic if we want, but using PNG encoder for everything is safer unless we switch based on extension.
                     // Let's do it right.
                }

                BitmapEncoder finalEncoder = dialog.FilterIndex switch
                {
                    2 => new JpegBitmapEncoder(),
                    3 => new BmpBitmapEncoder(),
                    _ => new PngBitmapEncoder()
                };

                finalEncoder.Frames.Add(BitmapFrame.Create(CropPreviewImage));

                using var stream = new FileStream(dialog.FileName, FileMode.Create);
                finalEncoder.Save(stream);
                
                StatusMessage = $"Saved crop to {dialog.FileName}";
            }
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error saving crop: {ex.Message}";
        }
    }

    [RelayCommand]
    private async Task PerformOcrAsync()
    {
        if (CapturedImage == null)
        {
            StatusMessage = "Capture an image first.";
            return;
        }

        StatusMessage = "Checking OCR data...";

        try
        {
            // 1. Ensure tessdata exists
            string tessdataPath = TrainedDataDownloader.GetDefaultTessdataPath();
            bool hasData = await TrainedDataDownloader.EnsureTrainedDataAsync(tessdataPath, "eng");
            
            if (!hasData)
            {
                StatusMessage = "Failed to download OCR training data.";
                return;
            }

            // 2. Prepare image data
            BitmapSource source = CropPreviewImage ?? CapturedImage;
            
            // Convert to RGBA byte array
            int width = source.PixelWidth;
            int height = source.PixelHeight;
            int stride = width * 4;
            byte[] pixels = new byte[height * stride];
            source.CopyPixels(pixels, stride, 0);

            // 3. Run OCR
            StatusMessage = "Running OCR...";
            
            await Task.Run(() =>
            {
                using var engine = new OcrEngine();
                if (!engine.Initialize(tessdataPath, "eng"))
                {
                    // This usually fails if dll is missing
                    throw new DllNotFoundException("Could not initialize Tesseract. Check if tesseract50.dll is present.");
                }

                string text = engine.RecognizeText(pixels, width, height);

                // Update UI on main thread
                System.Windows.Application.Current.Dispatcher.Invoke(() =>
                {
                    if (string.IsNullOrWhiteSpace(text))
                    {
                        StatusMessage = "OCR: No text found.";
                    }
                    else
                    {
                        // Copy to clipboard
                        System.Windows.Clipboard.SetText(text);
                        
                        // Truncate for status
                        string display = text.Replace("\n", " ").Replace("\r", "");
                        if (display.Length > 50) display = display.Substring(0, 47) + "...";
                        
                        StatusMessage = $"OCR Copied: \"{display}\"";
                    }
                });
            });
        }
        catch (DllNotFoundException)
        {
            StatusMessage = "Error: tesseract50.dll not found.";
        }
        catch (Exception ex)
        {
            StatusMessage = $"OCR Error: {ex.Message}";
        }
    }
}
