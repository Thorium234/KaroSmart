using System.Net.Http;
using System.Text.Json;

namespace KaroSmart.Services.Updates;

public sealed record UpdateInfo(string Current, string? Latest, bool HasUpdate, string ReleaseUrl, string? Error);

/// <summary>
/// Metadata-only release checker against the GitHub Releases API.
/// Review fix H1: this service never downloads or launches an installer; an automatic
/// updater that verifies SHA-256 before launch remains a documented deferred module.
/// </summary>
public sealed class UpdateCheckerService
{
    private static readonly HttpClient Http = new()
    {
        Timeout = TimeSpan.FromSeconds(8),
        DefaultRequestHeaders = { UserAgent = { new System.Net.Http.Headers.ProductInfoHeaderValue("KaroSmart", "1.0") } }
    };

    public string Current =>
        typeof(UpdateCheckerService).Assembly.GetName().Version?.ToString() ?? "1.0.0";

    public async Task<UpdateInfo> CheckAsync(string repository = "Thorium234/KaroSmart")
    {
        var current = Current;
        try
        {
            var url = $"https://api.github.com/repos/{repository}/releases/latest";
            using var resp = await Http.GetAsync(url);
            if (!resp.IsSuccessStatusCode)
                return new UpdateInfo(current, null, false, url, $"Release lookup returned {(int)resp.StatusCode}.");

            var json = await resp.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            var tag = root.TryGetProperty("tag_name", out var tagEl) ? tagEl.GetString() : null;
            var htmlUrl = root.TryGetProperty("html_url", out var urlEl) ? urlEl.GetString() : url;

            if (string.IsNullOrWhiteSpace(tag))
                return new UpdateInfo(current, null, false, htmlUrl ?? url, "No published release tag found.");

            var latest = tag.TrimStart('v', 'V');
            var hasUpdate = Version.TryParse(latest, out var latestVersion) &&
                            Version.TryParse(current, out var currentVersion) &&
                            latestVersion > currentVersion;
            return new UpdateInfo(current, latest, hasUpdate, htmlUrl ?? url, null);
        }
        catch (Exception ex)
        {
            return new UpdateInfo(current, null, false, $"https://github.com/{repository}/releases", ex.Message);
        }
    }
}
