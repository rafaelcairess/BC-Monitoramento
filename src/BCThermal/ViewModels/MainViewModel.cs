using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Windows.Media;
using System.Windows.Threading;
using BCThermal.Core.Models;
using BCThermal.Core.Services;
using BCThermal.Services;

namespace BCThermal.ViewModels;

public sealed partial class MainViewModel : INotifyPropertyChanged
{
    private static readonly Brush StableAccent = FrozenBrush(131, 201, 154);
    private static readonly Brush WarningAccent = FrozenBrush(225, 186, 102);
    private static readonly Brush CriticalAccent = FrozenBrush(239, 119, 119);
    private static readonly Brush UnavailableAccent = FrozenBrush(164, 169, 175);
    private readonly SettingsStore _store;
    private readonly SnmpCollector _snmp = new();
    private readonly SimulationCollector _simulation = new();
    private readonly CancellationTokenSource _stop = new();
    private readonly SemaphoreSlim _readGate = new(1, 1);
    private readonly DispatcherTimer _elapsedTimer = new(DispatcherPriority.Background)
    {
        Interval = TimeSpan.FromSeconds(1)
    };
    private ThermalSnapshot? _snapshot;
    private DateTimeOffset? _lastSuccess;
    private DateTimeOffset? _lastAttempt;
    private Task? _loop;
    private Task? _refreshPoll;
    private string _detail = "Aguardando primeira leitura.";
    private string? _lastCommunicationError;
    private int _settingsVersion;
    private TimeSpan? _lastPollGap;
    private TimeSpan? _lastPollDuration;
    private DateTimeOffset _lastDelayLog = DateTimeOffset.MinValue;

    public AppSettings Settings { get; private set; }
    public string Community { get; private set; }
    public event PropertyChangedEventHandler? PropertyChanged;

