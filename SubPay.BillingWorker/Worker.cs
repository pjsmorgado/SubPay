using Polly;
using Polly.CircuitBreaker;
using Polly.Retry;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using StackExchange.Redis;
using SubPay.Core.Events;
using System.Text;
using System.Text.Json;

namespace SubPay.BillingWorker;

public class Worker : BackgroundService
{
    private readonly ILogger<Worker> _logger;
    private readonly IConfiguration _configuration;
    private const string ExchangeName = "subpay.events";
    private const string QueueName = "billing.subscription-activated";
    private const string RoutingKey = "subscriptionactivatedintegrationevent";

    public Worker(ILogger<Worker> logger, IConfiguration configuration)
    {
        _logger = logger;
        _configuration = configuration;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Microsserviço de Faturação: A iniciar conexões (RabbitMQ + Redis)...");


        // 1. Ligação ao Redis para controlo atómico de Idempotência
        var redisConn = _configuration.GetConnectionString("Redis") ?? "localhost:6379";
        var redisConnection = await ConnectionMultiplexer.ConnectAsync(redisConn);
        var redisDb = redisConnection.GetDatabase();


        // 2. Construção do Pipeline de Resiliência do Polly v8 (Retry + Circuit Breaker)
        var resiliencePipeline = new ResiliencePipelineBuilder()
            .AddRetry(new RetryStrategyOptions
            {
                MaxRetryAttempts = 3,
                Delay = TimeSpan.FromSeconds(2),
                BackoffType = DelayBackoffType.Exponential,
                UseJitter = true,
                OnRetry = args =>
                {
                    _logger.LogWarning(
                        "[POLLY RETRY] Falha na emissão da fatura. Tentativa #{Attempt} agendada após {Delay:F0}ms...",
                        args.AttemptNumber + 1,
                        args.RetryDelay.TotalMilliseconds);
                    return ValueTask.CompletedTask;
                }
            })
            .AddCircuitBreaker(new CircuitBreakerStrategyOptions
            {
                FailureRatio = 0.5,
                SamplingDuration = TimeSpan.FromSeconds(30),
                MinimumThroughput = 4,
                BreakDuration = TimeSpan.FromSeconds(15),
                OnOpened = args =>
                {
                    _logger.LogError("[POLLY CIRCUIT BREAKER] DISJUNTOR ABERTO! Tráfego pausado por {Duration}s.", args.BreakDuration.TotalSeconds);
                    return ValueTask.CompletedTask;
                },
                OnClosed = _ =>
                {
                    _logger.LogInformation("[POLLY CIRCUIT BREAKER] Disjuntor FECHADO! Serviço normalizado.");
                    return ValueTask.CompletedTask;
                }
            })
            .Build();

        // 3. Ligação ao RabbitMQ e Topologia
        var rabbitHost = _configuration["RabbitMQ:HostName"] ?? "localhost";
        var factory = new ConnectionFactory { HostName = rabbitHost };
        var connection = await factory.CreateConnectionAsync(stoppingToken);
        var channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);

        await channel.ExchangeDeclareAsync(ExchangeName, ExchangeType.Topic, durable: true, autoDelete: false, cancellationToken: stoppingToken);
        await channel.QueueDeclareAsync(QueueName, durable: true, exclusive: false, autoDelete: false, cancellationToken: stoppingToken);
        await channel.QueueBindAsync(QueueName, ExchangeName, RoutingKey, cancellationToken: stoppingToken);

        await channel.BasicQosAsync(prefetchSize: 0, prefetchCount: 1, global: false, cancellationToken: stoppingToken);

        _logger.LogInformation("Microsserviço de Faturação: Blindado e à espera de eventos na fila [{Queue}]...", QueueName);

        var consumer = new AsyncEventingBasicConsumer(channel);

        consumer.ReceivedAsync += async (model, ea) =>
        {
            var body = ea.Body.ToArray();
            var json = Encoding.UTF8.GetString(body);
            _logger.LogInformation("JSON Recebido: {Json}", json);
            SubscriptionActivatedIntegrationEvent? integrationEvent;

            try
            {
                integrationEvent = JsonSerializer.Deserialize<SubscriptionActivatedIntegrationEvent>(json);
            }
            catch (JsonException jsonEx)
            {
                _logger.LogError(jsonEx, "[POISON MESSAGE] Payload JSON corrompido recebido e descartado da fila! JSON: {Json}", json);
                // requeue: false -> NUNCA devolve mensagem corrompida para a fila principal!
                await channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: false);
                return;
            }

            if (integrationEvent is null)
            {
                await channel.BasicAckAsync(ea.DeliveryTag, multiple: false);
                return;
            }

            var idempotencyKey = $"processed_event:{integrationEvent.EventId}";

            try
            {
                // A) ESCUDO 1 (Idempotência): Tenta registar o EventId atomicamente no Redis (SET NX)
                bool isFirstProcessing = await redisDb.StringSetAsync(
                    key: idempotencyKey,
                    value: "completed",
                    expiry: TimeSpan.FromDays(7),
                    when: When.NotExists);

                if (!isFirstProcessing)
                {
                    _logger.LogWarning(
                        "[IDEMPOTÊNCIA] Evento duplicado detetado e IGNORADO com segurança! EventId: {EventId} | SubId: {SubId}",
                        integrationEvent.EventId,
                        integrationEvent.SubscriptionId);

                    // Confirmamos ao RabbitMQ para limpar a mensagem repetida da fila!
                    await channel.BasicAckAsync(ea.DeliveryTag, multiple: false);
                    return;
                }

                // B) ESCUDO 2 (Polly): Executa o trabalho protegido por Retry + Circuit Breaker
                await resiliencePipeline.ExecuteAsync(async ct =>
                {

                    // Simulação do trabalho real (ex: chamar API externa das Finanças / gerar PDF)
                    _logger.LogInformation(
                        "FATURA EMITIDA COM SUCESSO! EventId: {EventId} | Cliente: {Customer} | Valor: {Amount} {Currency}",
                        integrationEvent.EventId,
                        integrationEvent.CustomerName,
                        integrationEvent.Amount,
                        integrationEvent.Currency);

                    await Task.Delay(300, ct);
                }, stoppingToken);

                // Tudo correu bem: confirmamos ao RabbitMQ!
                await channel.BasicAckAsync(ea.DeliveryTag, multiple: false);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Falha definitiva após retentativas do Polly para o EventId {EventId}. A reverter chave de idempotência.", integrationEvent.EventId);

                // ROLLBACK CRÍTICO: Apagamos a chave do Redis porque a fatura falhou e tem de poder ser reprocessada!
                await redisDb.KeyDeleteAsync(idempotencyKey);

                // Devolvemos à fila para futura tentativa
                await channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: true);
            }
        };

        await channel.BasicConsumeAsync(QueueName, autoAck: false, consumer: consumer, cancellationToken: stoppingToken);

        await Task.Delay(Timeout.Infinite, stoppingToken);
    }
}