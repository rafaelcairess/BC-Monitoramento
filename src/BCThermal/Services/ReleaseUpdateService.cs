using System.Net.Http;
using System.Reflection;
using System.Text.Json;

namespace BCThermal.Services;

public sealed record AvailableRelease(Version Version, bool Prerelease, Uri NotesUrl);

public static class ReleaseUpdateService
{
    private static readonly Uri ReleasesApi = new("https://api.github.com/repos/rafaelcairess/BC-Monitoramento/releases?per_page=30");
    public static Version InstalledVersion => Assembly.GetExecutingAssembly().GetName().Version ?? new Version(0, 0, 0);

    public static async Task<AvailableRelease?> CheckAsync(bool includePrerelease, CancellationToken token = default)
    {
        using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(12) };
        using var request = new HttpRequestMessage(HttpMethod.Get, ReleasesApi);
        request.Headers.UserAgent.ParseAdd("BC-Monitoramento/1.0");
        request.Headers.Accept.ParseAdd("application/vnd.github+json");
        using var response = await client.SendAsync(request, token);
        response.EnsureSuccessStatusCode();
        return Parse(await response.Content.ReadAsStringAsync(token), includePrerelease);
    }

    public static AvailableRelease? Parse(string json, bool includePrerelease)
    {
        using var document = JsonDocument.Parse(json);
        if (document.RootElement.ValueKind != JsonValueKind.Array) throw new JsonException("Lista de versões inválida.");
        AvailableRelease? latest = null;
        foreach (var item in document.RootElement.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.Object || !item.TryGetProperty("tag_name", out var tag) ||
                !item.TryGetProperty("html_url", out var url) || !item.TryGetProperty("prerelease", out var pre) ||
                !item.TryGetProperty("draft", out var draft) || draft.ValueKind != JsonValueKind.False) continue;
            var prerelease = pre.ValueKind == JsonValueKind.True;
            if (prerelease && !includePrerelease) continue;
            var tagValue = tag.GetString()?.TrimStart('v', 'V');
            if (!Version.TryParse(tagValue, out var version) || version.Build < 0) continue;
            if (!Uri.TryCreate(url.GetString(), UriKind.Absolute, out var notes) ||
                notes.Scheme != Uri.UriSchemeHttps || notes.Host != "github.com" ||
                !notes.AbsolutePath.StartsWith("/rafaelcairess/BC-Monitoramento/releases/tag/", StringComparison.OrdinalIgnoreCase)) continue;
            if (latest is null || version > latest.Version) latest = new AvailableRelease(version, prerelease, notes);
        }
        return latest;
    }
}
