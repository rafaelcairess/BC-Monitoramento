using System.IO;
using System.Text.Json;
using System.Windows;

namespace BCThermal.Services;

public enum MonitorViewMode { Compact, Expanded }

public sealed record ModeBounds(double Left, double Top, double Width, double Height, bool Maximized)
{
    public Rect Rect => new(Left, Top, Width, Height);
    public bool IsValid => double.IsFinite(Left) && double.IsFinite(Top) &&
        double.IsFinite(Width) && double.IsFinite(Height) && Width is >= 100 and <= 20000 && Height is >= 100 and <= 20000;
}

public sealed class DualModePlacementStore
{
    private sealed record SavedModes(ModeBounds? Compact, ModeBounds? Expanded);
    private readonly string _path;

    public DualModePlacementStore(string? path = null)
    {
        _path = path ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "BCThermal", "window-modes.json");
    }

    public ModeBounds? Load(MonitorViewMode mode)
    {
        try
        {
            if (!File.Exists(_path)) return null;
            var saved = JsonSerializer.Deserialize<SavedModes>(File.ReadAllText(_path));
            var bounds = mode == MonitorViewMode.Compact ? saved?.Compact : saved?.Expanded;
            return bounds?.IsValid == true ? bounds : null;
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException or ArgumentException)
        {
            LocalLog.Error("Falha ao ler posições dos modos", ex);
            return null;
        }
    }

    public void Save(MonitorViewMode mode, ModeBounds bounds)
    {
        if (!bounds.IsValid) return;
        try
        {
            var compact = Load(MonitorViewMode.Compact);
            var expanded = Load(MonitorViewMode.Expanded);
            var next = mode == MonitorViewMode.Compact
                ? new SavedModes(bounds, expanded) : new SavedModes(compact, bounds);
            Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
            var temporary = _path + ".tmp";
            File.WriteAllText(temporary, JsonSerializer.Serialize(next));
            File.Move(temporary, _path, true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            LocalLog.Error("Falha ao salvar posições dos modos", ex);
        }
    }

    public static ModeBounds Capture(Window window)
    {
        var bounds = window.WindowState == WindowState.Normal
            ? new Rect(window.Left, window.Top, window.Width, window.Height)
            : window.RestoreBounds;
        return new ModeBounds(bounds.Left, bounds.Top, bounds.Width, bounds.Height,
            window.WindowState == WindowState.Maximized);
    }

    public static Rect Fit(Rect requested, Rect work, double minimumWidth, double minimumHeight)
    {
        var width = Math.Clamp(requested.Width, Math.Min(minimumWidth, work.Width), work.Width);
        var height = Math.Clamp(requested.Height, Math.Min(minimumHeight, work.Height), work.Height);
        return new Rect(Math.Clamp(requested.Left, work.Left, work.Right - width),
            Math.Clamp(requested.Top, work.Top, work.Bottom - height), width, height);
    }
}
