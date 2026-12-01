using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Win32;
using BCThermal;
using BCThermal.Core.Models;
using BCThermal.Core.Services;
using BCThermal.Services;
using BCThermal.ViewModels;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        if (args.Contains("--startup-check")) { CheckStartupRegistration(); return; }
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        app.Resources.MergedDictionaries.Add(new ResourceDictionary
        {
            Source = new Uri("/BCThermal;component/Resources/Theme.xaml", UriKind.Relative)
        });
        SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(Dispatcher.CurrentDispatcher));
        CheckRealModeFailure();
        CheckReleaseSelection();
        var output = Path.Combine(AppContext.BaseDirectory, "results");
        Directory.CreateDirectory(output);
        var modesPath = Path.Combine(output, "window-modes-qa.json");
        var oldPath = Path.Combine(output, "window-legacy-qa.json");
        if (File.Exists(modesPath)) File.Delete(modesPath);
        var window = CreateWindow(modesPath, oldPath);
        window.Show();
        Pump();
        if (window.WindowStyle != WindowStyle.None ||
            Field<Grid>(window, "MinimalCaption").Visibility != Visibility.Visible)
            throw new Exception("Cabeçalho compacto personalizado não foi aplicado.");
        var compact = Control<CompactMonitorView>(window, "CompactView");
        var dashboard = Control<ExpandedDashboardView>(window, "DashboardView");
        var more = (Button)compact.FindName("MoreButton")!;
        var less = (Button)dashboard.FindName("LessButton")!;
        var work = new WindowPlacementStore(oldPath).GetCurrentWorkArea(window);
        Console.WriteLine($"DPI: {VisualTreeHelper.GetDpi(window).DpiScaleX:0.##}; work: {work}");
        window.Left = work.Left + 80;
        window.Top = work.Top + 70;
        foreach (var (width, height) in new[] { (240, 200), (300, 240), (300, 360), (400, 250), (560, 200) })
        {
            window.Width = width;
            window.Height = height;
            foreach (var state in new[] { "normal", "warning", "critical", "offline", "progressive", "recovery" })
            {
                window.DataContext = new PreviewModel(state);
                Pump();
                Capture(window, Path.Combine(output, $"compact-{width}x{height}-{state}.png"));
            }
            Console.WriteLine($"compact {width}x{height}: {window.ActualWidth:0}x{window.ActualHeight:0}; client view {compact.ActualWidth:0}x{compact.ActualHeight:0}");
            if (width == 300)
            {
                Capture(window, Path.Combine(output, "compact-300x240-125dpi.png"), 120);
                Capture(window, Path.Combine(output, "compact-300x240-150dpi.png"), 144);
            }
        }
        window.Width = 300;
        window.Height = 240;
        Pump();
        var beforeBar = new Rect(window.Left, window.Top, window.Width, window.Height);
        typeof(MainWindow).GetMethod("ToggleBar", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(window, null);
        Pump();
        if (window.Height is < 42 or > 48 || window.WindowStyle != WindowStyle.None)
            throw new Exception("Modo barra fora das dimensões ou sem chrome compacto.");
        Capture(window, Path.Combine(output, "bar-420x44.png"));
        var hookArgs = new object[] { IntPtr.Zero, 0x00A3, new IntPtr(2), IntPtr.Zero, false };
        typeof(MainWindow).GetMethod("WindowMessageHook", BindingFlags.NonPublic | BindingFlags.Instance)!
            .Invoke(window, hookArgs);
        Pump();
        AssertBounds(window, beforeBar, "restauração após duplo clique na barra");
        Console.WriteLine("bar mode: 44 DIP, double click and compact bounds restored");
        var actualModel = Field<MainViewModel>(window, "_viewModel");
        window.DataContext = actualModel;
        var sparkNow = DateTimeOffset.Now;
        var sparkRows = Enumerable.Range(0, 15).Select(index => new HistoryEntry(sparkNow.AddMinutes(index - 14),
            35 + index * 0.25, null, null, null, null, null, null, null, ThermalLevel.Stable, true)).ToArray();
        typeof(MainViewModel).GetField("_recent", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(actualModel, sparkRows);
        typeof(MainViewModel).GetMethod("BuildSparkline", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(actualModel, null);
        window.Width = 300;
        window.Height = 360;
        Pump();
        Capture(window, Path.Combine(output, "compact-300x360-sparkline.png"));
        window.Width = 300;
        window.Height = 240;
        window.Left = work.Left + 80;
        window.Top = work.Top + 70;
        Pump();
        var before = new Rect(window.Left, window.Top, window.Width, window.Height);
        more.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Pump();
        if (!window.IsExpanded) throw new Exception("Não expandiu.");
        if (Field<Grid>(window, "MinimalCaption").Visibility != Visibility.Visible)
            throw new Exception("Cabeçalho mínimo ausente no dashboard expandido.");
        actualModel.Settings.TrayHintShown = true;
        Field<Button>(window, "HeaderCloseButton").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Pump();
        if (window.IsVisible) throw new Exception("O X expandido não ocultou na bandeja.");
        window.RestoreFromTray();
        Pump();
        if (!window.IsVisible || !window.IsExpanded)
            throw new Exception("Dashboard não voltou da bandeja.");
        Console.WriteLine($"first expanded: {window.Width:0}x{window.Height:0} at {window.Left:0},{window.Top:0}");
        foreach (var (width, height) in new[] { (640, 480), (960, 720), (1200, 800) })
        {
            window.Width = width;
            window.Height = height;
            Pump();
            Wait(400);
            Capture(window, Path.Combine(output, $"expanded-{width}x{height}.png"));
            Console.WriteLine($"expanded {width}x{height}: {window.ActualWidth:0}x{window.ActualHeight:0}");
            if (width == 640)
            {
                var chart = Control<ThermalChartControl>(dashboard, "ChartPanel");
                ((Button)chart.FindName("Range10080")!).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Wait(400);
                Capture(window, Path.Combine(output, "expanded-640x480-7d.png"));
                ((Button)chart.FindName("Range15")!).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Wait(400);
            }
            if (width == 960)
            {
                var analysisField = typeof(MainViewModel).GetField("_analysisResult", BindingFlags.NonPublic | BindingFlags.Instance)!;
                var previousAnalysis = analysisField.GetValue(actualModel);
                analysisField.SetValue(actualModel, new ThermalAnalysisResult(AnalysisState.Stable,
                    "Temperatura estável.", "A tendência foi calculada com amostras contínuas.",
                    0.1, 0.2, 0.3, 0.04, 36, 3, 6, false));
                typeof(MainViewModel).GetMethod("RefreshMonitoring", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(actualModel, null);
                Pump();
                Capture(window, Path.Combine(output, "expanded-analysis-complete.png"));
                analysisField.SetValue(actualModel, previousAnalysis);
                typeof(MainViewModel).GetMethod("RefreshMonitoring", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(actualModel, null);
                var chart = Control<ThermalChartControl>(dashboard, "ChartPanel");
                ((CheckBox)chart.FindName("CpuCheck")!).IsChecked = true;
                ((CheckBox)chart.FindName("Board2Check")!).IsChecked = true;
                if (!Field<MainViewModel>(window, "_viewModel").ShowCpu || !Field<MainViewModel>(window, "_viewModel").ShowBoard2)
                    throw new Exception("Linhas opcionais do gráfico não foram ativadas.");
                Wait(300);
                Capture(window, Path.Combine(output, "expanded-optional-series.png"));
                ((CheckBox)chart.FindName("CpuCheck")!).IsChecked = false;
                ((CheckBox)chart.FindName("Board2Check")!).IsChecked = false;
                foreach (var (buttonName, label) in new[] { ("Range60", "1h"), ("Range360", "6h"), ("Range1440", "24h"), ("Range10080", "7d") })
                {
                    ((Button)chart.FindName(buttonName)!).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    Wait(180);
                    Capture(window, Path.Combine(output, $"expanded-960x720-{label}.png"));
                }
                ((Button)chart.FindName("Range15")!).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Wait(180);
                Capture(window, Path.Combine(output, "expanded-960x720-125dpi.png"), 120);
                Capture(window, Path.Combine(output, "expanded-960x720-150dpi.png"), 144);
                var model = Field<MainViewModel>(window, "_viewModel");
                var rowsField = typeof(MainViewModel).GetField("_chartRows", BindingFlags.NonPublic | BindingFlags.Instance)!;
                var priorRows = rowsField.GetValue(model);
                rowsField.SetValue(model, Array.Empty<HistoryEntry>());
                typeof(MainViewModel).GetMethod("RebuildChart", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(model, null);
                Wait(300);
                Capture(window, Path.Combine(output, "expanded-no-history.png"));
                rowsField.SetValue(model, priorRows);
                typeof(MainViewModel).GetMethod("RebuildChart", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(model, null);
            }
        }
        if (dashboard.FindName("DiagnosticsExpander") is not null)
            throw new Exception("O diagnóstico ainda está no dashboard.");
        var settings = new SettingsWindow(actualModel.Settings, actualModel.Community, () => actualModel.Diagnostics) { Owner = window };
        settings.Show();
        Pump();
        Capture(settings, Path.Combine(output, "settings-general.png"));
        ((TabControl)settings.FindName("SettingsTabs")!).SelectedIndex = 1;
        Pump();
        var diagnosticText = ((TextBox)settings.FindName("DiagnosticReportBox")!).Text;
        if (!diagnosticText.Contains("OID:") || !diagnosticText.Contains("Última tentativa:"))
            throw new Exception("O relatório SNMP está incompleto.");
        if (!string.IsNullOrWhiteSpace(actualModel.Community) && diagnosticText.Contains(actualModel.Community))
            throw new Exception("Credencial incluída no relatório.");
        Capture(settings, Path.Combine(output, "settings-diagnostics.png"));
        settings.Close();
        window.WindowState = WindowState.Maximized;
        Pump();
        Wait(400);
        Capture(window, Path.Combine(output, "expanded-maximized.png"));
        Console.WriteLine($"expanded maximized: {window.ActualWidth:0}x{window.ActualHeight:0}");
        less.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Pump();
        AssertBounds(window, before, "first collapse");
        more.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Pump();
        if (window.WindowState != WindowState.Maximized) throw new Exception("Dimensão maximizada do painel não foi restaurada.");
        less.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Pump();
        AssertBounds(window, before, "repeat collapse");

        foreach (var (x, y) in new[] { (work.Left, work.Top), (work.Right - 300, work.Bottom - 240) })
        {
            window.Left = x; window.Top = y; Pump();
            var corner = new Rect(window.Left, window.Top, window.Width, window.Height);
            more.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Pump();
            AssertInside(window, work);
            less.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Pump();
            AssertBounds(window, corner, "corner collapse");
        }
        for (var width = 640; width <= 1200; width += 20)
        {
            more.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            window.WindowState = WindowState.Normal;
            window.Width = width;
            window.Height = Math.Max(480, width * 0.65);
            Pump();
            if (dashboard.ActualWidth < 1) throw new Exception($"Painel sem largura em {width}.");
            less.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Pump();
        }
        Console.WriteLine("continuous expanded resize and collapse: 29 widths without exception");
        var reducedWork = new Rect(0, 0, 1366, 768);
        var adjusted = DualModePlacementStore.Fit(new Rect(1600, 850, 960, 720), reducedWork, 640, 480);
        if (adjusted.Right > reducedWork.Right || adjusted.Bottom > reducedWork.Bottom)
            throw new Exception("Simulação de redução de resolução saiu da área útil.");
        Console.WriteLine($"resolution change simulation: {adjusted}");
        window.Left = 50000;
        window.Top = 50000;
        typeof(MainWindow).GetMethod("ClampCurrentToWorkArea", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(window, null);
        Pump();
        AssertInside(window, new WindowPlacementStore(oldPath).GetCurrentWorkArea(window));
        Console.WriteLine($"offscreen recovery: {window.Left:0},{window.Top:0}");
        actualModel.Settings.TrayHintShown = true;
        Field<Button>(window, "HeaderCloseButton").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Pump();
        if (window.IsVisible) throw new Exception("O X compacto não ocultou o monitoramento na bandeja.");
        window.RestoreFromTray();
        Pump();
        if (!window.IsVisible) throw new Exception("O monitoramento não voltou da bandeja.");
        window.Close();

        new DualModePlacementStore(modesPath).SaveCurrent(MonitorViewMode.Bar, MonitorViewMode.Compact);

        var restored = CreateWindow(modesPath, oldPath);
        restored.Show();
        Pump();
        Console.WriteLine($"restart compact: {restored.Width:0}x{restored.Height:0} at {restored.Left:0},{restored.Top:0}");
        if (restored.IsExpanded || Field<Grid>(restored, "MinimalCaption").Visibility != Visibility.Visible)
            throw new Exception("Reiniciou na barra ou no painel em vez do monitor compacto.");
        var storedExpanded = new DualModePlacementStore(modesPath).Load(MonitorViewMode.Expanded);
        if (storedExpanded is null) throw new Exception("Dimensões do painel não persistiram.");
        var restoredCompact = Control<CompactMonitorView>(restored, "CompactView");
        ((Button)restoredCompact.FindName("MoreButton")!).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Pump();
        if (!restored.IsExpanded || Math.Abs(restored.Width - storedExpanded.Width) > 1)
            throw new Exception("Painel não restaurou dimensão salva após reiniciar.");
        Console.WriteLine($"restart expanded: {restored.Width:0}x{restored.Height:0}");
        Field<TrayService>(window, "_tray").Dispose();
        Field<TrayService>(restored, "_tray").Dispose();
        typeof(MainWindow).GetField("_exitRequested", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(window, true);
        typeof(MainWindow).GetField("_exitRequested", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(restored, true);
        StopWithDispatcher(Field<MainViewModel>(window, "_viewModel"));
        StopWithDispatcher(Field<MainViewModel>(restored, "_viewModel"));
        window.Close();
        restored.Close();
        app.Shutdown();
    }

    private static void CheckStartupRegistration()
    {
        const string path = @"Software\Microsoft\Windows\CurrentVersion\Run";
        const string name = "BCMonitoramento";
        using var existing = Registry.CurrentUser.OpenSubKey(path);
        var original = existing?.GetValue(name);
        var kind = original is null ? RegistryValueKind.String : existing!.GetValueKind(name);
        try
        {
            WindowsStartupService.Apply(true);
            if (!WindowsStartupService.IsEnabled()) throw new Exception("Inicialização não foi registrada.");
            WindowsStartupService.Apply(false);
            if (WindowsStartupService.IsEnabled()) throw new Exception("Inicialização não foi removida.");
            Console.WriteLine("Registro de inicialização do usuário: ativação e remoção verificadas.");
        }
        finally
        {
            if (original is null) WindowsStartupService.Apply(false);
            else
            {
                using var writable = Registry.CurrentUser.CreateSubKey(path, true)!;
                writable.SetValue(name, original, kind);
            }
        }
    }

    private static void CheckReleaseSelection()
    {
        const string releases = """
            [{"tag_name":"v1.0.1","html_url":"https://github.com/rafaelcairess/BC-Monitoramento/releases/tag/v1.0.1","prerelease":true,"draft":false},
             {"tag_name":"v1.0.0","html_url":"https://github.com/rafaelcairess/BC-Monitoramento/releases/tag/v1.0.0","prerelease":false,"draft":false},
             {"tag_name":"v9.0.0","html_url":"https://example.com/falso","prerelease":false,"draft":false}]
            """;
        if (ReleaseUpdateService.Parse(releases, false)?.Version != new Version(1, 0, 0) ||
            ReleaseUpdateService.Parse(releases, true)?.Version != new Version(1, 0, 1))
            throw new Exception("Seleção de versão estável ou de teste falhou.");
        Console.WriteLine("Seleção de Releases: estável, pré-lançamento e URL inválida verificados.");
    }

    private static void CheckRealModeFailure()
    {
        var model = new MainViewModel(new SettingsStore());
        model.Settings.SimulationEnabled = false;
        typeof(MainViewModel).GetMethod("SetOffline", BindingFlags.NonPublic | BindingFlags.Instance)!
            .Invoke(model, new object[] { "Falha na consulta SNMP." });
        if (model.Settings.SimulationEnabled || model.ModeShort != "SNMP" || model.Connection != "DESCONECTADO" ||
            model.BoardTemperature != "—" || model.DeviceName != "Identidade indisponível")
            throw new Exception("Falha SNMP alterou o modo real ou exibiu leitura não recebida.");
        model.StopAsync().GetAwaiter().GetResult();
        Console.WriteLine("Falha SNMP em modo real: simulação não ativada e leituras indisponíveis.");
    }

    private static MainWindow CreateWindow(string modesPath, string oldPath)
    {
        var window = new MainWindow { ShowInTaskbar = false, ShowActivated = false };
        typeof(MainWindow).GetField("_modePlacement", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(window, new DualModePlacementStore(modesPath));
        typeof(MainWindow).GetField("_legacyPlacement", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(window, new WindowPlacementStore(oldPath));
        Field<MainViewModel>(window, "_viewModel").Settings.SimulationEnabled = true;
        return window;
    }

    private static T Field<T>(object value, string name) => (T)value.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(value)!;
    private static T Control<T>(object value, string name) => (T)Field<object>(value, name);
    private static void Pump() => Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
    private static void Wait(int milliseconds)
    {
        var frame = new DispatcherFrame();
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(milliseconds) };
        timer.Tick += (_, _) => { timer.Stop(); frame.Continue = false; };
        timer.Start();
        Dispatcher.PushFrame(frame);
    }
    private static void StopWithDispatcher(MainViewModel model)
    {
        var stop = model.StopAsync();
        var deadline = DateTime.UtcNow.AddSeconds(10);
        while (!stop.IsCompleted && DateTime.UtcNow < deadline) Wait(50);
        if (!stop.IsCompleted) throw new Exception("Encerramento do monitoramento excedeu 10 segundos.");
        stop.GetAwaiter().GetResult();
    }
    private static void AssertBounds(Window window, Rect expected, string stage)
    {
        if (Math.Abs(window.Left - expected.Left) > 1 || Math.Abs(window.Top - expected.Top) > 1 ||
            Math.Abs(window.Width - expected.Width) > 1 || Math.Abs(window.Height - expected.Height) > 1)
            throw new Exception($"{stage}: esperado {expected}, obtido {new Rect(window.Left, window.Top, window.Width, window.Height)}");
    }
    private static void AssertInside(Window window, Rect work)
    {
        if (window.WindowState == WindowState.Maximized)
        {
            if (window.ActualWidth > work.Width + 2 || window.ActualHeight > work.Height + 2)
                throw new Exception("Janela maximizada maior que a área útil.");
            return;
        }
        if (window.Left < work.Left - 1 || window.Top < work.Top - 1 ||
            window.Left + window.Width > work.Right + 1 || window.Top + window.Height > work.Bottom + 1)
            throw new Exception("Janela expandida fora da área útil.");
    }
    private static void Capture(FrameworkElement visual, string path, double dpi = 96)
    {
        var width = Math.Max(1, (int)Math.Ceiling(visual.ActualWidth * dpi / 96));
        var height = Math.Max(1, (int)Math.Ceiling(visual.ActualHeight * dpi / 96));
        var image = new RenderTargetBitmap(width, height, dpi, dpi, PixelFormats.Pbgra32);
        image.Render(visual);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(image));
        using var output = File.Create(path);
        encoder.Save(output);
    }
}

internal sealed class PreviewModel(string state)
{
    public string DeviceName => "CCR1072";
    public string ModeShort => "SIMULAÇÃO";
    public string Connection => state == "offline" ? "DESCONECTADO" : "CONECTADO";
    public Brush ConnectionBrush => new SolidColorBrush((Color)ColorConverter.ConvertFromString(state == "offline" ? "#A4A9AF" : "#83C99A"));
    public string BoardTemperature => state == "offline" ? "—" : state == "critical" ? "43 °C" : state == "warning" ? "40 °C" : state == "progressive" ? "38 °C" : state == "recovery" ? "37 °C" : "36 °C";
    public string CpuTemperature => state == "offline" ? "—" : "48 °C";
    public string Board2Temperature => state == "offline" ? "—" : "34 °C";
    public string StatusLabel => state switch { "critical" => "CRÍTICO", "warning" => "ATENÇÃO", "offline" => "INDISPONÍVEL", _ => "NORMAL" };
    public Brush StatusBrush => new SolidColorBrush((Color)ColorConverter.ConvertFromString(state switch
    { "critical" => "#EF7777", "warning" => "#E1BA66", "offline" => "#A4A9AF", _ => "#83C99A" }));
    public string AnalysisSummary => state switch { "offline" => "Sem comunicação com o equipamento.", "critical" => "Temperatura crítica.", "progressive" => "Aquecimento progressivo detectado.", "recovery" => "Recuperação térmica.", _ => "Temperatura estável." };
    public string ElapsedSinceSuccess => "Última leitura: há 3 s";
    public bool AlwaysOnTop => false;
    public bool HasSparkline => false;
}
