using System.Net.Http.Json;
using System.Text.Json;

namespace WlanInfo;

public sealed class BssidLookupService
{
    private const string DefaultUrl = "http://ps.ismarty.pro/wlan/bssid.json";
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };
    private readonly HttpClient _http = new() { Timeout = TimeSpan.FromSeconds(10) };
    private List<BssidEntry>? _cache;
    private DateTime _cacheTime;
    private static readonly TimeSpan CacheExpiry = TimeSpan.FromMinutes(5);

    public async Task<BssidInfo?> GetByBssidAsync(string bssid, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(bssid)) return null;
        string normalized = bssid.Trim().ToLowerInvariant();

        await EnsureLoadedAsync(ct).ConfigureAwait(false);
        if (_cache == null) return null;

        var entry = _cache.Find(e => string.Equals(e.Bssid?.Trim().ToLowerInvariant(), normalized, StringComparison.Ordinal));
        if (entry == null) return null;

        return new BssidInfo
        {
            Bssid = entry.Bssid ?? normalized,
            Name = entry.Name ?? "",
            Description = entry.Description ?? ""
        };
    }

    public BssidInfo? GetByBssid(string bssid)
    {
        if (string.IsNullOrWhiteSpace(bssid)) return null;
        string normalized = bssid.Trim().ToLowerInvariant();

        try
        {
            if (_cache == null || DateTime.UtcNow - _cacheTime > CacheExpiry)
                LoadSync();
        }
        catch { /* ignore */ }

        if (_cache == null) return null;
        var entry = _cache.Find(e => string.Equals(e.Bssid?.Trim().ToLowerInvariant(), normalized, StringComparison.Ordinal));
        if (entry == null) return null;

        return new BssidInfo
        {
            Bssid = entry.Bssid ?? normalized,
            Name = entry.Name ?? "",
            Description = entry.Description ?? ""
        };
    }

    private async Task EnsureLoadedAsync(CancellationToken ct)
    {
        if (_cache != null && DateTime.UtcNow - _cacheTime < CacheExpiry)
            return;
        try
        {
            var list = await _http.GetFromJsonAsync<List<BssidEntry>>(DefaultUrl, JsonOptions, ct).ConfigureAwait(false);
            _cache = list ?? new List<BssidEntry>();
            _cacheTime = DateTime.UtcNow;
        }
        catch
        {
            _cache ??= new List<BssidEntry>();
        }
    }

    private void LoadSync()
    {
        try
        {
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(8));
            var task = _http.GetFromJsonAsync<List<BssidEntry>>(DefaultUrl, JsonOptions, cts.Token);
            task.GetAwaiter().GetResult();
            _cache = task.Result ?? new List<BssidEntry>();
            _cacheTime = DateTime.UtcNow;
        }
        catch
        {
            _cache ??= new List<BssidEntry>();
        }
    }

    private class BssidEntry
    {
        public string? Bssid { get; set; }
        public string? Name { get; set; }
        public string? Description { get; set; }
    }

    public void InvalidateCache() => _cache = null;
}

public record BssidInfo
{
    public string Bssid { get; init; } = "";
    public string Name { get; init; } = "";
    public string Description { get; init; } = "";
}
