using Musa.Shared.Setup.API.Key;
using Musa.Shared.Setup.API.RateLimiting;

WebApplication app = DefaultMusaWebApplication.Create(args, webappBuilder =>
{
    webappBuilder.Services.AddReverseProxy()
        .LoadFromConfig(webappBuilder.Configuration.GetSection("ReverseProxy"));

    webappBuilder.Services.AddApiToken(webappBuilder.Configuration);
    // ASP.NET Core 8+ requires the rate limiter services to be registered before UseRateLimiter
    webappBuilder.Services.AddRateLimiter(_ => { });
});

app.UseApiTokenMiddleware();
app.UseRateLimiter();
app.MapGet("/", () => "Hello World!");
app.MapGet("/rate-limiting-test", () =>
{
    return "Hello World!";
}).RequireRateLimiting(new MusaRateLimiterPolicy());

app.MapReverseProxy();

DefaultMusaWebApplication.Run(app);