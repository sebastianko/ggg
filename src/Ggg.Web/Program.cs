using Ggg.Web;
using Ggg.Web.Components;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddRazorComponents();
builder.Services.AddHttpClient<MarketClient>(c =>
    c.BaseAddress = new Uri(builder.Configuration["Api:BaseUrl"] ?? "http://localhost:5080"));

var app = builder.Build();
app.UseAntiforgery();
app.MapRazorComponents<App>();
app.Run();
