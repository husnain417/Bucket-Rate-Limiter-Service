using Microsoft.AspNetCore.Mvc;
using RateLimiter.Core;

namespace RateLimiter.Api.Controllers;

/// <summary>
/// Administrative API Controller for configuring client rate limit rules.
/// </summary>
[ApiController]
[Route("admin")]
public class AdminController : ControllerBase
{
    private readonly IRateLimiterStore _store;

    /// <summary>
    /// Initializes a new instance of the <see cref="AdminController"/> class.
    /// </summary>
    /// <param name="store">The rate limiter store.</param>
    public AdminController(IRateLimiterStore store)
    {
        _store = store;
    }

    /// <summary>
    /// Sets or updates the rate limit configuration for a specific client.
    /// </summary>
    /// <param name="clientKey">The unique key of the client to configure.</param>
    /// <param name="request">The configuration settings.</param>
    /// <returns>HTTP 200 OK with the applied configuration.</returns>
    [HttpPut("clients/{clientKey}/config")]
    public async Task<IActionResult> SetConfig(string clientKey, [FromBody] SetConfigRequest request)
    {
        var config = new ClientConfig
        {
            ClientKey = clientKey,
            RequestsPerSecond = request.RequestsPerSecond,
            BurstSize = request.BurstSize,
            Mode = request.Mode
        };
        await _store.SetConfigAsync(config);
        return Ok(config);
    }
}