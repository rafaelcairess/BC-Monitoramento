using BCThermal.Core.Models;
using BCThermal.Core.Services;

namespace BCThermal.Tests;

public sealed class HistoryCoverageTests
{
    private static HistoryEntry Row(DateTimeOffset time, double? board) => new(time, board, null, null,
        null, null, null, null, null, board is null ? ThermalLevel.Unavailable : ThermalLevel.Stable, false);

    [Fact]
    public void ThirteenMinuteGapIsVisibleWithoutInventingSamples()
    {
        var start = DateTimeOffset.Parse("2026-12-01T00:04:00Z");
        var rows = new[] { Row(start, 32), Row(start.AddSeconds(30), 32),
            Row(start.AddMinutes(13), 33), Row(start.AddMinutes(13.5), 33) };
        var coverage = HistoryCoverageService.Calculate(rows, TimeSpan.FromSeconds(30));
        var segments = HistorySeriesBuilder.Segments(rows, row => row.Board1, TimeSpan.FromSeconds(30));
        Assert.Equal(28, coverage.ExpectedSamples);
        Assert.Equal(4, coverage.RecordedSamples);
        Assert.Equal(4, coverage.ValidBoardSamples);
        Assert.Equal(TimeSpan.FromMinutes(12.5), coverage.LargestGap);
        Assert.Equal(2, segments.Count);
    }

    [Fact]
    public void InvalidSensorReadingStillCountsAsRecordedCollection()
    {
        var start = DateTimeOffset.UtcNow;
        var rows = new[] { Row(start, 30), Row(start.AddSeconds(30), null), Row(start.AddSeconds(60), 31) };
        var coverage = HistoryCoverageService.Calculate(rows, TimeSpan.FromSeconds(30));
        Assert.Equal(3, coverage.ExpectedSamples);
        Assert.Equal(3, coverage.RecordedSamples);
        Assert.Equal(2, coverage.ValidBoardSamples);
        Assert.Equal(100, coverage.Percent);
        Assert.Equal(2, HistorySeriesBuilder.Segments(rows, row => row.Board1,
            TimeSpan.FromSeconds(30)).Count);
    }

    [Fact]
    public void NoRecordedPeriodHasNoCoverageClaim()
    {
        Assert.Null(HistoryCoverageService.Calculate([], TimeSpan.FromSeconds(30)).Percent);
        Assert.Null(HistoryCoverageService.Calculate([Row(DateTimeOffset.UtcNow, 30)], TimeSpan.FromSeconds(30)).Percent);
    }

    [Fact]
    public void ConcurrentInstancesDoNotInflateCoverage()
    {
        var start = DateTimeOffset.Parse("2026-12-01T00:00:00Z");
        var rows = new[] { Row(start, 30), Row(start.AddSeconds(2), 31),
            Row(start.AddSeconds(30), 30), Row(start.AddSeconds(32), 31) };
        var coverage = HistoryCoverageService.Calculate(rows, TimeSpan.FromSeconds(30));
        Assert.Equal(2, coverage.RecordedSamples);
        Assert.Equal(2, coverage.ValidBoardSamples);
        Assert.Equal(2, coverage.ExpectedSamples);
    }

    [Fact]
    public void ReductionPreservesPeakEndpointsAndEveryGap()
    {
        var start = DateTimeOffset.Parse("2026-12-01T00:00:00Z");
        var rows = Enumerable.Range(0, 100).Select(index => Row(start.AddSeconds(index * 30), index == 48 ? 45 : 30d))
            .Concat([Row(start.AddMinutes(60), 31), Row(start.AddMinutes(75), 32)]).ToArray();
        var segments = HistorySeriesBuilder.Segments(rows, row => row.Board1, TimeSpan.FromSeconds(30), 20);
        Assert.Equal(3, segments.Count);
        Assert.Equal(start, segments[0][0].Timestamp);
        Assert.Contains(segments[0], point => point.Value == 45);
        Assert.Equal(start.AddSeconds(99 * 30), segments[0][^1].Timestamp);
    }
}
