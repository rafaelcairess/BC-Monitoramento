using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Windows;
using System.Windows.Interop;
using BCThermal.Services;

namespace BCThermal.Services;

public sealed class WindowPlacementStore
{
    private readonly string _path;

    public WindowPlacementStore(string? path = null)
    {
        _path = path ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BCThermal", "window.json");
    }

    public void Restore(Window window)
    {
        if (!File.Exists(_path)) return;
        try
        {
            var saved = JsonSerializer.Deserialize<SavedPlacement>(File.ReadAllText(_path));
            if (saved is null || saved.Width < 100 || saved.Height < 100 || saved.Width > 20000 || saved.Height > 20000)
                return;
            var requested = new NativeRect(saved.Left, saved.Top, saved.Left + saved.Width, saved.Top + saved.Height);
            var monitor = MonitorFromRect(ref requested, 0);
            if (monitor == IntPtr.Zero) monitor = MonitorFromWindow(new WindowInteropHelper(window).Handle, 1);
            var work = GetWorkArea(monitor);
            var width = Math.Min(saved.Width, work.Right - work.Left);
            var height = Math.Min(saved.Height, work.Bottom - work.Top);
            var left = Math.Clamp(saved.Left, work.Left, work.Right - width);
            var top = Math.Clamp(saved.Top, work.Top, work.Bottom - height);
            var placement = CreatePlacement();
            placement.ShowCommand = saved.Maximized ? 3 : 1;
            placement.NormalPosition = new NativeRect(left, top, left + width, top + height);
            SetWindowPlacement(new WindowInteropHelper(window).Handle, ref placement);
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException or ArgumentException)
        {
            LocalLog.Error("Falha ao restaurar posição da janela", ex);
        }
    }

    public void Save(Window window)
    {
        var placement = CreatePlacement();
        if (!GetWindowPlacement(new WindowInteropHelper(window).Handle, ref placement)) return;
        var rect = placement.NormalPosition;
        var saved = new SavedPlacement(rect.Left, rect.Top, rect.Right - rect.Left,
            rect.Bottom - rect.Top, window.WindowState == WindowState.Maximized);
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
            File.WriteAllText(_path, JsonSerializer.Serialize(saved));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            LocalLog.Error("Falha ao salvar posição da janela", ex);
        }
    }

    public Rect GetCurrentWorkArea(Window window)
    {
        var handle = new WindowInteropHelper(window).Handle;
        var monitor = MonitorFromWindow(handle, 2);
        var work = GetWorkArea(monitor);
        var source = HwndSource.FromHwnd(handle);
        if (source?.CompositionTarget is null) return SystemParameters.WorkArea;
        var transform = source.CompositionTarget.TransformFromDevice;
        var topLeft = transform.Transform(new Point(work.Left, work.Top));
        var bottomRight = transform.Transform(new Point(work.Right, work.Bottom));
        return new Rect(topLeft, bottomRight);
    }

    public static void ApplyDarkCaption(Window window)
    {
        var value = 1;
        // Native title bar stays intact: drag, minimize, maximize, close and resize remain Windows behavior.
        _ = DwmSetWindowAttribute(new WindowInteropHelper(window).Handle, 20, ref value, sizeof(int));
    }

    public static void ApplySquareCorners(Window window, bool square)
    {
        // Windows 11 can round custom chrome and clip the thin accent along its top edge.
        // Windows Server 2022 may not support this attribute; the call is optional there.
        var preference = square ? 1 : 0; // DWMWCP_DONOTROUND / DWMWCP_DEFAULT.
        _ = DwmSetWindowAttribute(new WindowInteropHelper(window).Handle, 33, ref preference, sizeof(int));
    }

    private static NativePlacement CreatePlacement() => new() { Length = Marshal.SizeOf<NativePlacement>() };

    private static NativeRect GetWorkArea(IntPtr monitor)
    {
        var info = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>() };
        return GetMonitorInfo(monitor, ref info) ? info.WorkArea : new NativeRect(
            (int)SystemParameters.WorkArea.Left, (int)SystemParameters.WorkArea.Top,
            (int)SystemParameters.WorkArea.Right, (int)SystemParameters.WorkArea.Bottom);
    }

    private sealed record SavedPlacement(int Left, int Top, int Width, int Height, bool Maximized);

    [StructLayout(LayoutKind.Sequential)]
    private struct NativePoint { public int X; public int Y; }
    [StructLayout(LayoutKind.Sequential)]
    private struct NativeRect(int left, int top, int right, int bottom)
    {
        public int Left = left;
        public int Top = top;
        public int Right = right;
        public int Bottom = bottom;
    }
    [StructLayout(LayoutKind.Sequential)]
    private struct NativePlacement
    {
        public int Length;
        public int Flags;
        public int ShowCommand;
        public NativePoint MinPosition;
        public NativePoint MaxPosition;
        public NativeRect NormalPosition;
    }
    [StructLayout(LayoutKind.Sequential)]
    private struct MonitorInfo
    {
        public int Size;
        public NativeRect MonitorArea;
        public NativeRect WorkArea;
        public int Flags;
    }

    [DllImport("user32.dll")]
    private static extern bool GetWindowPlacement(IntPtr window, ref NativePlacement placement);
    [DllImport("user32.dll")]
    private static extern bool SetWindowPlacement(IntPtr window, ref NativePlacement placement);
    [DllImport("user32.dll")]
    private static extern IntPtr MonitorFromRect(ref NativeRect rect, uint flags);
    [DllImport("user32.dll")]
    private static extern IntPtr MonitorFromWindow(IntPtr window, uint flags);
    [DllImport("user32.dll")]
    private static extern bool GetMonitorInfo(IntPtr monitor, ref MonitorInfo info);
    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);
}
