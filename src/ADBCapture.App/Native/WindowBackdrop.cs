using System.Runtime.InteropServices;

namespace ADBCapture.App.Native;

/// <summary>
/// Native Windows API for applying Mica/Acrylic backdrop.
/// AOT-safe using LibraryImport (Source Generator based).
/// </summary>
internal static partial class WindowBackdrop
{
    private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
    private const int DWMWA_SYSTEMBACKDROP_TYPE = 38;
    
    public enum BackdropType
    {
        Auto = 0,
        None = 1,
        Mica = 2,
        Acrylic = 3,
        MicaAlt = 4
    }
    
    [LibraryImport("dwmapi.dll")]
    private static partial int DwmSetWindowAttribute(
        IntPtr hwnd, 
        int attr, 
        ref int attrValue, 
        int attrSize);
    
    [LibraryImport("user32.dll")]
    private static partial IntPtr GetActiveWindow();
    
    /// <summary>
    /// Applies Mica backdrop to the specified window.
    /// </summary>
    public static bool ApplyMica(IntPtr hwnd, bool useDarkMode = true)
    {
        if (hwnd == IntPtr.Zero) return false;
        
        // Enable dark mode
        int darkMode = useDarkMode ? 1 : 0;
        DwmSetWindowAttribute(hwnd, DWMWA_USE_IMMERSIVE_DARK_MODE, ref darkMode, sizeof(int));
        
        // Set backdrop type to Mica
        int backdropType = (int)BackdropType.Mica;
        int result = DwmSetWindowAttribute(hwnd, DWMWA_SYSTEMBACKDROP_TYPE, ref backdropType, sizeof(int));
        
        return result >= 0;
    }
    
    /// <summary>
    /// Applies Acrylic backdrop to the specified window.
    /// </summary>
    public static bool ApplyAcrylic(IntPtr hwnd, bool useDarkMode = true)
    {
        if (hwnd == IntPtr.Zero) return false;
        
        int darkMode = useDarkMode ? 1 : 0;
        DwmSetWindowAttribute(hwnd, DWMWA_USE_IMMERSIVE_DARK_MODE, ref darkMode, sizeof(int));
        
        int backdropType = (int)BackdropType.Acrylic;
        int result = DwmSetWindowAttribute(hwnd, DWMWA_SYSTEMBACKDROP_TYPE, ref backdropType, sizeof(int));
        
        return result >= 0;
    }
    
    /// <summary>
    /// Applies Mica Alt backdrop (more prominent, good for settings windows).
    /// </summary>
    public static bool ApplyMicaAlt(IntPtr hwnd, bool useDarkMode = true)
    {
        if (hwnd == IntPtr.Zero) return false;
        
        int darkMode = useDarkMode ? 1 : 0;
        DwmSetWindowAttribute(hwnd, DWMWA_USE_IMMERSIVE_DARK_MODE, ref darkMode, sizeof(int));
        
        int backdropType = (int)BackdropType.MicaAlt;
        int result = DwmSetWindowAttribute(hwnd, DWMWA_SYSTEMBACKDROP_TYPE, ref backdropType, sizeof(int));
        
        return result >= 0;
    }
}
