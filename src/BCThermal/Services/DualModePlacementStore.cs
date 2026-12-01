using System.IO;
using System.Text.Json;
using System.Windows;

namespace BCThermal.Services;

public enum MonitorViewMode { Compact, Expanded, Bar }

public sealed record ModeBounds(double Left, double Top, double Width, double Height, bool Maximized)
{
    public Rect Rect => new(Left, Top, Width, Height);
    public bool IsValid => double.IsFinite(Left) && double.IsFinite(Top) &&
        double.IsFinite(Width) && double.IsFinite(Height) && Width is >= 100 and <= 20000 && Height is >= 30 and <= 20000;
}

public sealed class DualModePlacementStore
{
    private sealed class SavedModes
    {
        public ModeBounds? Compact { get; set; }
        public ModeBounds? Expanded { get; set; }
        public ModeBounds? Bar { get; set; }
        public MonitorViewMode LastMode { get; set; } = MonitorViewMode.Compact;
        public MonitorViewMode ReturnMode { get; set; } = MonitorViewMode.Compact;
    }
    private readonly string _path;

    public DualModePlacementStore(string? path = null)
    {
        _path = path ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "BCThermal", "window-modes.json");
    }

    public ModeBounds? Load(MonitorViewMode mode)
    {
        var saved = Read();
        var bounds = mode switch
        {
            MonitorViewMode.Expanded => saved.Expanded,
            MonitorViewMode.Bar => saved.Bar,
            _ => saved.Compact
        };
        return bounds?.IsValid == true ? bounds : null;
    }

    public MonitorViewMode LastMode => Read().LastMode;
    public MonitorViewMode ReturnMode => Read().ReturnMode is MonitorViewMode.Expanded
        ? MonitorViewMode.Expanded : MonitorViewMode.Compact;

    public void Save(MonitorViewMode mode, ModeBounds bounds)
    {
        if (!bounds.IsValid) return;
        var saved = Read();
        if (mode == MonitorViewMode.Bar) saved.Bar = bounds;
        else if (mode == MonitorViewMode.Expanded) saved.Expanded = bounds;
        else saved.Compact = bounds;
        Write(saved);
    }

    public void SaveCurrent(MonitorViewMode mode, MonitorViewMode returnMode)
    {
        var saved = Read();
        saved.LastMode = mode;
        saved.ReturnMode = returnMode is MonitorViewMode.Expanded
            ? MonitorViewMode.Expanded : MonitorViewMode.Compact;
        Write(saved);
    }

    private SavedModes Read()
    {
        try
        {
            return File.Exists(_path)
                ? JsonSerializer.Deserialize<SavedModes>(File.ReadAllText(_path)) ?? new SavedModes()
                : new SavedModes();
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException or ArgumentException)
        {
            LocalLog.Error("Falha ao ler posições dos modos", ex);
            return new SavedModes();
        }
    }

    private void Write(SavedModes saved)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
            var temporary = _path + ".tmp";
            File.WriteAllText(temporary, JsonSerializer.Serialize(saved));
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
