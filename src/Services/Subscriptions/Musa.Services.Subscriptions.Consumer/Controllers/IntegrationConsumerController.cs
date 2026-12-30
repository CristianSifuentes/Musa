using Musa.Shared.Communication.Consumer.Host;
using Musa.Shared.Communication.Consumer.Manager;
using Microsoft.AspNetCore.Mvc;

namespace Musa.Services.Subscriptions.Consumer.Controllers;

[ApiController]
[Route("[controller]")]
public class IntegrationConsumerController : ConsumerController<IntegrationMessage>
{
    public IntegrationConsumerController(IConsumerManager<IntegrationMessage> consumerManager) : base(consumerManager)
    {
    }
}