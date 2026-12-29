using System.Text;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Scattered.Shared.Communication.Messages;
using Scattered.Shared.Communication.Publisher;
using Scattered.Shared.Serialization;

namespace Scattered.Shared.Communication.Outbox;

/// <summary>
/// El relevo del outbox (paso 3.4): publica lo pendiente, en orden de llegada, y lo marca como publicado SOLO después de
/// que RabbitMQ lo confirma (publisher confirms). Si RabbitMQ no está, espera (2 s, 4 s… hasta 30 s) y reintenta: nunca
/// borra ni salta un mensaje sin publicar. Si cae entre publicar y marcar, el mensaje se publica otra vez con el mismo
/// MessageIdentifier y el inbox del consumer lo ignora (3.3).
/// </summary>
public sealed class OutboxRelay<TMessage> : BackgroundService where TMessage : IMessage
{
    public static readonly TimeSpan Intervalo = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan EsperaMaxima = TimeSpan.FromSeconds(30);
    private const int Lote = 50;

    private readonly IServiceScopeFactory _scopes;
    private readonly ISerializer _serializer;
    private readonly IExternalMessagePublisher<TMessage> _publisher;
    private readonly ILogger<OutboxRelay<TMessage>> _logger;

    public OutboxRelay(IServiceScopeFactory scopes, ISerializer serializer, IExternalMessagePublisher<TMessage> publisher,
        ILogger<OutboxRelay<TMessage>> logger)
    {
        _scopes = scopes; _serializer = serializer; _publisher = publisher; _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        TimeSpan espera = Intervalo;
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                int publicados = await PublicarPendientes(stoppingToken);
                espera = Intervalo;
                if (publicados == Lote) continue;   // quedan más: sigue sin esperar
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { return; }
            catch (Exception ex)
            {
                espera = TimeSpan.FromTicks(Math.Min(EsperaMaxima.Ticks, Math.Max(espera.Ticks * 2, TimeSpan.FromSeconds(2).Ticks)));
                _logger.LogWarning(ex, "Outbox: no se pudo publicar ({Error}); reintento en {Espera}", ex.Message, espera);
            }
            try { await Task.Delay(espera, stoppingToken); } catch (OperationCanceledException) { return; }
        }
    }

    /// <summary>Publica un lote de pendientes. Se detiene en el primero que falla, para conservar el orden.</summary>
    public async Task<int> PublicarPendientes(CancellationToken cancellationToken)
    {
        using IServiceScope scope = _scopes.CreateScope();
        var store = scope.ServiceProvider.GetRequiredService<IOutboxStore>();
        IReadOnlyList<OutboxMessage> pendientes = await store.Pending(Lote, cancellationToken);
        int publicados = 0;
        foreach (OutboxMessage pendiente in pendientes)
        {
            Type tipo = Type.GetType(pendiente.MessageType, throwOnError: true)!;
            var sobre = (TMessage)_serializer.DeserializeObject(Encoding.UTF8.GetBytes(pendiente.Payload), tipo)!;
            try
            {
                await _publisher.Publish(sobre, pendiente.RoutingKey, cancellationToken);   // vuelve cuando RabbitMQ confirma
            }
            catch
            {
                await store.MarkFailedAttempt(pendiente.Id, cancellationToken);
                throw;
            }
            await store.MarkPublished(pendiente.Id, cancellationToken);
            publicados++;
        }
        return publicados;
    }
}

public static class OutboxDependencyInjection
{
    /// <summary>Registra el relevo del outbox para un tipo de mensaje; el servicio registra su IOutboxStore.</summary>
    public static IServiceCollection AddOutboxRelay<TMessage>(this IServiceCollection services) where TMessage : IMessage
    {
        services.AddHostedService<OutboxRelay<TMessage>>();
        return services;
    }
}
