using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CSharpDesignPatterns.Async;
using CSharpDesignPatterns.Domain;
using CSharpDesignPatterns.Guards;
using CSharpDesignPatterns.Pagination;
using CSharpDesignPatterns.RateLimiting;
using CSharpDesignPatterns.Resilience;
using DesignPatterns.Structural.Adapter;
using Xunit;

namespace CSharpDesignPatterns.Tests;

public class PatternTests
{
    [Fact]
    public void XmlToJsonAdapter_ConvertsLegacyXmlIdToJson()
    {
        IJsonDataProvider adapter = new XmlToJsonAdapter();
        Assert.Equal("{\"id\": 101}", adapter.GetJson());
    }

    [Fact]
    public void Result_MapAndBind_PreservesSuccessAndPropagatesFailure()
    {
        var ok = Result<int>.Success(21)
            .Map(x => x * 2)
            .Bind(x => Result<string>.Success($"val={x}"));

        Assert.True(ok.IsSuccess);
        Assert.Equal("val=42", ok.Value);

        var fail = Result<int>.Failure("boom")
            .Map(x => x * 2);

        Assert.True(fail.IsFailure);
        Assert.Equal("boom", fail.Error);
    }

    [Fact]
    public void Guard_ThrowsOnInvalidInputs_AndReturnsValidValues()
    {
        Assert.Equal("hello", Guard.AgainstNullOrWhiteSpace("hello"));
        Assert.Throws<ArgumentException>(() => Guard.AgainstNullOrWhiteSpace("   "));
        Assert.Throws<ArgumentOutOfRangeException>(() => Guard.AgainstNegativeOrZero(0));
        Assert.Throws<ArgumentException>(() => Guard.AgainstEmpty(Array.Empty<int>()));
    }

    [Fact]
    public void TokenBucketRateLimiter_EnforcesCapacity()
    {
        var limiter = new TokenBucketRateLimiter(capacity: 2, tokensPerSecond: 1);
        Assert.True(limiter.TryConsume());
        Assert.True(limiter.TryConsume());
        Assert.False(limiter.TryConsume());
    }

    [Fact]
    public async Task AsyncLazy_InitializesFactoryOnce()
    {
        int calls = 0;
        var lazy = new AsyncLazy<int>(async () =>
        {
            Interlocked.Increment(ref calls);
            await Task.Delay(5);
            return 99;
        });

        var results = await Task.WhenAll(lazy.Value, lazy.Value, lazy.Value);
        Assert.All(results, r => Assert.Equal(99, r));
        Assert.Equal(1, calls);
    }

    [Fact]
    public async Task AsyncCircuitBreaker_OpensAfterThresholdFailures()
    {
        var breaker = new AsyncCircuitBreaker(failureThreshold: 2, durationOfBreak: TimeSpan.FromSeconds(5));

        await Assert.ThrowsAsync<ApplicationException>(() =>
            breaker.ExecuteAsync<int>(_ => Task.FromException<int>(new ApplicationException("err1"))));
        await Assert.ThrowsAsync<ApplicationException>(() =>
            breaker.ExecuteAsync<int>(_ => Task.FromException<int>(new ApplicationException("err2"))));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            breaker.ExecuteAsync(_ => Task.FromResult(1)));
    }

    [Fact]
    public async Task CursorPager_PaginatesWithNextCursor()
    {
        var data = Enumerable.Range(1, 5).ToList();
        var pager = new CursorPager<int, int>(
            (cursor, take, _) => Task.FromResult(data.Where(x => cursor == 0 || x > cursor).Take(take)),
            x => x);

        var page1 = await pager.GetNextPageAsync(0, 2);
        Assert.Equal(new[] { 1, 2 }, page1.Items);
        Assert.True(page1.HasMore);
        Assert.Equal(2, page1.NextCursor);

        var page2 = await pager.GetNextPageAsync(page1.NextCursor, 2);
        Assert.Equal(new[] { 3, 4 }, page2.Items);
        Assert.True(page2.HasMore);

        var page3 = await pager.GetNextPageAsync(page2.NextCursor, 2);
        Assert.Equal(new[] { 5 }, page3.Items);
        Assert.False(page3.HasMore);
    }
}
