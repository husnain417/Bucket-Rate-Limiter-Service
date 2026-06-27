namespace RateLimiter.Core;

/// <summary>
/// Implements the Token Bucket rate limiting algorithm.
/// Handles token refills based on elapsed time and consumption requests.
/// </summary>
public class TokenBucket
{
    /// <summary>
    /// Gets the current token count.
    /// </summary>
    public double Tokens { get; private set; }

    /// <summary>
    /// Gets the Unix epoch timestamp in milliseconds when the bucket was last refilled.
    /// </summary>
    public long LastRefillUnixMillis { get; private set; }

    private readonly int _burstSize;
    private readonly double _refillRatePerMs;

    /// <summary>
    /// Initializes a new instance of the <see cref="TokenBucket"/> class.
    /// </summary>
    /// <param name="config">The rate limit configuration.</param>
    /// <param name="currentTokens">The starting number of tokens in the bucket.</param>
    /// <param name="lastRefillUnixMillis">The timestamp of the last refill.</param>
    public TokenBucket(ClientConfig config, double currentTokens, long lastRefillUnixMillis)
    {
        _burstSize = config.BurstSize;
        _refillRatePerMs = config.RequestsPerSecond / 1000.0;
        Tokens = currentTokens;
        LastRefillUnixMillis = lastRefillUnixMillis;
    }

    /// <summary>
    /// Attempts to consume 1 token from the bucket after calculating any elapsed refills.
    /// </summary>
    /// <param name="nowUnixMillis">The current Unix epoch timestamp in milliseconds.</param>
    /// <returns>A <see cref="RateLimitResult"/> representing the allow/deny outcome.</returns>
    public RateLimitResult TryConsume(long nowUnixMillis)
    {
        var elapsed = nowUnixMillis - LastRefillUnixMillis;
        if (elapsed > 0)
        {
            Tokens = Math.Min(_burstSize, Tokens + elapsed * _refillRatePerMs);
            LastRefillUnixMillis = nowUnixMillis;
        }
        long resetAt = nowUnixMillis + (long)((_burstSize - Tokens) / _refillRatePerMs);
        if (Tokens >= 1)
        {
            Tokens -= 1;
            return new RateLimitResult
            {
                Allowed = true,
                Limit = _burstSize,
                Remaining = (int)Tokens,
                ResetUnixSeconds = resetAt / 1000
            };
        }
        else            
        {
            return new RateLimitResult
            {
                Allowed = false,
                Limit = _burstSize,
                Remaining = (int)Tokens,
                ResetUnixSeconds = resetAt / 1000
            };
        }
    }       
}
