using System.IO;
namespace BCThermal.Services;

public static class LocalLog
{
    private static readonly object Sync = new();
    private static readonly string PathName = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BCThermal", "errors.log");

    public static void Error(string message, Exception exception)
    {
        try
        {
            lock (Sync)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(PathName)!);
                if (File.Exists(PathName) && new FileInfo(PathName).Length > 512_000)
                    File.Move(PathName, PathName + ".old", true);
                // Exception messages may contain endpoint details. Record only type and a fixed context.
                File.AppendAllText(PathName, $"{DateTimeOffset.Now:O} {message}: {exception.GetType().Name}{Environment.NewLine}");
            }
        }
        catch { /* Logging must never terminate monitoring. */ }
    }
}
