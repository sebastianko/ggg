using System.Net.Http.Json;
using Ggg.Core;

namespace Ggg.Web;

public class MarketClient(HttpClient http)
{
    public async Task<List<QuoteDto>> GetQuotesAsync(string? category)
    {
        var url = string.IsNullOrWhiteSpace(category)
            ? "/api/quotes"
            : $"/api/quotes?category={Uri.EscapeDataString(category)}";
        return await http.GetFromJsonAsync<List<QuoteDto>>(url) ?? [];
    }

    public async Task<List<string>> GetCategoriesAsync() =>
        await http.GetFromJsonAsync<List<string>>("/api/categories") ?? [];

    public async Task<List<HistoryPointDto>> GetHistoryAsync(string key, int days = 30) =>
        await http.GetFromJsonAsync<List<HistoryPointDto>>(
            $"/api/history/{Uri.EscapeDataString(key)}?days={days}") ?? [];

    public async Task<List<OhlcPointDto>> GetItemOhlcAsync(string key, string interval, int days) =>
        await http.GetFromJsonAsync<List<OhlcPointDto>>(
            $"/api/ohlc/{Uri.EscapeDataString(key)}?interval={interval}&days={days}") ?? [];

    public async Task<List<IndexSummaryDto>> GetIndicesAsync() =>
        await http.GetFromJsonAsync<List<IndexSummaryDto>>("/api/indices") ?? [];

    public async Task<List<PointDto>> GetIndexHistoryAsync(string key, int days = 30) =>
        await http.GetFromJsonAsync<List<PointDto>>(
            $"/api/indices/history?key={Uri.EscapeDataString(key)}&days={days}") ?? [];

    public async Task<List<OhlcPointDto>> GetIndexOhlcAsync(string key, string interval, int days) =>
        await http.GetFromJsonAsync<List<OhlcPointDto>>(
            $"/api/indices/ohlc?key={Uri.EscapeDataString(key)}&interval={interval}&days={days}") ?? [];
}
