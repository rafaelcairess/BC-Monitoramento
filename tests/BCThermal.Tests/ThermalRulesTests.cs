using BCThermal.Core.Models;
using BCThermal.Core.Services;

namespace BCThermal.Tests;

public sealed class ThermalRulesTests
{
    [Fact]
    public void NewInstallationStartsInRealMode() => Assert.False(new AppSettings().SimulationEnabled);

    [Fact]
    public void Ccr1072ValidatedDefaultDivisors()
    {
        var settings = new AppSettings();
        Assert.Equal(1, settings.CpuDivisor);
        Assert.Equal(1, settings.Board1Divisor);
        Assert.Equal(1, settings.Board2Divisor);
        Assert.Equal(1, settings.FanDivisor);
        Assert.Equal(10, settings.PowerDivisor);
        Assert.Equal(10, settings.VoltageDivisor);
        Assert.Equal(10, settings.CurrentDivisor);
    }

    private static ThermalSnapshot Snapshot(double? board, bool online = true) => new(
        online, false, DateTimeOffset.Now,
        new("CPU", SensorOids.Cpu, "Integer32", "500", 50),
        new("Placa 1", SensorOids.Board1, "Integer32", "390", board),
        new("Placa 2", SensorOids.Board2, "Integer32", "340", 34), "test");

    [Theory]
    [InlineData(38.9, ThermalLevel.Stable)]
    [InlineData(39, ThermalLevel.Warning)]
    [InlineData(41.9, ThermalLevel.Warning)]
    [InlineData(42, ThermalLevel.Critical)]
    public void EvaluatesBoardOneThresholds(double value, ThermalLevel expected) =>
        Assert.Equal(expected, ThermalRules.Evaluate(Snapshot(value), new AppSettings()));

    [Fact]
    public void OfflineOrMissingBoardReadingIsUnavailable()
    {
        Assert.Equal(ThermalLevel.Unavailable, ThermalRules.Evaluate(Snapshot(36, false), new AppSettings()));
        Assert.Equal(ThermalLevel.Unavailable, ThermalRules.Evaluate(Snapshot(null), new AppSettings()));
    }

    [Fact]
    public void CpuTemperatureDoesNotSetBoardAlarm() =>
        Assert.Equal(ThermalLevel.Stable, ThermalRules.Evaluate(Snapshot(36), new AppSettings()));

    [Fact]
    public async Task SimulationCoversLossAndRecovery()
    {
        var settings = new AppSettings { Scenario = SimulationScenario.Recovery };
        var collector = new SimulationCollector();
        var first = await collector.ReadAsync(settings, "", CancellationToken.None);
        var second = await collector.ReadAsync(settings, "", CancellationToken.None);
        var third = await collector.ReadAsync(settings, "", CancellationToken.None);
        Assert.False(first.IsOnline);
        Assert.Null(first.Board1.Celsius);
        Assert.False(second.IsOnline);
        Assert.True(third.IsOnline);
        Assert.True(third.IsSimulated);
    }

    [Fact]
    public void InvalidThresholdOrderIsRejected() =>
        Assert.NotEmpty(ThermalRules.Validate(new AppSettings { WarningCelsius = 42, CriticalCelsius = 39 }));

    [Fact]
    public async Task HardwareSimulationKeepsZeroForUnusedPsu()
    {
        var reading = await new SimulationHardwareCollector().ReadAsync(new AppSettings(), "", CancellationToken.None);
        Assert.True(reading.IsSimulated);
        Assert.Equal(7077, reading.Value(SensorOids.Fan1));
        Assert.Equal(0, reading.Value(SensorOids.Psu2Voltage));
        Assert.Equal(0, reading.Value(SensorOids.Psu2Current));
    }

    [Theory]
    [InlineData(SimulationScenario.Gradual, ThermalLevel.Stable, ThermalLevel.Critical)]
    [InlineData(SimulationScenario.Cooling, ThermalLevel.Critical, ThermalLevel.Stable)]
    public async Task SimulationChangesTemperatureOverTime(SimulationScenario scenario, ThermalLevel firstLevel, ThermalLevel lastLevel)
    {
        var settings = new AppSettings { Scenario = scenario };
        var collector = new SimulationCollector();
        var first = await collector.ReadAsync(settings, "", CancellationToken.None);
        ThermalSnapshot last = first;
        for (var index = 0; index < 200; index++) last = await collector.ReadAsync(settings, "", CancellationToken.None);
        Assert.Equal(firstLevel, ThermalRules.Evaluate(first, settings));
        Assert.Equal(lastLevel, ThermalRules.Evaluate(last, settings));
        collector.Reset();
        Assert.Equal(first.Board1.Celsius, (await collector.ReadAsync(settings, "", CancellationToken.None)).Board1.Celsius);
    }
}
