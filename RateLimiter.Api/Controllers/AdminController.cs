using Microsoft.AspNetCore.Mvc;
using RateLimiter.Core;

namespace RateLimiter.Api.Controllers;

[ApiController]
[Route("admin")]
public class AdminController : ControllerBase
{
    private readonly IRateLimiterStore _store;

    public AdminController(IRateLimiterStore store)
    {
        _store = store;
    }

    // PUT /admin/clients/{clientKey}/config
    // Takes clientKey from the URL route, and the rest of the config from the body.
    // Steps:
    //   1. build a ClientConfig from the route clientKey + body fields
    //   2. call _store.SetConfigAsync(config)
    //   3. return something sensible (200 OK with the saved config?)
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