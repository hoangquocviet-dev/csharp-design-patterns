using System;
using System.Collections.Concurrent;

namespace CSharpDesignPatterns.Pooling;

public sealed class ObjectPool<T> where T : class
{
    private readonly ConcurrentBag<T> _items = new();
    private readonly Func<T> _factory;
    private readonly Action<T>? _reset;
    private readonly int _maxCapacity;

    public ObjectPool(Func<T> factory, Action<T>? reset = null, int maxCapacity = 1024)
    {
        _factory = factory ?? throw new ArgumentNullException(nameof(factory));
        _reset = reset;
        _maxCapacity = maxCapacity;
    }

    public T Rent()
    {
        return _items.TryTake(out var item) ? item : _factory();
    }

    public void Return(T item)
    {
        ArgumentNullException.ThrowIfNull(item);
        
        if (_items.Count < _maxCapacity)
        {
            _reset?.Invoke(item);
            _items.Add(item);
        }
    }
}
