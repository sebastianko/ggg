using Ggg.Collector;
using Ggg.Core;
using Ggg.Data;

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddGggData(builder.Configuration);
builder.Services.AddSingleton<IPriceSource, SamplePriceSource>();
builder.Services.AddHostedService<Worker>();
builder.Build().Run();
