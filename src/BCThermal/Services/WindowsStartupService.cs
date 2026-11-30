using Microsoft.Win32;

namespace BCThermal.Services;

public static class WindowsStartupService
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "BCMonitoramento";

    public static bool IsEnabled()
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKey);
        return string.Equals(key?.GetValue(ValueName) as string, LaunchCommand(), StringComparison.OrdinalIgnoreCase);
    }

    public static void Apply(bool enabled)
    {
        if (enabled)
        {
            using var key = Registry.CurrentUser.CreateSubKey(RunKey, true)
                ?? throw new InvalidOperationException("Não foi possível acessar a inicialização do usuário.");
            key.SetValue(ValueName, LaunchCommand(), RegistryValueKind.String);
        }
        else
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKey, true);
            key?.DeleteValue(ValueName, false);
        }
    }

    private static string LaunchCommand() => $"\"{Environment.ProcessPath ?? throw new InvalidOperationException("Executável não identificado.")}\"";
}
