using BCThermal.Core.Services;

namespace BCThermal.Tests;

public sealed class CompactChartScaleTests
{
    [Fact]
    public void OneDegreeOscillationUsesOperationalScale()
    {
        var bounds = CompactChartScale.Calculate([30, 31], 39, 42);
        Assert.Equal(25, bounds.Minimum);
        Assert.Equal(45, bounds.Maximum);
        Assert.Equal(0.05, bounds.Position(31) - bounds.Position(30), 6);
    }

    [Fact]
    public void ScaleExpandsForOutlyingReadingAndConfiguredLimit()
    {
        var bounds = CompactChartScale.Calculate([22, 51], 39, 55);
        Assert.True(bounds.Minimum < 22);
        Assert.True(bounds.Maximum >= 55);
    }

    [Fact]
    public void TimeCoordinatesUseWholeFifteenMinuteWindow()
    {
        var end = DateTimeOffset.Parse("2026-12-01T12:15:00Z");
        var start = end.AddMinutes(-15);
        Assert.Equal(0.5, CompactChartScale.TimePosition(end.AddMinutes(-7.5), start, end), 6);
    }
}
