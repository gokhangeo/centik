using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using Forms = System.Windows.Forms;

namespace Centik;

internal static class Native
{
    [StructLayout(LayoutKind.Sequential)] public struct Rect { public int Left, Top, Right, Bottom; public int Width => Right - Left; public int Height => Bottom - Top; }
    [StructLayout(LayoutKind.Sequential)] public struct Point { public int X, Y; }
    [DllImport("user32.dll")] internal static extern bool GetWindowRect(IntPtr hwnd, out Rect rect);
    [DllImport("user32.dll")] internal static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] private static extern IntPtr GetShellWindow();
    [DllImport("user32.dll")] private static extern IntPtr GetDesktopWindow();
    [DllImport("user32.dll")] private static extern bool IsWindowVisible(IntPtr hwnd);
    [DllImport("user32.dll")] private static extern bool IsIconic(IntPtr hwnd);
    [DllImport("user32.dll")] internal static extern bool SetWindowPos(IntPtr hwnd, IntPtr after, int x, int y, int cx, int cy, uint flags);
    [DllImport("user32.dll")] private static extern IntPtr MonitorFromPoint(Point point, uint flags);
    [DllImport("shcore.dll")] private static extern int GetDpiForMonitor(IntPtr monitor, int type, out uint x, out uint y);
    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")] private static extern IntPtr GetWindowLongPtr(IntPtr hwnd, int index);
    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")] private static extern IntPtr SetWindowLongPtr(IntPtr hwnd, int index, IntPtr value);
    [DllImport("user32.dll")] internal static extern bool GetCursorPos(out Point point);
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint processId);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetClassName(IntPtr hwnd, System.Text.StringBuilder text, int max);
    [DllImport("dwmapi.dll")] private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);
    [DllImport("user32.dll", SetLastError = true)] internal static extern bool AddClipboardFormatListener(IntPtr hwnd);
    [DllImport("user32.dll", SetLastError = true)] internal static extern bool RemoveClipboardFormatListener(IntPtr hwnd);
    [DllImport("user32.dll")] private static extern short GetAsyncKeyState(int key);
    [DllImport("user32.dll")] private static extern int GetSystemMetrics(int index);
    internal static bool LeftButtonDown() => (GetAsyncKeyState(GetSystemMetrics(23) != 0 ? 0x02 : 0x01) & 0x8000) != 0;
    internal static void MakeNoActivate(Window window)
    {
        var h = Handle(window);
        long style = GetWindowLongPtr(h, -20).ToInt64();
        style |= 0x08000000L | 0x80; style &= ~0x40000L;
        SetWindowLongPtr(h, -20, new IntPtr(style));
    }
    internal static readonly IntPtr TopMost = new(-1);
    internal const uint NoSize = 0x0001, NoMove = 0x0002, NoZOrder = 0x0004, NoActivate = 0x0010;

    internal static IntPtr Handle(Window w) => new WindowInteropHelper(w).Handle;
    internal static void MakeToolWindow(Window window)
    {
        var h = Handle(window);
        long style = GetWindowLongPtr(h, -20).ToInt64();
        style |= 0x80; style &= ~0x40000L;
        SetWindowLongPtr(h, -20, new IntPtr(style));
    }
    internal static void DarkTitleBar(Window window)
    { var handle = Handle(window); int dark = 1; DwmSetWindowAttribute(handle, 20, ref dark, sizeof(int)); }
    internal static void Move(Window window, int x, int y)
        => SetWindowPos(Handle(window), IntPtr.Zero, x, y, 0, 0, NoSize | NoActivate | NoZOrder);
    // A passive startup/restore must not cover the currently used application.
    internal static void BehindForeground(Window window)
    {
        var foreground = GetForegroundWindow();
        if (window.Topmost || !IsExternalWindow(foreground) || (GetWindowLongPtr(foreground, -20).ToInt64() & 8) != 0) return;
        SetWindowPos(Handle(window), foreground, 0, 0, 0, 0, NoSize | NoMove | NoActivate);
    }
    internal static Rect WindowRect(Window window) { GetWindowRect(Handle(window), out var r); return r; }
    public static double Scale(Forms.Screen screen)
    {
        var monitor = MonitorFromPoint(new() { X = screen.Bounds.Left + screen.Bounds.Width / 2, Y = screen.Bounds.Top + screen.Bounds.Height / 2 }, 2);
        return GetDpiForMonitor(monitor, 0, out var x, out _) == 0 ? x / 96.0 : 1;
    }
    internal static bool IsExternalWindow(IntPtr window)
    {
        if (window == IntPtr.Zero || window == GetShellWindow() || window == GetDesktopWindow() || !IsWindowVisible(window) || IsIconic(window)) return false;
        GetWindowThreadProcessId(window, out uint process); if (process == Environment.ProcessId) return false;
        var name = new System.Text.StringBuilder(128); GetClassName(window, name, 128);
        return name.ToString() is not ("WorkerW" or "Progman" or "Shell_TrayWnd" or "Shell_SecondaryTrayWnd");
    }
    internal static bool FullscreenOn(Forms.Screen screen)
    {
        var hwnd = GetForegroundWindow();
        if (!IsExternalWindow(hwnd) || !GetWindowRect(hwnd, out var r)) return false;
        var b = screen.Bounds; return r.Left <= b.Left && r.Top <= b.Top && r.Right >= b.Right && r.Bottom >= b.Bottom;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct ShFileInfo { public IntPtr Icon; public int IconIndex; public uint Attributes; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string DisplayName; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 80)] public string TypeName; }
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] private static extern IntPtr SHGetFileInfo(string path, uint attributes, ref ShFileInfo info, uint size, uint flags);
    [DllImport("user32.dll")] private static extern bool DestroyIcon(IntPtr icon);
    // Returns the Windows shell icon (large) for a file or folder; null if unavailable.
    internal static System.Windows.Media.ImageSource? ShellIcon(string path, bool exists)
    {
        var info = new ShFileInfo();
        uint flags = 0x100; // SHGFI_ICON | SHGFI_LARGEICON(0)
        uint attributes = 0;
        if (!exists) { flags |= 0x10; attributes = System.IO.Path.HasExtension(path) ? 0x80u : 0x10u; } // SHGFI_USEFILEATTRIBUTES
        if (SHGetFileInfo(path, attributes, ref info, (uint)Marshal.SizeOf<ShFileInfo>(), flags) == IntPtr.Zero || info.Icon == IntPtr.Zero) return null;
        try
        {
            var source = Imaging.CreateBitmapSourceFromHIcon(info.Icon, Int32Rect.Empty, System.Windows.Media.Imaging.BitmapSizeOptions.FromEmptyOptions());
            source.Freeze(); return source;
        }
        finally { DestroyIcon(info.Icon); }
    }
}
