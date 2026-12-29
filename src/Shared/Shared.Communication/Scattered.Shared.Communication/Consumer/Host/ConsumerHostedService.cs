using Scattered.Shared.Communication.Consumer.Manager;
using Microsoft.Extensions.Hosting;

namespace Scattered.Shared.Communication.Consumer.Host;

public class ConsumerHostedService<TMessage> : IHostedService
{
    private readonly IConsumerManager<TMessage> _consumerManager;
    private readonly IMessageConsumer<TMessage> _messageConsumer;
    private readonly CancellationTokenSource _stoppingCancellationTokenSource =
        new CancellationTokenSource();
    private Task? _executingTask;

    public ConsumerHostedService(IConsumerManager<TMessage> consumerManager, IMessageConsumer<TMessage> messageConsumer)
    {
        _consumerManager = consumerManager;
        _messageConsumer = messageConsumer;
    }

    public Task StartAsync(CancellationToken cancellationToken)
    {
        _executingTask = ConsumeMessages(_stoppingCancellationTokenSource.Token);

        return _executingTask.IsCompleted ? _executingTask : Task.CompletedTask;    
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        _stoppingCancellationTokenSource.Cancel();
        _consumerManager.StopExecution();
        return  Task.CompletedTask;
    }

    private async Task ConsumeMessages(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            // El consumo escucha DOS cancelaciones: la del host (apagar el servicio) y la del manager (PUT …/start, que reinicia).
            // Antes solo recibía la del host, así que «reiniciar» cancelaba un token que nadie miraba.
            var ct = _consumerManager.GetCancellationToken();
            if (ct.IsCancellationRequested) break;   // StopExecution: parar de verdad (RestartExecution entrega un token nuevo)
            using var ambos = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, ct);
            try
            {
                await _messageConsumer.StartAsync(ambos.Token);   // ahora vuelve solo cuando se cancela
            }
            catch (OperationCanceledException)
            {
                // cancelado: si fue un reinicio, la siguiente vuelta abre una conexión nueva
            }
            catch (Exception)
            {
                // #3 del original: una falla (RabbitMQ caído, credenciales vencidas) ya no rompe el consumer ni reintenta en
                // un bucle sin pausa: espera y vuelve a conectar.
                try { await Task.Delay(TimeSpan.FromSeconds(5), cancellationToken); } catch (OperationCanceledException) { }
            }
        }
    }
}

