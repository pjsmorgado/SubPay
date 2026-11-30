namespace SubPay.Core.Interfaces;

public interface IEventBus
{
    // O único papel do produtor: publicar qualquer evento T para a rede!
    Task PublishAsync<T>(T @event, string? routingKey = null, CancellationToken cancellationToken = default)
        where T : class;
}
