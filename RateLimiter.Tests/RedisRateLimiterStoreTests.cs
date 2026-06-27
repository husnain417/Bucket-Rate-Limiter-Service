using Xunit;
using StackExchange.Redis;
using RateLimiter.Core;
using RateLimiter.Infrastructure;

namespace RateLimiter.Tests;

public class RedisRateLimiterStoreTests : IDisposable
{
    private readonly ConnectionMultiplexer _redis;
    private readonly RedisRateLimiterStore _store;

    public RedisRateLimiterStoreTests()
    {
        _redis = ConnectionMultiplexer.Connect("localhost:6380");
        _store = new RedisRateLimiterStore(_redis);
    }

    public void Dispose()
    {
        _redis.Dispose();
    }

    [Fact]
    public async Task GetConfigAsync_SetConfigAsync_RoundTrip()
    {
        var clientKey = $"test-client-{Guid.NewGuid()}";
        var config = new ClientConfig
        {
            ClientKey = clientKey,
            RequestsPerSecond = 5,
            BurstSize = 15,
            Mode = RateLimitMode.TokenBucket
        };

        // Initially config should not exist
        var initial = await _store.GetConfigAsync(clientKey);
        Assert.Null(initial);

        // Set config
        await _store.SetConfigAsync(config);

        // Fetch again and verify
        var retrieved = await _store.GetConfigAsync(clientKey);
        Assert.NotNull(retrieved);
        Assert.Equal(config.ClientKey, retrieved.ClientKey);
        Assert.Equal(config.RequestsPerSecond, retrieved.RequestsPerSecond);
        Assert.Equal(config.BurstSize, retrieved.BurstSize);
        Assert.Equal(config.Mode, retrieved.Mode);
    }

    [Fact]
    public async Task CheckAsync_Concurrency_NeverExceedsBurstSize()
    {
        var clientKey = $"concurrency-client-{Guid.NewGuid()}";
        var config = new ClientConfig
        {
            ClientKey = clientKey,
            RequestsPerSecond = 10,
            BurstSize = 10,
            Mode = RateLimitMode.TokenBucket
        };

        // We run 50 parallel requests. The burst size is 10.
        // Therefore, exactly 10 requests must be allowed, and 40 must be denied.
        int numRequests = 50;
        var tasks = new List<Task<RateLimitResult>>();
        long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        for (int i = 0; i < numRequests; i++)
        {
            tasks.Add(_store.CheckAsync(clientKey, config, now));
        }

        var results = await Task.WhenAll(tasks);

        int allowedCount = results.Count(r => r.Allowed);
        int deniedCount = results.Count(r => !r.Allowed);

        Assert.Equal(10, allowedCount);
        Assert.Equal(40, deniedCount);
    }

    [Fact]
    public async Task CheckAsync_SlidingWindow_LimitsAndAllowsAgain()
    {
        var clientKey = $"sliding-client-{Guid.NewGuid()}";
        var config = new ClientConfig
        {
            ClientKey = clientKey,
            RequestsPerSecond = 3, // Limit is 3 requests per 1000ms window
            BurstSize = 3,
            Mode = RateLimitMode.SlidingWindow
        };

        long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        // 1st request -> allowed
        var r1 = await _store.CheckAsync(clientKey, config, now);
        Assert.True(r1.Allowed);

        // 2nd request -> allowed
        var r2 = await _store.CheckAsync(clientKey, config, now);
        Assert.True(r2.Allowed);

        // 3rd request -> allowed
        var r3 = await _store.CheckAsync(clientKey, config, now);
        Assert.True(r3.Allowed);

        // 4th request (within same window) -> denied
        var r4 = await _store.CheckAsync(clientKey, config, now);
        Assert.False(r4.Allowed);

        // Advance time by 1001ms (outside the 1000ms window)
        long postWindow = now + 1001;

        // 5th request -> allowed again
        var r5 = await _store.CheckAsync(clientKey, config, postWindow);
        Assert.True(r5.Allowed);
    }
}
