WebApplication app = DefaultMusaWebApplication.Create(args, webappBuilder =>
{
    webappBuilder.Services.AddServiceBusIntegrationPublisher(webappBuilder.Configuration);
});

DefaultMusaWebApplication.Run(app);

public partial class Program { }