    public MainViewModel(SettingsStore store)
    {
        _store = store;
        Settings = store.Load();
        Community = store.LoadCommunity();
        if (ThermalRules.Validate(Settings).Count > 0) Settings = new AppSettings();
        InitializeMonitoring();
        _elapsedTimer.Tick += (_, _) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ElapsedSinceSuccess)));
    }

    public string DeviceName => Settings.SimulationEnabled ? "CCR1072" :
        _snapshot?.IsOnline == true ? _identification?.Identity.Value ?? "Identidade não informada" : "Identidade indisponível";
    public string Mode => Settings.SimulationEnabled ? "DADOS SIMULADOS" : "SNMPv2c";
    public string ModeShort => Settings.SimulationEnabled ? "SIMULAÇÃO" : "SNMP";
    public string Connection => _snapshot?.IsOnline == true ? "CONECTADO" : "DESCONECTADO";
    public Brush ConnectionBrush => _snapshot?.IsOnline == true ? StableAccent : UnavailableAccent;
    public string BoardTemperature => Format(ValidTemperature(_snapshot?.Board1.Celsius));
    public string CpuTemperature => Format(ValidTemperature(_snapshot?.Cpu.Celsius));
    public string Board2Temperature => Format(ValidTemperature(_snapshot?.Board2.Celsius));
    public string StatusText => ThermalRules.Description(ThermalRules.Evaluate(_snapshot, Settings));
    public string StatusLabel => ThermalRules.Evaluate(_snapshot, Settings) switch
    {
        ThermalLevel.Stable => "NORMAL",
        ThermalLevel.Warning => "ATENÇÃO",
        ThermalLevel.Critical => "CRÍTICO",
        _ => "INDISPONÍVEL"
    };
    public Brush StatusBrush => ThermalRules.Evaluate(_snapshot, Settings) switch
    {
        ThermalLevel.Stable => StableAccent,
        ThermalLevel.Warning => WarningAccent,
        ThermalLevel.Critical => CriticalAccent,
        _ => UnavailableAccent
    };
    public string LastUpdate => _lastSuccess is null ? "Sem leitura válida" : $"Atualizado às {_lastSuccess:HH:mm:ss}";
    public string ElapsedSinceSuccess
    {
        get
        {
            if (_lastSuccess is null) return "Sem leitura válida";
            var elapsed = DateTimeOffset.Now - _lastSuccess.Value;
            if (elapsed < TimeSpan.FromSeconds(2)) return "Última leitura: agora";
            if (elapsed < TimeSpan.FromMinutes(1)) return $"Última leitura: há {(int)elapsed.TotalSeconds} s";
            if (elapsed < TimeSpan.FromHours(1)) return $"Última leitura: há {(int)elapsed.TotalMinutes} min";
            if (elapsed < TimeSpan.FromDays(1)) return $"Última leitura: há {(int)elapsed.TotalHours} h";
            return $"Última leitura: há {(int)elapsed.TotalDays} d";
        }
    }
    public string PollIntervalText => $"{Settings.PollSeconds} s · hardware {Settings.HardwarePollSeconds} s";
    public string WarningLimitText => Format(Settings.WarningCelsius);
    public string CriticalLimitText => Format(Settings.CriticalCelsius);
    public string Detail => _detail;
    public bool AlwaysOnTop => Settings.AlwaysOnTop;
    public string Diagnostics
    {
        get
        {
            string Line(SensorReading sensor) => $"{sensor.Name}\nOID: {sensor.Oid}\nTipo: {sensor.DataType} · Bruto: {sensor.RawValue} · °C: {Format(sensor.Celsius)}";
            SensorReading Missing(string name, string oid) => new(name, oid, "Sem leitura", "—", null);
            var board1 = _snapshot?.Board1 ?? Missing("Placa 1", SensorOids.Board1);
            var cpu = _snapshot?.Cpu ?? Missing("CPU", SensorOids.Cpu);
            var board2 = _snapshot?.Board2 ?? Missing("Placa 2", SensorOids.Board2);
            var attempt = _lastAttempt?.ToString("dd/MM/yyyy HH:mm:ss") ?? "Nenhuma";
            var success = _lastSuccess?.ToString("dd/MM/yyyy HH:mm:ss") ?? "Nenhuma";
            return $"BC Monitoramento — diagnóstico SNMP\nModo: {Mode}\nEstado: {Connection}\n" +
                $"Última tentativa: {attempt}\nÚltima resposta bem-sucedida com Placa 1: {success}\n" +
                $"Intervalo entre tentativas: {_lastPollGap?.TotalSeconds.ToString("0.#", CultureInfo.GetCultureInfo("pt-BR")) ?? "—"} s · " +
                $"duração da última coleta: {_lastPollDuration?.TotalMilliseconds.ToString("0", CultureInfo.GetCultureInfo("pt-BR")) ?? "—"} ms\nRuntime: {SnmpErrorSummary.Runtime}\n" +
                $"Histórico — última gravação: {(_lastHistorySuccess is null ? "Nenhuma" : _lastHistorySuccess.Value.ToString("dd/MM/yyyy HH:mm:ss"))} · erro: {_historyError ?? "Nenhum"}\n" +
                $"Comunicação: {_detail}\nÚltimo erro de comunicação: {_lastCommunicationError ?? "Nenhum"}\n" +
                $"Compatibilidade: {CompatibilityWarning ?? "Sem incompatibilidade detectada."}\n\n" +
                $"{IdentificationDiagnostics}\n\n{Line(board1)}\nDivisor: {Settings.Board1Divisor}\n\n" +
                $"{Line(cpu)}\nDivisor: {Settings.CpuDivisor}\n\n" +
                $"{Line(board2)}\nDivisor: {Settings.Board2Divisor}\n\n" +
                $"Hardware — última tentativa: {(_lastHardwareAttempt == DateTimeOffset.MinValue ? "Nenhuma" : _lastHardwareAttempt.ToString("dd/MM/yyyy HH:mm:ss"))}\n" +
                $"Erro de hardware: {_hardwareError ?? "Nenhum"}\n{HardwareDiagnostics}\n\n" +
                $"Divisores de hardware: ventoinhas {Settings.FanDivisor}; consumo {Settings.PowerDivisor}; tensão {Settings.VoltageDivisor}; corrente {Settings.CurrentDivisor}.";
        }
    }

    private static string Format(double? value) => value is null ? "—" : value.Value.ToString("0.#", CultureInfo.GetCultureInfo("pt-BR")) + " °C";
    private static double? ValidTemperature(double? value) => value is double number && double.IsFinite(number) &&
        number is >= -50 and <= 200 ? number : null;

    private static Brush FrozenBrush(byte red, byte green, byte blue)
    {
        var brush = new SolidColorBrush(Color.FromRgb(red, green, blue));
        brush.Freeze();
        return brush;
    }

    public void Start()
    {
        _elapsedTimer.Start();
        _loop = RunAsync(_stop.Token);
    }

    private async Task RunAsync(CancellationToken token)
    {
        while (!token.IsCancellationRequested)
        {
            var started = Stopwatch.GetTimestamp();
            await PollAsync(token);
            var remaining = TimeSpan.FromSeconds(Settings.PollSeconds) - Stopwatch.GetElapsedTime(started);
            try { if (remaining > TimeSpan.Zero) await Task.Delay(remaining, token); }
            catch (OperationCanceledException) { break; }
        }
    }

    public async Task PollAsync(CancellationToken token)
    {
        if (!await _readGate.WaitAsync(0, token)) return;
        var version = _settingsVersion;
        var settings = Settings;
        var community = Community;
        var started = Stopwatch.GetTimestamp();
        var previousAttempt = _lastAttempt;
        _lastAttempt = DateTimeOffset.Now;
        _lastPollGap = previousAttempt is null ? null : _lastAttempt - previousAttempt;
        if (_lastPollGap > TimeSpan.FromSeconds(settings.PollSeconds * 2.5) &&
            _lastAttempt - _lastDelayLog > TimeSpan.FromMinutes(1))
        {
            LocalLog.Event(MonitorLogEvent.CollectionDelayed);
            _lastDelayLog = _lastAttempt.Value;
        }
        try
        {
            var collector = settings.SimulationEnabled ? (IThermalCollector)_simulation : _snmp;
            var result = await collector.ReadAsync(settings, community, token);
            if (version != _settingsVersion) return;
            _snapshot = result;
            _detail = result.Detail;
            if (ThermalRules.Evaluate(result, settings) != ThermalLevel.Unavailable) _lastSuccess = result.Timestamp;
        }
        catch (OperationCanceledException) when (!token.IsCancellationRequested)
        {
            if (version == _settingsVersion) SetOffline("Tempo limite da consulta SNMP.");
        }
        catch (TimeoutException)
        {
            if (version == _settingsVersion) SetOffline("Tempo limite da consulta SNMP.");
        }
        catch (OperationCanceledException) { return; }
        catch (Exception ex)
        {
            LocalLog.Error("Falha na coleta", ex);
            if (version == _settingsVersion)
            {
                SetOffline($"Falha na consulta SNMP ({ex.GetType().Name}).");
                _lastCommunicationError = $"{DateTimeOffset.Now:dd/MM/yyyy HH:mm:ss} · {SnmpErrorSummary.Format(ex)} · " +
                    $"coleta {(long)Stopwatch.GetElapsedTime(started).TotalMilliseconds} ms";
            }
        }
        finally
        {
            try { if (version == _settingsVersion && !token.IsCancellationRequested) await AfterPollAsync(settings, community, token); }
            catch (OperationCanceledException) { }
            catch (Exception ex) { LocalLog.Error("Falha no monitoramento adicional", ex); }
            _lastPollDuration = Stopwatch.GetElapsedTime(started);
            _readGate.Release();
            Refresh();
        }
    }

    private void SetOffline(string reason)
    {
        SensorReading Empty(string name, string oid) => new(name, oid, "Indisponível", "—", null);
        _snapshot = new(false, Settings.SimulationEnabled, DateTimeOffset.Now,
            Empty("CPU", SensorOids.Cpu), Empty("Placa 1", SensorOids.Board1), Empty("Placa 2", SensorOids.Board2), reason);
        _detail = reason;
        _lastCommunicationError = $"{DateTimeOffset.Now:dd/MM/yyyy HH:mm:ss} · {reason}";
    }

    public void UpdateSettings(AppSettings settings, string community)
    {
        var previousStartup = WindowsStartupService.IsEnabled();
        WindowsStartupService.Apply(settings.StartWithWindows);
        try { _store.Save(settings, community); }
        catch
        {
            WindowsStartupService.Apply(previousStartup);
            throw;
        }
        _settingsVersion++;
        Settings = settings;
        Community = community;
        _simulation.Reset();
        _snapshot = null;
        _lastSuccess = null;
        _lastAttempt = null;
        _detail = "Aguardando primeira leitura.";
        _lastCommunicationError = null;
        ResetMonitoring();
        Refresh();
        _refreshPoll = PollAsync(_stop.Token);
    }

    public void ToggleAlwaysOnTop()
    {
        Settings.AlwaysOnTop = !Settings.AlwaysOnTop;
        _store.Save(Settings, Community);
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(AlwaysOnTop)));
    }

    public void MarkTrayHintShown()
    {
        Settings.TrayHintShown = true;
        _store.Save(Settings, Community);
    }

    private void Refresh()
    {
        foreach (var name in new[] { nameof(DeviceName), nameof(Mode), nameof(ModeShort), nameof(Connection), nameof(ConnectionBrush), nameof(BoardTemperature),
                     nameof(CpuTemperature), nameof(Board2Temperature), nameof(StatusText), nameof(StatusLabel),
                     nameof(StatusBrush), nameof(LastUpdate), nameof(ElapsedSinceSuccess),
                     nameof(PollIntervalText), nameof(WarningLimitText), nameof(CriticalLimitText),
                     nameof(Detail), nameof(Diagnostics), nameof(AlwaysOnTop) })
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        RefreshMonitoring();
    }

    public async Task StopAsync()
    {
        _elapsedTimer.Stop();
        _stop.Cancel();
        var active = new[] { _loop, _refreshPoll, _chartRefreshTask }.OfType<Task>().ToArray();
        try { await Task.WhenAll(active); } catch (OperationCanceledException) { }
        _stop.Dispose();
        _readGate.Dispose();
    }
}
