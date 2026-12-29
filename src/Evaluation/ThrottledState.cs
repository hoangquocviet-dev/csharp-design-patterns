using System;
using System.Threading;
using System.Threading.Tasks;

namespace CSharpDesignPatterns.Evaluation;

public sealed class ThrottledState<T>(T initialState, TimeSpan minInterval) where T : class
{
    private readonly TimeSpan _minInterval = minInterval;
    private T _currentValue = initialState;
    private long _lastUpdateTicks = 0;

    public T CurrentValue => Volatile.Read(ref _currentValue);

    public bool TryUpdate(T newValue, out T emittedValue)
    {
        ArgumentNullException.ThrowIfNull(newValue);
        long nowTicks = DateTime.UtcNow.Ticks;
        long lastTicks = Volatile.Read(ref _lastUpdateTicks);
        long intervalTicks = _minInterval.Ticks;

        if (nowTicks - lastTicks >= intervalTicks)
        {
            if (Interlocked.CompareExchange(ref _lastUpdateTicks, nowTicks, lastTicks) == lastTicks)
            {
                Volatile.Write(ref _currentValue, newValue);
                emittedValue = newValue;
                return true;
            }
        }

        emittedValue = _currentValue;
        return false;
    }

    public async ValueTask<T> UpdateAsync(T newValue, Func<T, CancellationToken, Task> onEmitAsync, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(newValue);
        ArgumentNullException.ThrowIfNull(onEmitAsync);

        Volatile.Write(ref _currentValue, newValue);
        long nowTicks = DateTime.UtcNow.Ticks;
        long lastTicks = Volatile.Read(ref _lastUpdateTicks);
        long intervalTicks = _minInterval.Ticks;

        if (nowTicks - lastTicks >= intervalTicks &&
            Interlocked.CompareExchange(ref _lastUpdateTicks, nowTicks, lastTicks) == lastTicks)
        {
            await onEmitAsync(newValue, cancellationToken).ConfigureAwait(false);
        }

        return _currentValue;
    }
}
