namespace RateLimiter.Core;

public enum RateLimitMode
{
    TokenBucket,
    SlidingWindow
}

public class ClientConfig
{
    public string ClientKey { get; set; } = default;
    public int RequestsPerSecond { get; set; } = 10;
    public int BurstSize { get; set; } = 20;
    public RateLimitMode Mode { get; set; } = RateLimitMode.TokenBucket;
}