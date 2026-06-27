using RateLimiter.Core;

namespace RateLimiter.Api.Controllers;

public class SetConfigRequest
{
    // What fields does an admin need to provide to configure a client?
    // Think back to ClientConfig — which of its fields make sense
    // for an admin to SET, vs which ones get filled in automatically?
    public int RequestsPerSecond { get; set; }
    public int BurstSize { get; set; }
    public RateLimitMode Mode { get; set; }
}