using Microsoft.Extensions.Caching.Memory;

namespace OrderFlow.API.Services;

public sealed record CacheStats(long Hits, long Misses, long Version);

public interface IProductCacheService
{
    Task<T> GetOrCreateAsync<T>(string keySuffix, Func<Task<T>> factory, TimeSpan? ttl = null);
    void InvalidateAll();
    CacheStats GetStats();
}

public sealed class ProductCacheService(IMemoryCache cache, IConfiguration configuration) : IProductCacheService
{
    private long _version = 1;
    private long _hits;
    private long _misses;

    private TimeSpan DefaultTtl =>
        TimeSpan.FromMinutes(configuration.GetValue<int?>("Cache:ProductListMinutes") ?? 5);

    public async Task<T> GetOrCreateAsync<T>(string keySuffix, Func<Task<T>> factory, TimeSpan? ttl = null)
    {
        var version = Interlocked.Read(ref _version);
        var cacheKey = $"products:v{version}:{keySuffix}";

        if (cache.TryGetValue(cacheKey, out T? cached) && cached is not null)
        {
            Interlocked.Increment(ref _hits);
            return cached;
        }

        Interlocked.Increment(ref _misses);
        var value = await factory();

        var duration = ttl ?? DefaultTtl;
        var options = new MemoryCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = duration,
            SlidingExpiration = TimeSpan.FromMinutes(Math.Max(1, duration.TotalMinutes / 2))
        };

        cache.Set(cacheKey, value, options);
        return value;
    }

    public void InvalidateAll()
    {
        // Incrementar la versión invalida lógicamente todas las vistas paginadas/filtradas en O(1).
        Interlocked.Increment(ref _version);
    }

    public CacheStats GetStats() =>
        new(Interlocked.Read(ref _hits), Interlocked.Read(ref _misses), Interlocked.Read(ref _version));
}
