using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Windows.Media;
using BCThermal.Core.Models;
using BCThermal.Core.Services;
using BCThermal.Services;

namespace BCThermal.ViewModels;

public sealed class MainViewModel : INotifyPropertyChanged
{
    private readonly SettingsStore _store;
    private readonly SnmpCollector _snmp = new();
    private readonly SimulationCollector _simulation = new();
    private readonly CancellationTokenSource _stop = new();
    private readonly SemaphoreSlim _readGate = new(1, 1);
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
    }

    public string DeviceName => Settings.SimulationEnabled ? "CCR1072 · SIMULAÇÃO" : $"CCR1072 · {Settings.DeviceAddress}";
    public string Mode => Settings.SimulationEnabled ? "DADOS SIMULADOS" : "SNMPv2c · LEITURA";
    public string Connection => _snapshot?.IsOnline == true ? "ONLINE" : "OFFLINE";
    public string BoardTemperature => Format(_snapshot?.Board1.Celsius);
    public string CpuTemperature => Format(_snapshot?.Cpu.Celsius);
    public string Board2Temperature => Format(_snapshot?.Board2.Celsius);
    public string StatusText => ThermalRules.Description(ThermalRules.Evaluate(_snapshot, Settings));
    public Brush StatusBrush => ThermalRules.Evaluate(_snapshot, Settings) switch
    {
        ThermalLevel.Stable => new SolidColorBrush(Color.FromRgb(65, 220, 151)),
        ThermalLevel.Warning => new SolidColorBrush(Color.FromRgb(255, 199, 87)),
        ThermalLevel.Critical => new SolidColorBrush(Color.FromRgb(255, 101, 113)),
        _ => new SolidColorBrush(Color.FromRgb(145, 159, 179))
    };
    public string LastUpdate => _lastSuccess is null ? "Sem leitura válida" : $"Atualizado às {_lastSuccess:HH:mm:ss}";
    public string Detail => _detail;
    public bool AlwaysOnTop => Settings.AlwaysOnTop;
    public string Diagnostics
    {
        get
        {
            if (_snapshot is null) return "Nenhuma resposta recebida.";
            string Line(SensorReading sensor) => $"{sensor.Name}\nOID: {sensor.Oid}\nTipo: {sensor.DataType} · Bruto: {sensor.RawValue} · °C: {Format(sensor.Celsius)}";
            return $"{_snapshot.Detail}\nÚltima tentativa: {_snapshot.Timestamp:dd/MM/yyyy HH:mm:ss}\nÚltimo sucesso: {LastUpdate}\n\n{Line(_snapshot.Board1)}\n\n{Line(_snapshot.Cpu)}\n\n{Line(_snapshot.Board2)}";
        }
    }

    private static string Format(double? value) => value is null ? "—" : value.Value.ToString("0.#", CultureInfo.GetCultureInfo("pt-BR")) + " °C";

    public void Start() => _loop = RunAsync(_stop.Token);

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
        finally { _readGate.Release(); Refresh(); }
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
        _snapshot = null;
        _lastSuccess = null;
        _detail = "Aguardando primeira leitura.";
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
        foreach (var name in new[] { nameof(DeviceName), nameof(Mode), nameof(Connection), nameof(BoardTemperature),
                     nameof(CpuTemperature), nameof(Board2Temperature), nameof(StatusText), nameof(StatusBrush),
                     nameof(LastUpdate), nameof(Detail), nameof(Diagnostics), nameof(AlwaysOnTop) })
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    public async Task StopAsync()
    {
        _stop.Cancel();
        try { if (_loop is not null) await _loop; } catch (OperationCanceledException) { }
        _stop.Dispose();
        _readGate.Dispose();
    }
}
