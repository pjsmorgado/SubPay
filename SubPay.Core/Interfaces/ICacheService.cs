namespace SubPay.Core.Interfaces;

public interface ICacheService
{
    // 1. Tenta ir buscar o objeto à cache. Se não existir, devolve null (ou default)
    Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default);

    // 2. Grava qualquer objeto na cache com um tempo de expiração opcional (TTL)
    Task SetAsync<T>(string key, T value, TimeSpan? expiration = null, CancellationToken cancellationToken = default);

    // 3. Remove a chave da cache (usado quando queremos invalidar dados)
    Task RemoveAsync(string key, CancellationToken cancellationToken = default);
}
