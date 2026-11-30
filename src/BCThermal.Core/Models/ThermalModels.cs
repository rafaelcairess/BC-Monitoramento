namespace BCThermal.Core.Models;

public enum ThermalLevel { Unavailable, Stable, Warning, Critical }
public enum SimulationScenario { Stable, Warning, Critical, Offline, Recovery, Gradual }

public sealed record SensorReading(string Name, string Oid, string DataType, string RawValue, double? Celsius);

public sealed record ThermalSnapshot(
    bool IsOnline,
    bool IsSimulated,
    DateTimeOffset Timestamp,
    SensorReading Cpu,
    SensorReading Board1,
    SensorReading Board2,
    string Detail);

public sealed class AppSettings
{
    public string DeviceAddress { get; set; } = "192.0.2.1";
    public int SnmpPort { get; set; } = 161;
    public int PollSeconds { get; set; } = 5;
    public int TimeoutMilliseconds { get; set; } = 2000;
    public double WarningCelsius { get; set; } = 39;
    public double CriticalCelsius { get; set; } = 42;
    public double CpuDivisor { get; set; } = 10;
    public double Board1Divisor { get; set; } = 10;
    public double Board2Divisor { get; set; } = 10;
    public bool SimulationEnabled { get; set; } = true;
    public SimulationScenario Scenario { get; set; } = SimulationScenario.Stable;
    public bool AlwaysOnTop { get; set; }
}
