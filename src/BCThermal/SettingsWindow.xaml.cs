using System.Globalization;
using System.Diagnostics;
using System.Windows;
using BCThermal.Core.Models;
using BCThermal.Core.Services;
using BCThermal.Services;

namespace BCThermal;

public partial class SettingsWindow : Window
{
    private readonly Func<string> _diagnosticProvider;
    private readonly bool _trayHintShown;
    private string? _testResult;
    private Uri? _releaseNotes;
    private sealed record SimulationChoice(string Name, SimulationScenario Value);
    private static readonly SimulationChoice[] Choices =
    [
        new("Estável", SimulationScenario.Stable), new("Elevada", SimulationScenario.Warning),
        new("Crítica", SimulationScenario.Critical), new("Sem comunicação", SimulationScenario.Offline),
        new("Recuperação da comunicação", SimulationScenario.Recovery), new("Aquecimento gradual", SimulationScenario.Gradual),
        new("Recuperação térmica", SimulationScenario.Cooling)
    ];
    public AppSettings? Result { get; private set; }
    public string Community => CommunityBox.Password;

    public SettingsWindow(AppSettings current, string community, Func<string> diagnosticProvider)
    {
        _diagnosticProvider = diagnosticProvider;
        _trayHintShown = current.TrayHintShown;
        InitializeComponent();
        SourceInitialized += (_, _) => WindowPlacementStore.ApplyDarkCaption(this);
        Loaded += (_, _) =>
        {
            var work = new WindowPlacementStore().GetCurrentWorkArea(this);
            MinWidth = Math.Min(480, work.Width);
            MinHeight = Math.Min(420, work.Height);
            MaxWidth = work.Width;
            MaxHeight = work.Height;
            Width = Math.Min(Width, work.Width);
            Height = Math.Min(Height, work.Height);
            Left = Math.Clamp(Left, work.Left, work.Right - Width);
            Top = Math.Clamp(Top, work.Top, work.Bottom - Height);
        };
        AddressBox.Text = current.DeviceAddress;
        PortBox.Text = current.SnmpPort.ToString();
        CommunityBox.Password = community;
        PollBox.Text = current.PollSeconds.ToString();
        TimeoutBox.Text = current.TimeoutMilliseconds.ToString();
        WarningBox.Text = current.WarningCelsius.ToString(CultureInfo.GetCultureInfo("pt-BR"));
        CriticalBox.Text = current.CriticalCelsius.ToString(CultureInfo.GetCultureInfo("pt-BR"));
        CpuDivisorBox.Text = current.CpuDivisor.ToString(CultureInfo.GetCultureInfo("pt-BR"));
        Board1DivisorBox.Text = current.Board1Divisor.ToString(CultureInfo.GetCultureInfo("pt-BR"));
        Board2DivisorBox.Text = current.Board2Divisor.ToString(CultureInfo.GetCultureInfo("pt-BR"));
        FanDivisorBox.Text = current.FanDivisor.ToString(CultureInfo.GetCultureInfo("pt-BR"));
        PowerDivisorBox.Text = current.PowerDivisor.ToString(CultureInfo.GetCultureInfo("pt-BR"));
        VoltageDivisorBox.Text = current.VoltageDivisor.ToString(CultureInfo.GetCultureInfo("pt-BR"));
        CurrentDivisorBox.Text = current.CurrentDivisor.ToString(CultureInfo.GetCultureInfo("pt-BR"));
        HardwarePollBox.Text = current.HardwarePollSeconds.ToString();
        HistoryWriteBox.Text = current.HistoryWriteSeconds.ToString();
        RetentionBox.Text = current.HistoryRetentionDays.ToString();
        TrendObserveBox.Text = current.TrendObserveTenMinutes.ToString(CultureInfo.GetCultureInfo("pt-BR"));
        TrendAbnormalBox.Text = current.TrendAbnormalFifteenMinutes.ToString(CultureInfo.GetCultureInfo("pt-BR"));
        SimulationCheck.IsChecked = current.SimulationEnabled;
        ScenarioBox.ItemsSource = Choices;
        ScenarioBox.SelectedItem = Choices.First(choice => choice.Value == current.Scenario);
        TopmostCheck.IsChecked = current.AlwaysOnTop;
        StartupCheck.IsChecked = WindowsStartupService.IsEnabled();
        InstalledVersionText.Text = $"Versão instalada: {ReleaseUpdateService.InstalledVersion.ToString(3)}";
        RefreshDiagnostic();
    }

