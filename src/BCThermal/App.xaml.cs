using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using System.Security.Principal;
using System.Text;
using System.Windows;
using BCThermal.Services;
using BCThermal.Core.Models;
using BCThermal.Core.Services;

namespace BCThermal;

public partial class App : Application
{
    private Mutex? _instanceMutex;
    private CancellationTokenSource? _pipeStop;
    private Task? _pipeTask;
    private static readonly Encoding PipeEncoding = new UTF8Encoding(false);

    public static string InstancePipeName =>
        $"BCMonitoramento-{WindowsIdentity.GetCurrent().User?.Value}-{Process.GetCurrentProcess().SessionId}";

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        if (e.Args is ["--snmp-wire-qa", var portText, var probeCommunity] &&
            int.TryParse(portText, out var probePort) && probePort is > 0 and <= 65535 &&
            !string.IsNullOrWhiteSpace(probeCommunity))
        {
            _ = RunWireProbeAsync(probePort, probeCommunity);
            return;
        }
        var name = @"Local\" + InstancePipeName;
        try { _instanceMutex = new Mutex(true, name, out var created); if (!created) { NotifyExisting(); Shutdown(); return; } }
        catch (UnauthorizedAccessException)
        {
            MessageBox.Show("Não foi possível verificar a instância existente nesta sessão.",
                "BC Monitoramento", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(1);
            return;
        }

        try
        {
            var window = new MainWindow();
            MainWindow = window;
            _pipeStop = new CancellationTokenSource();
            _pipeTask = ListenAsync(_pipeStop.Token);
            window.Show();
        }
        catch (Exception ex)
        {
            LocalLog.Error("Falha ao iniciar o aplicativo", ex);
            MessageBox.Show("Não foi possível iniciar o BC Monitoramento. Verifique a instalação e as configurações locais. " +
                "Detalhes foram registrados em %LOCALAPPDATA%\\BCThermal.",
                "BC Monitoramento", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(1);
        }
    }

    private async Task RunWireProbeAsync(int port, string community)
    {
        try
        {
            var settings = new AppSettings { DeviceAddress = "127.0.0.1", SnmpPort = port, TimeoutMilliseconds = 3000 };
            var reading = await new SnmpCollector().ReadAsync(settings, community, CancellationToken.None);
            Shutdown(reading.Board1.Celsius == 30 && reading.Cpu.Celsius == 30 && reading.Board2.Celsius == 30 ? 0 : 2);
        }
        catch (Exception ex)
        {
            LocalLog.Error("Falha no teste SNMP local", ex);
            Shutdown(1);
        }
    }

    private static void NotifyExisting()
    {
        try
        {
            using var pipe = new NamedPipeClientStream(".", InstancePipeName, PipeDirection.InOut);
            pipe.Connect(1500);
            using var writer = new StreamWriter(pipe, PipeEncoding, 1024, leaveOpen: true) { AutoFlush = true };
            using var reader = new StreamReader(pipe, PipeEncoding, false, 1024, leaveOpen: true);
            writer.WriteLine("OPEN");
            if (reader.ReadLine() == "OK") return;
        }
        catch (Exception ex) when (ex is IOException or TimeoutException or UnauthorizedAccessException)
        {
            LocalLog.Error("Falha ao avisar instância existente", ex);
        }
        MessageBox.Show("O BC Monitoramento já está em execução, mas não foi possível restaurar a janela.",
            "BC Monitoramento", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private async Task ListenAsync(CancellationToken token)
    {
        while (!token.IsCancellationRequested)
        {
            try
            {
                using var pipe = new NamedPipeServerStream(InstancePipeName, PipeDirection.InOut, 1,
                    PipeTransmissionMode.Byte, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
                await pipe.WaitForConnectionAsync(token);
                using var reader = new StreamReader(pipe, PipeEncoding, false, 1024, leaveOpen: true);
                using var writer = new StreamWriter(pipe, PipeEncoding, 1024, leaveOpen: true) { AutoFlush = true };
                var command = await reader.ReadLineAsync(token);
                if (command is not ("OPEN" or "EXIT_FOR_UPDATE")) continue;
                await writer.WriteLineAsync("OK");
                await Dispatcher.InvokeAsync(() =>
                {
                    if (MainWindow is not MainWindow window) return;
                    if (command == "OPEN") window.RestoreFromTray();
                    else _ = window.ExitApplicationAsync();
                });
            }
            catch (OperationCanceledException) { break; }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                LocalLog.Error("Falha no canal local de instância", ex);
                try { await Task.Delay(1000, token); } catch (OperationCanceledException) { break; }
            }
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _pipeStop?.Cancel();
        _pipeStop?.Dispose();
        if (_instanceMutex is not null)
        {
            try { _instanceMutex.ReleaseMutex(); } catch (ApplicationException) { }
            _instanceMutex.Dispose();
        }
        base.OnExit(e);
    }
}
