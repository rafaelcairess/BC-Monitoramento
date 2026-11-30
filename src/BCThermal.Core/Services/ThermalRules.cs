using BCThermal.Core.Models;

namespace BCThermal.Core.Services;

public static class ThermalRules
{
    public static ThermalLevel Evaluate(ThermalSnapshot? snapshot, AppSettings settings)
    {
        if (snapshot is null || !snapshot.IsOnline || snapshot.Board1.Celsius is not double value ||
            !double.IsFinite(value) || value < -50 || value > 200)
            return ThermalLevel.Unavailable;
        if (value >= settings.CriticalCelsius) return ThermalLevel.Critical;
        if (value >= settings.WarningCelsius) return ThermalLevel.Warning;
        return ThermalLevel.Stable;
    }

    public static string Description(ThermalLevel level) => level switch
    {
        ThermalLevel.Stable => "Temperatura estável.",
        ThermalLevel.Warning => "Temperatura elevada — possível falha de refrigeração.",
        ThermalLevel.Critical => "Temperatura crítica — inspeção física necessária.",
        _ => "Sem comunicação ou leitura válida do equipamento."
    };

    public static IReadOnlyList<string> Validate(AppSettings settings)
    {
        var errors = new List<string>();
        if (!System.Net.IPAddress.TryParse(settings.DeviceAddress, out var address) ||
            address.AddressFamily != System.Net.Sockets.AddressFamily.InterNetwork)
            errors.Add("Informe um endereço IPv4 válido.");
        if (settings.SnmpPort is < 1 or > 65535) errors.Add("A porta deve estar entre 1 e 65535.");
        if (settings.PollSeconds is < 2 or > 3600) errors.Add("O intervalo deve estar entre 2 e 3600 segundos.");
        if (settings.TimeoutMilliseconds is < 100 or > 30000) errors.Add("O timeout deve estar entre 100 e 30000 ms.");
        if (settings.HardwarePollSeconds is < 5 or > 3600) errors.Add("O intervalo de hardware deve estar entre 5 e 3600 segundos.");
        if (settings.HistoryWriteSeconds is < 10 or > 3600) errors.Add("O intervalo de histórico deve estar entre 10 e 3600 segundos.");
        if (settings.HardwarePollSeconds < settings.PollSeconds || settings.HistoryWriteSeconds < settings.PollSeconds)
            errors.Add("Os intervalos de hardware e histórico devem ser iguais ou maiores que o intervalo de temperatura.");
        if (settings.HistoryRetentionDays is < 1 or > 3650) errors.Add("A retenção deve estar entre 1 e 3650 dias.");
        if (!double.IsFinite(settings.TrendObserveTenMinutes) || settings.TrendObserveTenMinutes <= 0 ||
            !double.IsFinite(settings.TrendAbnormalFifteenMinutes) || settings.TrendAbnormalFifteenMinutes <= 0)
            errors.Add("Os limites de tendência devem ser positivos.");
        if (!double.IsFinite(settings.WarningCelsius) || !double.IsFinite(settings.CriticalCelsius) ||
            settings.WarningCelsius >= settings.CriticalCelsius)
            errors.Add("O limite de atenção deve ser menor que o crítico.");
        if (settings.CpuDivisor <= 0 || settings.Board1Divisor <= 0 || settings.Board2Divisor <= 0 ||
            !double.IsFinite(settings.CpuDivisor) || !double.IsFinite(settings.Board1Divisor) || !double.IsFinite(settings.Board2Divisor))
            errors.Add("Os divisores de escala devem ser positivos.");
        if (new[] { settings.FanDivisor, settings.PowerDivisor, settings.VoltageDivisor, settings.CurrentDivisor }
            .Any(value => !double.IsFinite(value) || value <= 0))
            errors.Add("Os divisores de hardware devem ser positivos.");
        return errors;
    }
}
