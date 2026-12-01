using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using BCThermal.Core.Services;

namespace BCThermal;

public sealed class CompactHistoryPlot : FrameworkElement
{
    private static readonly CultureInfo Pt = CultureInfo.GetCultureInfo("pt-BR");
    private const double LeftInset = 30;
    private const double RightInset = 6;
    private const double TopInset = 22;
    private const double BottomInset = 17;

    public static readonly DependencyProperty SegmentsProperty = DependencyProperty.Register(
        nameof(Segments), typeof(IReadOnlyList<IReadOnlyList<HistoryPoint>>), typeof(CompactHistoryPlot),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));
    public static readonly DependencyProperty EndTimeProperty = DependencyProperty.Register(
        nameof(EndTime), typeof(DateTimeOffset), typeof(CompactHistoryPlot),
        new FrameworkPropertyMetadata(DateTimeOffset.MinValue, FrameworkPropertyMetadataOptions.AffectsRender));
    public static readonly DependencyProperty WarningCelsiusProperty = DependencyProperty.Register(
        nameof(WarningCelsius), typeof(double), typeof(CompactHistoryPlot),
        new FrameworkPropertyMetadata(39d, FrameworkPropertyMetadataOptions.AffectsRender));
    public static readonly DependencyProperty CriticalCelsiusProperty = DependencyProperty.Register(
        nameof(CriticalCelsius), typeof(double), typeof(CompactHistoryPlot),
        new FrameworkPropertyMetadata(42d, FrameworkPropertyMetadataOptions.AffectsRender));

    public IReadOnlyList<IReadOnlyList<HistoryPoint>>? Segments
    {
        get => (IReadOnlyList<IReadOnlyList<HistoryPoint>>?)GetValue(SegmentsProperty);
        set => SetValue(SegmentsProperty, value);
    }
    public DateTimeOffset EndTime
    {
        get => (DateTimeOffset)GetValue(EndTimeProperty);
        set => SetValue(EndTimeProperty, value);
    }
    public double WarningCelsius
    {
        get => (double)GetValue(WarningCelsiusProperty);
        set => SetValue(WarningCelsiusProperty, value);
    }
    public double CriticalCelsius
    {
        get => (double)GetValue(CriticalCelsiusProperty);
        set => SetValue(CriticalCelsiusProperty, value);
    }

    public CompactHistoryPlot()
    {
        ToolTipService.SetInitialShowDelay(this, 100);
        ToolTipService.SetShowDuration(this, 10000);
    }

    protected override void OnRender(DrawingContext drawing)
    {
        base.OnRender(drawing);
        var width = ActualWidth;
        var height = ActualHeight;
        if (width < 180 || height < 70) return;

        var secondary = (Brush?)TryFindResource("SecondaryTextBrush") ?? Brushes.LightGray;
        var border = (Brush?)TryFindResource("BorderBrush") ?? Brushes.Gray;
        var normal = (Brush?)TryFindResource("SuccessBrush") ?? Brushes.LightGreen;
        var warning = (Brush?)TryFindResource("WarningBrush") ?? Brushes.Goldenrod;
        var critical = (Brush?)TryFindResource("CriticalBrush") ?? Brushes.IndianRed;
        var end = EndTime == DateTimeOffset.MinValue ? DateTimeOffset.Now : EndTime;
        var start = end.AddMinutes(-15);
        var visible = (Segments ?? []).SelectMany(segment => segment)
            .Where(point => point.Timestamp >= start && point.Timestamp <= end && double.IsFinite(point.Value)).ToArray();
        var bounds = CompactChartScale.Calculate(visible.Select(point => point.Value), WarningCelsius, CriticalCelsius);
        var top = TopInset;
        var bottom = height - BottomInset;
        var right = width - RightInset;
        double X(DateTimeOffset time) => LeftInset + Math.Clamp(CompactChartScale.TimePosition(time, start, end), 0, 1) * (right - LeftInset);
        double Y(double value) => bottom - Math.Clamp(bounds.Position(value), 0, 1) * (bottom - top);

        DrawLabel(drawing, "PLACA 1 · 15 MIN", 0, 0, secondary, 9);
        if (visible.Length > 0 && width >= 235)
        {
            var minimum = visible.Min(point => point.Value);
            var maximum = visible.Max(point => point.Value);
            DrawLabel(drawing, $"mín {minimum.ToString("0.#", Pt)}° · máx {maximum.ToString("0.#", Pt)}°",
                right, 0, secondary, 9, true);
        }
        var verticalSteps = height >= 125 ? 4 : height >= 100 ? 2 : 1;
        for (var tick = 0; tick <= verticalSteps; tick++)
        {
            var level = bounds.Minimum + (bounds.Maximum - bounds.Minimum) * tick / verticalSteps;
            var y = Y(level);
            drawing.DrawLine(new Pen(border, tick == 0 || tick == verticalSteps ? 0.6 : 0.35), new Point(LeftInset, y), new Point(right, y));
            DrawLabel(drawing, $"{level.ToString("0", Pt)}°", 0, Math.Clamp(y - 7, top - 8, bottom - 8), secondary, 9);
        }
        if (bottom - top >= 38)
        {
            DrawLimit(drawing, WarningCelsius, warning, bounds, Y, right);
            DrawLimit(drawing, CriticalCelsius, critical, bounds, Y, right);
        }
        DrawLabel(drawing, start.LocalDateTime.ToString("HH:mm", Pt), LeftInset, bottom + 3, secondary, 9);
        DrawLabel(drawing, end.LocalDateTime.ToString("HH:mm", Pt), right, bottom + 3, secondary, 9, true);
        if (width >= 310)
            DrawLabel(drawing, start.AddMinutes(7.5).LocalDateTime.ToString("HH:mm", Pt), (LeftInset + right) / 2,
                bottom + 3, secondary, 9, centered: true);

        if (visible.Length == 0)
        {
            DrawLabel(drawing, "Sem histórico neste período", width / 2, (top + bottom) / 2 - 6,
                secondary, 10, centered: true);
            return;
        }
        var stroke = new Pen(normal, 1.8);
        foreach (var segment in Segments ?? [])
        {
            var points = segment.Where(point => point.Timestamp >= start && point.Timestamp <= end &&
                double.IsFinite(point.Value)).ToArray();
            for (var index = 1; index < points.Length; index++)
                drawing.DrawLine(stroke, new Point(X(points[index - 1].Timestamp), Y(points[index - 1].Value)),
                    new Point(X(points[index].Timestamp), Y(points[index].Value)));
            if (points.Length == 1)
                drawing.DrawEllipse(normal, null, new Point(X(points[0].Timestamp), Y(points[0].Value)), 2, 2);
        }
        if (width >= 285 && visible.Length > 0)
        {
            var last = visible[^1];
            DrawLabel(drawing, last.Value.ToString("0.#", Pt) + "°", Math.Min(X(last.Timestamp) + 5, right),
                Math.Max(top, Y(last.Value) - 14), normal, 9, rightAligned: X(last.Timestamp) > right - 34);
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var end = EndTime == DateTimeOffset.MinValue ? DateTimeOffset.Now : EndTime;
        var start = end.AddMinutes(-15);
        var point = e.GetPosition(this);
        var candidates = (Segments ?? []).SelectMany(segment => segment)
            .Where(item => item.Timestamp >= start && item.Timestamp <= end).ToArray();
        var nearest = candidates.MinBy(item => Math.Abs(
            LeftInset + CompactChartScale.TimePosition(item.Timestamp, start, end) *
            (ActualWidth - RightInset - LeftInset) - point.X));
        if (nearest is null)
        {
            ToolTip = null;
            return;
        }
        var x = LeftInset + CompactChartScale.TimePosition(nearest.Timestamp, start, end) *
            (ActualWidth - RightInset - LeftInset);
        ToolTip = Math.Abs(x - point.X) <= 10
            ? $"Placa 1 · {nearest.Timestamp.LocalDateTime:dd/MM/yyyy HH:mm:ss} · {nearest.Value.ToString("0.#", Pt)} °C"
            : null;
    }

    protected override void OnMouseLeave(MouseEventArgs e)
    {
        base.OnMouseLeave(e);
        ToolTip = null;
    }

    private void DrawLimit(DrawingContext drawing, double value, Brush brush, CompactChartBounds bounds,
        Func<double, double> yPosition, double right)
    {
        if (!double.IsFinite(value) || value <= bounds.Minimum || value >= bounds.Maximum) return;
        var pen = new Pen(brush, 0.8) { DashStyle = DashStyles.Dash };
        var y = yPosition(value);
        drawing.DrawLine(pen, new Point(LeftInset, y), new Point(right, y));
    }

    private void DrawLabel(DrawingContext drawing, string value, double x, double y, Brush brush,
        double size, bool rightAligned = false, bool centered = false)
    {
        var text = new FormattedText(value, Pt, System.Windows.FlowDirection.LeftToRight,
            new Typeface("Segoe UI"), size, brush, VisualTreeHelper.GetDpi(this).PixelsPerDip);
        if (rightAligned) x -= text.Width;
        if (centered) x -= text.Width / 2;
        drawing.DrawText(text, new Point(x, y));
    }
}
