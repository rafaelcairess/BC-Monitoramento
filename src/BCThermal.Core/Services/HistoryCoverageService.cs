using BCThermal.Core.Models;

namespace BCThermal.Core.Services;

public sealed record HistoryCoverage(
    int ExpectedSamples, int RecordedSamples, int ValidBoardSamples,
    TimeSpan LargestGap, DateTimeOffset? First, DateTimeOffset? Last)
{
    public double? Percent => ExpectedSamples == 0 ? null :
        Math.Min(100, 100.0 * RecordedSamples / ExpectedSamples);
}

public static class HistoryCoverageService
{
    public static HistoryCoverage Calculate(IReadOnlyList<HistoryEntry> rows, TimeSpan expectedInterval)
    {
        if (rows.Count == 0 || expectedInterval <= TimeSpan.Zero)
            return new HistoryCoverage(0, 0, 0, TimeSpan.Zero, null, null);
        var firstTime = rows.Min(row => row.Timestamp);
        var ordered = rows.OrderBy(row => row.Timestamp)
            .GroupBy(row => (long)Math.Round((row.Timestamp - firstTime).TotalMilliseconds / expectedInterval.TotalMilliseconds,
                MidpointRounding.AwayFromZero))
            .Select(group => group.FirstOrDefault(row => row.Board1 is double value && double.IsFinite(value)) ?? group.First()).ToArray();
        var largestGap = TimeSpan.Zero;
        for (var index = 1; index < ordered.Length; index++)
        {
            var gap = ordered[index].Timestamp - ordered[index - 1].Timestamp;
            if (gap > largestGap) largestGap = gap;
        }
        var duration = ordered[^1].Timestamp - ordered[0].Timestamp;
        var expected = Math.Max(ordered.Length,
            (int)Math.Round(duration.TotalSeconds / expectedInterval.TotalSeconds,
                MidpointRounding.AwayFromZero) + 1);
        return new HistoryCoverage(expected, ordered.Length,
            ordered.Count(row => row.Board1 is double value && double.IsFinite(value)),
            largestGap, ordered[0].Timestamp, ordered[^1].Timestamp);
    }
}
