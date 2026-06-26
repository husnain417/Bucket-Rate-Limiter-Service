namespace RateLimiter.Core;

// This represents the ANSWER to "can this client make a request?"
// It needs to carry back enough info for the API to:
//   1. decide ALLOW or DENY
//   2. populate the X-RateLimit-* response headers (Stage 7, but design for it now)

public record RateLimitResult
{
    // Was the request allowed?
    public bool Allowed { get; init; }

    // What's the configured limit (so client knows their ceiling)?
    public int Limit { get; init; }

    // How many requests/tokens remain right now?
    public int Remaining { get; init; } 

    // When does the limit reset (as a Unix timestamp in seconds)?
    public long ResetUnixSeconds { get; init; }
}