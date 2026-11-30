using BCThermal.Core.Models;
using BCThermal.Core.Services;

namespace BCThermal.Tests;

public sealed class HistorySeriesBuilderTests
{
    private static HistoryEntry Row(DateTimeOffset time, double? board) => new(time, board, null, null,
        null, null, null, null, null, ThermalLevel.Stable, false);

    [Fact]
    public void MissingReadingCreatesGap()
    {
        var now = DateTimeOffset.UtcNow;
        var rows = new[] { Row(now, 36), Row(now.AddSeconds(30), 37),
            Row(now.AddSeconds(60), null), Row(now.AddSeconds(90), 38), Row(now.AddSeconds(120), 39) };
        var segments = HistorySeriesBuilder.Segments(rows, row => row.Board1, TimeSpan.FromSeconds(30));
        Assert.Equal(2, segments.Count);
        Assert.Equal(2, segments[0].Count);
        Assert.Equal(2, segments[1].Count);
    }

    [Fact]
    public void ReductionRetainsExtrema()
    {
        var now = DateTimeOffset.UtcNow;
        var rows = Enumerable.Range(0, 1000).Select(index => Row(now.AddSeconds(index * 30),
            index == 511 ? 45 : index == 600 ? 30 : 36d)).ToArray();
        var segments = HistorySeriesBuilder.Segments(rows, row => row.Board1, TimeSpan.FromSeconds(30), 100);
        Assert.Single(segments);
        Assert.Contains(segments[0], point => point.Value == 45);
        Assert.Contains(segments[0], point => point.Value == 30);
        Assert.True(segments[0].Count <= 100);
    }

    [Fact]
    public void RepeatedGapsDoNotCreateUnboundedChartSeries()
    {
        var now = DateTimeOffset.UtcNow;
        var rows = Enumerable.Range(0, 2000).Select(index => Row(now.AddMinutes(index * 3), 36d)).ToArray();
        var segments = HistorySeriesBuilder.Segments(rows, row => row.Board1, TimeSpan.FromSeconds(30), 100);
        Assert.True(segments.Count <= 51);
        Assert.All(segments, segment => Assert.Single(segment));
    }
}
