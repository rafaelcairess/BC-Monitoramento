using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Media;
using BCThermal.Core.Models;
using BCThermal.Core.Services;
using BCThermal.Services;
using LiveChartsCore;
using LiveChartsCore.Defaults;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using SkiaSharp;

namespace BCThermal.ViewModels;

public sealed partial class MainViewModel
{
    private static readonly CultureInfo Pt = CultureInfo.GetCultureInfo("pt-BR");
    private readonly SnmpHardwareCollector _snmpHardware = new();
    private readonly SnmpIdentificationCollector _snmpIdentification = new();
    private readonly SimulationHardwareCollector _simulationHardware = new();
    private readonly ThermalAnalysisService _analysis = new();
    private HistoryStore _realHistory = null!;
    private HistoryStore _simulationHistory = null!;
    private HardwareSnapshot? _hardware;
    private DeviceIdentification? _identification;
    private string? _identificationError;
    private string? _hardwareError;
    private DateTimeOffset _lastIdentificationAttempt = DateTimeOffset.MinValue;
    private ThermalAnalysisResult? _analysisResult;
    private IReadOnlyList<HistoryEntry> _recent = [];
    private IReadOnlyList<HistoryEntry> _chartRows = [];
    private DateTimeOffset _lastHardwareAttempt = DateTimeOffset.MinValue;
    private DateTimeOffset _lastHistoryWrite = DateTimeOffset.MinValue;
    private DateTimeOffset? _lastHistorySuccess;
    private string? _historyError;
    private DateTimeOffset _lastHistoryLog = DateTimeOffset.MinValue;
    private DateTimeOffset _lastPurge = DateTimeOffset.MinValue;
    private bool _historyVisible;
    private Task? _chartRefreshTask;
    private bool _chartRefreshRequested;
    private int _chartRequestVersion;
    private int _historyMinutes = 15;
    private double _chartWidth = 600;
    private bool _hasChartData;
    private DateTimeOffset _chartStart = DateTimeOffset.Now.AddMinutes(-15);
    private bool _showCpu;
    private bool _showBoard2;

