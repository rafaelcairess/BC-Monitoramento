using BCThermal.Core.Models;
using BCThermal.Core.Services;

namespace BCThermal.Tests;

public sealed class ThermalAnalysisTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 30, 18, 0, 0, TimeSpan.Zero);

    private static ThermalSnapshot Snapshot(double? board, bool online = true) => new(
        online, false, Now, new("CPU", SensorOids.Cpu, "Integer32", "480", 48),
        new("Placa 1", SensorOids.Board1, "Integer32", "360", board),
        new("Placa 2", SensorOids.Board2, "Integer32", "340", 34), "test");

    private static IReadOnlyList<HistoryEntry> History(int minutes, Func<double, double> temperature) =>
        Enumerable.Range(0, minutes * 2 + 1).Select(index =>
        {
            var elapsed = index / 2d;
            return new HistoryEntry(Now.AddMinutes(-minutes + elapsed), temperature(elapsed), 34, 48,
                null, null, null, null, null, ThermalLevel.Stable, false);
        }).ToArray();

    [Fact]
    public void InsufficientHistoryDoesNotPredict()
    {
        var result = new ThermalAnalysisService().Analyze([], Snapshot(36), new AppSettings());
        Assert.Equal(AnalysisState.InsufficientData, result.State);
        Assert.Null(result.SlopeCelsiusPerMinute);
    }

    [Fact]
    public void StableSeriesRemainsStable()
    {
        var service = new ThermalAnalysisService();
        var history = History(15, _ => 36);
        service.Analyze(history, Snapshot(36), new AppSettings());
        var result = service.Analyze(history, Snapshot(36), new AppSettings());
        Assert.Equal(AnalysisState.Stable, result.State);
        Assert.Equal(0, result.SlopeCelsiusPerMinute!.Value, 3);
    }

    [Fact]
    public void ProgressiveHeatingRequiresPersistence()
    {
        var service = new ThermalAnalysisService();
        var history = History(10, minute => 35 + minute * 0.25);
        var first = service.Analyze(history, Snapshot(37.5), new AppSettings());
        var second = service.Analyze(history, Snapshot(37.5), new AppSettings());
        Assert.Equal(AnalysisState.InsufficientData, first.State);
        Assert.Equal(AnalysisState.ProgressiveHeating, second.State);
        Assert.InRange(second.SlopeCelsiusPerMinute!.Value, 0.24, 0.26);
    }

    [Fact]
    public void AbnormalHeatingUsesFifteenMinuteChange()
    {
        var service = new ThermalAnalysisService();
        var history = History(15, minute => 34 + minute * 0.24);
        service.Analyze(history, Snapshot(37.6), new AppSettings());
        var result = service.Analyze(history, Snapshot(37.6), new AppSettings());
        Assert.Equal(AnalysisState.AbnormalHeating, result.State);
        Assert.InRange(result.Delta15Minutes!.Value, 3.5, 3.7);
    }

    [Fact]
    public void CoolingAfterWarningIsRecovery()
    {
        var service = new ThermalAnalysisService();
        var history = History(15, minute => 40 - minute * 0.2);
        service.Analyze(history, Snapshot(37), new AppSettings());
        Assert.Equal(AnalysisState.ThermalRecovery,
            service.Analyze(history, Snapshot(37), new AppSettings()).State);
    }

    [Fact]
    public void OfflineAndCriticalOverrideTrend()
    {
        var service = new ThermalAnalysisService();
        Assert.Equal(AnalysisState.NoCommunication, service.Analyze([], Snapshot(null, false), new AppSettings()).State);
        Assert.Equal(AnalysisState.CriticalTemperature, service.Analyze([], Snapshot(42), new AppSettings()).State);
    }

    [Fact]
    public void LongCollectionGapPreventsTrendClassification()
    {
        var history = new[] { -15, -14, -13, -2, -1, 0 }.Select((minute, index) =>
            new HistoryEntry(Now.AddMinutes(minute), 35 + index, null, null,
                null, null, null, null, null, ThermalLevel.Stable, false)).ToArray();
        var result = new ThermalAnalysisService().Analyze(history, Snapshot(40), new AppSettings());
        Assert.Equal(AnalysisState.InsufficientData, result.State);
    }

    [Fact]
    public void RecentContiguousWindowCanBeAnalyzedAfterOlderGap()
    {
        var old = History(3, _ => 36).Select(row => row with { Timestamp = row.Timestamp.AddMinutes(-12) });
        var recent = History(6, _ => 36);
        var history = old.Concat(recent).ToArray();
        var service = new ThermalAnalysisService();
        service.Analyze(history, Snapshot(36), new AppSettings());
        var result = service.Analyze(history, Snapshot(36), new AppSettings());
        Assert.Equal(AnalysisState.Stable, result.State);
        Assert.InRange(result.AnalyzedMinutes!.Value, 5.9, 6.1);
        Assert.Null(result.Delta10Minutes);
    }

    [Fact]
    public void SparseSixSamplesOverFiveMinutesDoNotProveStability()
    {
        var history = Enumerable.Range(0, 6).Select(index =>
            new HistoryEntry(Now.AddMinutes(index - 5), 36, null, null,
                null, null, null, null, null, ThermalLevel.Stable, false)).ToArray();
        var result = new ThermalAnalysisService().Analyze(history, Snapshot(36), new AppSettings());
        Assert.Equal(AnalysisState.InsufficientData, result.State);
        Assert.Null(result.AnalyzedMinutes);
    }

    [Fact]
    public void OneDegreeInFifteenMinutesIsNotProgressiveHeating()
    {
        var history = History(15, minute => 30 + minute / 15);
        var service = new ThermalAnalysisService();
        service.Analyze(history, Snapshot(31), new AppSettings());
        var result = service.Analyze(history, Snapshot(31), new AppSettings());
        Assert.Equal(AnalysisState.Stable, result.State);
    }
}
