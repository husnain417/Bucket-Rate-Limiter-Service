using System.Collections.Concurrent;

namespace RateLimiter.Core;

/// <summary>
/// An in-memory, thread-safe implementation of <see cref="IRateLimiterStore"/>.
/// Useful for testing, local execution, or single-instance applications.
/// </summary>
public class InMemoryRateLimiterStore : IRateLimiterStore
{
    private readonly ConcurrentDictionary<string, TokenBucketState> _buckets = new();
    private readonly ConcurrentDictionary<string, ClientConfig> _configs = new();

    private class TokenBucketState
    {
        public double Tokens { get; set; }
        public long LastRefillUnixMillis { get; set; }
    }

    /// <inheritdoc/>
    public Task<RateLimitResult> CheckAsync(string clientKey, ClientConfig config, long nowUnixMillis)
    {
        var state = _buckets.GetOrAdd(clientKey, key => new TokenBucketState
        {
            Tokens = config.BurstSize,
            LastRefillUnixMillis = nowUnixMillis
        });

        lock (state)
        {
            var bucket = new TokenBucket(config, state.Tokens, state.LastRefillUnixMillis);
            var result = bucket.TryConsume(nowUnixMillis);
            
            state.Tokens = bucket.Tokens;
            state.LastRefillUnixMillis = bucket.LastRefillUnixMillis;
            
            return Task.FromResult(result);
        }
    }

    /// <inheritdoc/>
    public Task<ClientConfig?> GetConfigAsync(string clientKey)
    {
        _configs.TryGetValue(clientKey, out var config);
        return Task.FromResult<ClientConfig?>(config);
    }

    /// <inheritdoc/>
    public Task SetConfigAsync(ClientConfig config)
    {
        _configs[config.ClientKey] = config;
        return Task.CompletedTask;
    }
}