    private HistoryStore ActiveHistory => Settings.SimulationEnabled ? _simulationHistory : _realHistory;
    public ISeries[] ChartSeries { get; private set; } = [];
    public Axis[] ChartXAxes { get; private set; } = [];
    public Axis[] ChartYAxes { get; private set; } = [];
    public string HistoryStatsText { get; private set; } = "Aguardando histórico.";
    public string HistoryCoverageText { get; private set; } = "Cobertura do histórico: aguardando registros.";
    public bool HasChartData => _hasChartData;
    public string HistoryDataMessage { get; private set; } = "Aguardando leituras da Placa 1 neste período.";
    public IReadOnlyList<IReadOnlyList<HistoryPoint>> CompactHistorySegments { get; private set; } = [];
    public DateTimeOffset CompactChartEnd { get; private set; } = DateTimeOffset.Now;
    public bool ShowCpu { get => _showCpu; set { _showCpu = value; RebuildChart(); Notify(nameof(ShowCpu)); } }
    public bool ShowBoard2 { get => _showBoard2; set { _showBoard2 = value; RebuildChart(); Notify(nameof(ShowBoard2)); } }
    public int HistoryMinutes => _historyMinutes;
    public string AnalysisSummary => _analysisResult?.Summary ?? "Coletando histórico para análise.";
    public string AnalysisExplanation => _analysisResult?.Explanation ?? "Aguardando amostras válidas.";
    public string AnalysisWindowText => _analysisResult?.AnalyzedMinutes is double minutes
        ? $"Janela analisada: {minutes.ToString("0.#", Pt)} min" : "";
    public Visibility AnalysisWindowVisibility => _analysisResult?.AnalyzedMinutes is null
        ? Visibility.Collapsed : Visibility.Visible;
    public Brush AnalysisAccent => _analysisResult?.State switch
    {
        AnalysisState.CriticalTemperature => CriticalAccent,
        AnalysisState.AbnormalHeating or AnalysisState.ProgressiveHeating => WarningAccent,
        AnalysisState.Stable or AnalysisState.ThermalRecovery => StableAccent,
        _ => UnavailableAccent
    };
    public string AnalysisDelta5 => SignedUnit(_analysisResult?.Delta5Minutes, "°C");
    public string AnalysisDelta10 => SignedUnit(_analysisResult?.Delta10Minutes, "°C");
    public string AnalysisDelta15 => SignedUnit(_analysisResult?.Delta15Minutes, "°C");
    public string AnalysisSlope => SignedUnit(_analysisResult?.SlopeCelsiusPerMinute, "°C/min");
    public string AnalysisAverage => Temp(_analysisResult?.RecentAverage);
    public string AnalysisToWarning => SignedUnit(_analysisResult?.DistanceToWarning, "°C");
    public string AnalysisToCritical => SignedUnit(_analysisResult?.DistanceToCritical, "°C");
    public string AnalysisPersistent => _analysisResult?.SlopeCelsiusPerMinute is null ? "—" :
        _analysisResult.PersistentHeating ? "Sim" : "Não";
    public Visibility AnalysisTrendVisibility => _analysisResult?.SlopeCelsiusPerMinute is null
        ? Visibility.Collapsed : Visibility.Visible;
    public Visibility AnalysisMarginsVisibility => _analysisResult?.DistanceToWarning is null
        ? Visibility.Collapsed : Visibility.Visible;
    public string Fan1Rpm => HardwareText(SensorOids.Fan1, "RPM", "0");
    public string Fan2Rpm => HardwareText(SensorOids.Fan2, "RPM", "0");
    public string Fan3Rpm => HardwareText(SensorOids.Fan3, "RPM", "0");
    public string Fan4Rpm => HardwareText(SensorOids.Fan4, "RPM", "0");
    public double? Fan1Value => HardwareValue(SensorOids.Fan1);
    public double? Fan2Value => HardwareValue(SensorOids.Fan2);
    public double? Fan3Value => HardwareValue(SensorOids.Fan3);
    public double? Fan4Value => HardwareValue(SensorOids.Fan4);
    public string Power => HardwareText(SensorOids.Power, "W", "0.#");
    public string Psu1Voltage => HardwareText(SensorOids.Psu1Voltage, "V", "0.#");
    public string Psu2Voltage => HardwareText(SensorOids.Psu2Voltage, "V", "0.#");
    public string Psu1Current => HardwareText(SensorOids.Psu1Current, "A", "0.#");
    public string Psu2Current => HardwareText(SensorOids.Psu2Current, "A", "0.#");
    public string HardwareStatus => _snapshot?.IsOnline != true || _lastHardwareAttempt == DateTimeOffset.MinValue ? "" :
        _hardware?.IsOnline != true ? "Sensores de hardware indisponíveis" :
        _hardware.Sensors.Values.Any(item => item.Value is null) ? "Leitura de hardware parcial" : "";
    public string DeviceModel => Settings.SimulationEnabled || _snapshot?.IsOnline != true || _identification?.BoardName.Value is not string model
        ? "" : $"Modelo: {model}";
    public string RouterOsDisplay => Settings.SimulationEnabled || _snapshot?.IsOnline != true || _identification?.RouterOsVersion.Value is not string version
        ? "" : $"RouterOS {version}";
    public string? CompatibilityWarning
    {
        get
        {
            if (Settings.SimulationEnabled) return null;
            var warning = CompatibilityAssessment.Warning(_snapshot, _hardware, _identification);
            if (_snapshot?.IsOnline == true && _lastHardwareAttempt != DateTimeOffset.MinValue &&
                _hardware is null && _hardwareError is not null)
                return warning is null ? "Sensores de hardware não confirmados; consulte o diagnóstico SNMP." :
                    warning + " Sensores de hardware não confirmados.";
            return warning;
        }
    }
    private string IdentificationDiagnostics => _identification is null
        ? $"Identificação: sem resposta válida. {_identificationError}"
        : $"Identificação consultada: {_identification.Timestamp:dd/MM/yyyy HH:mm:ss}\n" +
          string.Join("\n\n", new[] { _identification.Identity, _identification.BoardName, _identification.RouterOsVersion }
              .Select(item => $"{item.Name}\nOID: {item.Oid}\nTipo: {item.DataType} · Bruto: {item.RawValue} · Interpretado: {item.Value ?? "—"}")) +
          (_identificationError is null ? "" : $"\nÚltimo erro de identificação: {_identificationError}");
    private string HardwareDiagnostics => _hardware is null ? "Hardware: nenhuma resposta recebida." :
        $"Hardware: {_hardware.Detail}\n" + string.Join("\n\n", SensorOids.Hardware.Select(oid => _hardware.Get(oid))
            .OfType<HardwareReading>().Select(item => $"{item.Name}\nOID: {item.Oid}\nTipo: {item.DataType} · Bruto: {item.RawValue} · Interpretado: {HardwareText(item.Oid, item.Unit, "0.#")}"));

    private void InitializeMonitoring()
    {
        var directory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BCThermal");
        _realHistory = new HistoryStore(Path.Combine(directory, "history.sqlite"), false);
        _simulationHistory = new HistoryStore(Path.Combine(directory, "history-simulation.sqlite"), true);
        var labels = new SolidColorPaint(new SKColor(188, 194, 200));
        var separators = new SolidColorPaint(new SKColor(56, 59, 64));
        ChartXAxes = [new Axis { Labeler = value => _chartStart.AddMinutes(value).LocalDateTime.ToString(_historyMinutes >= 10080 ? "dd/MM" : _historyMinutes >= 360 ? "dd/MM HH:mm" : "HH:mm"), TextSize = 11, LabelsPaint = labels, SeparatorsPaint = separators, MinLimit = 0, MaxLimit = 15 }];
        ChartYAxes = [new Axis { Name = "°C", TextSize = 11, LabelsPaint = labels, NamePaint = labels,
            SeparatorsPaint = separators, Labeler = value => value.ToString("0.#", Pt) + "°" }];
        SetChartWidth(_chartWidth);
    }

    private void ResetMonitoring()
    {
        _hardware = null;
        _identification = null;
        _identificationError = _hardwareError = null;
        _lastIdentificationAttempt = DateTimeOffset.MinValue;
        _recent = [];
        _chartRows = [];
        _analysis.Reset();
        _analysisResult = null;
        _lastHardwareAttempt = _lastHistoryWrite = _lastPurge = DateTimeOffset.MinValue;
        _lastHistorySuccess = null;
        _historyError = null;
        _lastHistoryLog = DateTimeOffset.MinValue;
        BuildSparkline();
        RebuildChart();
    }

    private async Task AfterPollAsync(AppSettings settings, string community, CancellationToken token)
    {
        var version = _settingsVersion;
        var now = DateTimeOffset.Now;
        if (_snapshot?.IsOnline != true) _hardware = null;
        if (_snapshot?.IsOnline == true && now - _lastHardwareAttempt >= TimeSpan.FromSeconds(settings.HardwarePollSeconds))
        {
            _lastHardwareAttempt = now;
            try
            {
                var collector = settings.SimulationEnabled ? (IHardwareCollector)_simulationHardware : _snmpHardware;
                var result = await collector.ReadAsync(settings, community, token);
                if (version == _settingsVersion) { _hardware = result; _hardwareError = null; }
            }
            catch (OperationCanceledException) when (!token.IsCancellationRequested) { _hardware = null; _hardwareError = "Tempo limite da consulta de hardware."; }
            catch (TimeoutException) { _hardware = null; _hardwareError = "Tempo limite da consulta de hardware."; }
            catch (OperationCanceledException) { throw; }
            catch (Exception ex) { LocalLog.Error("Falha na coleta de hardware", ex); _hardware = null; _hardwareError = ex.GetType().Name; }
        }
        if (version != _settingsVersion) return;
        if (!settings.SimulationEnabled && _snapshot?.IsOnline == true &&
            now - _lastIdentificationAttempt >= TimeSpan.FromMinutes(5))
        {
            _lastIdentificationAttempt = now;
            try
            {
                var identified = await _snmpIdentification.ReadAsync(settings, community, token);
                if (version == _settingsVersion) { _identification = identified; _identificationError = null; }
            }
            catch (OperationCanceledException) when (!token.IsCancellationRequested) { _identificationError = "Tempo limite da identificação."; }
            catch (TimeoutException) { _identificationError = "Tempo limite da identificação."; }
            catch (OperationCanceledException) { throw; }
            catch (Exception ex) { LocalLog.Error("Falha na identificação SNMP", ex); _identificationError = ex.GetType().Name; }
        }
        if (_snapshot?.IsOnline != true) _lastIdentificationAttempt = DateTimeOffset.MinValue;
        if (version != _settingsVersion) return;
        now = DateTimeOffset.Now;
        if (now - _lastHistoryWrite >= TimeSpan.FromSeconds(settings.HistoryWriteSeconds))
        {
            var row = new HistoryEntry(now, ValidTemperature(_snapshot?.Board1.Celsius),
                ValidTemperature(_snapshot?.Board2.Celsius), ValidTemperature(_snapshot?.Cpu.Celsius),
                HardwareValue(SensorOids.Fan1), HardwareValue(SensorOids.Fan2), HardwareValue(SensorOids.Fan3),
                HardwareValue(SensorOids.Fan4), HardwareValue(SensorOids.Power),
                ThermalRules.Evaluate(_snapshot, settings), settings.SimulationEnabled);
            var historyStore = settings.SimulationEnabled ? _simulationHistory : _realHistory;
            try
            {
                await historyStore.AppendAsync(row, token);
                if (version != _settingsVersion) return;
                _lastHistoryWrite = now;
                _lastHistorySuccess = now;
                _historyError = null;
                _recent = await historyStore.QueryAsync(now.AddMinutes(-16), now, token);
                if (version != _settingsVersion) return;
                BuildSparkline();
                if (_historyVisible) QueueChartRefresh();
            }
            catch (OperationCanceledException) { throw; }
            catch (Exception ex)
            {
                var detail = $"Falha de gravação ou consulta ({ex.GetType().Name}).";
                if (_historyError != detail || now - _lastHistoryLog >= TimeSpan.FromMinutes(5))
                {
                    LocalLog.Error("Falha no histórico SQLite", ex);
                    _lastHistoryLog = now;
                }
                _historyError = detail;
                HistoryCoverageText = "Histórico não atualizado. Consulte Configurações → Diagnóstico SNMP.";
                Notify(nameof(HistoryCoverageText));
            }
        }
        if (now - _lastPurge >= TimeSpan.FromDays(1))
        {
            try
            {
                await (settings.SimulationEnabled ? _simulationHistory : _realHistory)
                    .PurgeAsync(settings.HistoryRetentionDays, now, token);
                if (version == _settingsVersion) _lastPurge = now;
            }
            catch (OperationCanceledException) { throw; }
            catch (Exception ex) { LocalLog.Error("Falha na retenção SQLite", ex); }
        }
        if (version == _settingsVersion) _analysisResult = _analysis.Analyze(_recent, _snapshot, settings);
    }

    public async Task SetHistoryVisibleAsync(bool visible)
    {
        _historyVisible = visible;
        if (visible) await LoadChartAsync(_stop.Token);
    }

    public async Task SelectHistoryRangeAsync(int minutes)
    {
        if (minutes is not (15 or 60 or 360 or 1440 or 10080)) return;
        _historyMinutes = minutes;
        Notify(nameof(HistoryMinutes));
        SetChartWidth(_chartWidth);
        await LoadChartAsync(_stop.Token);
    }

    public void SetChartWidth(double width)
    {
        if (!double.IsFinite(width) || width <= 0 || ChartXAxes.Length == 0) return;
        _chartWidth = width;
        var labelWidth = _historyMinutes >= 360 && _historyMinutes < 10080 ? 94 : 64;
        var slots = Math.Clamp((int)(width / labelWidth), 2, 8);
        var minimum = _historyMinutes / (double)(slots - 1);
        var steps = new[] { 1d, 2, 3, 5, 10, 15, 20, 30, 60, 90, 120, 180, 240, 360, 720, 1440, 2880, 5040, 10080 };
        var step = steps.First(value => value >= minimum);
        if (Math.Abs(ChartXAxes[0].MinStep - step) < 0.001) return;
        ChartXAxes[0].MinStep = step;
        Notify(nameof(ChartXAxes));
    }

    private async Task LoadChartAsync(CancellationToken token)
    {
        var version = _settingsVersion;
        var request = ++_chartRequestVersion;
        try
        {
            var now = DateTimeOffset.Now;
            var start = now.AddMinutes(-_historyMinutes);
            var rows = await ActiveHistory.QueryAsync(start, now, token);
            if (version != _settingsVersion || request != _chartRequestVersion || !_historyVisible) return;
            _chartStart = start;
            ChartXAxes[0].MaxLimit = _historyMinutes;
            Notify(nameof(ChartXAxes));
            _chartRows = rows;
            RebuildChart();
        }
        catch (OperationCanceledException) { }
        catch (Exception ex) { LocalLog.Error("Falha ao consultar gráfico", ex); HistoryStatsText = "Histórico indisponível."; Notify(nameof(HistoryStatsText)); }
    }

    private void QueueChartRefresh()
    {
        if (_chartRefreshTask is { IsCompleted: false })
        {
            _chartRefreshRequested = true;
            return;
        }
        _chartRefreshTask = RefreshChartLoopAsync();
    }

    private async Task RefreshChartLoopAsync()
    {
        do
        {
            _chartRefreshRequested = false;
            await LoadChartAsync(_stop.Token);
        }
        while (_chartRefreshRequested && _historyVisible && !_stop.IsCancellationRequested);
    }

    private void RebuildChart()
    {
        var series = new List<ISeries>();
        var chartBudget = Math.Clamp((int)(_chartWidth * 1.5), 120, 1500);
        var boardSegments = HistorySeriesBuilder.Segments(_chartRows, row => row.Board1,
            TimeSpan.FromSeconds(Settings.HistoryWriteSeconds), chartBudget);
        _hasChartData = boardSegments.Any(segment => segment.Count > 0);
        HistoryDataMessage = _chartRows.Count == 0 ? "Aguardando registros neste período." :
            _hasChartData ? "" : "Sem leituras válidas da Placa 1 neste período.";
        AddSeries(series, "Placa 1", row => row.Board1, new SKColor(131, 201, 154));
        if (_showCpu) AddSeries(series, "CPU", row => row.Cpu, new SKColor(130, 168, 213));
        if (_showBoard2) AddSeries(series, "Placa 2", row => row.Board2, new SKColor(196, 169, 215));
        if (_hasChartData)
        {
            series.Add(LimitSeries("Atenção", Settings.WarningCelsius, _historyMinutes, new SKColor(225, 186, 102)));
            series.Add(LimitSeries("Crítico", Settings.CriticalCelsius, _historyMinutes, new SKColor(239, 119, 119)));
        }
        ChartSeries = [.. series];
        var stats = HistorySeriesBuilder.Statistics(_chartRows, row => row.Board1);
        var coverage = HistoryCoverageService.Calculate(_chartRows, TimeSpan.FromSeconds(Settings.HistoryWriteSeconds));
        var lastValid = _chartRows.LastOrDefault(row => row.Board1 is double value && double.IsFinite(value));
        HistoryStatsText = stats is null ? "Sem leituras da Placa 1 no período." :
            $"Placa 1   Mínima {Temp(stats.Minimum)}   Média {Temp(stats.Average)}   Máxima {Temp(stats.Maximum)}\n" +
            $"Última leitura histórica: {Temp(lastValid?.Board1)} em {lastValid?.Timestamp.LocalDateTime.ToString("dd/MM HH:mm:ss", Pt)}";
        HistoryCoverageText = coverage.Percent is double percent
            ? $"Cobertura do histórico: {percent.ToString("0.#", Pt)}%   ·   {coverage.RecordedSamples} de {coverage.ExpectedSamples} registros esperados\n" +
              $"Leituras válidas: {coverage.ValidBoardSamples}   ·   Indisponíveis: {coverage.RecordedSamples - coverage.ValidBoardSamples}" +
              $"   ·   Trecho: {coverage.First?.LocalDateTime.ToString("dd/MM HH:mm", Pt)} a {coverage.Last?.LocalDateTime.ToString("dd/MM HH:mm", Pt)}" +
              (coverage.LargestGap > TimeSpan.FromSeconds(Settings.HistoryWriteSeconds * 2.5)
                  ? $"\nMaior intervalo sem registro: {coverage.LargestGap.TotalMinutes.ToString("0.#", Pt)} min" : "") +
              (coverage.ValidBoardSamples > boardSegments.Sum(segment => segment.Count)
                  ? "   ·   Visualização reduzida; lacunas preservadas" : "")
            : coverage.RecordedSamples == 0 ? "Cobertura do histórico: sem registros no período." :
              "Cobertura do histórico: aguardando mais registros para calcular o período.";
        Notify(nameof(ChartSeries));
        Notify(nameof(HistoryStatsText));
        Notify(nameof(HistoryCoverageText));
        Notify(nameof(HasChartData));
        Notify(nameof(HistoryDataMessage));
    }

    private void AddSeries(List<ISeries> series, string name, Func<HistoryEntry, double?> selector, SKColor color)
    {
        var segments = HistorySeriesBuilder.Segments(_chartRows, selector, TimeSpan.FromSeconds(Settings.HistoryWriteSeconds),
            Math.Clamp((int)(_chartWidth * 1.5), 120, 1500));
        for (var index = 0; index < segments.Count; index++)
            series.Add(new LineSeries<ObservablePoint>
            {
                Name = index == 0 ? name : $"{name} (continuação)",
                Values = segments[index].Select(point => new ObservablePoint((point.Timestamp - _chartStart).TotalMinutes, point.Value)).ToArray(),
                Stroke = new SolidColorPaint(color, 1.7f), Fill = null, GeometrySize = segments[index].Count == 1 ? 5 : 0,
                LineSmoothness = 0,
                XToolTipLabelFormatter = point => _chartStart.AddMinutes(point.Coordinate.SecondaryValue)
                    .LocalDateTime.ToString("dd/MM HH:mm:ss", Pt),
                YToolTipLabelFormatter = point => point.Coordinate.PrimaryValue.ToString("0.#", Pt) + " °C"
            });
    }

    private static ISeries LimitSeries(string name, double value, int minutes, SKColor color) =>
        new LineSeries<ObservablePoint>
        {
            Name = name, Values = [new ObservablePoint(0, value), new ObservablePoint(minutes, value)],
            Stroke = new SolidColorPaint(color.WithAlpha(170), 1), Fill = null, GeometrySize = 0, LineSmoothness = 0
        };

    private void BuildSparkline()
    {
        CompactChartEnd = DateTimeOffset.Now;
        CompactHistorySegments = HistorySeriesBuilder.Segments(_recent, row => row.Board1,
            TimeSpan.FromSeconds(Settings.HistoryWriteSeconds), 80);
        Notify(nameof(CompactChartEnd));
        Notify(nameof(CompactHistorySegments));
    }

    private double? HardwareValue(string oid) => _snapshot?.IsOnline == true && _hardware?.IsOnline == true ? _hardware.Value(oid) : null;
    private string HardwareText(string oid, string unit, string format) => HardwareValue(oid) is double value ? $"{value.ToString(format, Pt)} {unit}" : "—";
    private static string Temp(double? value) => value is null ? "—" : value.Value.ToString("0.#", Pt) + " °C";
    private static string Signed(double? value) => value?.ToString("+0.#;-0.#;0", Pt) ?? "—";
    private static string SignedUnit(double? value, string unit) => value is null ? "—" : $"{Signed(value)} {unit}";
    private void Notify(string name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    private void RefreshMonitoring()
    {
        foreach (var name in new[] { nameof(AnalysisSummary), nameof(AnalysisExplanation),
            nameof(AnalysisWindowText), nameof(AnalysisWindowVisibility), nameof(AnalysisAccent),
            nameof(AnalysisDelta5), nameof(AnalysisDelta10), nameof(AnalysisDelta15), nameof(AnalysisSlope),
            nameof(AnalysisAverage), nameof(AnalysisToWarning), nameof(AnalysisToCritical), nameof(AnalysisPersistent),
            nameof(AnalysisTrendVisibility), nameof(AnalysisMarginsVisibility),
            nameof(Fan1Rpm), nameof(Fan2Rpm), nameof(Fan3Rpm), nameof(Fan4Rpm),
            nameof(Fan1Value), nameof(Fan2Value), nameof(Fan3Value), nameof(Fan4Value),
            nameof(Power), nameof(Psu1Voltage), nameof(Psu2Voltage), nameof(Psu1Current), nameof(Psu2Current),
            nameof(HardwareStatus), nameof(DeviceModel), nameof(RouterOsDisplay), nameof(CompatibilityWarning) }) Notify(name);
    }
}
