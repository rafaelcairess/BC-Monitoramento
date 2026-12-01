using System.Globalization;
using BCThermal.Core.Models;

namespace BCThermal.Core.Services;

public enum AnalysisState
{
    InsufficientData, Stable, ProgressiveHeating, AbnormalHeating,
    CriticalTemperature, ThermalRecovery, NoCommunication
}

public sealed record ThermalAnalysisResult(
    AnalysisState State,
    string Summary,
    string Explanation,
    double? Delta5Minutes,
    double? Delta10Minutes,
    double? Delta15Minutes,
    double? SlopeCelsiusPerMinute,
    double? RecentAverage,
    double? DistanceToWarning,
    double? DistanceToCritical,
    bool PersistentHeating)
{
    public double? AnalyzedMinutes { get; init; }
}

public sealed class ThermalAnalysisService
{
    private AnalysisState _committed = AnalysisState.InsufficientData;
    private AnalysisState? _pending;
    private int _pendingCount;

    public void Reset()
    {
        _committed = AnalysisState.InsufficientData;
        _pending = null;
        _pendingCount = 0;
    }

    public ThermalAnalysisResult Analyze(IReadOnlyList<HistoryEntry> history, ThermalSnapshot? current, AppSettings settings)
    {
        if (current is null || !current.IsOnline || current.Board1.Celsius is not double currentValue)
            return CommitImmediately(Create(AnalysisState.NoCommunication));

        var now = current.Timestamp;
        var samples = history.Where(entry => entry.Timestamp >= now.AddMinutes(-15) && entry.Timestamp <= now &&
            entry.Board1 is double value && double.IsFinite(value) && entry.IsSimulated == current.IsSimulated)
            .Select(entry => (entry.Timestamp, Value: entry.Board1!.Value)).ToList();
        if (samples.Count == 0 || samples[^1].Timestamp < now.AddSeconds(-5))
            samples.Add((now, currentValue));
        samples = samples.OrderBy(item => item.Timestamp).ToList();

        var warningDistance = settings.WarningCelsius - currentValue;
        var criticalDistance = settings.CriticalCelsius - currentValue;
        if (currentValue >= settings.CriticalCelsius)
            return CommitImmediately(Create(AnalysisState.CriticalTemperature,
                distanceWarning: warningDistance, distanceCritical: criticalDistance));

        var maxGap = TimeSpan.FromSeconds(Math.Max(120, settings.HistoryWriteSeconds * 2.5));
        var startIndex = 0;
        for (var index = 1; index < samples.Count; index++)
            if (samples[index].Timestamp - samples[index - 1].Timestamp > maxGap) startIndex = index;
        samples = samples.Skip(startIndex).ToList();
        var spanMinutes = samples.Count == 0 ? 0 : (samples[^1].Timestamp - samples[0].Timestamp).TotalMinutes;
        var expectedSamples = spanMinutes * 60 / settings.HistoryWriteSeconds + 1;
        if (samples.Count < 6 || spanMinutes < 5 || samples.Count < expectedSamples * 0.7)
            return CommitImmediately(Create(AnalysisState.InsufficientData,
                distanceWarning: warningDistance, distanceCritical: criticalDistance));

        double? Delta(int minutes)
        {
            var target = now.AddMinutes(-minutes);
            var previous = samples.Where(item => Math.Abs((item.Timestamp - target).TotalSeconds) <= 60)
                .OrderBy(item => Math.Abs((item.Timestamp - target).TotalSeconds)).FirstOrDefault();
            return previous.Timestamp == default ? null : currentValue - previous.Value;
        }

        var delta5 = Delta(5);
        var delta10 = Delta(10);
        var delta15 = Delta(15);
        var recent = samples.Where(item => item.Timestamp >= now.AddMinutes(-5)).ToList();
        var average = recent.Average(item => item.Value);
        var first = samples[0].Timestamp;
        var xs = samples.Select(item => (item.Timestamp - first).TotalMinutes).ToArray();
        var meanX = xs.Average();
        var meanY = samples.Average(item => item.Value);
        var denominator = xs.Sum(x => Math.Pow(x - meanX, 2));
        var slope = denominator <= 0 ? 0 : samples.Select((item, index) =>
            (xs[index] - meanX) * (item.Value - meanY)).Sum() / denominator;
        var recentSteps = samples.Zip(samples.Skip(1), (a, b) => b.Value - a.Value).ToArray();
        var positiveRatio = recentSteps.Length == 0 ? 0 : recentSteps.Count(change => change > 0.02) / (double)recentSteps.Length;
        var persistent = positiveRatio >= 0.65 && slope >= 0.1;
        var wasElevated = samples.Any(item => item.Timestamp < now.AddMinutes(-1) && item.Value >= settings.WarningCelsius);

        var candidate = wasElevated && currentValue < settings.WarningCelsius && slope <= -0.1
            ? AnalysisState.ThermalRecovery
            : delta15 >= settings.TrendAbnormalFifteenMinutes && persistent
                ? AnalysisState.AbnormalHeating
                : (delta10 >= settings.TrendObserveTenMinutes ||
                    delta10 is null && delta5 >= settings.TrendObserveTenMinutes / 2) && persistent
                    ? AnalysisState.ProgressiveHeating
                    : AnalysisState.Stable;
        if (candidate == _committed) { _pending = null; _pendingCount = 0; }
        else if (candidate == _pending) { _pendingCount++; }
        else { _pending = candidate; _pendingCount = 1; }
        if (_pendingCount >= 2) { _committed = candidate; _pending = null; _pendingCount = 0; }

        return Create(_committed, delta5, delta10, delta15, slope, average,
            warningDistance, criticalDistance, persistent, spanMinutes);
    }

