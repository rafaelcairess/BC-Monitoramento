using System.ComponentModel;
using System.Windows;
using BCThermal.Services;
using BCThermal.ViewModels;

namespace BCThermal;

public partial class MainWindow : Window
{
    private readonly MainViewModel _viewModel = new(new SettingsStore());
    private readonly WindowPlacementStore _placement = new();
    private Rect? _collapsedBounds;
    private bool _expanded;

    public MainWindow()
    {
        InitializeComponent();
        DataContext = _viewModel;
        Topmost = _viewModel.AlwaysOnTop;
        SourceInitialized += (_, _) =>
        {
            WindowPlacementStore.ApplyDarkCaption(this);
            _placement.Restore(this);
        };
        Loaded += (_, _) =>
        {
            UpdateLayoutMode();
            _viewModel.Start();
        };
        SizeChanged += (_, _) => UpdateLayoutMode();
        Closing += OnClosing;
        Closed += async (_, _) => await _viewModel.StopAsync();
    }

    private void UpdateLayoutMode()
    {
        var baseHeight = _expanded ? ActualHeight - DetailsRegion.ActualHeight - 8 : ActualHeight;
        var horizontal = ActualWidth >= 500 && baseHeight < 270;
        var compact = !horizontal && (ActualWidth < 300 || baseHeight < 270);
        CompactLayout.Visibility = compact ? Visibility.Visible : Visibility.Collapsed;
        StandardLayout.Visibility = !compact && !horizontal ? Visibility.Visible : Visibility.Collapsed;
        HorizontalLayout.Visibility = horizontal ? Visibility.Visible : Visibility.Collapsed;
        RootGrid.Margin = compact || horizontal ? new Thickness(8) : new Thickness(12);
        var oversized = !_expanded && ActualHeight >= 450;
        RootGrid.VerticalAlignment = oversized ? VerticalAlignment.Top : VerticalAlignment.Stretch;
        RootGrid.RowDefinitions[1].Height = oversized ? GridLength.Auto : new GridLength(1, GridUnitType.Star);
    }

    private void Settings_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new SettingsWindow(_viewModel.Settings, _viewModel.Community) { Owner = this };
        if (dialog.ShowDialog() == true)
        {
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
    }

    private void More_Click(object sender, RoutedEventArgs e)
    {
        if (_expanded) CollapseDetails();
        else ExpandDetails();
    }

    private void ExpandDetails()
    {
        _collapsedBounds = new Rect(Left, Top, Width, Height);
        var work = _placement.GetCurrentWorkArea(this);
        var normal = WindowState == WindowState.Normal;
        var available = Math.Max(0, work.Height - Height);
        var added = normal ? Math.Min(208, available) : 0;
        var detailsHeight = added >= 100 ? added - 8 : Math.Min(200, Math.Max(88, work.Height * 0.3));

        _expanded = true;
        DetailsRegion.Height = detailsHeight;
        DetailsRegion.Visibility = Visibility.Visible;
        MoreButton.Content = "Ver menos";
        if (normal)
        {
            MinHeight = Math.Min(work.Height, 280);
            Height = Math.Min(work.Height, Height + added);
            Left = Math.Clamp(Left, work.Left, Math.Max(work.Left, work.Right - Width));
            Top = Math.Clamp(Top, work.Top, Math.Max(work.Top, work.Bottom - Height));
        }
        UpdateLayoutMode();
    }

    private void CollapseDetails()
    {
        DetailsRegion.Visibility = Visibility.Collapsed;
        DetailsRegion.Height = 0;
        MoreButton.Content = "Ver mais";
        _expanded = false;
        MinHeight = 190;
        if (_collapsedBounds is Rect previous && WindowState == WindowState.Normal)
        {
            var work = _placement.GetCurrentWorkArea(this);
            Width = Math.Min(previous.Width, work.Width);
            Height = Math.Min(previous.Height, work.Height);
            Left = Math.Clamp(previous.Left, work.Left, Math.Max(work.Left, work.Right - Width));
            Top = Math.Clamp(previous.Top, work.Top, Math.Max(work.Top, work.Bottom - Height));
        }
        _collapsedBounds = null;
        UpdateLayoutMode();
    }

    private void OnClosing(object? sender, CancelEventArgs e)
    {
        if (_expanded) CollapseDetails();
        _placement.Save(this);
    }

    private void Topmost_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            _viewModel.ToggleAlwaysOnTop();
            Topmost = _viewModel.AlwaysOnTop;
        }
        catch (Exception ex)
        {
            PinToggle.IsChecked = _viewModel.AlwaysOnTop;
            LocalLog.Error("Falha ao salvar opção de janela", ex);
            MessageBox.Show("Não foi possível salvar a opção de janela.", "BC Monitoramento", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
