using Musa.Shared.Communication.Consumer.Host;
using Musa.Shared.Communication.Consumer.Manager;
using Microsoft.AspNetCore.Mvc;

namespace Musa.Services.Products.Consumer.Controllers;

[ApiController]
[Route("[controller]")]
public class DomainConsumerController : ConsumerController<DomainMessage>
{
    public DomainConsumerController(IConsumerManager<DomainMessage> consumerManager) : base(consumerManager)
    {
    }
}