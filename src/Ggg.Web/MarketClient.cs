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
}
