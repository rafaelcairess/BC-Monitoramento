using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using BCThermal.Core.Models;

namespace BCThermal.Services;

public sealed class SettingsStore
{
    private readonly string _folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BCThermal");
    private string SettingsPath => Path.Combine(_folder, "settings.json");
    private string SecretPath => Path.Combine(_folder, "community.dat");

    public AppSettings Load()
    {
        try
        {
            return File.Exists(SettingsPath)
                ? JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(SettingsPath)) ?? new AppSettings()
                : new AppSettings();
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
        {
            LocalLog.Error("Falha ao carregar configurações", ex);
            return new AppSettings();
        }
    }

    public string LoadCommunity()
    {
        try
        {
            if (!File.Exists(SecretPath)) return "";
            var bytes = ProtectedData.Unprotect(File.ReadAllBytes(SecretPath), null, DataProtectionScope.CurrentUser);
            return Encoding.UTF8.GetString(bytes);
        }
        catch (Exception ex) when (ex is IOException or CryptographicException or UnauthorizedAccessException)
        {
            LocalLog.Error("Falha ao ler comunidade protegida", ex);
            return "";
        }
    }

    public void Save(AppSettings settings, string community)
    {
        Directory.CreateDirectory(_folder);
        var json = JsonSerializer.Serialize(settings, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(SettingsPath, json);
        var protectedBytes = ProtectedData.Protect(Encoding.UTF8.GetBytes(community), null, DataProtectionScope.CurrentUser);
        File.WriteAllBytes(SecretPath, protectedBytes);
    }
}
