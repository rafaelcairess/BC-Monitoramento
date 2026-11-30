using BCThermal.Core.Models;

namespace BCThermal.Core.Services;

public static class CompatibilityAssessment
{
    public const string ExpectedModel = "CCR1072-1G-8S+";

    public static string? Warning(ThermalSnapshot? temperatures, HardwareSnapshot? hardware,
        DeviceIdentification? identification)
    {
        if (temperatures?.IsOnline != true) return null;
        var issues = new List<string>();
        var model = identification?.BoardName.Value;
        if (!string.IsNullOrWhiteSpace(model) &&
            !model.Equals(ExpectedModel, StringComparison.OrdinalIgnoreCase))
            issues.Add($"modelo identificado: {model}");
        var missing = new List<string>();
        if (!ValidTemperature(temperatures.Board1.Celsius)) missing.Add("Placa 1");
        if (!ValidTemperature(temperatures.Cpu.Celsius)) missing.Add("CPU");
        if (!ValidTemperature(temperatures.Board2.Celsius)) missing.Add("Placa 2");
        if (hardware?.IsOnline == true)
        {
            foreach (var (name, oid) in new[]
            {
                ("Fan 1", SensorOids.Fan1), ("Fan 2", SensorOids.Fan2),
                ("Fan 3", SensorOids.Fan3), ("Fan 4", SensorOids.Fan4),
                ("Consumo", SensorOids.Power), ("Fonte 1", SensorOids.Psu1Voltage),
                ("Fonte 2", SensorOids.Psu2Voltage)
            })
                if (hardware.Value(oid) is null) missing.Add(name);
        }
        if (missing.Count > 0) issues.Add($"sensores indisponíveis: {string.Join(", ", missing)}");
        return issues.Count == 0 ? null : $"Compatibilidade não confirmada — {string.Join("; ", issues)}.";
    }

    private static bool ValidTemperature(double? value) => value is double number &&
        double.IsFinite(number) && number is >= -50 and <= 200;
}