    private AppSettings? ReadForm()
    {
        var culture = CultureInfo.GetCultureInfo("pt-BR");
        if (!int.TryParse(PortBox.Text, out var port) || !int.TryParse(PollBox.Text, out var poll) ||
            !int.TryParse(TimeoutBox.Text, out var timeout) ||
            !double.TryParse(WarningBox.Text, NumberStyles.Float, culture, out var warning) ||
            !double.TryParse(CriticalBox.Text, NumberStyles.Float, culture, out var critical) ||
            !double.TryParse(CpuDivisorBox.Text, NumberStyles.Float, culture, out var cpuScale) ||
            !double.TryParse(Board1DivisorBox.Text, NumberStyles.Float, culture, out var board1Scale) ||
            !double.TryParse(Board2DivisorBox.Text, NumberStyles.Float, culture, out var board2Scale) ||
            !double.TryParse(FanDivisorBox.Text, NumberStyles.Float, culture, out var fanScale) ||
            !double.TryParse(PowerDivisorBox.Text, NumberStyles.Float, culture, out var powerScale) ||
            !double.TryParse(VoltageDivisorBox.Text, NumberStyles.Float, culture, out var voltageScale) ||
            !double.TryParse(CurrentDivisorBox.Text, NumberStyles.Float, culture, out var currentScale) ||
            !int.TryParse(HardwarePollBox.Text, out var hardwarePoll) ||
            !int.TryParse(HistoryWriteBox.Text, out var historyWrite) ||
            !int.TryParse(RetentionBox.Text, out var retention) ||
            !double.TryParse(TrendObserveBox.Text, NumberStyles.Float, culture, out var trendObserve) ||
            !double.TryParse(TrendAbnormalBox.Text, NumberStyles.Float, culture, out var trendAbnormal))
        {
            Feedback.Text = "Verifique os campos numéricos.";
            return null;
        }
        var settings = new AppSettings
        {
            DeviceAddress = AddressBox.Text.Trim(), SnmpPort = port, PollSeconds = poll, TimeoutMilliseconds = timeout,
            WarningCelsius = warning, CriticalCelsius = critical, CpuDivisor = cpuScale,
            Board1Divisor = board1Scale, Board2Divisor = board2Scale,
            FanDivisor = fanScale, PowerDivisor = powerScale, VoltageDivisor = voltageScale, CurrentDivisor = currentScale,
            HardwarePollSeconds = hardwarePoll, HistoryWriteSeconds = historyWrite, HistoryRetentionDays = retention,
            TrendObserveTenMinutes = trendObserve, TrendAbnormalFifteenMinutes = trendAbnormal,
            SimulationEnabled = SimulationCheck.IsChecked == true,
            Scenario = (ScenarioBox.SelectedItem as SimulationChoice)?.Value ?? SimulationScenario.Stable,
            AlwaysOnTop = TopmostCheck.IsChecked == true,
            StartWithWindows = StartupCheck.IsChecked == true,
            TrayHintShown = _trayHintShown
        };
        var errors = ThermalRules.Validate(settings);
        if (!settings.SimulationEnabled && string.IsNullOrWhiteSpace(Community))
            errors = [.. errors, "Informe a comunidade SNMP para o modo real."];
        if (errors.Count > 0)
        {
            Feedback.Text = string.Join("\n", errors);
            return null;
        }
        Feedback.Text = "";
        return settings;
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        Result = ReadForm();
        if (Result is not null) DialogResult = true;
    }

