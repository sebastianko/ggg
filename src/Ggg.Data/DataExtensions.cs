using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Ggg.Data;

public static class DataExtensions
{
    public static IServiceCollection AddGggData(this IServiceCollection services, IConfiguration config)
    {
        var path = config["Market:DbPath"];
        if (string.IsNullOrWhiteSpace(path))
        {
            var dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ggg");
            path = Path.Combine(dir, "market.db");
        }
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        services.AddDbContext<MarketDbContext>(o => o.UseSqlite($"Data Source={path}"));
        return services;
    }
}
