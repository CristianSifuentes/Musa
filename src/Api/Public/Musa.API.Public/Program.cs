using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.FileProviders;
using Musa.API.Public;
using Musa.API.Public.Tienda;
using Musa.Services.Subscriptions.Dtos;

WebApplication app = DefaultMusaWebApplication.Create(args, webappBuilder =>
{
    webappBuilder.Services.AddReverseProxy()
        .LoadFromConfig(webappBuilder.Configuration.GetSection("ReverseProxy"));
    webappBuilder.Services.AddServiceBusIntegrationPublisher(webappBuilder.Configuration);
    webappBuilder.Services.AddTienda(webappBuilder.Configuration);   // D37
});

// D34: Musa Web en el mismo origen, y lo que llega de fuera solo ve lo permitido. Va antes que cualquier otra cosa.
IFileProvider? web = MusaWeb.Archivos(app.Configuration);
// Quien reenvía desde fuera (Codespaces, Tailscale) recibe https y nos habla por http desde esta misma máquina: se le cree solo
// eso, para no redirigir al visitante a un localhost que no es el suyo.
app.UseForwardedHeaders(new ForwardedHeadersOptions { ForwardedHeaders = ForwardedHeaders.XForwardedProto });
app.UsarPuertaExterior(web, MusaWeb.Archivos(app.Configuration, "Shop:Root"),
    new Accesos(app.Configuration["Puerta:Codigo"], app.Configuration["Puerta:CodigoTienda"]));
if (web is null) app.MapGet("/", () => "Hello World!");
else app.MapFallback(contexto => MusaWeb.Responder(contexto, web));

app.MapPost("/subscribe", async (SubscriptionDto subscriptionDto) =>
{
    IIntegrationMessagePublisher publisher = app.Services.GetRequiredService<IIntegrationMessagePublisher>();
    await publisher.Publish(subscriptionDto, routingKey: "subscription");
});


app.MapTienda();
app.MapReverseProxy();


DefaultMusaWebApplication.Run(app);