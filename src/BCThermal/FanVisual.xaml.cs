using System.Windows;
using System.Windows.Controls;

namespace BCThermal;

public partial class FanVisual : UserControl
{
    public static readonly DependencyProperty LabelProperty = DependencyProperty.Register(
        nameof(Label), typeof(string), typeof(FanVisual), new PropertyMetadata("Fan", OnReadingChanged));
    public static readonly DependencyProperty RpmProperty = DependencyProperty.Register(
        nameof(Rpm), typeof(double?), typeof(FanVisual), new PropertyMetadata(null, OnReadingChanged));
    public string Label { get => (string)GetValue(LabelProperty); set => SetValue(LabelProperty, value); }
    public double? Rpm { get => (double?)GetValue(RpmProperty); set => SetValue(RpmProperty, value); }
    public bool AnimationsEnabled { get; set; }
    private double _angle;

    public FanVisual()
    {
        InitializeComponent();
        Loaded += (_, _) => Update();
    }

    private static void OnReadingChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args) => ((FanVisual)sender).Update();

    public void Update()
    {
        if (FanName is null || SpeedText is null || Rotor is null) return;
        FanName.Text = Label;
        SpeedText.Text = Rpm is double value ? $"{value:0} RPM" : "—";
        if (Rpm is not > 0) { _angle = 0; Rotor.Angle = 0; }
    }

    public void Advance()
    {
        if (!AnimationsEnabled || !IsLoaded || Rpm is not > 0) return;
        _angle = (_angle + Math.Clamp(Rpm.Value / 7000 * 27, 5, 36)) % 360;
        Rotor.Angle = _angle;
    }
}
