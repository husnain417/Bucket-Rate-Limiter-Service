namespace RateLimiter.Core;

public record RateLimitResult(bool Allowed, int Limit, int Remaining, long ResetUnixSeconds);

public interface IRateLimiterStore
{
    Task<RateLimitResult> CheckAsync(ClientConfig config);
    Task<ClientConfig?> GetConfigAsync(string clientKey);
    Task SetConfigAsync(ClientConfig config);
}