namespace BCThermal.Core.Models;

public enum ThermalLevel { Unavailable, Stable, Warning, Critical }
public enum SimulationScenario { Stable, Warning, Critical, Offline, Recovery, Gradual, Cooling }

public sealed record SensorReading(string Name, string Oid, string DataType, string RawValue, double? Celsius);

public sealed record SnmpTextReading(string Name, string Oid, string DataType, string RawValue, string? Value);

public sealed record DeviceIdentification(
    DateTimeOffset Timestamp,
    SnmpTextReading Identity,
    SnmpTextReading BoardName,
    SnmpTextReading RouterOsVersion);

public sealed record ThermalSnapshot(
    bool IsOnline,
    bool IsSimulated,
    DateTimeOffset Timestamp,
    SensorReading Cpu,
    SensorReading Board1,
    SensorReading Board2,
    string Detail);

public sealed record HardwareReading(string Name, string Oid, string DataType, string RawValue, double? Value, string Unit);

public sealed record HardwareSnapshot(
    bool IsOnline,
    bool IsSimulated,
    DateTimeOffset Timestamp,
    IReadOnlyDictionary<string, HardwareReading> Sensors,
    string Detail)
{
    public HardwareReading? Get(string oid) => Sensors.GetValueOrDefault(oid);
    public double? Value(string oid) => Get(oid)?.Value;
}

public sealed class AppSettings
{
    public string DeviceAddress { get; set; } = "192.0.2.1";
    public int SnmpPort { get; set; } = 161;
    public int PollSeconds { get; set; } = 5;
    public int TimeoutMilliseconds { get; set; } = 2000;
    public double WarningCelsius { get; set; } = 39;
    public double CriticalCelsius { get; set; } = 42;
    public double CpuDivisor { get; set; } = 1;
    public double Board1Divisor { get; set; } = 1;
    public double Board2Divisor { get; set; } = 1;
    public double FanDivisor { get; set; } = 1;
    public double PowerDivisor { get; set; } = 10;
    public double VoltageDivisor { get; set; } = 10;
    public double CurrentDivisor { get; set; } = 10;
    public int HardwarePollSeconds { get; set; } = 15;
    public int HistoryWriteSeconds { get; set; } = 30;
    public int HistoryRetentionDays { get; set; } = 90;
    public double TrendObserveTenMinutes { get; set; } = 2;
    public double TrendAbnormalFifteenMinutes { get; set; } = 3;
    public bool SimulationEnabled { get; set; }
    public SimulationScenario Scenario { get; set; } = SimulationScenario.Stable;
    public bool AlwaysOnTop { get; set; }
    public bool StartWithWindows { get; set; }
    public bool TrayHintShown { get; set; }
}
