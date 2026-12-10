using System;
using System.Diagnostics;
using System.Threading;

namespace CSharpDesignPatterns.RateLimiting;

public sealed class TokenBucketRateLimiter
{
    private readonly int _capacity;
    private readonly double _tokensPerTick;
    private readonly long _tickFrequency;
    private double _tokens;
    private long _lastRefillTicks;
    private readonly Lock _lock = new();

    public TokenBucketRateLimiter(int capacity, int tokensPerSecond)
    {
        _capacity = capacity;
        _tokens = capacity;
        _tokensPerTick = (double)tokensPerSecond / Stopwatch.Frequency;
        _tickFrequency = Stopwatch.GetTimestamp();
        _lastRefillTicks = _tickFrequency;
    }

    public bool TryConsume(int tokens = 1)
    {
        lock (_lock)
        {
            Refill();

            if (_tokens < tokens)
            {
                return false;
            }

            _tokens -= tokens;
            return true;
        }
    }

    private void Refill()
    {
        long currentTicks = Stopwatch.GetTimestamp();
        long elapsedTicks = currentTicks - _lastRefillTicks;

        if (elapsedTicks <= 0)
        {
            return;
        }

        double generatedTokens = elapsedTicks * _tokensPerTick;
        _tokens = Math.Min(_capacity, _tokens + generatedTokens);
        _lastRefillTicks = currentTicks;
    }
}
