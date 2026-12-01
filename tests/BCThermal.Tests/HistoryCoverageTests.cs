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
    }
}
