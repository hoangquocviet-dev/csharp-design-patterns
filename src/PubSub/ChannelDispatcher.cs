using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;

namespace CSharpDesignPatterns.PubSub;

public sealed class ChannelDispatcher<TMessage> : IAsyncDisposable
{
    private readonly Channel<TMessage> _channel;
    private readonly ConcurrentDictionary<Guid, Func<TMessage, CancellationToken, ValueTask>> _subscribers;
    private readonly CancellationTokenSource _cts;
    private readonly Task _processingTask;

    public ChannelDispatcher(BoundedChannelOptions? options = null)
    {
        options ??= new BoundedChannelOptions(1024)
        {
            FullMode = BoundedChannelFullMode.Wait
        };

        _channel = Channel.CreateBounded<TMessage>(options);
        _subscribers = new();
        _cts = new();
        _processingTask = Task.Run(() => ProcessQueueAsync(_cts.Token));
    }

    public async ValueTask<bool> PublishAsync(TMessage message, CancellationToken cancellationToken = default)
    {
        await _channel.Writer.WriteAsync(message, cancellationToken);
        return true;
    }

    public IDisposable Subscribe(Func<TMessage, CancellationToken, ValueTask> handler)
    {
        var id = Guid.NewGuid();
        _subscribers[id] = handler;
        return new SubscriptionToken(() => _subscribers.TryRemove(id, out _));
    }

    private async Task ProcessQueueAsync(CancellationToken cancellationToken)
    {
        try
        {
            await foreach (var message in _channel.Reader.ReadAllAsync(cancellationToken))
            {
                foreach (var handler in _subscribers.Values)
                {
                    _ = Task.Run(() => handler(message, cancellationToken), cancellationToken);
                }
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // Graceful termination
        }
    }

    public async ValueTask DisposeAsync()
    {
        _channel.Writer.Complete();
        await _cts.CancelAsync();
        try
        {
            await _processingTask;
        }
        catch (Exception)
        {
            // Swallow cancellation exceptions on exit
        }
        _cts.Dispose();
    }

    private sealed class SubscriptionToken(Action disposeAction) : IDisposable
    {
        private Action? _disposeAction = disposeAction;

        public void Dispose()
        {
            Interlocked.Exchange(ref _disposeAction, null)?.Invoke();
        }
    }
}
