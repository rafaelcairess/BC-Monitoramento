using System.Windows;
using System.Windows.Controls;

namespace BCThermal;

public partial class ExpandedDashboardView : UserControl
{
    public event EventHandler? LessRequested;
    public event EventHandler? SettingsRequested;
    public event EventHandler? TopmostRequested;
    public event EventHandler? FanVisibilityChanged;
    public IReadOnlyList<FanVisual> Fans => FanControl.Fans;
    public bool AreFansVisible
    {
        get
        {
            if (!IsVisible || DashboardScroll.ViewportHeight <= 0 || FanPanel.ActualHeight <= 0) return false;
            var bounds = FanPanel.TransformToAncestor(DashboardScroll)
                .TransformBounds(new Rect(0, 0, FanPanel.ActualWidth, FanPanel.ActualHeight));
            return bounds.IntersectsWith(new Rect(0, 0, DashboardScroll.ViewportWidth, DashboardScroll.ViewportHeight));
        }
    }

    public ExpandedDashboardView()
    {
        InitializeComponent();
        SizeChanged += (_, _) => UpdateResponsive();
        DashboardScroll.ScrollChanged += (_, _) => FanVisibilityChanged?.Invoke(this, EventArgs.Empty);
    }

    public void UpdateResponsive()
    {
        if (ContentGrid is null) return;
        var wide = ActualWidth >= 800;
        ChartPanel.Height = wide ? Math.Clamp(ActualHeight - 450, 265, 430) : Math.Clamp(ActualHeight * 0.38, 200, 265);
        if (wide)
        {
            Place(ChartPanel, 0, 0, 1, new Thickness(0, 0, 13, 13));
            Place(AnalysisPanel, 0, 1, 1, new Thickness(0, 0, 0, 13));
            Place(FanPanel, 1, 0, 1, new Thickness(0, 0, 13, 10));
            Place(EnergyPanel, 1, 1, 1, new Thickness(0, 0, 0, 10));
        }
        else
        {
            Place(ChartPanel, 0, 0, 2, new Thickness(0, 0, 0, 12));
            Place(AnalysisPanel, 1, 0, 1, new Thickness(0, 0, 7, 12));
            Place(EnergyPanel, 1, 1, 1, new Thickness(7, 0, 0, 12));
            Place(FanPanel, 2, 0, 2, new Thickness(0, 0, 0, 12));
        }
    }

    private static void Place(FrameworkElement element, int row, int column, int span, Thickness margin)
    {
        Grid.SetRow(element, row);
        Grid.SetColumn(element, column);
        Grid.SetColumnSpan(element, span);
        element.Margin = margin;
    }

    private void Less_Click(object sender, RoutedEventArgs e) => LessRequested?.Invoke(this, EventArgs.Empty);
    private void Settings_Click(object sender, RoutedEventArgs e) => SettingsRequested?.Invoke(this, EventArgs.Empty);
    private void Topmost_Click(object sender, RoutedEventArgs e) => TopmostRequested?.Invoke(this, EventArgs.Empty);
}
