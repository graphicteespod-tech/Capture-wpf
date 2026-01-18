using System.Runtime.InteropServices;

namespace ADBCapture.Core.Ocr;

/// <summary>
/// AOT-safe P/Invoke bindings for Tesseract OCR native library.
/// Uses LibraryImport (Source Generator) instead of DllImport (reflection-based).
/// </summary>
internal static partial class TesseractNative
{
    private const string TesseractDll = "tesseract50";
    
    // ============ API Lifecycle ============
    
    [LibraryImport(TesseractDll, EntryPoint = "TessBaseAPICreate")]
    internal static partial IntPtr TessBaseAPICreate();
    
    [LibraryImport(TesseractDll, EntryPoint = "TessBaseAPIDelete")]
    internal static partial void TessBaseAPIDelete(IntPtr handle);
    
    [LibraryImport(TesseractDll, EntryPoint = "TessBaseAPIInit3")]
    internal static partial int TessBaseAPIInit3(
        IntPtr handle,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string datapath,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string language);
    
    [LibraryImport(TesseractDll, EntryPoint = "TessBaseAPIEnd")]
    internal static partial void TessBaseAPIEnd(IntPtr handle);
    
    // ============ Image Setting ============
    
    [LibraryImport(TesseractDll, EntryPoint = "TessBaseAPISetImage")]
    internal static partial void TessBaseAPISetImage(
        IntPtr handle,
        IntPtr imagedata,
        int width,
        int height,
        int bytesPerPixel,
        int bytesPerLine);
    
    [LibraryImport(TesseractDll, EntryPoint = "TessBaseAPISetSourceResolution")]
    internal static partial void TessBaseAPISetSourceResolution(IntPtr handle, int ppi);
    
    // ============ Recognition ============
    
    [LibraryImport(TesseractDll, EntryPoint = "TessBaseAPIGetUTF8Text")]
    internal static partial IntPtr TessBaseAPIGetUTF8Text(IntPtr handle);
    
    [LibraryImport(TesseractDll, EntryPoint = "TessDeleteText")]
    internal static partial void TessDeleteText(IntPtr text);
    
    // ============ Page Segmentation Mode ============
    
    [LibraryImport(TesseractDll, EntryPoint = "TessBaseAPISetPageSegMode")]
    internal static partial void TessBaseAPISetPageSegMode(IntPtr handle, int mode);
}

/// <summary>
/// Tesseract Page Segmentation Modes
/// </summary>
public enum PageSegMode
{
    OsdOnly = 0,
    AutoOsd = 1,
    AutoOnly = 2,
    Auto = 3,
    SingleColumn = 4,
    SingleBlockVertText = 5,
    SingleBlock = 6,
    SingleLine = 7,
    SingleWord = 8,
    CircleWord = 9,
    SingleChar = 10,
    SparseText = 11,
    SparseTextOsd = 12,
    RawLine = 13
}
