using BCThermal.Core.Models;

namespace BCThermal.Core.Services;

public sealed record HistoryPoint(DateTimeOffset Timestamp, double Value);
public sealed record HistoryStats(double Minimum, double Average, double Maximum);

public static class HistorySeriesBuilder
{
    public static IReadOnlyList<IReadOnlyList<HistoryPoint>> Segments(
        IReadOnlyList<HistoryEntry> rows, Func<HistoryEntry, double?> selector,
        TimeSpan expectedInterval, int maxPoints = 500)
    {
        var segments = new List<List<HistoryPoint>>();
        List<HistoryPoint>? current = null;
        var maxGap = TimeSpan.FromSeconds(Math.Max(90, expectedInterval.TotalSeconds * 2.5));
        foreach (var row in rows.OrderBy(item => item.Timestamp).GroupBy(item => item.Timestamp).Select(group => group.Last()))
        {
            var value = selector(row);
            if (value is null || !double.IsFinite(value.Value)) { current = null; continue; }
            if (current is null || current.Count > 0 && row.Timestamp - current[^1].Timestamp > maxGap)
            {
                current = [];
                segments.Add(current);
            }
            current.Add(new HistoryPoint(row.Timestamp, value.Value));
        }

        var total = segments.Sum(segment => segment.Count);
        var bucketSize = Math.Max(1, (int)Math.Ceiling(total / (double)Math.Max(2, (maxPoints - segments.Count * 2) / 2)));
        var reduced = segments.Select(segment => (IReadOnlyList<HistoryPoint>)Reduce(segment, bucketSize)).ToArray();
        if (reduced.Sum(segment => segment.Count) <= maxPoints) return reduced;
        // Keep isolated segments isolated. When gaps outnumber pixels, omit some segments
        // and let the UI report visual reduction instead of joining unavailable periods.
        var stride = Math.Max(1, (int)Math.Ceiling(reduced.Length / (double)Math.Max(2, maxPoints / 2)));
        return reduced.Where((_, index) => index == 0 || index % stride == 0 || index == reduced.Length - 1).ToArray();
    }

    public static HistoryStats? Statistics(IReadOnlyList<HistoryEntry> rows, Func<HistoryEntry, double?> selector)
    {
        var values = rows.Select(selector).Where(value => value is double number && double.IsFinite(number))
            .Select(value => value!.Value).ToArray();
        return values.Length == 0 ? null : new(values.Min(), values.Average(), values.Max());
    }

    private static List<HistoryPoint> Reduce(List<HistoryPoint> source, int bucketSize)
    {
        if (bucketSize == 1) return source;
        var result = new List<HistoryPoint> { source[0] };
        for (var start = 0; start < source.Count; start += bucketSize)
        {
            var bucket = source.Skip(start).Take(bucketSize).ToArray();
            var minimum = bucket.MinBy(point => point.Value)!;
            var maximum = bucket.MaxBy(point => point.Value)!;
            if (!result.Contains(minimum)) result.Add(minimum);
            if (maximum != minimum && !result.Contains(maximum)) result.Add(maximum);
        }
        if (!result.Contains(source[^1])) result.Add(source[^1]);
        result.Sort((a, b) => a.Timestamp.CompareTo(b.Timestamp));
        return result;
    }
}
