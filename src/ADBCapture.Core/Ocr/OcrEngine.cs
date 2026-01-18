using System.Runtime.InteropServices;

namespace ADBCapture.Core.Ocr;

/// <summary>
/// High-level OCR engine wrapping Tesseract native API.
/// Thread-safe and AOT-compatible.
/// </summary>
public sealed class OcrEngine : IDisposable
{
    private IntPtr _handle;
    private bool _disposed;
    private readonly object _lock = new();
    
    public bool IsInitialized => _handle != IntPtr.Zero;
    
    /// <summary>
    /// Initializes Tesseract with specified language and tessdata path.
    /// </summary>
    /// <param name="tessdataPath">Path to tessdata folder containing .traineddata files</param>
    /// <param name="language">Language code (e.g., "eng", "vie", "eng+vie")</param>
    public bool Initialize(string tessdataPath, string language = "eng")
    {
        lock (_lock)
        {
            if (_handle != IntPtr.Zero)
                return true;
            
            _handle = TesseractNative.TessBaseAPICreate();
            if (_handle == IntPtr.Zero)
                return false;
            
            int result = TesseractNative.TessBaseAPIInit3(_handle, tessdataPath, language);
            if (result != 0)
            {
                TesseractNative.TessBaseAPIDelete(_handle);
                _handle = IntPtr.Zero;
                return false;
            }
            
            // Default to single block mode
            TesseractNative.TessBaseAPISetPageSegMode(_handle, (int)PageSegMode.SingleBlock);
            TesseractNative.TessBaseAPISetSourceResolution(_handle, 96);
            
            return true;
        }
    }
    
    /// <summary>
    /// Recognizes text from RGBA image data.
    /// </summary>
    /// <param name="imageData">Raw RGBA pixel data</param>
    /// <param name="width">Image width in pixels</param>
    /// <param name="height">Image height in pixels</param>
    /// <returns>Recognized text or empty string on failure</returns>
    public string RecognizeText(ReadOnlySpan<byte> imageData, int width, int height)
    {
        if (_handle == IntPtr.Zero || imageData.IsEmpty)
            return string.Empty;
        
        lock (_lock)
        {
            unsafe
            {
                fixed (byte* ptr = imageData)
                {
                    TesseractNative.TessBaseAPISetImage(
                        _handle,
                        (IntPtr)ptr,
                        width,
                        height,
                        bytesPerPixel: 4,    // RGBA
                        bytesPerLine: width * 4);
                    
                    IntPtr textPtr = TesseractNative.TessBaseAPIGetUTF8Text(_handle);
                    if (textPtr == IntPtr.Zero)
                        return string.Empty;
                    
                    string result = Marshal.PtrToStringUTF8(textPtr) ?? string.Empty;
                    TesseractNative.TessDeleteText(textPtr);
                    
                    return result.Trim();
                }
            }
        }
    }
    
    /// <summary>
    /// Recognizes text with Memory<byte> for buffer reuse.
    /// </summary>
    public string RecognizeText(Memory<byte> imageData, int width, int height)
        => RecognizeText(imageData.Span, width, height);
    
    public void SetPageSegMode(PageSegMode mode)
    {
        if (_handle != IntPtr.Zero)
        {
            lock (_lock)
            {
                TesseractNative.TessBaseAPISetPageSegMode(_handle, (int)mode);
            }
        }
    }
    
    public void Dispose()
    {
        if (_disposed) return;
        
        lock (_lock)
        {
            if (_handle != IntPtr.Zero)
            {
                TesseractNative.TessBaseAPIEnd(_handle);
                TesseractNative.TessBaseAPIDelete(_handle);
                _handle = IntPtr.Zero;
            }
            _disposed = true;
        }
    }
}
