using StackExchange.Redis;
using System.Text.Json;
using RateLimiter.Core;

namespace RateLimiter.Infrastructure;

/// <summary>
/// Represents the internal raw state of a Token Bucket stored in Redis.
/// </summary>
public class BucketState
{
    /// <summary>
    /// Gets or sets the remaining number of tokens.
    /// </summary>
    public double Tokens { get; set; }

    /// <summary>
    /// Gets or sets the Unix epoch timestamp in milliseconds when the bucket was last refilled.
    /// </summary>
    public long LastRefillUnixMillis { get; set; }
}

/// <summary>
/// A Redis-backed implementation of <see cref="IRateLimiterStore"/> supporting atomic Token Bucket checks (via Lua script) and Sliding Window checks.
/// </summary>
public class RedisRateLimiterStore : IRateLimiterStore
{
    private readonly IDatabase _db;

    /// <summary>
    /// Initializes a new instance of the <see cref="RedisRateLimiterStore"/> class.
    /// </summary>
    /// <param name="redis">The Redis connection multiplexer.</param>
    public RedisRateLimiterStore(IConnectionMultiplexer redis)
    {
        _db = redis.GetDatabase();
    }

    /// <inheritdoc/>
    public async Task<ClientConfig?> GetConfigAsync(string clientKey)
    {
        var value = await _db.StringGetAsync($"config:{clientKey}");
        if (value.IsNullOrEmpty)
        {
            return null;
        }
        else
        {
            return JsonSerializer.Deserialize<ClientConfig>((string)value!);
        }
    }

    /// <inheritdoc/>
    public async Task SetConfigAsync(ClientConfig config)
    {
        var json = JsonSerializer.Serialize(config);
        await _db.StringSetAsync($"config:{config.ClientKey}", json);
    }

    private const string TokenBucketScript = @"
    local key = KEYS[1]
    local burstSize = tonumber(ARGV[1])
    local refillRatePerMs = tonumber(ARGV[2])
    local now = tonumber(ARGV[3])

    local data = redis.call('GET', key)
    local tokens
    local lastRefill

    if data then
        local decoded = cjson.decode(data)
        tokens = decoded.Tokens
        lastRefill = decoded.LastRefillUnixMillis
    else
        tokens = burstSize
        lastRefill = now
    end

    local elapsed = now - lastRefill
    if elapsed > 0 then
        tokens = math.min(burstSize, tokens + elapsed * refillRatePerMs)
        lastRefill = now
    end

    local allowed = 0
    if tokens >= 1 then
        tokens = tokens - 1
        allowed = 1
    end

    redis.call('SET', key, cjson.encode({Tokens = tokens, LastRefillUnixMillis = lastRefill}))

    return {allowed, tostring(tokens), tostring(lastRefill)}
";

    /// <inheritdoc/>
    public async Task<RateLimitResult> CheckAsync(string clientKey, ClientConfig config, long nowUnixMillis)
    {
        if (config.Mode == RateLimitMode.SlidingWindow)
        {
            return await CheckSlidingWindowAsync(clientKey, config, nowUnixMillis);
        }

        var key = $"bucket:{clientKey}";
        double refillRatePerMs = config.RequestsPerSecond / 1000.0;

        var redisResult = (RedisResult[])(await _db.ScriptEvaluateAsync(
            TokenBucketScript,
            new RedisKey[] { key },
            new RedisValue[] { config.BurstSize, refillRatePerMs, nowUnixMillis }
        ))!;

        bool allowed = (long)redisResult[0] == 1;
        double tokens = double.Parse((string)redisResult[1]!);
        long lastRefill = long.Parse((string)redisResult[2]!);

        long resetAt = nowUnixMillis + (long)((config.BurstSize - tokens) / refillRatePerMs);

        return new RateLimitResult
        {
            Allowed = allowed,
            Limit = config.BurstSize,
            Remaining = (int)tokens,
            ResetUnixSeconds = resetAt / 1000
        };
    }

    /// <summary>
    /// Performs a sliding window rate limit check using a Redis sorted set within a transaction.
    /// </summary>
    /// <param name="clientKey">The client identifier.</param>
    /// <param name="config">The rate limit config.</param>
    /// <param name="nowUnixMillis">The current timestamp in Unix epoch milliseconds.</param>
    /// <returns>A <see cref="RateLimitResult"/>.</returns>
    private async Task<RateLimitResult> CheckSlidingWindowAsync(string clientKey, ClientConfig config, long nowUnixMillis)
    {
        var key = $"window:{clientKey}";
        long windowMs = 1000; // 1 second window
        long windowStart = nowUnixMillis - windowMs;

        var tran = _db.CreateTransaction();
        _ = tran.SortedSetRemoveRangeByScoreAsync(key, double.NegativeInfinity, windowStart);
        var countTask = tran.SortedSetLengthAsync(key);
        await tran.ExecuteAsync();

        long count = await countTask;

        bool allowed = count < config.RequestsPerSecond;
        if (allowed)
        {
            await _db.SortedSetAddAsync(key, Guid.NewGuid().ToString(), nowUnixMillis);
            await _db.KeyExpireAsync(key, TimeSpan.FromMilliseconds(windowMs * 2));
        }

        return new RateLimitResult
        {
            Allowed = allowed,
            Limit = config.RequestsPerSecond,
            Remaining = (int)Math.Max(0, config.RequestsPerSecond - count - (allowed ? 1 : 0)),
            ResetUnixSeconds = (nowUnixMillis + windowMs) / 1000
        };
    }
}