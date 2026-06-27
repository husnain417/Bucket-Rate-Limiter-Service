namespace RateLimiter.Core;

/// <summary>
/// Defines the storage contract for rate limiter state and client configurations.
/// </summary>
public interface IRateLimiterStore
{
    /// <summary>
    /// Checks if a request from the specified client is permitted based on the provided configuration and current timestamp.
    /// </summary>
    /// <param name="clientKey">The unique identifier of the client.</param>
    /// <param name="config">The rate limiter rules for the client.</param>
    /// <param name="nowUnixMillis">The current time in Unix epoch milliseconds.</param>
    /// <returns>A <see cref="RateLimitResult"/> containing the outcome of the limit check.</returns>
    Task<RateLimitResult> CheckAsync(string clientKey, ClientConfig config, long nowUnixMillis);

    /// <summary>
    /// Fetches the stored rate limit configuration for the specified client.
    /// </summary>
    /// <param name="clientKey">The unique identifier of the client.</param>
    /// <returns>The <see cref="ClientConfig"/> if found; otherwise, null.</returns>
    Task<ClientConfig?> GetConfigAsync(string clientKey);

    /// <summary>
    /// Saves or overwrites the rate limit configuration for a client.
    /// </summary>
    /// <param name="config">The client configuration to save.</param>
    Task SetConfigAsync(ClientConfig config);
}