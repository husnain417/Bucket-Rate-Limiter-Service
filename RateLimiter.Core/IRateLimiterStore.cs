namespace RateLimiter.Core;

public interface IRateLimiterStore
{
    // 1. Check if a request from this client is allowed right now.
    //    Needs: the client's key (to look up their bucket state)
    //           the client's config (rate/burst/mode, to know the rules)
    //           the current time (to do refill math)
    //    Returns (eventually): a RateLimitResult
    Task<RateLimitResult> CheckAsync(string clientKey, ClientConfig config, long nowUnixMillis);

    

    // 2. Fetch a client's stored config. Might not exist yet (new client),
    //    hence the nullable return type.
    Task<ClientConfig?> GetConfigAsync(string clientKey);

    // 3. Save/overwrite a client's config (used by admin endpoint).
    //    The config object itself already contains ClientKey, so no
    //    separate key parameter is needed.
    Task SetConfigAsync(ClientConfig config);
}