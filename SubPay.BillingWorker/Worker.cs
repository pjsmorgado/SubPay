using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using SubPay.Core.Events;
using System.Text;
using System.Text.Json;

namespace SubPay.BillingWorker;

public class Worker : BackgroundService
{
    private readonly ILogger<Worker> _logger;
    private const string ExchangeName = "subpay.events";
    private const string QueueName = "billing.subscription-activated";
    private const string RoutingKey = "subscriptionactivatedintegrationevent";

    public Worker(ILogger<Worker> logger)
    {
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Microsserviço de Faturação: A inicializar conexão com o RabbitMQ...");

        // 1. Configuração da Fábrica de Conexões
        var factory = new ConnectionFactory { HostName = "localhost" };
        var connection = await factory.CreateConnectionAsync(stoppingToken);
        var channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);

        // 2. Garante que a Exchange existe (Idempotência)
        await channel.ExchangeDeclareAsync(
            exchange: ExchangeName,
            type: ExchangeType.Topic,
            durable: true,
            autoDelete: false,
            cancellationToken: stoppingToken
        );

        // 3. Garante que a Fila de Faturação existe e é durável
        await channel.QueueDeclareAsync(
            queue: QueueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            cancellationToken: stoppingToken
        );

        // 4. O BINDING: Liga a Fila à Exchange com a Routing Key certa
        await channel.QueueBindAsync(
            queue: QueueName,
            exchange: ExchangeName,
            routingKey: RoutingKey,
            cancellationToken: stoppingToken
        );

        // 5. QoS (Prefetch Count = 1): Só aceita 1 fatura de cada vez!
        await channel.BasicQosAsync(prefetchSize: 0, prefetchCount: 1, global: false, cancellationToken: stoppingToken);

        _logger.LogInformation("Microsserviço de Faturação: À espera de eventos na fila [{Queue}]...", QueueName);

        // 6. O Consumidor de Eventos Assíncrono
        var consumer = new AsyncEventingBasicConsumer(channel);

        consumer.ReceivedAsync += async (model, ea) =>
        {
            try
            {
                // A) Desempacota os bytes binários para texto JSON
                var body = ea.Body.ToArray();
                var json = Encoding.UTF8.GetString(body);

                // B) Deserializa para o nosso contrato de evento do Core!
                var integrationEvent = JsonSerializer.Deserialize<SubscriptionActivatedIntegrationEvent>(json);

                if (integrationEvent is not null)
                {
                    _logger.LogInformation(
                        " FATURA EMITIDA COM SUCESSO! Cliente: {Customer} | Email: {Email} | Valor: {Amount} {Currency} | ID: {SubId}",
                        integrationEvent.CustomerName,
                        integrationEvent.CustomerEmail,
                        integrationEvent.Amount,
                        integrationEvent.Currency,
                        integrationEvent.SubscriptionId
                    );

                    // Simulação de processamento de fatura (ex: gerar PDF / comunicar à Autoridade Tributária)
                    await Task.Delay(500, stoppingToken);
                }

                // C) CONFIRMAÇÃO MANUAL (ACK): Só agora o RabbitMQ pode apagar a mensagem da fila!
                await channel.BasicAckAsync(deliveryTag: ea.DeliveryTag, multiple: false);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erro catastrófico ao emitir fatura. Mensagem devolvida à fila.");

                // Se houver erro inesperado, rejeita e devolve à fila (requeue = true)
                await channel.BasicNackAsync(deliveryTag: ea.DeliveryTag, multiple: false, requeue: true);
            }
        };

        // 7. Inicia o consumo com autoAck = false (Segurança Financeira!)
        await channel.BasicConsumeAsync(queue: QueueName, autoAck: false, consumer: consumer, cancellationToken: stoppingToken);

        // Mantém o worker vivo à espera de mensagens até a aplicação parar
        await Task.Delay(Timeout.Infinite, stoppingToken);
    }
}