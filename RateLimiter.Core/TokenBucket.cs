namespace RateLimiter.Core;

public class TokenBucket
{
    public double Tokens { get; private set; }
    public long LastRefillUnixMillis { get; private set; }
    private readonly int _burstSize;
    private readonly double _refillRatePerMs;

    public TokenBucket(ClientConfig config, double currentTokens, long lastRefillUnixMillis)
    {
        _burstSize = config.BurstSize;
        _refillRatePerMs = config.RequestsPerSecond / 1000.0;
        Tokens = currentTokens;
        LastRefillUnixMillis = lastRefillUnixMillis;
    }

    public RateLimitResult TryConsume(long nowUnixMillis)
    {
        var elapsed = nowUnixMillis - LastRefillUnixMillis;
        if(elapsed > 0)
        {
            Tokens = Math.Min(_burstSize, Tokens + elapsed * _refillRatePerMs);
            LastRefillUnixMillis = nowUnixMillis;
        }
        long resetAt = nowUnixMillis + (long)((_burstSize - Tokens) / _refillRatePerMs);
        if(Tokens >= 1)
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