    private async void Test_Click(object sender, RoutedEventArgs e)
    {
        var settings = ReadForm();
        if (settings is null) return;
        if (string.IsNullOrWhiteSpace(Community))
        {
            Feedback.Text = "Informe a comunidade SNMP para testar a conexão.";
            return;
        }
        Feedback.Text = "Consultando SNMP...";
        TestButton.IsEnabled = false;
        try
        {
            // Explicit test always uses the real collector, even while simulation is enabled.
            var snapshot = await new SnmpCollector().ReadAsync(settings, Community, CancellationToken.None);
            Feedback.Text = snapshot.Board1.Celsius is null
                ? "SNMP respondeu, mas a Placa 1 não apresentou valor válido. Confira o diagnóstico e a escala."
                : $"SNMP respondeu. Placa 1: bruto {snapshot.Board1.RawValue}, tipo {snapshot.Board1.DataType}, interpretado {snapshot.Board1.Celsius:0.#} °C.";
            _testResult = $"{DateTimeOffset.Now:dd/MM/yyyy HH:mm:ss}: {Feedback.Text}";
        }
        catch (Exception ex)
        {
            LocalLog.Error("Falha no teste SNMP", ex);
            Feedback.Text = $"Teste sem resposta válida: {SnmpErrorSummary.Format(ex)}. Verifique IP, porta, comunidade, rede e timeout.";
            _testResult = $"{DateTimeOffset.Now:dd/MM/yyyy HH:mm:ss}: {Feedback.Text}";
        }
        finally { TestButton.IsEnabled = true; RefreshDiagnostic(); }
    }

    private void Tabs_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        if (SettingsTabs is not null && DiagnosticTab is not null && DiagnosticReportBox is not null &&
            ReferenceEquals(e.Source, SettingsTabs) && DiagnosticTab.IsSelected) RefreshDiagnostic();
    }

    private void RefreshDiagnostic() => DiagnosticReportBox.Text = _diagnosticProvider() +
        (_testResult is null ? "" : $"\n\nÚltimo teste manual nesta janela\n{_testResult}");

    private void RefreshDiagnostic_Click(object sender, RoutedEventArgs e) => RefreshDiagnostic();

    private void CopyDiagnostic_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            RefreshDiagnostic();
            Clipboard.SetText(DiagnosticReportBox.Text);
            DiagnosticFeedback.Text = "Relatório copiado sem credenciais.";
        }
        catch (Exception ex)
        {
            LocalLog.Error("Falha ao copiar diagnóstico", ex);
            DiagnosticFeedback.Text = "Não foi possível copiar o relatório.";
        }
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;

    private async void CheckUpdates_Click(object sender, RoutedEventArgs e)
    {
        CheckUpdatesButton.IsEnabled = false;
        ReleaseNotesLink.Visibility = Visibility.Collapsed;
        AvailableVersionText.Text = "Consultando versões publicadas...";
        try
        {
            var release = await ReleaseUpdateService.CheckAsync(IncludePrereleaseCheck.IsChecked == true);
            if (release is null)
            {
                AvailableVersionText.Text = "Nenhuma versão elegível encontrada.";
                return;
            }
            _releaseNotes = release.NotesUrl;
            ReleaseNotesLink.Visibility = Visibility.Visible;
            var kind = release.Prerelease ? "versão de teste" : "versão estável";
            AvailableVersionText.Text = release.Version > ReleaseUpdateService.InstalledVersion
                ? $"Disponível: {release.Version.ToString(3)} ({kind}). Instale pelo script Atualizar-BC.ps1 após ler as notas."
                : $"Sem atualização: {release.Version.ToString(3)} é a versão mais recente ({kind}).";
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException)
        {
            LocalLog.Error("Falha ao verificar atualizações", ex);
            AvailableVersionText.Text = "Não foi possível consultar o GitHub agora. O monitoramento continua normalmente.";
        }
        finally { CheckUpdatesButton.IsEnabled = true; }
    }

    private void ReleaseNotes_Click(object sender, RoutedEventArgs e)
    {
        if (_releaseNotes is null) return;
        try { Process.Start(new ProcessStartInfo(_releaseNotes.AbsoluteUri) { UseShellExecute = true }); }
        catch (Exception ex) { LocalLog.Error("Falha ao abrir notas da versão", ex); }
    }
}
