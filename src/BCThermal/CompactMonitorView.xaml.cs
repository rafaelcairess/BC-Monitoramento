using System.Windows;
using System.Windows.Controls;
using BCThermal.ViewModels;

namespace BCThermal;

public partial class CompactMonitorView : UserControl
{
    public event EventHandler? MoreRequested;
    public event EventHandler? SettingsRequested;
    public event EventHandler? TopmostRequested;

    public CompactMonitorView()
    {
        InitializeComponent();
        SizeChanged += (_, _) => UpdateResponsive();
        DataContextChanged += (_, _) => UpdateResponsive();
    }

    public void UpdateResponsive()
    {
        if (CompactRoot is null) return;
        var wide = ActualWidth >= 500 && ActualHeight <= 260;
        WideLayout.Visibility = wide ? Visibility.Visible : Visibility.Collapsed;
        NarrowLayout.Visibility = wide ? Visibility.Collapsed : Visibility.Visible;
        var showChart = !wide && ActualHeight >= 255 && ActualWidth >= 280;
        SparklineRegion.Visibility = showChart ? Visibility.Visible : Visibility.Collapsed;
        CompactRoot.RowDefinitions[2].Height = new GridLength(1, GridUnitType.Star);
        AnalysisText.Visibility = !wide && ActualHeight >= 190 ? Visibility.Visible : Visibility.Collapsed;
        CompactRoot.Margin = ActualWidth < 280 ? new Thickness(8, 5, 8, 5) : new Thickness(12, 8, 12, 8);
    }

    private void More_Click(object sender, RoutedEventArgs e) => MoreRequested?.Invoke(this, EventArgs.Empty);
    private void Settings_Click(object sender, RoutedEventArgs e) => SettingsRequested?.Invoke(this, EventArgs.Empty);
    private void Topmost_Click(object sender, RoutedEventArgs e) => TopmostRequested?.Invoke(this, EventArgs.Empty);
}
