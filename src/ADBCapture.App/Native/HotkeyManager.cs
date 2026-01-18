using System.Runtime.InteropServices;

namespace ADBCapture.App.Native;

/// <summary>
/// Global hotkey registration using Win32 API.
/// AOT-safe with LibraryImport.
/// </summary>
public sealed partial class HotkeyManager : IDisposable
{
    private const int WM_HOTKEY = 0x0312;
    
    [LibraryImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);
    
    [LibraryImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool UnregisterHotKey(IntPtr hWnd, int id);
    
    private readonly IntPtr _windowHandle;
    private readonly Dictionary<int, Action> _hotkeyActions = new();
    private int _nextId = 1;
    private bool _disposed;
    
    /// <summary>Keyboard modifiers for hotkeys.</summary>
    [Flags]
    public enum Modifiers : uint
    {
        None = 0x0000,
        Alt = 0x0001,
        Control = 0x0002,
        Shift = 0x0004,
        Win = 0x0008
    }
    
    public HotkeyManager(IntPtr windowHandle)
    {
        _windowHandle = windowHandle;
    }
    
    /// <summary>
    /// Registers a global hotkey.
    /// </summary>
    /// <param name="modifiers">Key modifiers (Ctrl, Alt, Shift, Win)</param>
    /// <param name="key">Virtual key code</param>
    /// <param name="action">Action to execute when hotkey pressed</param>
    /// <returns>Hotkey ID, or -1 if registration failed</returns>
    public int Register(Modifiers modifiers, uint virtualKey, Action action)
    {
        int id = _nextId++;
        
        if (RegisterHotKey(_windowHandle, id, (uint)modifiers, virtualKey))
        {
            _hotkeyActions[id] = action;
            return id;
        }
        
        return -1;
    }
    
    /// <summary>
    /// Registers a hotkey with common key names.
    /// </summary>
    public int Register(Modifiers modifiers, ConsoleKey key, Action action)
        => Register(modifiers, (uint)key, action);
    
    /// <summary>
    /// Unregisters a hotkey by ID.
    /// </summary>
    public bool Unregister(int hotkeyId)
    {
        if (_hotkeyActions.Remove(hotkeyId))
        {
            return UnregisterHotKey(_windowHandle, hotkeyId);
        }
        return false;
    }
    
    /// <summary>
    /// Processes a hotkey message from WndProc.
    /// Call this from your window's message handler.
    /// </summary>
    public void ProcessHotkeyMessage(int hotkeyId)
    {
        if (_hotkeyActions.TryGetValue(hotkeyId, out var action))
        {
            action.Invoke();
        }
    }
    
    /// <summary>
    /// Gets whether a message is a hotkey message.
    /// </summary>
    public static bool IsHotkeyMessage(int msg) => msg == WM_HOTKEY;
    
    public void Dispose()
    {
        if (_disposed) return;
        
        foreach (var id in _hotkeyActions.Keys)
        {
            UnregisterHotKey(_windowHandle, id);
        }
        _hotkeyActions.Clear();
        _disposed = true;
    }
}

/// <summary>
/// Common virtual key codes.
/// </summary>
public static class VirtualKeys
{
    public const uint F1 = 0x70;
    public const uint F2 = 0x71;
    public const uint F3 = 0x72;
    public const uint F4 = 0x73;
    public const uint F5 = 0x74;
    public const uint F6 = 0x75;
    public const uint F7 = 0x76;
    public const uint F8 = 0x77;
    public const uint F9 = 0x78;
    public const uint F10 = 0x79;
    public const uint F11 = 0x7A;
    public const uint F12 = 0x7B;
    
    public const uint Key0 = 0x30;
    public const uint Key1 = 0x31;
    public const uint Key2 = 0x32;
    public const uint Key3 = 0x33;
    public const uint Key4 = 0x34;
    public const uint Key5 = 0x35;
    public const uint Key6 = 0x36;
    public const uint Key7 = 0x37;
    public const uint Key8 = 0x38;
    public const uint Key9 = 0x39;
    
    public const uint Space = 0x20;
    public const uint Enter = 0x0D;
    public const uint Escape = 0x1B;
    public const uint Tab = 0x09;
}
