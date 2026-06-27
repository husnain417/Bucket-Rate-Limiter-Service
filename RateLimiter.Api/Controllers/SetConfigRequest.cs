using RateLimiter.Core;

namespace RateLimiter.Api.Controllers;

/// <summary>
/// Data transfer object containing parameters to set/configure client rate limit rules.
/// </summary>
public class SetConfigRequest
{
    /// <summary>
    /// Gets or sets the client's allowed steady-state requests per second.
    /// </summary>
    public int RequestsPerSecond { get; set; }

    /// <summary>
    /// Gets or sets the client's maximum burst size (capacity of the token bucket).
    /// </summary>
    public int BurstSize { get; set; }

    /// <summary>
    /// Gets or sets the rate limiting mode to apply.
    /// </summary>
    public RateLimitMode Mode { get; set; }
}