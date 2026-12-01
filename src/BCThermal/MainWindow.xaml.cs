using System.ComponentModel;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Shell;
using System.Windows.Threading;
using BCThermal.Services;
using BCThermal.ViewModels;

namespace BCThermal;

public partial class MainWindow : Window
{
    private readonly MainViewModel _viewModel = new(new SettingsStore());
    private readonly WindowPlacementStore _legacyPlacement = new();
    private readonly DualModePlacementStore _modePlacement = new();
    private readonly DispatcherTimer _fanTimer = new(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(250) };
    private MonitorViewMode _mode = MonitorViewMode.Compact;
    private MonitorViewMode _returnMode = MonitorViewMode.Compact;
    private bool _expanded;
    private bool _switching;
    private bool _started;
    private bool _exitRequested;
    private TrayService? _tray;

    public bool IsExpanded => _expanded;

    public MainWindow()
    {
        InitializeComponent();
        DataContext = _viewModel;
        Topmost = _viewModel.AlwaysOnTop;
        CompactView.MoreRequested += (_, _) => ExpandDashboard();
        BarView.RestoreRequested += (_, _) => RestoreFromBar();
        BarView.CloseRequested += (_, _) => Close();
        CompactView.SettingsRequested += (_, _) => OpenSettings();
        CompactView.TopmostRequested += (_, _) => ToggleTopmost();
        DashboardView.LessRequested += (_, _) => CollapseDashboard();
        DashboardView.SettingsRequested += (_, _) => OpenSettings();
        DashboardView.TopmostRequested += (_, _) => ToggleTopmost();
        DashboardView.FanVisibilityChanged += (_, _) => UpdateFanAnimations();
        _fanTimer.Tick += (_, _) => { foreach (var fan in DashboardView.Fans) fan.Advance(); };
        SourceInitialized += (_, _) =>
        {
            WindowPlacementStore.ApplyDarkCaption(this);
            HwndSource.FromHwnd(new WindowInteropHelper(this).Handle)?.AddHook(WindowMessageHook);
            _mode = _modePlacement.LastMode;
            _returnMode = _modePlacement.ReturnMode;
            _expanded = _mode == MonitorViewMode.Expanded;
            ShowModeView();
            ApplyChrome();
            var saved = _modePlacement.Load(_mode);
            if (saved is null && _mode == MonitorViewMode.Compact)
            {
                _legacyPlacement.Restore(this);
                ClampCurrentToWorkArea();
            }
            else ApplyModeBounds(saved ?? DefaultBounds(_mode), _mode);
        };
        Loaded += (_, _) =>
        {
            CompactView.UpdateResponsive();
            DashboardView.UpdateResponsive();
            if (!_started)
            {
                _started = true;
                LocalLog.Event(MonitorLogEvent.ApplicationStarted);
                _viewModel.Start();
                _tray = new TrayService(
                    () => Dispatcher.BeginInvoke(RestoreFromTray),
                    () => Dispatcher.BeginInvoke(OpenDashboardFromTray),
                    () => Dispatcher.BeginInvoke(OpenBarFromTray),
                    () => Dispatcher.BeginInvoke(OpenSettingsFromTray),
                    () => Dispatcher.BeginInvoke(CheckUpdatesFromTray),
                    () => Dispatcher.BeginInvoke(() => _ = ExitApplicationAsync()));
                _viewModel.PropertyChanged += (_, e) =>
                {
                    if (e.PropertyName is nameof(MainViewModel.DeviceName) or nameof(MainViewModel.BoardTemperature)
                        or nameof(MainViewModel.StatusLabel) or nameof(MainViewModel.Connection))
                        _tray?.Update(_viewModel);
                };
                _tray.Update(_viewModel);
            }
            UpdateFanAnimations();
            if (_expanded) _ = _viewModel.SetHistoryVisibleAsync(true);
        };
        StateChanged += (_, _) =>
        {
            UpdateFanAnimations();
            _ = _viewModel.SetHistoryVisibleAsync(_expanded && IsVisible && WindowState != WindowState.Minimized);
        };
        Closing += OnClosing;
        Application.Current.SessionEnding += (_, _) => _ = ExitApplicationAsync();
    }

    private void ExpandDashboard()
    {
        SwitchMode(MonitorViewMode.Expanded);
    }

    private void CollapseDashboard()
    {
        SwitchMode(MonitorViewMode.Compact);
    }

    private void ToggleBar() => SwitchMode(_mode == MonitorViewMode.Bar ? _returnMode : MonitorViewMode.Bar);
    private void RestoreFromBar() => SwitchMode(_returnMode);

