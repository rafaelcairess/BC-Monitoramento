using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using BCThermal.ViewModels;
using DrawingColor = System.Drawing.Color;

namespace BCThermal.Services;

public sealed class TrayService : IDisposable
{
    private readonly NotifyIcon _notify;
    private readonly Icon _baseIcon;
    private Icon? _stateIcon;
    private string _state = "";

    public TrayService(Action open, Action dashboard, Action bar, Action settings,
        Action checkUpdates, Action exit)
    {
        var resource = System.Windows.Application.GetResourceStream(new Uri("pack://application:,,,/BCThermal;component/Assets/app.ico"))
            ?? throw new InvalidOperationException("Ícone do aplicativo indisponível.");
        using (resource.Stream)
        using (var source = new Icon(resource.Stream))
            _baseIcon = (Icon)source.Clone();

        var menu = new ContextMenuStrip();
        Add(menu, "Abrir monitoramento", open);
        Add(menu, "Abrir dashboard", dashboard);
        Add(menu, "Modo barra", bar);
        Add(menu, "Configurações", settings);
        Add(menu, "Verificar atualizações", checkUpdates);
        menu.Items.Add(new ToolStripSeparator());
        Add(menu, "Encerrar aplicativo", exit);
        _notify = new NotifyIcon { Icon = _baseIcon, Text = "BC Monitoramento", ContextMenuStrip = menu, Visible = true };
        _notify.DoubleClick += (_, _) => open();
    }

    public void Update(MainViewModel model)
    {
        var state = model.Connection == "DESCONECTADO" ? "offline" : model.StatusLabel;
        if (state != _state)
        {
            _stateIcon?.Dispose();
            _stateIcon = AddStateDot(_baseIcon, state switch
            {
                "NORMAL" => DrawingColor.FromArgb(131, 201, 154),
                "ATENÇÃO" => DrawingColor.FromArgb(225, 186, 102),
                "CRÍTICO" => DrawingColor.FromArgb(239, 119, 119),
                _ => DrawingColor.FromArgb(164, 169, 175)
            });
            _notify.Icon = _stateIcon;
            _state = state;
        }
        var label = $"{model.DeviceName} · {model.BoardTemperature} · {model.StatusLabel} · {model.Connection}";
        _notify.Text = label.Length <= 63 ? label : label[..63];
    }

    public void ShowFirstCloseHint() =>
        _notify.ShowBalloonTip(3500, "BC Monitoramento",
            "O monitoramento continua na bandeja. Use o ícone para reabrir ou encerrar.",
            ToolTipIcon.Info);

    private static void Add(ContextMenuStrip menu, string label, Action action)
    {
        var item = new ToolStripMenuItem(label);
        item.Click += (_, _) => action();
        menu.Items.Add(item);
    }

    private static Icon AddStateDot(Icon original, DrawingColor color)
    {
        using var bitmap = original.ToBitmap();
        using (var graphics = Graphics.FromImage(bitmap))
        {
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            var size = Math.Max(6, bitmap.Width / 3);
            var x = bitmap.Width - size - 1;
            var y = bitmap.Height - size - 1;
            using var border = new SolidBrush(DrawingColor.FromArgb(25, 27, 30));
            using var fill = new SolidBrush(color);
            graphics.FillEllipse(border, x - 1, y - 1, size + 2, size + 2);
            graphics.FillEllipse(fill, x, y, size, size);
        }
        var handle = bitmap.GetHicon();
        try
        {
            using var temporary = Icon.FromHandle(handle);
            return (Icon)temporary.Clone();
        }
        finally { DestroyIcon(handle); }
    }

    public void Dispose()
    {
        _notify.Visible = false;
        _notify.ContextMenuStrip?.Dispose();
        _notify.Dispose();
        _stateIcon?.Dispose();
        _baseIcon.Dispose();
    }

    [DllImport("user32.dll")]
    private static extern bool DestroyIcon(IntPtr handle);
}
