using System.Net.Sockets;
using System.Runtime.InteropServices;
using BCThermal.Core.Services;

namespace BCThermal.Services;

public static class SnmpErrorSummary
{
    public static string Format(Exception exception)
    {
        var parts = new List<string>();
        for (var current = exception; current is not null && parts.Count < 5; current = current.InnerException)
        {
            var part = current.GetType().Name;
            if (current is SnmpQueryException query)
                part += $" [etapa: {query.Stage}; duração: {query.ElapsedMilliseconds} ms]";
            if (current is SocketException socket)
                part += $" [socket: {socket.SocketErrorCode}; código: {socket.NativeErrorCode}]";
            parts.Add(part);
        }
        return string.Join(" → ", parts);
    }

    public static string Runtime => $"{RuntimeInformation.FrameworkDescription}; {RuntimeInformation.ProcessArchitecture}; " +
        $"Windows {Environment.OSVersion.Version}; processo {(Environment.Is64BitProcess ? "64" : "32")} bits";
}