    private void SwitchMode(MonitorViewMode target)
    {
        if (_mode == target) return;
        var prior = DualModePlacementStore.Capture(this);
        _modePlacement.Save(_mode, prior);
        if (target == MonitorViewMode.Bar && _mode != MonitorViewMode.Bar) _returnMode = _mode;
        _switching = true;
        try
        {
            WindowState = WindowState.Normal;
            _mode = target;
            _expanded = target == MonitorViewMode.Expanded;
            ShowModeView();
            ApplyChrome();
            ApplyModeBounds(_modePlacement.Load(target) ?? DefaultBounds(target), target);
            _modePlacement.SaveCurrent(target, _returnMode);
            CompactView.UpdateResponsive();
            DashboardView.UpdateResponsive();
        }
        finally { _switching = false; }
        UpdateFanAnimations();
        _ = _viewModel.SetHistoryVisibleAsync(target == MonitorViewMode.Expanded && IsVisible);
    }

    private ModeBounds DefaultBounds(MonitorViewMode mode)
    {
        var width = mode switch { MonitorViewMode.Bar => 420, MonitorViewMode.Expanded => 960, _ => 300 };
        var height = mode switch { MonitorViewMode.Bar => 40, MonitorViewMode.Expanded => 720, _ => 240 };
        var current = DualModePlacementStore.Capture(this).Rect;
        return new ModeBounds(current.Left + (current.Width - width) / 2,
            current.Top + (current.Height - height) / 2, width, height, false);
    }

    private void ShowModeView()
    {
        CompactCaption.Visibility = _mode == MonitorViewMode.Compact ? Visibility.Visible : Visibility.Collapsed;
        BarView.Visibility = _mode == MonitorViewMode.Bar ? Visibility.Visible : Visibility.Collapsed;
        CompactView.Visibility = _mode == MonitorViewMode.Compact ? Visibility.Visible : Visibility.Collapsed;
        DashboardView.Visibility = _mode == MonitorViewMode.Expanded ? Visibility.Visible : Visibility.Collapsed;
    }

    private void ApplyChrome()
    {
        if (_mode is MonitorViewMode.Bar or MonitorViewMode.Compact)
        {
            WindowStyle = WindowStyle.None;
            WindowChrome.SetWindowChrome(this, new WindowChrome
            {
                CaptionHeight = _mode == MonitorViewMode.Compact ? 31 : 36,
                ResizeBorderThickness = new Thickness(5),
                GlassFrameThickness = new Thickness(0), UseAeroCaptionButtons = false
            });
        }
        else
        {
            WindowChrome.SetWindowChrome(this, null);
            WindowStyle = WindowStyle.SingleBorderWindow;
        }
    }

    private void Minimize_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
    private void Maximize_Click(object sender, RoutedEventArgs e) =>
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
    private void CompactClose_Click(object sender, RoutedEventArgs e) => Close();

    private void ApplyModeBounds(ModeBounds bounds, MonitorViewMode mode)
    {
        WindowState = WindowState.Normal;
        Left = bounds.Left;
        Top = bounds.Top;
        var work = _legacyPlacement.GetCurrentWorkArea(this);
        SetModeLimits(work, mode);
        var requested = new Rect(bounds.Left, bounds.Top,
            Math.Min(bounds.Width, MaxWidth), Math.Min(bounds.Height, MaxHeight));
        var fitted = DualModePlacementStore.Fit(requested, work, MinWidth, MinHeight);
        Width = fitted.Width;
        Height = fitted.Height;
        Left = fitted.Left;
        Top = fitted.Top;
        if (bounds.Maximized && mode != MonitorViewMode.Bar) WindowState = WindowState.Maximized;
    }

    private void ClampCurrentToWorkArea()
    {
        if (_switching) return;
        var work = _legacyPlacement.GetCurrentWorkArea(this);
        SetModeLimits(work, _mode);
        if (WindowState != WindowState.Normal) return;
        var fitted = DualModePlacementStore.Fit(new Rect(Left, Top, Width, Height), work, MinWidth, MinHeight);
        Width = fitted.Width;
        Height = fitted.Height;
        Left = fitted.Left;
        Top = fitted.Top;
    }

    private void SetModeLimits(Rect work, MonitorViewMode mode)
    {
        MaxWidth = work.Width;
        MaxHeight = work.Height;
        MinWidth = Math.Min(mode switch { MonitorViewMode.Bar => 270, MonitorViewMode.Expanded => 640, _ => 240 }, work.Width);
        MinHeight = Math.Min(mode switch { MonitorViewMode.Bar => 38, MonitorViewMode.Expanded => 480, _ => 200 }, work.Height);
        MaxWidth = Math.Min(mode == MonitorViewMode.Compact ? 700 : work.Width, work.Width);
        MaxHeight = Math.Min(mode switch { MonitorViewMode.Bar => 44, MonitorViewMode.Compact => 360, _ => work.Height }, work.Height);
    }