    private ThermalAnalysisResult CommitImmediately(ThermalAnalysisResult result)
    {
        _committed = result.State;
        _pending = null;
        _pendingCount = 0;
        return result;
    }

    private static ThermalAnalysisResult Create(AnalysisState state,
        double? delta5 = null, double? delta10 = null, double? delta15 = null,
        double? slope = null, double? average = null, double? distanceWarning = null,
        double? distanceCritical = null, bool persistent = false, double? analyzedMinutes = null)
    {
        var culture = CultureInfo.GetCultureInfo("pt-BR");
        string Number(double? value) => value?.ToString("+0.#;-0.#;0", culture) ?? "indisponível";
        var summary = state switch
        {
            AnalysisState.NoCommunication => "Sem comunicação com o equipamento.",
            AnalysisState.CriticalTemperature => "Temperatura crítica.",
            AnalysisState.AbnormalHeating => "Aquecimento anormal detectado.",
            AnalysisState.ProgressiveHeating => "Aquecimento progressivo detectado.",
            AnalysisState.ThermalRecovery => "Recuperação térmica.",
            AnalysisState.Stable => "Temperatura estável.",
            _ => "Histórico insuficiente para análise."
        };
        var explanation = state switch
        {
            AnalysisState.NoCommunication => "A leitura atual está indisponível. A análise de tendência foi suspensa até a comunicação voltar.",
            AnalysisState.CriticalTemperature => "A Placa 1 atingiu o limite crítico configurado. É necessária inspeção física.",
            AnalysisState.AbnormalHeating => $"A Placa 1 subiu {Number(delta15)} °C em 15 minutos e o aumento persistiu nas amostras. Recomenda-se verificar a refrigeração.",
            AnalysisState.ProgressiveHeating => delta10 is null
                ? $"A Placa 1 subiu {Number(delta5)} °C em 5 minutos com tendência persistente. Acompanhe a refrigeração."
                : $"A Placa 1 subiu {Number(delta10)} °C em 10 minutos com tendência persistente. Acompanhe a refrigeração.",
            AnalysisState.ThermalRecovery => "A Placa 1 voltou abaixo do limite de atenção após temperatura elevada e apresenta tendência de queda.",
            AnalysisState.Stable => "Não foi detectado aquecimento persistente na janela analisada.",
            _ => "São necessárias amostras válidas distribuídas por pelo menos cinco minutos para analisar a tendência."
        };
        return new(state, summary, explanation, delta5, delta10, delta15, slope, average,
            distanceWarning, distanceCritical, persistent) { AnalyzedMinutes = analyzedMinutes };
    }
}
