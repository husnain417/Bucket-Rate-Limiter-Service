using Microsoft.AspNetCore.Mvc;
using RateLimiter.Core;

namespace RateLimiter.Api.Controllers;

[ApiController]
[Route("ratelimit")]
public class RateLimitController : ControllerBase
{
    private readonly IRateLimiterStore _store;

    public RateLimitController(IRateLimiterStore store)
    {
        _store = store;
    }

    // POST /ratelimit/check
    // body: { "clientKey": "client-123" }
    // Steps inside:
    //   1. look up the client's config via _store.GetConfigAsync
    //      - if null, use some sensible default ClientConfig
    //   2. call _store.CheckAsync(clientKey, config, nowUnixMillis)
    //   3. return the RateLimitResult (Ok() if allowed, TooManyRequests-ish if not)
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

public class CheckRequest
{
    public string ClientKey { get; set; } = default!;
}