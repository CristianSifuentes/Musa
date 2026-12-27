using System.Net;
using Scattered.Services.Subscriptions.Dtos;
using Microsoft.AspNetCore.Mvc;

namespace Scattered.Services.Subscriptions.Controllers;

[ApiController]
[Route("[controller]")]
public class SubscriptionController
{
    private readonly IIntegrationMessagePublisher _integrationMessagePublisher;

    public SubscriptionController(IIntegrationMessagePublisher integrationMessagePublisher)
    {
        _integrationMessagePublisher = integrationMessagePublisher;
    }

    [HttpPost(Name = "subscribe")]
    [ProducesResponseType(typeof(ResultDto<bool>), (int)HttpStatusCode.Accepted)]
    public async Task<IActionResult> Subscribe(SubscriptionDto subscription)
    {
        // subscription.exchange only routes to subscription-queue with the "subscription" key (tools/rabbitmq/definitions.json):
        // without it the message is dropped silently. Same key the public API uses.
        await _integrationMessagePublisher.Publish(subscription, routingKey: "subscription");
        return true.Success().ToActionResult();
    }

    [HttpDelete(Name = "unsubscribe")]
    [ProducesResponseType(typeof(ResultDto<bool>), (int)HttpStatusCode.Accepted)]
    public async Task<IActionResult> Unsubscribe(SubscriptionDto subscription)
    {
        // The consumer dispatches by message type, so UnSubscriptionDto travels on the same queue and reaches UnSubscriptionHandler.
        await _integrationMessagePublisher.Publish(new UnSubscriptionDto(subscription.Email), routingKey: "subscription");
        return true.Success().ToActionResult();
    }
}

