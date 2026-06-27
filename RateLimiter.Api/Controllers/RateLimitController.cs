using Microsoft.AspNetCore.Mvc;
using RateLimiter.Core;

namespace RateLimiter.Api.Controllers;

/// <summary>
/// API Controller for evaluating client rate limits.
/// </summary>
[ApiController]
[Route("ratelimit")]
public class RateLimitController : ControllerBase
{
    private readonly IRateLimiterStore _store;

    /// <summary>
    /// Initializes a new instance of the <see cref="RateLimitController"/> class.
    /// </summary>
    /// <param name="store">The rate limiter store.</param>
    public RateLimitController(IRateLimiterStore store)
    {
        _store = store;
    }

    /// <summary>
    /// Evaluates rate limit status for a given client key.
    /// </summary>
    /// <param name="request">The rate limit check request containing the client key.</param>
    /// <returns>HTTP 200 OK with details if allowed; HTTP 429 Too Many Requests if limited.</returns>
    [HttpPost("check")]
    public async Task<IActionResult> Check([FromBody] CheckRequest request)
    {
        var config = await _store.GetConfigAsync(request.ClientKey);
        if (config == null)
        {
            config = new ClientConfig
            {
                ClientKey = request.ClientKey,
                BurstSize = 100,
                RequestsPerSecond = 10
            };
        }

        var result = await _store.CheckAsync(request.ClientKey, config, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
        Response.Headers["X-RateLimit-Limit"] = result.Limit.ToString();
        Response.Headers["X-RateLimit-Remaining"] = result.Remaining.ToString();
        Response.Headers["X-RateLimit-Reset"] = result.ResetUnixSeconds.ToString();
        if (result.Allowed)
        {
            return Ok(result);
        }
        else
        {
            return TooManyRequests(result);
        }
    }

    private IActionResult TooManyRequests(RateLimitResult result)
    {
        return StatusCode(429, new { 
            Allowed = result.Allowed, 
            Remaining = result.Remaining, 
            ResetAfterMillis = result.ResetUnixSeconds - DateTimeOffset.UtcNow.ToUnixTimeSeconds() 
        });
    }
}

/// <summary>
/// Data transfer object for the client key rate limit verification request.
/// </summary>
public class CheckRequest
{
    /// <summary>
    /// Gets or sets the unique client identifier key.
    /// </summary>
    public string ClientKey { get; set; } = default!;
}