using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace BCThermal;

public partial class BarMonitorView : UserControl
{
    public event EventHandler? RestoreRequested;
    public event EventHandler? CloseRequested;

    public BarMonitorView()
    {
        InitializeComponent();
        SizeChanged += (_, _) => BarStatus.Visibility = ActualWidth >= 360
            ? Visibility.Visible : Visibility.Collapsed;
    }

    private void Bar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount != 2) return;
        e.Handled = true;
        RestoreRequested?.Invoke(this, EventArgs.Empty);
    }

    private void Restore_Click(object sender, RoutedEventArgs e) => RestoreRequested?.Invoke(this, EventArgs.Empty);
    private void Close_Click(object sender, RoutedEventArgs e) => CloseRequested?.Invoke(this, EventArgs.Empty);
}
