using Microsoft.Extensions.Caching.Distributed;
using SubPay.Core.Interfaces;
using System.Text.Json;

namespace SubPay.Infrastructure.Services;

public class RedisCacheService : ICacheService
{
    private readonly IDistributedCache _distributedCache;

    // Opções de JSON com camelCase para compatibilidade universal
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public RedisCacheService(IDistributedCache distributedCache)
    {
        _distributedCache = distributedCache;
    }

    public async Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default)
    {
        // 1. O IDistributedCache lê a string crua do Redis
        var cachedData = await _distributedCache.GetStringAsync(key, cancellationToken);

        if (string.IsNullOrWhiteSpace(cachedData))
            return default;

        // 2. Deserializa o JSON de volta para o tipo T especificado
        return JsonSerializer.Deserialize<T>(cachedData, JsonOptions);
    }

    public async Task SetAsync<T>(string key, T value, TimeSpan? expiration = null, CancellationToken cancellationToken = default)
    {
        // 1. Serializa o objeto C# para texto JSON
        var jsonData = JsonSerializer.Serialize(value, JsonOptions);

        // 2. Configura a Expiração Absoluta (por omissão: 5 minutos se não for passado nada)
        var options = new DistributedCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = expiration ?? TimeSpan.FromMinutes(5)
        };

        // 3. Grava no Redis
        await _distributedCache.SetStringAsync(key, jsonData, options, cancellationToken);
    }

    public async Task RemoveAsync(string key, CancellationToken cancellationToken = default)
    {
        await _distributedCache.RemoveAsync(key, cancellationToken);
    }
}