    private IntPtr WindowMessageHook(IntPtr hwnd, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (message == 0x00A3 && wParam.ToInt64() == 2) // WM_NCLBUTTONDBLCLK on the caption.
        {
            Dispatcher.BeginInvoke(ToggleBar, DispatcherPriority.Input);
            handled = true;
        }
        if (message is 0x0232 or 0x007E or 0x02E0) // End move/resize, display change, DPI change.
            Dispatcher.BeginInvoke(ClampCurrentToWorkArea, DispatcherPriority.Loaded);
        return IntPtr.Zero;
    }

    private void OpenSettings()
    {
        var dialog = new SettingsWindow(_viewModel.Settings, _viewModel.Community, () => _viewModel.Diagnostics) { Owner = this };
        if (dialog.ShowDialog() != true) return;
        try
        {
            _viewModel.UpdateSettings(dialog.Result!, dialog.Community);
            Topmost = _viewModel.AlwaysOnTop;
        }
        catch (Exception ex)
        {
            LocalLog.Error("Falha ao salvar configurações", ex);
            MessageBox.Show("Não foi possível salvar as configurações.", "BC Monitoramento", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void ToggleTopmost()
    {
        try
        {
            _viewModel.ToggleAlwaysOnTop();
            Topmost = _viewModel.AlwaysOnTop;
        }
        catch (Exception ex)
        {
            CompactView.PinToggle.IsChecked = _viewModel.AlwaysOnTop;
            DashboardView.PinToggle.IsChecked = _viewModel.AlwaysOnTop;
            LocalLog.Error("Falha ao salvar opção de janela", ex);
            MessageBox.Show("Não foi possível salvar a opção de janela.", "BC Monitoramento", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void UpdateFanAnimations()
    {
        var enabled = _expanded && WindowState != WindowState.Minimized && IsVisible && DashboardView.AreFansVisible;
        if (enabled) _fanTimer.Start(); else _fanTimer.Stop();
        foreach (var fan in DashboardView.Fans)
        {
            fan.AnimationsEnabled = enabled;
            fan.Update();
        }
    }

    private void OnClosing(object? sender, CancelEventArgs e)
    {
        _modePlacement.Save(_mode, DualModePlacementStore.Capture(this));
        _modePlacement.SaveCurrent(_mode, _returnMode);
        if (_exitRequested) return;
        e.Cancel = true;
        Hide();
        UpdateFanAnimations();
        _ = _viewModel.SetHistoryVisibleAsync(false);
        if (!_viewModel.Settings.TrayHintShown)
        {
            _tray?.ShowFirstCloseHint();
            try { _viewModel.MarkTrayHintShown(); }
            catch (Exception ex) { LocalLog.Error("Falha ao salvar dica da bandeja", ex); }
        }
    }

    public void RestoreFromTray()
    {
        if (!IsVisible) Show();
        if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
        Activate();
        UpdateFanAnimations();
        _ = _viewModel.SetHistoryVisibleAsync(_expanded);
    }

    private void OpenDashboardFromTray()
    {
        RestoreFromTray();
        SwitchMode(MonitorViewMode.Expanded);
    }

    private void OpenBarFromTray()
    {
        RestoreFromTray();
        SwitchMode(MonitorViewMode.Bar);
    }

    private void OpenSettingsFromTray()
    {
        RestoreFromTray();
        OpenSettings();
    }

    private async void CheckUpdatesFromTray()
    {
        RestoreFromTray();
        try
        {
            var release = await ReleaseUpdateService.CheckAsync(false);
            var message = release is null ? "Nenhuma versão estável encontrada." :
                release.Version > ReleaseUpdateService.InstalledVersion
                    ? $"Versão estável {release.Version.ToString(3)} disponível. Consulte as notas e use Atualizar-BC.ps1 para instalar."
                    : "Nenhuma atualização estável disponível. Versões de teste podem ser consultadas em Configurações.";
            MessageBox.Show(this, message, "BC Monitoramento", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException)
        {
            LocalLog.Error("Falha ao verificar atualizações", ex);
            MessageBox.Show(this, "Não foi possível consultar o GitHub agora. O monitoramento continua normalmente.",
                "BC Monitoramento", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }

    public async Task ExitApplicationAsync()
    {
        if (_exitRequested) return;
        _exitRequested = true;
        _modePlacement.Save(_mode, DualModePlacementStore.Capture(this));
        _modePlacement.SaveCurrent(_mode, _returnMode);
        _fanTimer.Stop();
        _tray?.Dispose();
        _tray = null;
        try { await _viewModel.StopAsync(); }
        catch (Exception ex) { LocalLog.Error("Falha no encerramento", ex); }
        LocalLog.Event(MonitorLogEvent.ApplicationStopped);
        Close();
        Application.Current.Shutdown();
    }
}
