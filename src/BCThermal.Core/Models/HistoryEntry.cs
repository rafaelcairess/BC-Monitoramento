namespace BCThermal.Core.Models;

public sealed record HistoryEntry(
    DateTimeOffset Timestamp,
    double? Board1,
    double? Board2,
    double? Cpu,
    double? Fan1Rpm,
    double? Fan2Rpm,
    double? Fan3Rpm,
    double? Fan4Rpm,
    double? PowerWatts,
    ThermalLevel Level,
    bool IsSimulated);
