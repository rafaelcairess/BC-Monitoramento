using System.ComponentModel;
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
    private Task? _loop;
    private string _detail = "Aguardando primeira leitura.";
    private int _settingsVersion;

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

    public string DeviceName => Settings.SimulationEnabled ? "CCR1072" : $"CCR1072 · {Settings.DeviceAddress}";
    public string Mode => Settings.SimulationEnabled ? "DADOS SIMULADOS" : "SNMPv2c";
    public string ModeShort => Settings.SimulationEnabled ? "SIMULAÇÃO" : "SNMP";
    public string Connection => _snapshot?.IsOnline == true ? "ONLINE" : "OFFLINE";
    public Brush ConnectionBrush => _snapshot?.IsOnline == true ? StableAccent : UnavailableAccent;
    public string BoardTemperature => Format(_snapshot?.Board1.Celsius);
    public string CpuTemperature => Format(_snapshot?.Cpu.Celsius);
    public string Board2Temperature => Format(_snapshot?.Board2.Celsius);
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
            if (_snapshot is null) return "Nenhuma resposta recebida.";
            string Line(SensorReading sensor) => $"{sensor.Name}\nOID: {sensor.Oid}\nTipo: {sensor.DataType} · Bruto: {sensor.RawValue} · °C: {Format(sensor.Celsius)}";
            return $"{_snapshot.Detail}\nÚltima tentativa: {_snapshot.Timestamp:dd/MM/yyyy HH:mm:ss}\nÚltimo sucesso: {LastUpdate}\n\n{Line(_snapshot.Board1)}\n\n{Line(_snapshot.Cpu)}\n\n{Line(_snapshot.Board2)}\n\n{HardwareDiagnostics}";
        }
    }

    private static string Format(double? value) => value is null ? "—" : value.Value.ToString("0.#", CultureInfo.GetCultureInfo("pt-BR")) + " °C";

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
            await PollAsync(token);
            try { await Task.Delay(TimeSpan.FromSeconds(Settings.PollSeconds), token); }
            catch (OperationCanceledException) { break; }
        }
    }

    public async Task PollAsync(CancellationToken token)
    {
        if (!await _readGate.WaitAsync(0, token)) return;
        var version = _settingsVersion;
        var settings = Settings;
        var community = Community;
        try
        {
            var collector = settings.SimulationEnabled ? (IThermalCollector)_simulation : _snmp;
            var result = await collector.ReadAsync(settings, community, token);
            if (version != _settingsVersion) return;
            _snapshot = result;
            _detail = result.Detail;
            if (result.IsOnline && result.Board1.Celsius is not null) _lastSuccess = result.Timestamp;
        }
        catch (OperationCanceledException) when (!token.IsCancellationRequested)
        {
            if (version == _settingsVersion) SetOffline("Tempo limite da consulta SNMP.");
        }
        catch (OperationCanceledException) { return; }
        catch (Exception ex)
        {
            LocalLog.Error("Falha na coleta", ex);
            if (version == _settingsVersion) SetOffline($"Falha na consulta SNMP ({ex.GetType().Name}).");
        }
        finally
        {
            try { if (version == _settingsVersion && !token.IsCancellationRequested) await AfterPollAsync(settings, community, token); }
            catch (OperationCanceledException) { }
            catch (Exception ex) { LocalLog.Error("Falha no monitoramento adicional", ex); }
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
    }

    public void UpdateSettings(AppSettings settings, string community)
    {
        _store.Save(settings, community);
        _settingsVersion++;
        Settings = settings;
        Community = community;
        _simulation.Reset();
        _snapshot = null;
        _lastSuccess = null;
        _detail = "Aguardando primeira leitura.";
        ResetMonitoring();
        Refresh();
        _ = PollAsync(_stop.Token);
    }

    public void ToggleAlwaysOnTop()
    {
        Settings.AlwaysOnTop = !Settings.AlwaysOnTop;
        _store.Save(Settings, Community);
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(AlwaysOnTop)));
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
        try { if (_loop is not null) await _loop; } catch (OperationCanceledException) { }
        _stop.Dispose();
        _readGate.Dispose();
    }
}
