using System.ComponentModel;
using System.Windows;
using System.Windows.Interop;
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
    private ModeBounds? _compactBeforeExpansion;
    private bool _expanded;
    private bool _switching;

    public bool IsExpanded => _expanded;

    public MainWindow()
    {
        InitializeComponent();
        DataContext = _viewModel;
        Topmost = _viewModel.AlwaysOnTop;
        CompactView.MoreRequested += (_, _) => ExpandDashboard();
        CompactView.SettingsRequested += (_, _) => OpenSettings();
        CompactView.TopmostRequested += (_, _) => ToggleTopmost();
        DashboardView.LessRequested += (_, _) => CollapseDashboard();
        DashboardView.SettingsRequested += (_, _) => OpenSettings();
        DashboardView.TopmostRequested += (_, _) => ToggleTopmost();
        _fanTimer.Tick += (_, _) => { foreach (var fan in DashboardView.Fans) fan.Advance(); };
        SourceInitialized += (_, _) =>
        {
            WindowPlacementStore.ApplyDarkCaption(this);
            HwndSource.FromHwnd(new WindowInteropHelper(this).Handle)?.AddHook(WindowMessageHook);
            var saved = _modePlacement.Load(MonitorViewMode.Compact);
            if (saved is null)
            {
                _legacyPlacement.Restore(this);
                ClampCurrentToWorkArea();
            }
            else ApplyModeBounds(saved, MonitorViewMode.Compact);
        };
        Loaded += (_, _) =>
        {
            CompactView.UpdateResponsive();
            LocalLog.Event(MonitorLogEvent.ApplicationStarted);
            _viewModel.Start();
        };
        StateChanged += (_, _) => UpdateFanAnimations();
        Closing += OnClosing;
        Closed += async (_, _) => { _fanTimer.Stop(); await _viewModel.StopAsync(); LocalLog.Event(MonitorLogEvent.ApplicationStopped); };
    }

    private void ExpandDashboard()
    {
        if (_expanded) return;
        _compactBeforeExpansion = DualModePlacementStore.Capture(this);
        _modePlacement.Save(MonitorViewMode.Compact, _compactBeforeExpansion);
        _switching = true;
        try
        {
            _expanded = true;
            CompactView.Visibility = Visibility.Collapsed;
            DashboardView.Visibility = Visibility.Visible;
            var compact = _compactBeforeExpansion.Rect;
            var fallback = new ModeBounds(compact.Left + compact.Width / 2 - 480,
                compact.Top + compact.Height / 2 - 360, 960, 720, false);
            ApplyModeBounds(_modePlacement.Load(MonitorViewMode.Expanded) ?? fallback, MonitorViewMode.Expanded);
            DashboardView.UpdateResponsive();
        }
        finally { _switching = false; }
        UpdateFanAnimations();
        _ = _viewModel.SetHistoryVisibleAsync(true);
    }

    private void CollapseDashboard()
    {
        if (!_expanded) return;
        _modePlacement.Save(MonitorViewMode.Expanded, DualModePlacementStore.Capture(this));
        _switching = true;
        try
        {
            _expanded = false;
            DashboardView.Visibility = Visibility.Collapsed;
            CompactView.Visibility = Visibility.Visible;
            var fallback = new ModeBounds(Left, Top, 300, 240, false);
            ApplyModeBounds(_compactBeforeExpansion ?? _modePlacement.Load(MonitorViewMode.Compact) ?? fallback,
                MonitorViewMode.Compact);
            _compactBeforeExpansion = null;
            CompactView.UpdateResponsive();
        }
        finally { _switching = false; }
        UpdateFanAnimations();
        _ = _viewModel.SetHistoryVisibleAsync(false);
    }

    private void ApplyModeBounds(ModeBounds bounds, MonitorViewMode mode)
    {
        WindowState = WindowState.Normal;
        Left = bounds.Left;
        Top = bounds.Top;
        var work = _legacyPlacement.GetCurrentWorkArea(this);
        var compact = mode == MonitorViewMode.Compact;
        MinWidth = Math.Min(compact ? 240 : 640, work.Width);
        MinHeight = Math.Min(compact ? 200 : 480, work.Height);
        MaxWidth = Math.Min(compact ? 700 : work.Width, work.Width);
        MaxHeight = Math.Min(compact ? 360 : work.Height, work.Height);
        var requested = new Rect(bounds.Left, bounds.Top,
            Math.Min(bounds.Width, MaxWidth), Math.Min(bounds.Height, MaxHeight));
        var fitted = DualModePlacementStore.Fit(requested, work, MinWidth, MinHeight);
        Width = fitted.Width;
        Height = fitted.Height;
        Left = fitted.Left;
        Top = fitted.Top;
        if (bounds.Maximized) WindowState = WindowState.Maximized;
    }

    private void ClampCurrentToWorkArea()
    {
        if (_switching) return;
        var work = _legacyPlacement.GetCurrentWorkArea(this);
        var compact = !_expanded;
        MinWidth = Math.Min(compact ? 240 : 640, work.Width);
        MinHeight = Math.Min(compact ? 200 : 480, work.Height);
        MaxWidth = Math.Min(compact ? 700 : work.Width, work.Width);
        MaxHeight = Math.Min(compact ? 360 : work.Height, work.Height);
        if (WindowState != WindowState.Normal) return;
        var fitted = DualModePlacementStore.Fit(new Rect(Left, Top, Width, Height), work, MinWidth, MinHeight);
        Width = fitted.Width;
        Height = fitted.Height;
        Left = fitted.Left;
        Top = fitted.Top;
    }

    private IntPtr WindowMessageHook(IntPtr hwnd, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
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
        var enabled = _expanded && WindowState != WindowState.Minimized && IsVisible;
        if (enabled) _fanTimer.Start(); else _fanTimer.Stop();
        foreach (var fan in DashboardView.Fans)
        {
            fan.AnimationsEnabled = enabled;
            fan.Update();
        }
    }

    private void OnClosing(object? sender, CancelEventArgs e)
    {
        _modePlacement.Save(_expanded ? MonitorViewMode.Expanded : MonitorViewMode.Compact,
            DualModePlacementStore.Capture(this));
    }
}
