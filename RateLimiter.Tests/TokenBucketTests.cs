using Xunit;
using RateLimiter.Core;

namespace RateLimiter.Tests;

public class TokenBucketTests
{
    [Fact]
    public void TryConsume_RefillsTokensCorrectly()
    {
        var config = new ClientConfig { BurstSize = 10, RequestsPerSecond = 10 };
        var bucket = new TokenBucket(config, 5, 0);

        // 100 ms elapsed -> refills 100 * (10/1000.0) = 1 token.
        // Starting 5 + 1 refilled = 6. TryConsume consumes 1, remaining should be 5.
        var result = bucket.TryConsume(100);

        Assert.True(result.Allowed);
        Assert.Equal(5, result.Remaining);
    }

    [Fact]
    public void TryConsume_CappedAtBurstSize()
    {
        var config = new ClientConfig { BurstSize = 5, RequestsPerSecond = 10 };
        var bucket = new TokenBucket(config, 5, 0);

        // 1000 ms elapsed -> would refill 10 tokens, but capped at burstSize = 5.
        // Consuming 1 token leaves 4 remaining.
        var result = bucket.TryConsume(1000);

        Assert.True(result.Allowed);
        Assert.Equal(4, result.Remaining);
    }

    [Fact]
    public void TryConsume_FailsWhenEmptyAndRefillsSufficientlyLater()
    {
        var config = new ClientConfig { BurstSize = 5, RequestsPerSecond = 10 };
        var bucket = new TokenBucket(config, 0, 0);

        // Try to consume immediately with no tokens.
        var result1 = bucket.TryConsume(0);
        Assert.False(result1.Allowed);

        // 50 ms elapsed -> refills 0.5 tokens. Total = 0.5, which is < 1.0, so allowed should be false.
        var result2 = bucket.TryConsume(50);
        Assert.False(result2.Allowed);

        // 100 ms elapsed -> refills 1.0 token. Allowed should be true, remaining should be 0.
        var result3 = bucket.TryConsume(100);
        Assert.True(result3.Allowed);
        Assert.Equal(0, result3.Remaining);
    }
}
