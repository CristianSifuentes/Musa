using Musa.Services.Subscriptions.Consumer.Handler;

WebApplication app = DefaultMusaWebApplication.Create(args, x =>
{
    x.Services.AddScoped<IDependenciaTest, DependenciaTest>();
    x.Services.AddHandlersInAssembly<SubscriptionHandler>();
    x.Services.AddServiceBusIntegrationConsumer(x.Configuration);
});


DefaultMusaWebApplication.Run(app);