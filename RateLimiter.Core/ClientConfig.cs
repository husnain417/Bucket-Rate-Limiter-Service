namespace RateLimiter.Core;

/// <summary>
/// Specifies the supported rate limiting algorithms/modes.
/// </summary>
public enum RateLimitMode
{
    /// <summary>
    /// Token Bucket algorithm allowing smooth refills and burst allowance.
    /// </summary>
    TokenBucket,

    /// <summary>
    /// Sliding Window Log algorithm tracking exact requests over a rolling time window.
    /// </summary>
    SlidingWindow
}

/// <summary>
/// Configures the rate limiting parameters for a client.
/// </summary>
public class ClientConfig
{
    /// <summary>
    /// Gets or sets the unique key of the client.
    /// </summary>
    public string ClientKey { get; set; } = default!;

    /// <summary>
    /// Gets or sets the allowed requests per second.
    /// </summary>
    public int RequestsPerSecond { get; set; } = 10;

    /// <summary>
    /// Gets or sets the maximum burst size (capacity of the bucket).
    /// </summary>
    public int BurstSize { get; set; } = 20;

    /// <summary>
    /// Gets or sets the active rate limit mode.
    /// </summary>
    public RateLimitMode Mode { get; set; } = RateLimitMode.TokenBucket;
}