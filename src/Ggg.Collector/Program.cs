using Ggg.Collector;
using Ggg.Collector.PoeNinja;
using Ggg.Core;
using Ggg.Data;
using Microsoft.Extensions.Options;

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddGggData(builder.Configuration);
builder.Services.AddSingleton<OhlcService>();
builder.Services.AddSingleton<IndexService>();
builder.Services.AddSingleton<IndexOhlcService>();

var source = builder.Configuration["Collector:Source"] ?? "ninja";
if (source.Equals("sample", StringComparison.OrdinalIgnoreCase))
{
    builder.Services.AddSingleton<IPriceSource, SamplePriceSource>();
}
else
{
    builder.Services.Configure<PoeNinjaOptions>(builder.Configuration.GetSection("PoeNinja"));
    builder.Services.AddHttpClient<PoeNinjaPriceSource>((sp, c) =>
    {
        var o = sp.GetRequiredService<IOptions<PoeNinjaOptions>>().Value;
        c.BaseAddress = new Uri(o.BaseUrl.TrimEnd('/') + "/");
        c.DefaultRequestHeaders.UserAgent.ParseAdd(o.UserAgent);
        c.Timeout = TimeSpan.FromSeconds(30);
    });
    builder.Services.AddSingleton<IPriceSource>(sp => sp.GetRequiredService<PoeNinjaPriceSource>());
    builder.Services.AddSingleton<ILeagueDiscovery>(sp => (PoeNinjaPriceSource)sp.GetRequiredService<IPriceSource>());
}

builder.Services.AddHostedService<Worker>();
builder.Build().Run();
