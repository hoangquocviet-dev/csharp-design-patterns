using System;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;

namespace CSharpDesignPatterns.Caching;

public sealed class AsyncMemoizer<TKey, TValue> where TKey : notnull
{
    private readonly ConcurrentDictionary<TKey, Task<TValue>> _cache = new();

    public Task<TValue> GetOrAddAsync(TKey key, Func<TKey, CancellationToken, Task<TValue>> valueFactory, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(valueFactory);

        return _cache.GetOrAdd(key, k => ExecuteFactoryAsync(k, valueFactory, cancellationToken));
    }

    private async Task<TValue> ExecuteFactoryAsync(TKey key, Func<TKey, CancellationToken, Task<TValue>> factory, CancellationToken cancellationToken)
    {
        try
        {
            return await factory(key, cancellationToken).ConfigureAwait(false);
        }
        catch
        {
            _cache.TryRemove(key, out _);
            throw;
        }
    }
}
