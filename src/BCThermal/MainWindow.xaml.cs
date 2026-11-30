using System.Windows;
using BCThermal.Services;
using BCThermal.ViewModels;

namespace BCThermal;

public partial class MainWindow : Window
{
    private readonly MainViewModel _viewModel = new(new SettingsStore());

    public MainWindow()
    {
        InitializeComponent();
        DataContext = _viewModel;
        Topmost = _viewModel.AlwaysOnTop;
        Loaded += (_, _) => _viewModel.Start();
        Closed += async (_, _) => await _viewModel.StopAsync();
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
                MessageBox.Show("Não foi possível salvar as configurações.", "BC Thermal", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }

    private void More_Click(object sender, RoutedEventArgs e) => new DetailsWindow { Owner = this, DataContext = _viewModel }.Show();

    private void Topmost_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            _viewModel.ToggleAlwaysOnTop();
            Topmost = _viewModel.AlwaysOnTop;
        }
        catch (Exception ex)
        {
            LocalLog.Error("Falha ao salvar opção de janela", ex);
            MessageBox.Show("Não foi possível salvar a opção de janela.", "BC Thermal", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
