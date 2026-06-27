namespace RateLimiter.Core;

/// <summary>
/// Represents the result of a rate limiting evaluation.
/// Contains decision outcome and values for HTTP headers.
/// </summary>
public record RateLimitResult
{
    /// <summary>
    /// Gets a value indicating whether the request is allowed.
    /// </summary>
    public bool Allowed { get; init; }

    /// <summary>
    /// Gets the configured limit capacity (e.g., burst size or max requests in window).
    /// </summary>
    public int Limit { get; init; }

    /// <summary>
    /// Gets the remaining number of tokens or allowed requests.
    /// </summary>
    public int Remaining { get; init; } 

    /// <summary>
    /// Gets the Unix epoch timestamp in seconds indicating when the limit will reset or refill.
    /// </summary>
    public long ResetUnixSeconds { get; init; }
}