namespace BCThermal.Core.Services;

public readonly record struct CompactChartBounds(double Minimum, double Maximum)
{
    public double Height => Maximum - Minimum;
    public double Position(double celsius) => (celsius - Minimum) / Height;
}

public static class CompactChartScale
{
    public static CompactChartBounds Calculate(IEnumerable<double> readings, double warning, double critical)
    {
        var values = readings.Where(double.IsFinite).ToArray();
        var minimum = Math.Min(25, Math.Min(warning, critical));
        var maximum = Math.Max(45, Math.Max(warning, critical));
        if (values.Length > 0)
        {
            minimum = Math.Min(minimum, values.Min() - 1);
            maximum = Math.Max(maximum, values.Max() + 1);
        }
        minimum = Math.Floor(minimum / 5) * 5;
        maximum = Math.Ceiling(maximum / 5) * 5;
        if (maximum <= minimum) maximum = minimum + 5;
        return new CompactChartBounds(minimum, maximum);
    }

    public static double TimePosition(DateTimeOffset timestamp, DateTimeOffset start, DateTimeOffset end) =>
        end <= start ? 0 : (timestamp - start).TotalSeconds / (end - start).TotalSeconds;
}
