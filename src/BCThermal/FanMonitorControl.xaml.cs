using System.Windows.Controls;

namespace BCThermal;

public partial class FanMonitorControl : UserControl
{
    public IReadOnlyList<FanVisual> Fans { get; }

    public FanMonitorControl()
    {
        InitializeComponent();
        Fans = [FanOne, FanTwo, FanThree, FanFour];
    }
}
