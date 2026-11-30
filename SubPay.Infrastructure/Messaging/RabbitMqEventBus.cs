using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using SubPay.Core.Interfaces;
using System.Text;
using System.Text.Json;

namespace SubPay.Infrastructure.Messaging;

public class RabbitMqEventBus : IEventBus, IAsyncDisposable
{
    private readonly ConnectionFactory _connectionFactory;
    private readonly ILogger<RabbitMqEventBus> _logger;
    private IConnection? _connection; // A conexão única persistente!
    private const string ExchangeName = "subpay.events";

    public RabbitMqEventBus(IConfiguration configuration, ILogger<RabbitMqEventBus> logger)
    {
        _logger = logger;
        _connectionFactory = new ConnectionFactory
        {
            HostName = configuration["RabbitMQ:HostName"] ?? "localhost",
            Port = int.Parse(configuration["RabbitMQ:Port"] ?? "5672"),
            UserName = configuration["RabbitMQ:UserName"] ?? "guest",
            Password = configuration["RabbitMQ:Password"] ?? "guest"
        };
    }

    // Método auxiliar: só abre a conexão física TCP se ela ainda não existir ou tiver caído!
    private async Task<IConnection> GetOrCreateConnectionAsync(CancellationToken cancellationToken)
    {
        if (_connection is null || !_connection.IsOpen)
        {
            _connection = await _connectionFactory.CreateConnectionAsync(cancellationToken);
            _logger.LogInformation("Conexão TCP persistente estabelecida com o RabbitMQ na porta 5672.");
        }
        return _connection;
    }

    public async Task PublishAsync<T>(T @event, string? routingKey = null, CancellationToken cancellationToken = default) where T : class
    {
        // 1. Reutiliza a conexão TCP física já existente (Zero handshakes repetidos!)
        var connection = await GetOrCreateConnectionAsync(cancellationToken);

        // 2. Abre apenas um Canal virtual leve (Fibra Óptica multiplexada)
        await using var channel = await connection.CreateChannelAsync(cancellationToken: cancellationToken);

        // 3. Garante que a Exchange durável do tipo Topic existe
        await channel.ExchangeDeclareAsync(
            exchange: ExchangeName,
            type: ExchangeType.Topic,
            durable: true,
            autoDelete: false,
            cancellationToken: cancellationToken
        );

        var effectiveRoutingKey = routingKey ?? typeof(T).Name.ToLowerInvariant();
        var json = JsonSerializer.Serialize(@event);
        var body = Encoding.UTF8.GetBytes(json);

        // 4. Publica a mensagem de forma assíncrona
        await channel.BasicPublishAsync(
            exchange: ExchangeName,
            routingKey: effectiveRoutingKey,
            body: body,
            cancellationToken: cancellationToken
        );

        _logger.LogInformation("Evento {EventType} publicado com sucesso na exchange {Exchange} com routing key {RoutingKey}",
            typeof(T).Name, ExchangeName, effectiveRoutingKey);
    }

    // Quando a aplicação .NET for encerrada, fecha a conexão TCP graciosamente
    public async ValueTask DisposeAsync()
    {
        if (_connection is not null)
        {
            await _connection.CloseAsync();
            await _connection.DisposeAsync();
        }
    }
}