using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace CSharpDesignPatterns.PubSub;

public sealed class InMemoryEventAggregator
{
    private readonly ConcurrentDictionary<Type, List<object>> _subscribers = new();

    public IDisposable Subscribe<TEvent>(Func<TEvent, Task> handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        var eventType = typeof(TEvent);
        
        _subscribers.AddOrUpdate(
            eventType,
            _ => [handler],
            (_, list) => { lock (list) { list.Add(handler); } return list; });

        return new Subscription(() => Unsubscribe(eventType, handler));
    }

    public async Task PublishAsync<TEvent>(TEvent eventMessage)
    {
        ArgumentNullException.ThrowIfNull(eventMessage);
        var eventType = typeof(TEvent);

        if (!_subscribers.TryGetValue(eventType, out var list))
        {
            return;
        }

        List<Func<TEvent, Task>> handlers;
        lock (list)
        {
            handlers = list.Cast<Func<TEvent, Task>>().ToList();
        }

        foreach (var handler in handlers)
        {
            await handler(eventMessage).ConfigureAwait(false);
        }
    }

    private void Unsubscribe(Type eventType, object handler)
    {
        if (_subscribers.TryGetValue(eventType, out var list))
        {
            lock (list)
            {
                list.Remove(handler);
            }
        }
    }

    private sealed class Subscription(Action unsubscribe) : IDisposable
    {
        private int _disposed;

        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposed, 1) == 0)
            {
                unsubscribe();
            }
        }
    }
}
