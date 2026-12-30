using Microsoft.Extensions.FileProviders;
using Musa.API.Public;
using Musa.Services.Subscriptions.Dtos;

WebApplication app = DefaultMusaWebApplication.Create(args, webappBuilder =>
{
    webappBuilder.Services.AddReverseProxy()
        .LoadFromConfig(webappBuilder.Configuration.GetSection("ReverseProxy"));
    webappBuilder.Services.AddServiceBusIntegrationPublisher(webappBuilder.Configuration);
});

// D34: Musa Web en el mismo origen, y lo que llega de fuera solo ve lo permitido. Va antes que cualquier otra cosa.
IFileProvider? web = MusaWeb.Archivos(app.Configuration);
app.UsarPuertaExterior(web, new CodigoDeAcceso(app.Configuration["Puerta:Codigo"]));
if (web is null) app.MapGet("/", () => "Hello World!");
else app.MapFallback(contexto => MusaWeb.Responder(contexto, web));

app.MapPost("/subscribe", async (SubscriptionDto subscriptionDto) =>
{
    IIntegrationMessagePublisher publisher = app.Services.GetRequiredService<IIntegrationMessagePublisher>();
    await publisher.Publish(subscriptionDto, routingKey: "subscription");
});


app.MapReverseProxy();


DefaultMusaWebApplication.Run(app);