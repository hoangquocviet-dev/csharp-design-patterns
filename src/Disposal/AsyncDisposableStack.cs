using System;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace CSharpDesignPatterns.Disposal;

public sealed class AsyncDisposableStack : IAsyncDisposable, IDisposable
{
    private readonly Stack<object> _disposables = new();
    private readonly Lock _lock = new();
    private bool _disposed;

    public void Push<T>(T disposable) where T : notnull
    {
        lock (_lock)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            _disposables.Push(disposable);
        }
    }

    public async ValueTask DisposeAsync()
    {
        List<object> items;
        lock (_lock)
        {
            if (_disposed) return;
            _disposed = true;
            items = [.. _disposables];
            _disposables.Clear();
        }

        foreach (var item in items)
        {
            switch (item)
            {
                case IAsyncDisposable asyncDisp:
                    await asyncDisp.DisposeAsync().ConfigureAwait(false);
                    break;
                case IDisposable disp:
                    disp.Dispose();
                    break;
            }
        }
        GC.SuppressFinalize(this);
    }

    public void Dispose()
    {
        List<object> items;
        lock (_lock)
        {
            if (_disposed) return;
            _disposed = true;
            items = [.. _disposables];
            _disposables.Clear();
        }

        foreach (var item in items)
        {
            if (item is IDisposable disp)
            {
                disp.Dispose();
            }
            else if (item is IAsyncDisposable asyncDisp)
            {
                asyncDisp.DisposeAsync().AsTask().GetAwaiter().GetResult();
            }
        }
        GC.SuppressFinalize(this);
    }
}
