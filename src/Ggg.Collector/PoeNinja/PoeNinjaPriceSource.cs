using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Ggg.Core;
using Microsoft.Extensions.Options;

namespace Ggg.Collector.PoeNinja;

public class PoeNinjaPriceSource(
    HttpClient http,
    IOptions<PoeNinjaOptions> options,
    ILogger<PoeNinjaPriceSource> log) : IPriceSource, ILeagueDiscovery
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private static readonly Dictionary<string, string> CategoryNames = new()
    {
        ["Currency"] = "Currency",
        ["Fragments"] = "Fragments",
        ["Abyss"] = "Abyssal Bones",
        ["UncutGems"] = "Uncut Gems",
        ["LineageSupportGems"] = "Lineage Gems",
        ["Essences"] = "Essences",
        ["SoulCores"] = "Soul Cores",
        ["Idols"] = "Idols",
        ["Runes"] = "Runes",
        ["Ritual"] = "Omens",
        ["Expedition"] = "Expedition",
        ["Delirium"] = "Liquid Emotions",
        ["Breach"] = "Catalysts",
        ["Verisium"] = "Verisium",
        ["Forgemarks"] = "Forgemarks & Bloodmarks"
    };

    private readonly Dictionary<string, string> _etags = new();

    public string Name => "poe.ninja";

    public async Task<string?> GetCurrentLeagueAsync(CancellationToken ct)
    {
        var leagues = await http.GetFromJsonAsync<List<NinjaLeague>>("leagues", Json, ct);
        return leagues?.FirstOrDefault()?.Id;
    }

    public async Task<IReadOnlyList<PriceQuote>> GetQuotesAsync(string league, CancellationToken ct)
    {
        var o = options.Value;
        var now = DateTime.UtcNow;
        var result = new List<PriceQuote>();
        var first = true;

        foreach (var type in o.Types)
        {
            if (!first) await Task.Delay(TimeSpan.FromSeconds(o.RequestDelaySeconds), ct);
            first = false;

            var url = $"exchange/current/overview?league={Uri.EscapeDataString(league)}&type={Uri.EscapeDataString(type)}";
            using var req = new HttpRequestMessage(HttpMethod.Get, url);
            if (_etags.TryGetValue(url, out var etag))
                req.Headers.TryAddWithoutValidation("If-None-Match", etag);

            using var resp = await http.SendAsync(req, ct);

            if (resp.StatusCode == HttpStatusCode.NotModified)
            {
                log.LogDebug("poe.ninja {Type}: not modified", type);
                continue;
            }
            if (resp.StatusCode == HttpStatusCode.NotFound)
            {
                log.LogWarning("poe.ninja {Type}: 404 for league {League}", type, league);
                continue;
            }
            if (resp.StatusCode == HttpStatusCode.TooManyRequests)
            {
                log.LogWarning("poe.ninja: 429, stopping this cycle");
                break;
            }
            if (!resp.IsSuccessStatusCode)
            {
                log.LogWarning("poe.ninja {Type}: HTTP {Status}", type, (int)resp.StatusCode);
                continue;
            }

            if (resp.Headers.ETag is { } e) _etags[url] = e.ToString();

            var data = await resp.Content.ReadFromJsonAsync<NinjaOverview>(Json, ct);
            result.AddRange(Map(data, type, now));
        }

        return result;
    }

    private IEnumerable<PriceQuote> Map(NinjaOverview? data, string type, DateTime now)
    {
        if (data?.Lines is null) yield break;

        if (!string.Equals(data.Core?.Primary, "divine", StringComparison.OrdinalIgnoreCase))
        {
            log.LogWarning("poe.ninja {Type}: primary currency is '{Primary}', expected 'divine'; skipped", type, data.Core?.Primary);
            yield break;
        }

        var meta = new Dictionary<string, NinjaItem>();
        foreach (var m in (data.Items ?? []).Concat(data.Core?.Items ?? []))
            meta.TryAdd(m.Id, m);

        var category = CategoryNames.GetValueOrDefault(type, type);
        foreach (var line in data.Lines)
        {
            meta.TryGetValue(line.Id, out var m);
            yield return new PriceQuote(
                line.Id,
                m?.Name ?? line.Id,
                category,
                line.PrimaryValue,
                line.VolumePrimaryValue,
                now,
                m?.Image);
        }
    }
}
