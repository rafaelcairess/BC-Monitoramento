using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using BCThermal.ViewModels;

namespace BCThermal;

public partial class ThermalChartControl : UserControl
{
    public ThermalChartControl()
    {
        InitializeComponent();
        SizeChanged += (_, _) => UpdateAxisDensity();
        HistoryChart.SizeChanged += (_, _) => UpdateAxisDensity();
        DataContextChanged += (_, _) => { UpdateAxisDensity(); UpdateRangeButtons(); };
    }

    private void UpdateAxisDensity()
    {
        if (DataContext is MainViewModel model && HistoryChart is not null)
            model.SetChartWidth(Math.Max(180, HistoryChart.ActualWidth));
    }

    private void UpdateRangeButtons()
    {
        if (DataContext is not MainViewModel model) return;
        foreach (var button in new[] { Range15, Range60, Range360, Range1440, Range10080 })
        {
            var selected = int.TryParse(button.Tag?.ToString(), out var minutes) && minutes == model.HistoryMinutes;
            button.BorderBrush = (Brush)FindResource(selected ? "SuccessBrush" : "BorderBrush");
            button.Foreground = (Brush)FindResource(selected ? "SuccessBrush" : "PrimaryTextBrush");
        }
    }

    private async void Range_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel model && sender is Button button &&
            int.TryParse(button.Tag?.ToString(), out var minutes))
        {
            await model.SelectHistoryRangeAsync(minutes);
            await Dispatcher.InvokeAsync(() => { UpdateRangeButtons(); UpdateAxisDensity(); });
        }
    }
}
