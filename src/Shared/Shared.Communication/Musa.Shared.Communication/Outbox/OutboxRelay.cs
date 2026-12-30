using System.Text;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Musa.Shared.Communication.Messages;
using Musa.Shared.Communication.Publisher;
using Musa.Shared.Serialization;

namespace Musa.Shared.Communication.Outbox;

/// <summary>
/// El relevo del outbox (paso 3.4): publica lo pendiente, en orden de llegada, y lo marca como publicado SOLO después de
/// que RabbitMQ lo confirma (publisher confirms). Si RabbitMQ no está, espera (2 s, 4 s… hasta 30 s) y reintenta: nunca
/// borra ni salta un mensaje sin publicar. Si cae entre publicar y marcar, el mensaje se publica otra vez con el mismo
/// MessageIdentifier y el inbox del consumer lo ignora (3.3).
/// </summary>
/// <summary>El relevo de siempre: lee el IOutboxStore registrado y publica en el exchange configurado del publicador.</summary>
public sealed class OutboxRelay<TMessage> : OutboxRelay<TMessage, IOutboxStore> where TMessage : IMessage
{
    public OutboxRelay(IServiceScopeFactory scopes, ISerializer serializer, IExternalMessagePublisher<TMessage> publisher,
        ILogger<OutboxRelay<TMessage>> logger) : base(scopes, serializer, publisher, logger) { }
}

/// <summary>
/// Un relevo por base (paso 5, D20): un proceso con dos contextos tiene dos outbox (TStore) y publica cada uno en el
/// exchange de su contexto (musa.&lt;context&gt;). Sin exchange, usa el que el publicador tenga configurado.
/// </summary>
public class OutboxRelay<TMessage, TStore> : BackgroundService where TMessage : IMessage where TStore : IOutboxStore
{
    public static readonly TimeSpan Intervalo = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan EsperaMaxima = TimeSpan.FromSeconds(30);
    private const int Lote = 50;

    private readonly IServiceScopeFactory _scopes;
    private readonly ISerializer _serializer;
    private readonly IExternalMessagePublisher<TMessage> _publisher;
    private readonly ILogger _logger;
    private readonly string? _exchange;

    public OutboxRelay(IServiceScopeFactory scopes, ISerializer serializer, IExternalMessagePublisher<TMessage> publisher,
        ILogger logger, string? exchange = null)
    {
        _scopes = scopes; _serializer = serializer; _publisher = publisher; _logger = logger; _exchange = exchange;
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
        TStore store = scope.ServiceProvider.GetRequiredService<TStore>();
        IReadOnlyList<OutboxMessage> pendientes = await store.Pending(Lote, cancellationToken);
        int publicados = 0;
        foreach (OutboxMessage pendiente in pendientes)
        {
            Type tipo = Musa.Shared.Serialization.NombresDeTipo.ResolverOLanzar(pendiente.MessageType);
            var sobre = (TMessage)_serializer.DeserializeObject(Encoding.UTF8.GetBytes(pendiente.Payload), tipo)!;
            try
            {
                if (_exchange is null)
                    await _publisher.Publish(sobre, pendiente.RoutingKey, cancellationToken);   // vuelve cuando RabbitMQ confirma
                else
                    await ((IExchangePublisher<TMessage>)_publisher).PublishTo(_exchange, sobre, pendiente.RoutingKey, cancellationToken);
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

    /// <summary>Un relevo más, para el outbox TStore, que publica en «exchange» (varios por proceso: D20).</summary>
    public static IServiceCollection AddOutboxRelay<TMessage, TStore>(this IServiceCollection services, string exchange)
        where TMessage : IMessage where TStore : IOutboxStore
    {
        services.AddSingleton<IHostedService>(sp => new OutboxRelay<TMessage, TStore>(
            sp.GetRequiredService<IServiceScopeFactory>(), sp.GetRequiredService<ISerializer>(),
            sp.GetRequiredService<IExternalMessagePublisher<TMessage>>(),
            sp.GetRequiredService<ILoggerFactory>().CreateLogger($"OutboxRelay[{exchange}]"), exchange));
        return services;
    }
}
