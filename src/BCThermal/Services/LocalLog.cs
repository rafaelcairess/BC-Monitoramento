using System.IO;
namespace BCThermal.Services;

public enum MonitorLogEvent { ApplicationStarted, ApplicationStopped, CollectionDelayed }

public static class LocalLog
{
    private static readonly object Sync = new();
    private static readonly string PathName = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BCThermal", "errors.log");

    public static void Error(string message, Exception exception)
        => Write($"{message}: {SnmpErrorSummary.Format(exception)}");

    public static void Event(MonitorLogEvent kind) => Write(kind switch
    {
        MonitorLogEvent.ApplicationStarted => $"Aplicativo iniciado; {SnmpErrorSummary.Runtime}",
        MonitorLogEvent.ApplicationStopped => "Aplicativo encerrado",
        _ => "Intervalo de coleta acima do esperado"
    });

    private static void Write(string message)
    {
        try
        {
            lock (Sync)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(PathName)!);
                if (File.Exists(PathName) && new FileInfo(PathName).Length > 512_000)
                    File.Move(PathName, PathName + ".old", true);
                // Exception messages may contain endpoint details. Record only type and a fixed context.
                File.AppendAllText(PathName, $"{DateTimeOffset.Now:O} {message}{Environment.NewLine}");
            }
        }
        catch { /* Logging must never terminate monitoring. */ }
    }
}
